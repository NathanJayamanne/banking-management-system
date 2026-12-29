using System.Threading;
using System.Threading.Tasks;

namespace BankApi.Services
{
    // Safwan's Code for part b
    public interface IAdminActionLogger
    {
        Task LogAsync(int actorUserId, string actorEmail, string actionType, string targetType, string? targetId, string? summary, System.DateTime createdUtc, CancellationToken ct);
    }
}

