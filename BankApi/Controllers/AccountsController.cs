using BankApi.Data;
using BankApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BankApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AccountsController : ControllerBase
{
    private readonly AppDbContext _db;
    public AccountsController(AppDbContext db) => _db = db;

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] AccountCreateDto dto)
    {

        var account = new Account
        {
            AccountNumber = dto.AccountNumber,
            HolderName = dto.HolderName,
            Balance = dto.Balance
        };


        _db.Accounts.Add(account);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return Conflict(Problem(
                title: "Duplicate value.",
                detail: $"An account with AccountNumber '{dto.AccountNumber}' already exists.",
                statusCode: StatusCodes.Status409Conflict));
        }

        return CreatedAtAction(nameof(GetById), new { id = account.Id }, account);
    }





    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var acc = await _db.Accounts.FindAsync(id);

        if (acc is null)
        {
            return NotFound(Problem(
                title:"Account not found.", 
                detail:$"Account with id '{id}' was not found", 
                statusCode:StatusCodes.Status404NotFound));
        }

        return Ok(acc);
    }



    [HttpGet]
    public IActionResult GetAllAccounts()
    {
        var accounts = _db.Accounts.ToList();
        return Ok(accounts);
    }




    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] AccountUpdateDto dto)
    {

        var acc = await _db.Accounts.FindAsync(id);

        if (acc is null)
        {
            return NotFound(Problem(
                    title: "Resource not found.",
                    detail: $"Account with id '{id}' was not found.",
                    statusCode: StatusCodes.Status404NotFound));
        }


        acc.HolderName = dto.HolderName;
        acc.Balance = dto.Balance;



        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            return BadRequest(Problem(
                title:"Database Update Failed",
                detail:ex.Message,
                statusCode:StatusCodes.Status400BadRequest));
        }

        return NoContent();
    }





    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var acc = await _db.Accounts.FindAsync(id);
        if (acc is null)
        {
            return NotFound(Problem(
                 title: "Resource not found.",
                 detail: $"Account with id '{id}' was not found.",
                 statusCode: StatusCodes.Status404NotFound));
        }


        _db.Accounts.Remove(acc);
        await _db.SaveChangesAsync();


        return NoContent();
    }
}
