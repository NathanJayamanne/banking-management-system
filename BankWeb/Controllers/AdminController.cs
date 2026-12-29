using System.Net.Http.Json;
using BankWeb.Models.Dto;
using BankWeb.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;

namespace BankWeb.Controllers
{
    [Route("[controller]")]
    public class AdminController : Controller
    {
        private readonly ApiClient _api;
        public AdminController(ApiClient api) => _api = api;

        // Get the currently logged-in user's id from session
        private int? CurrentUserId => HttpContext.Session.GetInt32("UserId");

        [HttpGet("Profile")]
        public async Task<IActionResult> Profile()
        {
            // not logged in → go to login
            if (CurrentUserId is null)
                return RedirectToAction("Login", "Auth");

            // load the current user's profile from the API
            var vm = await _api.GetAsync<UserProfileVm>($"/api/users/{CurrentUserId.Value}");
            if (vm is null)
                return NotFound();

            var form = new UpdateUserProfileDto
            {
                Name = vm.Name ?? string.Empty,
                Email = vm.Email ?? string.Empty,
                Phone = vm.Phone
                // NewPassword left null by default
            };

            ViewBag.Display = vm; // for read-only display
            return View(form);
        }

        [HttpPost("Profile")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(UpdateUserProfileDto dto)
        {
            if (!ModelState.IsValid)
                return View(dto);

            if (CurrentUserId is null)
                return RedirectToAction("Login", "Auth");

            var resp = await _api.PutAsync($"/api/users/{CurrentUserId.Value}", dto);

            if (resp.IsSuccessStatusCode)
                return RedirectToAction(nameof(Profile));

            // Show API problem detail if provided
            var problem = await resp.Content.ReadFromJsonAsync<ProblemDetails>();
            ModelState.AddModelError(string.Empty, problem?.Detail ?? "Update failed.");
            return View(dto);
        }
    }
}

