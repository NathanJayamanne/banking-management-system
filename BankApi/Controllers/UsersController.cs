using BankApi.Models;
using BankApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace BankApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class UsersController : ControllerBase
{
    private readonly IUserService _svc;
    public UsersController(IUserService svc) => _svc = svc;




    [HttpPost]
    public async Task<IActionResult> Create([FromBody] UserCreateDto dto, CancellationToken ct)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        try
        {
            var created = await _svc.CreateAsync(dto, ct);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(Problem(title: "Duplicate email.", detail: ex.Message, statusCode: 409));
        }
    }





    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id, CancellationToken ct)
        => (await _svc.GetByIdAsync(id, ct)) is { } u ? Ok(u)
           : NotFound(Problem(title: "User not found.", detail: $"User '{id}' not found.", statusCode: 404));





    [HttpGet("by-email/{email}")]
    public async Task<IActionResult> GetByEmail(string email, CancellationToken ct)
        => (await _svc.GetByEmailAsync(email, ct)) is { } u ? Ok(u)
           : NotFound(Problem(title: "User not found.", detail: $"Email '{email}' not found.", statusCode: 404));




    [HttpGet("by-username/{name}")]
    public async Task<IActionResult> GetByUsername(string name, CancellationToken ct)
        => (await _svc.GetByUsernameAsync(name, ct)) is { } u ? Ok(u)
           : NotFound(Problem(title: "User not found.", detail: $"Username '{name}' not found.", statusCode: 404));





    [HttpGet]
    public async Task<IActionResult> List([FromQuery] int page = 1, [FromQuery] int pageSize = 50, CancellationToken ct = default)
        => Ok(await _svc.ListAsync(page, pageSize, ct));






    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UserUpdateDto dto, CancellationToken ct)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        try
        {
            await _svc.UpdateAsync(id, dto, ct);
            return NoContent();
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(Problem(title: "User not found.", detail: ex.Message, statusCode: 404));
        }
    }





    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        try
        {
            await _svc.DeleteAsync(id, ct);
            return NoContent();
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(Problem(title: "User not found.", detail: ex.Message, statusCode: 404));
        }
    }




    [HttpPost("{id:int}/reset-password")]
    public async Task<IActionResult> ResetPassword(int id, [FromBody] ResetPasswordDto dto, CancellationToken ct)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        try { await _svc.ResetPasswordAsync(id, dto.NewPassword, ct); return NoContent(); }
        catch (KeyNotFoundException ex) { return NotFound(Problem(title: "User not found.", detail: ex.Message, statusCode: 404)); }
    }



}
