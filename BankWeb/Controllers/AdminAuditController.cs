// ============================= AdminAuditController.cs =============================
// Purpose:
//    Admin audit log grid. Your view lives at:
//       BankWeb/Views/Admin/Audit.cshtml
//    so we return with an **explicit view path**: View("~/Views/Admin/Audit.cshtml", model)
//
// Data strategy:
//    - Prefer server-side list: GET /api/admin-actions?q=&actorEmail=&actionType=&from=&to=&page=&pageSize=&sort=
//    - If not supported, fallback: GET /api/admin-actions (all) and filter/sort/page client-side.
//    - Columns: Timestamp (UTC), ActorEmail, ActionType, TargetType/Id, Summary
// -----------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;

namespace BankWeb.Models.AdminAudit
{
    public sealed class AuditQueryVm
    {
        public string? ActorEmail { get; set; }
        public string? ActionType { get; set; }        // e.g. TransferInitiated, UserUpdated, etc.
        public string? Q { get; set; }                 // free text over Summary/TargetId/ActionType/ActorEmail
        public DateTime? From { get; set; }            // local time
        public DateTime? To { get; set; }              // local time
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;        // 20 | 50 | 100
        public string Sort { get; set; } = "dateDesc"; // dateDesc | dateAsc
    }

    public sealed class AdminActionVm
    {
        public int Id { get; set; }
        public int? ActorUserId { get; set; }
        public string? ActorEmail { get; set; }
        public string ActionType { get; set; } = "";
        public string TargetType { get; set; } = "";
        public string? TargetId { get; set; }
        public string? Summary { get; set; }
        public DateTime CreatedUtc { get; set; }
    }

    public sealed class PagedResult<T>
    {
        public List<T> Items { get; set; } = new();
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalCount { get; set; }
        public int TotalPages { get; set; }
    }

    /// <summary>Raw shape (unpaged) we map from when doing client-side filtering.</summary>
    public sealed class AdminActionRaw
    {
        public int Id { get; set; }
        public int? ActorUserId { get; set; }
        public string? ActorEmail { get; set; }
        public string ActionType { get; set; } = "";
        public string TargetType { get; set; } = "";
        public string? TargetId { get; set; }
        public string? Summary { get; set; }
        public DateTime CreatedUtc { get; set; }
    }
}

namespace BankWeb.Controllers
{
    using BankWeb.Models.AdminAudit;

    public sealed class AdminAuditController : Controller
    {
        private readonly IHttpClientFactory _httpFactory;
        private readonly string _apiBase;

        public AdminAuditController(IHttpClientFactory httpFactory, IConfiguration config)
        {
            _httpFactory = httpFactory;
            _apiBase = config["Api:BaseUrl"]?.TrimEnd('/')
                ?? throw new InvalidOperationException("Missing Api:BaseUrl in appsettings.json");
        }

        private HttpClient CreateApi()
        {
            var c = _httpFactory.CreateClient();
            c.BaseAddress = new Uri(_apiBase);
            return c;
        }

        /// <summary>
        /// GET /Admin/Audit
        /// Uses explicit view path: ~/Views/Admin/Audit.cshtml
        /// </summary>
        [HttpGet("/Admin/Audit")]
        public async Task<IActionResult> Index([FromQuery] AuditQueryVm query)
        {
            // Guard: require login (swap for real admin-role check if available)
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId is null)
                return RedirectToAction("Login", "Auth");

            // Normalize paging
            query.Page = Math.Max(1, query.Page);
            query.PageSize = Math.Clamp(query.PageSize, 5, 100);

            // ---------------- Preferred: server-side endpoint with filters ----------------
            try
            {
                using var api = CreateApi();

                string? from = query.From.HasValue ? query.From.Value.ToUniversalTime().ToString("o") : null;
                string? to = query.To.HasValue ? query.To.Value.ToUniversalTime().ToString("o") : null;

                var parts = new List<string>();
                if (!string.IsNullOrWhiteSpace(query.ActorEmail)) parts.Add($"actorEmail={Uri.EscapeDataString(query.ActorEmail)}");
                if (!string.IsNullOrWhiteSpace(query.ActionType)) parts.Add($"actionType={Uri.EscapeDataString(query.ActionType)}");
                if (!string.IsNullOrWhiteSpace(query.Q)) parts.Add($"q={Uri.EscapeDataString(query.Q)}");
                if (!string.IsNullOrEmpty(from)) parts.Add($"from={Uri.EscapeDataString(from)}");
                if (!string.IsNullOrEmpty(to)) parts.Add($"to={Uri.EscapeDataString(to)}");
                parts.Add($"page={query.Page}");
                parts.Add($"pageSize={query.PageSize}");
                parts.Add($"sort={Uri.EscapeDataString(query.Sort)}");

                var url = "/api/admin-actions" + (parts.Count > 0 ? "?" + string.Join("&", parts) : "");
                var server = await api.GetFromJsonAsync<PagedResult<AdminActionVm>>(url);

                // If API returns a proper paging envelope, use it.
                if (server?.Items != null && server.TotalPages >= 0)
                {
                    ViewBag.UsedServerEndpoint = true;
                    return View("~/Views/Admin/Audit.cshtml", (server, query));
                }
            }
            catch
            {
                // Ignore and fall back to client-side mode
            }

