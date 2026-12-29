using BankApi.Models;
using Microsoft.EntityFrameworkCore;

namespace BankApi.Data
{
    public static class AccountSeeder
    {
        public static async Task SeedAsync(IServiceProvider services, CancellationToken ct = default)
        {
            var cfg = services.GetRequiredService<IConfiguration>();
            var db = services.GetRequiredService<AppDbContext>();

            // Toggle seeding
            if (!cfg.GetValue("Seeding:Enabled", true)) return;

            // Don’t duplicate if already seeded
            if (cfg.GetValue("Seeding:SkipIfAnyAccountsExist", true) &&
                await db.Accounts.AsNoTracking().AnyAsync(ct))
            {
                return;
            }

            // Optional clear
            if (cfg.GetValue("Seeding:ClearAccountsBeforeSeeding", false))
            {
                db.Accounts.RemoveRange(db.Accounts);
                await db.SaveChangesAsync(ct);
            }

            // --- parameters ---
            int seed = cfg.GetValue("Seeding:Seed", 12455);
            int total = 10; // fixed per your request

            decimal minBal = Math.Max(0m, cfg.GetValue("Seeding:Accounts:StartingBalance:Min", 100m));
            decimal maxBal = Math.Max(minBal, cfg.GetValue("Seeding:Accounts:StartingBalance:Max", 5000m));

            var rng = new Random();

            var userIds = await db.Users
                .AsNoTracking()
                .Select(u => u.Id)
                .ToListAsync(ct);

            var hasUsers = userIds.Count > 0;

            // Track per-user holder-name counters
            var perUserCounters = new Dictionary<int, int>(); // userId -> count
            int globalCounter = 0; // used only if no users

            // Ensure unique account numbers across table
            var takenNumbers = new HashSet<string>(
                await db.Accounts.AsNoTracking().Select(a => a.AccountNumber).ToListAsync(ct)
            );

            var newAccounts = new List<Account>(capacity: total);
            int created = 0;

            while (created < total)
            {
                int? userId = null;
                int holderIndex;

                if (hasUsers)
                {
                    // Pick a random existing user
                    var uid = userIds[rng.Next(userIds.Count)];
                    userId = uid;

                    // Bump that user's own account sequence
                    if (!perUserCounters.TryGetValue(uid, out var n))
                    {
                        n = 0;
                    }
                    n += 1;
                    perUserCounters[uid] = n;
                    holderIndex = n; // "Account {n}" for this specific user
                }
                else
                {
                    // No users exist: single global sequence, UserId stays null
                    globalCounter += 1;
                    holderIndex = globalCounter;
                }

                var acctNo = UniqueAccountNumber(rng, takenNumbers);
                var bal = Round2(RandomAmount(rng, minBal, maxBal));
                var createdAt = DateTime.UtcNow.AddDays(-rng.Next(0, 120));

                newAccounts.Add(new Account
                {
                    AccountNumber = acctNo,
                    HolderName = $"Account {holderIndex}", // restarts per user
                    Balance = bal,
                    CreatedAt = createdAt,
                    UserId = userId
                });

                created++;
            }

            if (newAccounts.Count > 0)
            {
                db.Accounts.AddRange(newAccounts);
                await db.SaveChangesAsync(ct);
            }
        }

        // --- helpers ---
        private static string UniqueAccountNumber(Random r, HashSet<string> taken)
        {
            // ACC + 10 digits
            while (true)
            {
                var num = "ACC" + r.NextInt64(0, 1_000_000_0000L).ToString("D10");
                if (taken.Add(num)) return num;
            }
        }

        private static decimal RandomAmount(Random r, decimal min, decimal max)
            => min + (decimal)r.NextDouble() * (max - min);

        private static decimal Round2(decimal d)
            => Math.Round(d, 2, MidpointRounding.AwayFromZero);
    }
}
