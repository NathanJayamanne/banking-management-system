using System;

namespace BankApi.Models
{
    /// <summary>
    /// Minimal audit record for admin/user-sensitive actions.
    /// Indexes should be added on CreatedUtc DESC, ActorEmail, ActionType.
    /// </summary>
    public sealed class AdminAction
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public int ActorUserId { get; set; }             // who did the action
        public string ActorEmail { get; set; } = string.Empty;

        public string ActionType { get; set; } = string.Empty;  // e.g., "TransferInitiated", "UserUpdated"
        public string TargetType { get; set; } = "Account";     // e.g., "User", "Account", "Transaction", "System"
        public string? TargetId { get; set; }                   // e.g., destination account, user id

        public string? Summary { get; set; }                    // short human-readable summary (<=256)
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    }
}