            // ---------------- Fallback: fetch all and filter in-memory ----------------
            try
            {
                using var api = CreateApi();

                // *** FIX START: Use GetAsync instead of GetFromJsonAsync for resilient reading ***
                var response = await api.GetAsync("/api/admin-actions");

                List<AdminActionRaw> allRaw;

                if (response.IsSuccessStatusCode)
                {
                    // Only attempt to read JSON array if the status code is successful
                    allRaw = await response.Content.ReadFromJsonAsync<List<AdminActionRaw>>()
                                ?? new List<AdminActionRaw>();
                }
                else
                {
                    // Handle API failure gracefully: log the error and proceed with an empty list.
                    // Reading content as string is often useful for debugging API errors.
                    var errorContent = await response.Content.ReadAsStringAsync();

                    // Log the detailed error using TempData so it shows up on the page
                    TempData["ToastError"] = $"API Error ({(int)response.StatusCode} {response.ReasonPhrase}) fetching audit log. Response: {errorContent.Substring(0, Math.Min(100, errorContent.Length))}...";

                    allRaw = new List<AdminActionRaw>();
                }
                // *** FIX END ***

                IEnumerable<AdminActionVm> list = allRaw.Select(a => new AdminActionVm
                {
                    Id = a.Id,
                    ActorUserId = a.ActorUserId,
                    ActorEmail = a.ActorEmail,
                    ActionType = a.ActionType,
                    TargetType = a.TargetType,
                    TargetId = a.TargetId,
                    Summary = a.Summary,
                    CreatedUtc = a.CreatedUtc
                });

                // Filters
                if (!string.IsNullOrWhiteSpace(query.ActorEmail))
                {
                    var em = query.ActorEmail.Trim();
                    list = list.Where(x => (x.ActorEmail?.Contains(em, StringComparison.OrdinalIgnoreCase) ?? false));
                }
                if (!string.IsNullOrWhiteSpace(query.ActionType))
                {
                    var at = query.ActionType.Trim();
                    list = list.Where(x => string.Equals(x.ActionType, at, StringComparison.OrdinalIgnoreCase));
                }
                if (!string.IsNullOrWhiteSpace(query.Q))
                {
                    var needle = query.Q.Trim();
                    list = list.Where(x =>
                        (x.Summary?.Contains(needle, StringComparison.OrdinalIgnoreCase) ?? false) ||
                        (x.TargetId?.Contains(needle, StringComparison.OrdinalIgnoreCase) ?? false) ||
                        (x.ActionType?.Contains(needle, StringComparison.OrdinalIgnoreCase) ?? false) ||
                        (x.ActorEmail?.Contains(needle, StringComparison.OrdinalIgnoreCase) ?? false));
                }
                if (query.From.HasValue)
                {
                    var fromUtc = query.From.Value.ToUniversalTime();
                    list = list.Where(x => x.CreatedUtc >= fromUtc);
                }
                if (query.To.HasValue)
                {
                    var toUtc = query.To.Value.ToUniversalTime();
                    list = list.Where(x => x.CreatedUtc <= toUtc);
                }

                // Sort (only date for audit)
                list = query.Sort == "dateAsc"
                    ? list.OrderBy(x => x.CreatedUtc)
                    : list.OrderByDescending(x => x.CreatedUtc);

                // Page
                var total = list.Count();
                var items = list.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToList();

                var result = new PagedResult<AdminActionVm>
                {
                    Items = items,
                    Page = query.Page,
                    PageSize = query.PageSize,
                    TotalCount = total,
                    TotalPages = Math.Max(1, (int)Math.Ceiling(total / (double)query.PageSize))
                };

                ViewBag.UsedServerEndpoint = false;
                // IMPORTANT: explicit view path to match your folder:
                //    BankWeb/Views/Admin/Audit.cshtml
                return View("~/Views/Admin/Audit.cshtml", (result, query));
            }
            catch (Exception ex)
            {
                // Show friendly banner and return empty page so UI still renders
                TempData["ToastError"] = $"Could not load audit log: {ex.Message}";
                var empty = new PagedResult<AdminActionVm>
                {
                    Items = new List<AdminActionVm>(),
                    Page = query.Page,
                    PageSize = query.PageSize,
                    TotalCount = 0,
                    TotalPages = 1
                };
                return View("~/Views/Admin/Audit.cshtml", (empty, query));
            }
        }
    }
}
