using BankApi.Models;
using Microsoft.EntityFrameworkCore;

namespace BankApi.Data
{
    /// <summary>
    /// Seeds random transactions for existing accounts (no overdrafts).
    /// Skips if disabled or if transactions already exist (idempotent by default).
    /// Config is read from appsettings:
    /// 
    /// "Seeding": {
    ///   "Enabled": true,
    ///   "SkipIfAnyTransactionsExist": true,
    ///   "Seed": 12345,
    ///   "TransactionsPerAccount": { "Min": 10, "Max": 25 },
    ///   "MaxSingleDeposit": 300.00,
    ///   "MaxSingleWithdrawal": 200.00
    /// }
    /// </summary>
    public static class TransactionSeeder
    {
        public static async Task SeedAsync(IServiceProvider services, CancellationToken ct = default)
        {
            var config = services.GetRequiredService<IConfiguration>();
            var db = services.GetRequiredService<AppDbContext>();

            // Read config (with sane defaults)
            bool enabled = config.GetValue("Seeding:Enabled", false);
            if (!enabled) return;

            bool skipIfAny = config.GetValue("Seeding:SkipIfAnyTransactionsExist", true);
            int minPerAcc = Math.Max(1, config.GetValue("Seeding:TransactionsPerAccount:Min", 10));
            int maxPerAcc = Math.Max(minPerAcc, config.GetValue("Seeding:TransactionsPerAccount:Max", 25));
            int seed = config.GetValue("Seeding:Seed", 12345);
            decimal maxDeposit = config.GetValue("Seeding:MaxSingleDeposit", 300.00m);
            decimal maxWithdraw = config.GetValue("Seeding:MaxSingleWithdrawal", 200.00m);

            if (skipIfAny && await db.Transactions.AsNoTracking().AnyAsync(ct))
                return; // already seeded

            var accounts = await db.Accounts.OrderBy(a => a.Id).ToListAsync(ct);
            if (accounts.Count == 0) return; // nothing to seed against

            var rng = new Random(seed);
            var now = DateTime.UtcNow;

            foreach (var acc in accounts)
            {
                // Randomize how many transactions this account gets
                int txCount = rng.Next(minPerAcc, maxPerAcc + 1);

                // Generate a spread of timestamps over last ~60 days
                for (int i = 0; i < txCount; i++)
                {
                    bool doDeposit = (acc.Balance <= 0) || rng.NextDouble() < 0.55; // slight bias to keep balances positive
                    if (doDeposit)
                    {
                        var amount = Round2(RandomAmount(rng, 10m, maxDeposit));
                        var before = acc.Balance;
                        var after = before + amount;

                        db.Transactions.Add(new Transaction
                        {
                            AccountId = acc.Id,
                            Type = TransactionType.Deposit,
                            Amount = amount,
                            BalanceBefore = before,
                            BalanceAfter = after,
                            Reference = RandomReference(rng, isDeposit: true),
                            CreatedAtUtc = RandomTime(now, rng)
                        });
                        acc.Balance = after;
                    }
                    else
                    {
                        // withdrawal safely capped by balance and MaxSingleWithdrawal
                        var cap = Math.Max(0.01m, Math.Min(acc.Balance, maxWithdraw));
                        if (cap < 0.01m) continue; // nothing to withdraw

                        var amount = Round2(RandomAmount(rng, 5m, cap));
                        var before = acc.Balance;
                        var after = before - amount;

                        db.Transactions.Add(new Transaction
                        {
                            AccountId = acc.Id,
                            Type = TransactionType.Withdrawal,
                            Amount = amount,
                            BalanceBefore = before,
                            BalanceAfter = after,
                            Reference = RandomReference(rng, isDeposit: false),
                            CreatedAtUtc = RandomTime(now, rng)
                        });
                        acc.Balance = after;
                    }
                }
            }

            await db.SaveChangesAsync(ct);
        }

        private static decimal RandomAmount(Random rng, decimal min, decimal max)
        {
            // linear spread between min and max
            var d = (decimal)rng.NextDouble();
            return min + (max - min) * d;
        }

        private static decimal Round2(decimal val) => Math.Round(val, 2, MidpointRounding.AwayFromZero);

        private static DateTime RandomTime(DateTime nowUtc, Random rng)
        {
            // Random date in the past 1–60 days
            int backDays = rng.Next(1, 61);
            int seconds = rng.Next(0, 24 * 3600);
            return nowUtc.AddDays(-backDays).Date.AddSeconds(seconds);
        }

        private static string RandomReference(Random rng, bool isDeposit)
        {
            string[] dep = { "salary", "gift", "transfer in", "cash deposit", "refund" };
            string[] wit = { "atm", "groceries", "utilities", "rent", "transfer out" };
            var list = isDeposit ? dep : wit;
            return list[rng.Next(list.Length)];
        }
    }
}

