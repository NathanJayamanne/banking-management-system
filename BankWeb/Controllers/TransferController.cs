using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using BankWeb.Models.Dto;
using Microsoft.AspNetCore.Http;          // for Session GetInt32
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration; // for IConfiguration

namespace BankWeb.Controllers
{
    /// <summary>
    /// MVC controller for the Money Transfer feature.
    /// Responsibilities:
    ///  - GET /Transfer/New : fetch user's accounts and render the form
    ///  - POST /Transfer/New: send transfer request to Web API, display success/error
    ///
    /// Data sources:
    ///  - Reads UserId (and optionally UserEmail) from Session for actor context.
    ///  - Calls Web API at {ApiBaseUrl}/api/... using HttpClient.
    ///
    /// Error handling:
    ///  - Maps API ProblemDetails into ModelState for friendly inline messages.
    ///  - Uses TempData to pass toast messages to the view.
    /// </summary>
    public sealed class TransferController : Controller
    {
        private readonly IHttpClientFactory _httpFactory;
        private readonly string _apiBase;

        public TransferController(IHttpClientFactory httpFactory, IConfiguration config)
        {
            _httpFactory = httpFactory;
            _apiBase = config["Api:BaseUrl"]?.TrimEnd('/')
                ?? throw new InvalidOperationException("Missing Api:BaseUrl in appsettings.json");
        }

        // Helper: create an API client preconfigured with the base address
        private HttpClient CreateApi()
        {
            var client = _httpFactory.CreateClient(); // unnamed client is fine
            client.BaseAddress = new Uri(_apiBase);
            return client;
        }

        /// <summary>
        /// Render the transfer form with the current user's source accounts.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> New()
        {
            // Guard: ensure we have a logged-in user
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId is null)
                return RedirectToAction("Login", "Auth");

            var vm = new TransferFormVm();

            // Fetch accounts owned by this user to populate source dropdown.
            // Endpoint example: /api/accounts?ownerId=123
            try
            {
                using var api = CreateApi();
                var accounts = await api.GetFromJsonAsync<List<AccountSummaryVm>>($"/api/accounts?ownerId={userId.Value}");
                vm.SourceAccounts = accounts ?? new List<AccountSummaryVm>();
            }
            catch (Exception ex)
            {
                // Surface a friendly banner if API is down
                TempData["ErrorBanner"] = $"Could not load accounts. {ex.Message}";
            }

            return View(vm);
        }

        /// <summary>
        /// Submit the transfer to the Web API and show a success/failure toast.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> New(TransferFormVm form)
        {
            // Guard: ensure we have a logged-in user
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId is null)
                return RedirectToAction("Login", "Auth");

            // Basic server-side validation (amount > 0, non-empty fields)
            if (!ModelState.IsValid)
            {
                // Refill the accounts list for redisplay
                await PopulateSourceAccountsAsync(form, userId.Value);
                return View(form);
            }

            // Extra guard: source != destination (null-safe)
            var src = (form.SourceAccountNumber ?? string.Empty).Trim();
            var dst = (form.DestinationAccountNumber ?? string.Empty).Trim();

            if (string.Equals(src, dst, StringComparison.OrdinalIgnoreCase))
            {
                ModelState.AddModelError(nameof(form.DestinationAccountNumber), "Destination must be different to source.");
                await PopulateSourceAccountsAsync(form, userId.Value);
                return View(form);
            }

            // Build request payload that the Web API expects
            var payload = new TransferRequestDto
            {
                SourceAccountNumber = src,
                DestinationAccountNumber = dst,
                Amount = form.Amount,
                Description = string.IsNullOrWhiteSpace(form.Description) ? null : form.Description!.Trim(),
                ActorUserId = userId.Value
            };

            try
            {
                using var api = CreateApi();
                var resp = await api.PostAsJsonAsync("/api/transactions/transfer", payload);

                if (resp.IsSuccessStatusCode)
                {
                    // Success → show toast and clear amount/description only
                    TempData["ToastSuccess"] = $"Transfer of {form.Amount:0.00} submitted.";
                    ModelState.Clear();
                    form.Amount = 0;
                    form.Description = null;

                    // Reload accounts to reflect updated balances when the page rerenders
                    await PopulateSourceAccountsAsync(form, userId.Value);
                    return View(form);
                }

                // Map ProblemDetails to user-friendly feedback (null-safe)
                var vpd = await resp.Content.ReadFromJsonAsync<ValidationProblemDetails>();
                if (vpd?.Errors != null)
                {
                    var detail = vpd.Detail ?? vpd.Title ?? "Transfer failed.";
                    TempData["ToastError"] = detail;

                    foreach (var kvp in vpd.Errors)
                    {
                        var key = kvp.Key ?? string.Empty;
                        var msgs = kvp.Value;
                        if (msgs == null) continue;
                        foreach (var msg in msgs)
                            ModelState.AddModelError(key, msg ?? "Invalid value.");
                    }
                }
                else
                {
                    var pd = await resp.Content.ReadFromJsonAsync<ProblemDetails>();
                    TempData["ToastError"] = (pd?.Detail ?? pd?.Title) ?? $"Transfer failed. HTTP {(int)resp.StatusCode} {resp.ReasonPhrase}";
                }
            }
            catch (Exception ex)
            {
                TempData["ToastError"] = $"Transfer failed: {ex.Message}";
            }

            // Refill accounts and redisplay the form with errors
            await PopulateSourceAccountsAsync(form, userId.Value);
            return View(form);
        }

        /// <summary>
        /// Helper: repopulates the source accounts list for redisplay after POST.
        /// </summary>
        private async Task PopulateSourceAccountsAsync(TransferFormVm vm, int userId)
        {
            try
            {
                using var api = CreateApi();
                var accounts = await api.GetFromJsonAsync<List<AccountSummaryVm>>($"/api/accounts?ownerId={userId}");
                vm.SourceAccounts = accounts ?? new List<AccountSummaryVm>();
            }
            catch
            {
                vm.SourceAccounts = new List<AccountSummaryVm>();
            }
        }
    }
}
