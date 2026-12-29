using BankApi.Models;

namespace BankApi.Services
{
    /// <summary>
    /// Business logic for deposits, withdrawals, and transaction queries.
    /// </summary>
    public interface ITransactionService
    {
        Task<TransactionDto> DepositAsync(string accountNumber, decimal amount, string? reference, CancellationToken ct = default);
        Task<TransactionDto> WithdrawAsync(string accountNumber, decimal amount, string? reference, CancellationToken ct = default);

        Task<TransactionDto?> GetAsync(int id, CancellationToken ct = default);
        Task<IReadOnlyList<TransactionDto>> ListByAccountAsync(string accountNumber, int page = 1, int pageSize = 20, CancellationToken ct = default);
    }
}
