using BankWeb.Models.Dto;
using BankWeb.Services;
using Microsoft.AspNetCore.Mvc;


namespace BankWeb.Controllers
{
    [Route("[controller]")]
    public class TransactionController : Controller
    {
        private readonly ApiClient _api;
        public TransactionController(ApiClient api) => _api = api;

        // Route: /Transaction/{accountNumber}?startDate=...&endDate=...
        [HttpGet("{accountNumber}")]
        public async Task<IActionResult> Index(string accountNumber, DateTime? startDate, DateTime? endDate)
        {
            // 1. API Call
            var list = await _api.GetAsync<List<TransactionVm>>($"/api/transactions/by-account/{accountNumber}");

            if (list == null)
                // Returning a specific message when no transactions are found is helpful for debugging
                return NotFound($"No transactions found for account: {accountNumber}.");

            // 2. Server-side Filtering by date range (if query parameters are provided)
            if (startDate.HasValue)
                list = list.Where(t => t.CreatedAtUtc >= startDate.Value).ToList();
            if (endDate.HasValue)
                list = list.Where(t => t.CreatedAtUtc <= endDate.Value).ToList();

            // 3. Prepare View Data
            ViewBag.AccountNumber = accountNumber;
            return View(list.OrderByDescending(t => t.CreatedAtUtc).ToList());
        }
    }
}