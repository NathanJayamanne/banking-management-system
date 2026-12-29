using System.ComponentModel.DataAnnotations;

namespace BankApi.Models
{
    /// <summary>
    /// Request DTO for deposits and withdrawals. We’ll reuse this shape for both endpoints.
    /// </summary>
    public record TransactionCreateDto(
        [Required, StringLength(32)] string AccountNumber,
        [Range(0.01, double.MaxValue)] decimal Amount,
        [StringLength(128)] string? Reference
    );

    /// <summary>
    /// Read DTO returned by the API after a transaction is created or queried.
    /// </summary>
    public record TransactionDto(
        int Id,
        string AccountNumber,
        TransactionType Type,
        decimal Amount,
        decimal BalanceBefore,
        decimal BalanceAfter,
        DateTime CreatedAtUtc,
        string? Reference,
        string? Metadata
    );
}
