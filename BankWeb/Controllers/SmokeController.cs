using BankWeb.Services;
using Microsoft.AspNetCore.Mvc;

namespace BankWeb.Controllers
{
    public class SmokeController : Controller
    {
        private readonly ApiClient _api;
        public SmokeController(ApiClient api) => _api = api;

        // TEMP: until auth is ready
        private int CurrentUserId => 1;

        [HttpGet("/smoke/users")]
        public async Task<IActionResult> Users()
        {
            var user = await _api.GetAsync<object>($"/api/users/{CurrentUserId}");
            return Content(user is null ? "FAIL: /api/users/1" : "OK: /api/users/1");
        }

        [HttpGet("/smoke/accounts")]
        public async Task<IActionResult> Accounts()
        {
            var accounts = await _api.GetAsync<object>($"/api/accounts");
            return Content(accounts is null ? "FAIL: /api/accounts" : "OK: /api/accounts");
        }
    }
}
