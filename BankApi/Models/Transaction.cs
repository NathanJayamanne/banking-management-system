using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BankApi.Models
{
    // summary
    // Transaction record for auditing deposits and withdrawals on an account.
    
    public class Transaction
    {
        public int Id { get; set; }

        /// <summary>FK → Accounts.Id</summary>
        [Required]
        public int AccountId { get; set; }

        /// <summary>Navigation to Account (required).</summary>
        public Account Account { get; set; } = default!;

        /// <summary>Deposit = 1, Withdrawal = 2</summary>
        [Required]
        public TransactionType Type { get; set; }

        /// <summary>Amount of the transaction (always > 0 for both deposit/withdrawal).</summary>
        [Column(TypeName = "decimal(18,2)")]
        [Range(0.01, double.MaxValue)]
        public decimal Amount { get; set; }

        /// <summary>Balance just before applying this transaction.</summary>
        [Column(TypeName = "decimal(18,2)")]
        public decimal BalanceBefore { get; set; }

        /// <summary>Balance immediately after applying this transaction.</summary>
        [Column(TypeName = "decimal(18,2)")]
        public decimal BalanceAfter { get; set; }

        /// <summary>Optional client-provided reference (e.g., note, external id).</summary>
        [StringLength(128)]
        public string? Reference { get; set; }

        /// <summary>Optional metadata (free-form JSON string if needed).</summary>
        public string? Metadata { get; set; }

        /// <summary>UTC timestamp when the transaction was created.</summary>
        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    }

    public enum TransactionType
    {
        Deposit = 1,
        Withdrawal = 2
    }
}
