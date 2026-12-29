using BankApi.Data;
using BankApi.Models;
using Microsoft.EntityFrameworkCore;

namespace BankApi.Services
{
    /// <summary>
    /// Implements atomic deposit/withdraw with full history using EF Core transactions.
    /// </summary>
    public sealed class TransactionService : ITransactionService
    {
        private readonly AppDbContext _db;

        public TransactionService(AppDbContext db) => _db = db;

        public async Task<TransactionDto> DepositAsync(string accountNumber, decimal amount, string? reference, CancellationToken ct = default)
        {
            if (amount <= 0) throw new InvalidAmountException(amount);

            // Ensure account exists (AccountNumber is unique)
            var account = await _db.Accounts
                .SingleOrDefaultAsync(a => a.AccountNumber == accountNumber, ct)
                ?? throw new AccountNotFoundException(accountNumber);

            // Atomic: update balance + insert transaction
            await using var tx = await _db.Database.BeginTransactionAsync(ct);

            var before = account.Balance;
            var after = before + amount;

            account.Balance = after;

            var trn = new Transaction
            {
                AccountId = account.Id,
                Type = TransactionType.Deposit,
                Amount = amount,
                BalanceBefore = before,
                BalanceAfter = after,
                Reference = TrimOrNull(reference),
                CreatedAtUtc = DateTime.UtcNow
            };

            _db.Transactions.Add(trn);
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return ToDto(trn, account.AccountNumber);
        }

        public async Task<TransactionDto> WithdrawAsync(string accountNumber, decimal amount, string? reference, CancellationToken ct = default)
        {
            if (amount <= 0) throw new InvalidAmountException(amount);

            var account = await _db.Accounts
                .SingleOrDefaultAsync(a => a.AccountNumber == accountNumber, ct)
                ?? throw new AccountNotFoundException(accountNumber);

            if (account.Balance < amount)
                throw new InsufficientFundsException(account.Balance, amount);

            await using var tx = await _db.Database.BeginTransactionAsync(ct);

            var before = account.Balance;
            var after = before - amount;

            account.Balance = after;

            var trn = new Transaction
            {
                AccountId = account.Id,
                Type = TransactionType.Withdrawal,
                Amount = amount,
                BalanceBefore = before,
                BalanceAfter = after,
                Reference = TrimOrNull(reference),
                CreatedAtUtc = DateTime.UtcNow
            };

            _db.Transactions.Add(trn);
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return ToDto(trn, account.AccountNumber);
        }

        public async Task<TransactionDto?> GetAsync(int id, CancellationToken ct = default)
        {
            // Join to fetch AccountNumber for DTO without tracking
            var data = await _db.Transactions
                .AsNoTracking()
                .Where(t => t.Id == id)
                .Select(t => new
                {
                    t.Id,
                    t.Type,
                    t.Amount,
                    t.BalanceBefore,
                    t.BalanceAfter,
                    t.CreatedAtUtc,
                    t.Reference,
                    t.Metadata,
                    AccountNumber = t.Account.AccountNumber
                })
                .SingleOrDefaultAsync(ct);

            if (data is null) return null;

            return new TransactionDto(
                data.Id, data.AccountNumber, data.Type, data.Amount,
                data.BalanceBefore, data.BalanceAfter, data.CreatedAtUtc,
                data.Reference, data.Metadata
            );
        }

        public async Task<IReadOnlyList<TransactionDto>> ListByAccountAsync(string accountNumber, int page = 1, int pageSize = 20, CancellationToken ct = default)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 1, 200);

            // Resolve account Id first (and validate existence)
            var account = await _db.Accounts
                .AsNoTracking()
                .SingleOrDefaultAsync(a => a.AccountNumber == accountNumber, ct)
                ?? throw new AccountNotFoundException(accountNumber);

            var items = await _db.Transactions
                .AsNoTracking()
                .Where(t => t.AccountId == account.Id)
                .OrderByDescending(t => t.CreatedAtUtc)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(t => new TransactionDto(
                    t.Id,
                    accountNumber,
                    t.Type,
                    t.Amount,
                    t.BalanceBefore,
                    t.BalanceAfter,
                    t.CreatedAtUtc,
                    t.Reference,
                    t.Metadata
                ))
                .ToListAsync(ct);

            return items;
        }

        private static string? TrimOrNull(string? s)
        {
            if (string.IsNullOrWhiteSpace(s)) return null;
            s = s.Trim();
            return s.Length > 128 ? s.Substring(0, 128) : s;
        }

        private static TransactionDto ToDto(Transaction t, string accountNumber) =>
            new TransactionDto(
                t.Id,
                accountNumber,
                t.Type,
                t.Amount,
                t.BalanceBefore,
                t.BalanceAfter,
                t.CreatedAtUtc,
                t.Reference,
                t.Metadata
            );
    }
}
