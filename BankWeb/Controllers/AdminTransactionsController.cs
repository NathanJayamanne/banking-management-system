// ========================== AdminTransactionsController.cs ==========================
// Purpose:
//   Admin read-only grid for transactions. Because your views live under
//     BankWeb/Views/Admin/Transactions.cshtml
//   (NOT /Views/AdminTransactions/Transactions.cshtml),
//   we return the view with an **explicit path** using View("~/Views/Admin/Transactions.cshtml", model).
//
// Data strategy:
//   - We prefer a server-wide endpoint but since we only have
//       GET /api/Transactions/by-account/{accountNumber}
//     we aggregate client-side:
//       1) GET /api/accounts  (Id, AccountNumber, HolderName)
//       2) For each account, GET /api/Transactions/by-account/{accountNumber}
//       3) Join/minimally map -> grid rows
//   - Then apply filters (q/type/date), sort, and paging in-memory.
// ------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;

namespace BankWeb.Models.AdminTransactions
{
    /// <summary>Query parameters bound from query string.</summary>
    public sealed class TransactionQueryVm
    {
        public string? Q { get; set; }
        public string Type { get; set; } = "All";       // All | Deposit | Withdrawal | Transfer (UI)
        public DateTime? From { get; set; }             // Local time from UI; we convert to UTC for compare
        public DateTime? To { get; set; }               // Local time from UI; we convert to UTC for compare
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;         // 20 | 50 | 100
        public string Sort { get; set; } = "dateDesc";  // dateDesc | dateAsc | amountDesc | amountAsc
    }

    /// <summary>One row in the admin transactions grid.</summary>
    public sealed class AdminTransactionRowVm
    {
        public int Id { get; set; }
        public string AccountNumber { get; set; } = "";
        public string? HolderName { get; set; }
        public string Type { get; set; } = "";          // Deposit | Withdrawal | Transfer (mapped from int)
        public decimal Amount { get; set; }
        public string? Description { get; set; }
        public string? Reference { get; set; }
        public DateTime CreatedAtUtc { get; set; }
    }

    /// <summary>Simple paging envelope so the view can render controls easily.</summary>
    public sealed class PagedResult<T>
    {
        public List<T> Items { get; set; } = new();
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalCount { get; set; }
        public int TotalPages { get; set; }
    }

    /// <summary>Minimal projection of Account returned by /api/accounts.</summary>
    public sealed class AccountLite
    {
        public int Id { get; set; }
        public string AccountNumber { get; set; } = "";
        public string? HolderName { get; set; }
    }

    /// <summary>Raw transaction shape from /api/Transactions/by-account/{accountNumber}.</summary>
    public sealed class TransactionRaw
    {
        public int Id { get; set; }
        public int AccountId { get; set; }
        public int Type { get; set; }                 // 1 = Deposit, 2 = Withdrawal, else treated as Transfer
        public decimal Amount { get; set; }
        public string? Description { get; set; }
        public string? Reference { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public string? AccountNumber { get; set; }    // Some APIs may send it; we keep it if present
    }
}

namespace BankWeb.Controllers
{
    using BankWeb.Models.AdminTransactions;

    public sealed class AdminTransactionsController : Controller
    {
        private readonly IHttpClientFactory _httpFactory;
        private readonly string _apiBase;

        public AdminTransactionsController(IHttpClientFactory httpFactory, IConfiguration config)
        {
            _httpFactory = httpFactory;
            _apiBase = config["Api:BaseUrl"]?.TrimEnd('/')
                ?? throw new InvalidOperationException("Missing Api:BaseUrl in appsettings.json");
        }

        /// <summary>Create an HttpClient pointed at the API base.</summary>
        private HttpClient CreateApi()
        {
            var c = _httpFactory.CreateClient();
            c.BaseAddress = new Uri(_apiBase);
            return c;
        }

        /// <summary>
        /// GET /Admin/Transactions
        /// Renders the grid using explicit view path: ~/Views/Admin/Transactions.cshtml
        /// Using explicit path avoids folder-name coupling to controller name.
        /// </summary>
        [HttpGet("/Admin/Transactions")]
        public async Task<IActionResult> Index([FromQuery] TransactionQueryVm query)
        {
            // Guard: require a logged-in session (replace with real admin check if you have one)
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId is null)
                return RedirectToAction("Login", "Auth");

