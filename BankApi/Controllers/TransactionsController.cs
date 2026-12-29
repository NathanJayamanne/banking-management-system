using BankApi.Models;
using BankApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace BankApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class TransactionsController : ControllerBase
{
    private readonly ITransactionService _svc;

    public TransactionsController(ITransactionService svc)
    {
        _svc = svc;
    }

    /// <summary>
    /// Make a deposit into an account and record a transaction.
    /// </summary>
    [HttpPost("deposit")]
    public async Task<IActionResult> Deposit([FromBody] TransactionCreateDto dto, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        try
        {
            var trn = await _svc.DepositAsync(dto.AccountNumber, dto.Amount, dto.Reference, ct);

            // 201 with Location to the transaction resource
            return CreatedAtAction(nameof(GetById), new { id = trn.Id }, trn);
        }
        catch (AccountNotFoundException ex)
        {
            return NotFound(Problem(
                title: "Account not found.",
                detail: ex.Message,
                statusCode: StatusCodes.Status404NotFound));
        }
        catch (InvalidAmountException ex)
        {
            return UnprocessableEntity(Problem(
                title: "Invalid amount.",
                detail: ex.Message,
                statusCode: StatusCodes.Status422UnprocessableEntity));
        }
    }

    /// <summary>
    /// Withdraw from an account and record a transaction.
    /// </summary>
    [HttpPost("withdraw")]
    public async Task<IActionResult> Withdraw([FromBody] TransactionCreateDto dto, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        try
        {
            var trn = await _svc.WithdrawAsync(dto.AccountNumber, dto.Amount, dto.Reference, ct);
            return CreatedAtAction(nameof(GetById), new { id = trn.Id }, trn);
        }
        catch (AccountNotFoundException ex)
        {
            return NotFound(Problem(
                title: "Account not found.",
                detail: ex.Message,
                statusCode: StatusCodes.Status404NotFound));
        }
        catch (InvalidAmountException ex)
        {
            return UnprocessableEntity(Problem(
                title: "Invalid amount.",
                detail: ex.Message,
                statusCode: StatusCodes.Status422UnprocessableEntity));
        }
        catch (InsufficientFundsException ex)
        {
            return Conflict(Problem(
                title: "Insufficient funds.",
                detail: ex.Message,
                statusCode: StatusCodes.Status409Conflict));
        }
    }

    /// <summary>
    /// Get a single transaction by id.
    /// </summary>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById([FromRoute] int id, CancellationToken ct)
    {
        var trn = await _svc.GetAsync(id, ct);
        if (trn is null)
        {
            return NotFound(Problem(
                title: "Transaction not found.",
                detail: $"Transaction with id '{id}' was not found.",
                statusCode: StatusCodes.Status404NotFound));
        }

        return Ok(trn);
    }

    /// <summary>
    /// List transactions by account number (paged).
    /// </summary>
    [HttpGet("by-account/{accountNumber}")]
    public async Task<IActionResult> ListByAccount(
        [FromRoute] string accountNumber,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        try
        {
            var items = await _svc.ListByAccountAsync(accountNumber, page, pageSize, ct);
            return Ok(items);
        }
        catch (AccountNotFoundException ex)
        {
            return NotFound(Problem(
                title: "Account not found.",
                detail: ex.Message,
                statusCode: StatusCodes.Status404NotFound));
        }
    }
}

