using System;
using System.Threading;
using System.Threading.Tasks;
using BankApi.Data;              // AppDbContext
using BankApi.Models;            // Account, Transaction, TransactionType, User TransderRequestDto, TransactionRequestDto,

using Microsoft.EntityFrameworkCore;

namespace BankApi.Services
{
    /// <summary>
    /// Implements the money transfer use case.
    ///
    /// Data structures used:
    /// - AppDbContext: EF Core context with DbSet<Account>, DbSet<Transaction>, DbSet<User>, DbSet<AdminAction>.
    /// - Account: has AccountNumber (string), UserId (int), Balance (decimal).
    /// - Transaction: immutable ledger with Amount, Type, BalanceBefore/After, CreatedAtUtc.
    ///
    /// Concurrency & atomicity:
    /// - Uses ONE EF Core database transaction so debit and credit succeed together or rollback together.
    ///
    /// NEW: Audit logging
    /// - After a successful commit, we record an AdminAction with:
    ///     ActionType = "TransferInitiated"
    ///     TargetType = "Account"
    ///     TargetId   = <destination account number>
    ///     Summary    = "$<amount> from <src> to <dest>"
    ///     Actor      = (id & email of the user initiating transfer)
    /// </summary>
    public sealed class TransferService : ITransferService
    {
        private readonly AppDbContext _db;

        // NEW: logger dependency to persist AdminAction rows
        private readonly IAdminActionLogger _logger;

        public TransferService(AppDbContext db, IAdminActionLogger logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<TransferResponseDto> TransferAsync(TransferRequestDto request, CancellationToken ct)
        {
            // ---- Basic guards ----
            if (string.Equals(request.SourceAccountNumber, request.DestinationAccountNumber, StringComparison.OrdinalIgnoreCase))
                throw new TransferException(400, "Source and destination accounts must be different.");

            if (request.Amount <= 0m)
                throw new TransferException(400, "Amount must be greater than 0.00.");

            if (request.Amount > 100_000m) // demo safety cap
                throw new TransferException(400, "Amount exceeds the permitted limit for a single transfer.");

            // Load accounts
            var source = await _db.Accounts
                .AsTracking()
                .SingleOrDefaultAsync(a => a.AccountNumber == request.SourceAccountNumber, ct);

            if (source is null)
                throw new TransferException(404, $"Source account '{request.SourceAccountNumber}' not found.");

            // Ownership check: source must belong to actor
            if (source.UserId != request.ActorUserId)
                throw new TransferException(404, "Source account not found for the current user.");

            var dest = await _db.Accounts
                .AsTracking()
                .SingleOrDefaultAsync(a => a.AccountNumber == request.DestinationAccountNumber, ct);

            if (dest is null)
                throw new TransferException(404, $"Destination account '{request.DestinationAccountNumber}' not found.");

            // Capture balances BEFORE mutation for accurate ledger lines
            var srcBefore = source.Balance;
            var destBefore = dest.Balance;

            // Correlation id & timestamp (also used in audit log)
            var transferId = Guid.NewGuid();
            var nowUtc = DateTime.UtcNow;

            // ---- Atomic section ----
            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            try
            {
                if (srcBefore < request.Amount)
                    throw new TransferException(422, $"Insufficient funds in {source.AccountNumber}. Available: {srcBefore:0.00}.");

                // 1) Apply balance changes
                source.Balance = srcBefore - request.Amount;
                dest.Balance = destBefore + request.Amount;

                _db.Accounts.Update(source);
                _db.Accounts.Update(dest);

                // 2) Create ledger rows (DEBIT source, CREDIT destination)
                _db.Transactions.Add(new Transaction
                {
                    // Id is int identity — do not set explicitly
                    AccountId = source.Id,
                    Amount = request.Amount,
                    Type = TransactionType.Withdrawal,
                    BalanceBefore = srcBefore,
                    BalanceAfter = source.Balance,
                    CreatedAtUtc = nowUtc
                });

                _db.Transactions.Add(new Transaction
                {
                    AccountId = dest.Id,
                    Amount = request.Amount,
                    Type = TransactionType.Deposit,
                    BalanceBefore = destBefore,
                    BalanceAfter = dest.Balance,
                    CreatedAtUtc = nowUtc
                });

                // 3) Persist both balance updates + ledger rows
                await _db.SaveChangesAsync(ct);

                // 4) Commit the transfer atomically
                await tx.CommitAsync(ct);
            }
            catch
            {
                await tx.RollbackAsync(ct);
                throw;
            }

            // ---- POST-COMMIT: Audit logging (non-transactional) ----
            // We log AFTER the commit so the audit never causes a transfer rollback.
            // Fetch actor email to enrich the audit record (no tracking = lightweight).
            var actor = await _db.Users
                .AsNoTracking()
                .SingleOrDefaultAsync(u => u.Id == request.ActorUserId, ct);

            var actorEmail = actor?.Email ?? $"user#{request.ActorUserId}";
            var summary = $"{request.Amount:0.00} from {source.AccountNumber} to {dest.AccountNumber}";

            // Persist audit entry
            await _logger.LogAsync(
                actorUserId: request.ActorUserId,
                actorEmail: actorEmail,
                actionType: "TransferInitiated",
                targetType: "Account",
                targetId: dest.AccountNumber,
                summary: summary,
                createdUtc: nowUtc,
                ct: ct);

            // Build response for the caller/UI
            return new TransferResponseDto
            {
                TransferId = transferId,
                SourceAccountNumber = source.AccountNumber,
                DestinationAccountNumber = dest.AccountNumber,
                Amount = request.Amount,
                Description = request.Description,
                CreatedUtc = nowUtc
            };
        }

        /// <summary>
        /// Custom typed exception to carry an HTTP-friendly status code from the service.
        /// </summary>
        public sealed class TransferException : Exception
        {
            public int StatusCode { get; }
            public TransferException(int statusCode, string message) : base(message)
            {
                StatusCode = statusCode;
            }
        }
    }
}
