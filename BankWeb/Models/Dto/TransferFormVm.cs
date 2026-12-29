using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace BankWeb.Models.Dto
{
    /// <summary>
    /// ViewModel for the Transfer form (GET renders accounts; POST binds inputs).
    /// Data structure:
    ///   - SourceAccounts           : dropdown options (render-only; not posted)
    ///   - SourceAccountNumber      : chosen source
    ///   - DestinationAccountNumber : text input
    ///   - Amount                   : money (> 0)
    ///   - Description              : optional note
    /// </summary>
    public sealed class TransferFormVm
    {
        // Render-only list for GET /Transfer/New
        public List<AccountSummaryVm> SourceAccounts { get; set; } = new();

        [Required]
        [Display(Name = "From (source account)")]
        public string SourceAccountNumber { get; set; } = string.Empty;

        [Required]
        [Display(Name = "To (destination account)")]
        public string DestinationAccountNumber { get; set; } = string.Empty;

        [Required]
        [Range(typeof(decimal), "0.01", "79228162514264337593543950335", ErrorMessage = "Amount must be greater than 0.00")]
        public decimal Amount { get; set; }

        [StringLength(140)]
        public string? Description { get; set; }
    }
}
