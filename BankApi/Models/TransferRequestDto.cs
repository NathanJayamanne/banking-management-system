
using System.ComponentModel.DataAnnotations;

namespace BankApi.Models
{
    // Safwan's Code for Part B
  
    /// <summary>
    /// Contract sent from the MVC app to the Web API to initiate a money transfer.
    /// This is a simple Data Transfer Object (DTO): it holds only the data required
    /// to perform the transfer and does not contain any business logic or EF metadata.
    ///
    /// Data structure:
    ///   - string SourceAccountNumber: the debited account (must belong to the actor).
    ///   - string DestinationAccountNumber: the credited account (can be same user or different user).
    ///   - decimal Amount: positive money value (2 decimal places expected by API).
    ///   - string? Description: optional short note for the ledger/audit trail.
    ///   - int ActorUserId: who is requesting this transfer (from session on MVC side).
    ///
    /// Validation strategy:
    ///   - DataAnnotations here provide early model binding validation (400 Bad Request).
    ///   - Deeper rules (ownership, existence, balance, self-transfer) are enforced in the service.
    /// </summary>
    public sealed class TransferRequestDto
    {
        /// <summary>
        /// The debited account number. Must exist and be owned by ActorUserId.
        /// </summary>
        [Required]
        [Display(Name = "Source Account Number")]
        [StringLength(32, MinimumLength = 3, ErrorMessage = "Source account number length looks invalid.")]
        // Optional: allow digits and dashes (e.g., 123-456). Relax if your data uses a different format.
        [RegularExpression(@"^[A-Za-z0-9\- ]+$", ErrorMessage = "Account number can contain letters, digits, spaces, and dashes only.")]

        public string SourceAccountNumber { get; set; } = string.Empty;

        /// <summary>
        /// The credited account number. Must exist and be different from SourceAccountNumber.
        /// </summary>
        [Required]
        [Display(Name = "Destination Account Number")]
        [StringLength(32, MinimumLength = 3, ErrorMessage = "Destination account number length looks invalid.")]
        [RegularExpression(@"^[A-Za-z0-9\- ]+$", ErrorMessage = "Account number can contain letters, digits, spaces, and dashes only.")]

        public string DestinationAccountNumber { get; set; } = string.Empty;

        /// <summary>
        /// Transfer amount. Must be > 0.00. The API/service will also enforce an upper bound if needed.
        /// </summary>
        [Required]
        [Range(typeof(decimal), "0.01", "79228162514264337593543950335", // decimal.MaxValue
            ErrorMessage = "Amount must be greater than 0.00.")]
        public decimal Amount { get; set; }

        /// <summary>
        /// Optional human-readable description (e.g., "Rent October").
        /// Will be stored alongside transaction rows and/or in audit trails.
        /// </summary>
        [StringLength(140, ErrorMessage = "Description cannot exceed 140 characters.")]
        public string? Description { get; set; }

        /// <summary>
        /// The user initiating this transfer (populated by the MVC app from session).
        /// The API uses this to verify ownership of the source account and for auditing.
        /// </summary>
        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "Actor user id must be a positive integer.")]
        public int ActorUserId { get; set; }
    }
}
