using BankApi.Models;
using Microsoft.EntityFrameworkCore;

namespace BankApi.Data
{
    public static class UserSeeder
    {
        public static async Task SeedAsync(IServiceProvider services, CancellationToken ct = default)
        {
            var cfg = services.GetRequiredService<IConfiguration>();
            var db = services.GetRequiredService<AppDbContext>();

            if (!cfg.GetValue("Seeding:Enabled", true))
                return;

            if (cfg.GetValue("Seeding:SkipIfAnyUsersExist", true) &&
                await db.Users.AnyAsync(ct))
                return;

            if (cfg.GetValue("Seeding:ClearUsersBeforeSeeding", false))
            {
                db.Users.RemoveRange(db.Users);
                await db.SaveChangesAsync(ct);
            }


            string hashedPass = SimpleHash("DEMO-ONLY-NOT-A-REAL-PASSWORD"); 


            var firstNames = new[] { "Alice", "Ben", "Clara", "David", "Emma", "Ravi", "Liam", "Sara" };
            var lastNames = new[] { "Johnson", "Parker", "Singh", "Liu", "Brown", "Nguyen", "Taylor", "Khan" };
            var streets = new[] { "Main St", "Oak Ave", "River Rd", "King St", "Hilltop Rd", "Maple Dr" };
            var cities = new[] { "Perth", "Sydney", "Melbourne", "Adelaide", "Brisbane" };
            var phones = new[] { "555-1010", "555-2020", "555-3030", "555-4040", "555-5050", "555-9090" };

            int userCount = cfg.GetValue("Seeding:Users:Count", 5);
            var rng = new Random();

            var users = new List<User>();

            for (int i = 0; i < userCount; i++)
            {
                string f = firstNames[rng.Next(firstNames.Length)];
                string l = lastNames[rng.Next(lastNames.Length)];
                string name = $"{f} {l}";

                string email = $"{f.ToLower()}.{l.ToLower()}{rng.Next(100, 999)}@example.com";
                string address = $"{rng.Next(10, 999)} {streets[rng.Next(streets.Length)]}, {cities[rng.Next(cities.Length)]}";
                string phone = phones[rng.Next(phones.Length)];

                users.Add(new User
                {
                    Name = name,
                    Email = email,
                    Address = address,
                    Phone = phone,
                    Picture = null,
                    PasswordHash = hashedPass
                });
            }

            db.Users.AddRange(users);
            await db.SaveChangesAsync(ct);
        }


        static string SimpleHash(string pw)
        {
            using var sha = System.Security.Cryptography.SHA256.Create();
            return $"sha256::{Convert.ToBase64String(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(pw)))}";
        }
    }
}
