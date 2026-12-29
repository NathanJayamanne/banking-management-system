using BankWeb.Models.Dto;
using BankWeb.Services;
using Microsoft.AspNetCore.Mvc;

namespace BankWeb.Controllers
{
    [Route("Admin/Users")]
    public class UserManagementController : Controller
    {
        private readonly ApiClient _api;
        public UserManagementController(ApiClient api) => _api = api;

        [HttpGet]
        public async Task<IActionResult> Index(string? search)
        {
            var users = await _api.GetAsync<List<UserProfileVm>>("/api/users");
            if (users == null) return NotFound();

            if (!string.IsNullOrWhiteSpace(search))
                users = users.Where(u =>
                    (u.Name != null && u.Name.Contains(search, StringComparison.OrdinalIgnoreCase)) ||
                    (u.Email != null && u.Email.Contains(search, StringComparison.OrdinalIgnoreCase)) ||
                    (u.Phone != null && u.Phone.Contains(search, StringComparison.OrdinalIgnoreCase))
                ).ToList();

            ViewBag.Search = search;
            return View(users);
        }

        [HttpGet("Edit/{id}")]
        public async Task<IActionResult> Edit(int id)
        {
            var user = await _api.GetAsync<UserProfileVm>($"/api/users/{id}");
            if (user == null) return NotFound();
            var dto = new UpdateUserProfileDto { Name = user.Name ?? "", Email = user.Email ?? "", Phone = user.Phone };
            return View(dto);
        }

        [HttpPost("Edit/{id}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, UpdateUserProfileDto dto)
        {
            var resp = await _api.PutAsync($"/api/users/{id}", dto);
            if (resp.IsSuccessStatusCode)
                return RedirectToAction(nameof(Index));

            ModelState.AddModelError("", "Failed to update user.");
            return View(dto);
        }

        [HttpPost("Delete/{id}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var resp = await _api.DeleteAsync($"/api/users/{id}");

            if (resp.IsSuccessStatusCode)
            {
                return RedirectToAction(nameof(Index));
            }

            var content = await resp.Content.ReadAsStringAsync();
            TempData["Error"] = string.IsNullOrWhiteSpace(content)
                ? "Failed to delete user."
                : content;  
            return RedirectToAction(nameof(Index));
        }



        [HttpGet("Create")]
        public IActionResult Create() => View(new CreateUserDto());

        [HttpPost("Create")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateUserDto dto)
        {
            if (!ModelState.IsValid) return View(dto);
            var resp = await _api.PostAsync("/api/users", dto);
            if (resp.IsSuccessStatusCode) return RedirectToAction(nameof(Index));
            ModelState.AddModelError("", "Failed to create user.");
            return View(dto);
        }



        [HttpGet("ResetPassword/{id}")]
        public IActionResult ResetPassword(int id) { ViewBag.UserId = id; return View(new ResetPasswordVm()); }

        [HttpPost("ResetPassword/{id}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(int id, ResetPasswordVm vm)
        {
            if (!ModelState.IsValid) { ViewBag.UserId = id; return View(vm); }
            var resp = await _api.PostAsync($"/api/users/{id}/reset-password", vm);
            if (resp.IsSuccessStatusCode) return RedirectToAction(nameof(Index));
            ModelState.AddModelError("", "Failed to reset password.");
            ViewBag.UserId = id; return View(vm);
        }


    }
}
