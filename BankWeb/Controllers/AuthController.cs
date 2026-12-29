using BankWeb.Models.Dto;
using BankWeb.Services;
using Microsoft.AspNetCore.Mvc;

namespace BankWeb.Controllers
{
    public class AuthController : Controller
    {
        private readonly ApiClient _api;
        public AuthController(ApiClient api) => _api = api;

        [HttpGet]
        public IActionResult Login() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginDto dto)
        {
            var users = await _api.GetAsync<List<UserProfileVm>>("/api/users");
            var user = users?.FirstOrDefault(u =>
                u.Email?.Equals(dto.Email, StringComparison.OrdinalIgnoreCase) == true);

            if (user == null)
            {
                ModelState.AddModelError("", "Invalid credentials");
                return View();
            }

            HttpContext.Session.SetInt32("UserId", user.Id);
            HttpContext.Session.SetString("UserEmail", user.Email ?? "");
            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }
    }
}
