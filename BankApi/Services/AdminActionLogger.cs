using System;
using System.Threading;
using System.Threading.Tasks;
using BankApi.Data;
using BankApi.Models;

namespace BankApi.Services
{
    // Safwan's code for Part B

    /// <summary>
    /// Persists AdminAction entries. Thin abstraction so any service can log without duplicating code.
    /// </summary>
    public sealed class AdminActionLogger : IAdminActionLogger
    {
        private readonly AppDbContext _db;
        public AdminActionLogger(AppDbContext db) => _db = db;

        public async Task LogAsync(int actorUserId, string actorEmail, string actionType, string targetType, string? targetId, string? summary, DateTime createdUtc, CancellationToken ct)
        {
            _db.AdminActions.Add(new AdminAction
            {
                ActorUserId = actorUserId,
                ActorEmail = actorEmail ?? string.Empty,
                ActionType = actionType,
                TargetType = targetType,
                TargetId = targetId,
                Summary = summary,
                CreatedUtc = createdUtc
            });

            await _db.SaveChangesAsync(ct);
        }
    }
}
