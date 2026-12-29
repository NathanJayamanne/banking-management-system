using BankWeb.Models.Dto;
using BankWeb.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Json;
using System.Security.Claims;

namespace BankWeb.Controllers
{
    [Route("[controller]")]
    public class UserController : Controller
    {
        private readonly ApiClient _api;
        public UserController(ApiClient api) => _api = api;

        private int? CurrentUserId => HttpContext.Session.GetInt32("UserId");

        [HttpGet("Profile")]
        public async Task<IActionResult> Profile()
        {
            if (CurrentUserId is null)
                return RedirectToAction("Login", "Auth");

            var vm = await _api.GetAsync<UserProfileVm>($"/api/users/{CurrentUserId.Value}");
            if (vm is null) return NotFound();

            var form = new UpdateUserProfileDto
            {
                Name = vm.Name ?? "",
                Email = vm.Email ?? "",
                Phone = vm.Phone,
                // NewPassword left null (user can enter to change)
            };

            ViewBag.Display = vm;
            return View(form);
        }

        [HttpPost("Profile")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(UpdateUserProfileDto dto)
        {
            if (!ModelState.IsValid) return View(dto);
            if (CurrentUserId is null) return RedirectToAction("Login", "Auth");

            var resp = await _api.PutAsync($"/api/users/{CurrentUserId.Value}", dto);
            if (resp.IsSuccessStatusCode)
                return RedirectToAction(nameof(Profile));

            // Try to read ProblemDetails; otherwise fall back to raw text
            try
            {
                var problem = await resp.Content.ReadFromJsonAsync<ProblemDetails>();
                ModelState.AddModelError(string.Empty, problem?.Detail ?? problem?.Title ?? "Update failed.");
            }
            catch
            {
                var text = await resp.Content.ReadAsStringAsync();
                ModelState.AddModelError(string.Empty, $"API error {(int)resp.StatusCode} {resp.ReasonPhrase}. {text}");
            }

            return View(dto);
        }

        [HttpGet("Accounts")]
        public async Task<IActionResult> Accounts()
        {
            // 1) Get all accounts from your API
            var list = await _api.GetAsync<List<AccountSummaryVm>>("/api/accounts")
                       ?? new List<AccountSummaryVm>();

            // 2) Resolve the current user's id from claims
            var userId = HttpContext.Session.GetInt32("UserId");

            // 3) Filter on client side
            list = list.Where(a => a.UserId == userId).ToList();

            // 4) Send filtered list to the view (your .cshtml stays the same)
            return View(list);
        }
    }
}
