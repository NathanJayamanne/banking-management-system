using System;

namespace BankWeb.Models.Dto
{
    // Safwan's part B
    /// <summary>
    /// Minimal projection of an Account for populating the source account dropdown.
    /// This shape matches the Web API /api/accounts response fields we actually use.
    /// Data structure:
    ///   - Id               : internal int id
    ///   - AccountNumber    : human-facing identifier (shown in UI)
    ///   - HolderName       : for display
    ///   - Balance          : current money balance
    /// </summary>
    public sealed class AccountSummaryVm
    {
        public int Id { get; set; }
        public string AccountNumber { get; set; } = string.Empty;
        public string? HolderName { get; set; }
        public decimal Balance { get; set; }

        public int? UserId { get; set; }

    }
}
