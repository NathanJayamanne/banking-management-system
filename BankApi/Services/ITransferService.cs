using BankApi.Models;
using System.Threading;
using System.Threading.Tasks;

namespace BankApi.Services
{
    // Safwan's Code for Part B

    /// <summary>
    /// Defines the contract for the money transfer use case.
    ///
    /// Data structures involved:
    ///   - TransferRequestDto: input contract from the frontend (BankWeb).
    ///   - TransferResponseDto: confirmation payload returned to the caller.
    ///
    /// Concurrency & atomicity (to be implemented later):
    ///   - The eventual implementation MUST wrap debit (source) and credit (destination)
    ///     in a SINGLE database transaction so both succeed or both fail (all-or-nothing).
    ///   - Recommended: use EF Core transaction (BeginTransaction/Commit/Rollback).
    ///   - Optional: add optimistic concurrency (RowVersion) on Accounts to detect
    ///     concurrent balance updates (return 409 Conflict on mismatch).
    ///
    /// Audit logging (to be implemented later):
    ///   - On successful commit, record an Admin/User action with:
    ///       ActionType = "TransferInitiated"
    ///       TargetType = "Account"
    ///       TargetId   = "<dest-account-number>"
    ///       Summary    = "Transfer 123.45 from <src> to <dest> by <actorEmail|actorId>"
    /// </summary>
    public interface ITransferService
    {
        /// <summary>
        /// Initiates a money transfer between two accounts (can be same user or cross-user).
        /// VALIDATION (enforced in implementation):
        ///   - Source account exists and belongs to ActorUserId.
        ///   - Destination account exists and is different from source.
        ///   - Amount > 0; source has sufficient funds.
        ///   - Business rules for max/min limits if required by the assignment.
        ///
        /// ERROR MAPPING (suggested for the controller):
        ///   - 400 BadRequest: basic model validation fails.
        ///   - 404 NotFound: source or destination not found; or source not owned by actor.
        ///   - 422 UnprocessableEntity: insufficient funds.
        ///   - 409 Conflict: optimistic concurrency conflict (if enabled).
        ///   - 500 InternalServerError: unexpected failures.
        /// </summary>
        Task<TransferResponseDto> TransferAsync(TransferRequestDto request, CancellationToken ct);
    }
}