            // Normalize paging to stay within sensible bounds
            query.Page = Math.Max(1, query.Page);
            query.PageSize = Math.Clamp(query.PageSize, 5, 100);

            var all = new List<AdminTransactionRowVm>();

            try
            {
                using var api = CreateApi();

                // 1) Load all accounts once
                var accounts = await api.GetFromJsonAsync<List<AccountLite>>("/api/accounts")
                               ?? new List<AccountLite>();
                var accById = accounts.ToDictionary(a => a.Id, a => a);

                // 2) For each account, fetch its transactions and map to row VMs
                foreach (var acc in accounts)
                {
                    var txs = await api.GetFromJsonAsync<List<TransactionRaw>>(
                                  $"/api/Transactions/by-account/{Uri.EscapeDataString(acc.AccountNumber)}")
                              ?? new List<TransactionRaw>();

                    foreach (var t in txs)
                    {
                        // Map numeric type -> friendly name for UI
                        var typeName = t.Type switch { 1 => "Deposit", 2 => "Withdrawal", _ => "Transfer" };

                        // Ensure AccountNumber is filled (prefer dictionary by AccountId; else API field; else loop acc)
                        var accountNumber = accById.TryGetValue(t.AccountId, out var accRef)
                            ? accRef.AccountNumber
                            : (t.AccountNumber ?? acc.AccountNumber);

                        all.Add(new AdminTransactionRowVm
                        {
                            Id = t.Id,
                            AccountNumber = accountNumber,
                            HolderName = acc.HolderName,
                            Type = typeName,
                            Amount = t.Amount,
                            Description = t.Description,
                            Reference = t.Reference,
                            CreatedAtUtc = t.CreatedAtUtc
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                // Friendly banner; the page will still render a (possibly empty) grid
                TempData["ToastError"] = $"Could not load transactions: {ex.Message}";
            }

            // ---------------- Filters (client-side) ----------------
            IEnumerable<AdminTransactionRowVm> filtered = all;

            if (!string.IsNullOrWhiteSpace(query.Q))
            {
                var needle = query.Q.Trim();
                filtered = filtered.Where(x =>
                    (x.AccountNumber?.Contains(needle, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (x.HolderName?.Contains(needle, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (x.Description?.Contains(needle, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (x.Reference?.Contains(needle, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (x.Type?.Contains(needle, StringComparison.OrdinalIgnoreCase) ?? false));
            }

            if (!string.Equals(query.Type, "All", StringComparison.OrdinalIgnoreCase))
                filtered = filtered.Where(x => string.Equals(x.Type, query.Type, StringComparison.OrdinalIgnoreCase));

            if (query.From.HasValue)
                filtered = filtered.Where(x => x.CreatedAtUtc >= query.From.Value.ToUniversalTime());

            if (query.To.HasValue)
                filtered = filtered.Where(x => x.CreatedAtUtc <= query.To.Value.ToUniversalTime());

            // ---------------- Sorting ----------------
            filtered = query.Sort switch
            {
                "dateAsc" => filtered.OrderBy(x => x.CreatedAtUtc),
                "amountDesc" => filtered.OrderByDescending(x => x.Amount),
                "amountAsc" => filtered.OrderBy(x => x.Amount),
                _ => filtered.OrderByDescending(x => x.CreatedAtUtc) // dateDesc default
            };

            // ---------------- Paging ----------------
            var total = filtered.Count();
            var items = filtered.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToList();

            var result = new PagedResult<AdminTransactionRowVm>
            {
                Items = items,
                Page = query.Page,
                PageSize = query.PageSize,
                TotalCount = total,
                TotalPages = Math.Max(1, (int)Math.Ceiling(total / (double)query.PageSize))
            };

            // IMPORTANT: explicit view path to match your folder:
            //   BankWeb/Views/Admin/Transactions.cshtml
            return View("~/Views/Admin/Transactions.cshtml", (result, query));
        }
    }
}
