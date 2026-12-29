using Microsoft.EntityFrameworkCore;
using BankApi.Models;

namespace BankApi.Data
{
    /// <summary>
    /// EF Core database context for the Bank application.
    /// 
    /// Data sets (tables):
    ///   - Accounts        : bank accounts with current Balance and AccountNumber.
    ///   - Transactions    : immutable ledger entries (Deposit/Withdrawal/etc.).
    ///   - Users           : application users (Email is unique).
    ///   - AdminActions    : audit trail for sensitive admin/user actions.
    /// 
    /// Model configuration:
    ///   - Enforces unique indexes (AccountNumber, User.Email).
    ///   - Sets money columns to decimal(18,2).
    ///   - Configures relationships and delete behaviors.
    ///   - Adds useful indexes for query performance (e.g., CreatedAtUtc, ActorEmail).
    /// </summary>
   

    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        // ---- Tables (DbSet<T>) ----
        public DbSet<Account> Accounts => Set<Account>();
        public DbSet<Transaction> Transactions => Set<Transaction>();
        public DbSet<User> Users => Set<User>();
        public DbSet<AdminAction> AdminActions => Set<AdminAction>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // =========================
            // Accounts
            // =========================
            modelBuilder.Entity<Account>()
                .HasIndex(a => a.AccountNumber)
                .IsUnique(); // each account number must be unique

            modelBuilder.Entity<Account>()
                .Property(a => a.Balance)
                .HasColumnType("decimal(18,2)"); // money type with 2dp

            // Optional FK: many Accounts → one User (nullable)
            modelBuilder.Entity<Account>()
                .HasOne<User>()
                .WithMany()
                .HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // =========================
            // Transactions (ledger rows)
            // =========================
            var t = modelBuilder.Entity<Transaction>();

            // FK: each transaction belongs to one account
            t.HasOne(x => x.Account)
                .WithMany()
                .HasForeignKey(x => x.AccountId)
                .OnDelete(DeleteBehavior.Cascade);

            // Store enum as int; money columns as decimal(18,2)
            t.Property(x => x.Type).HasConversion<int>();
            t.Property(x => x.Amount).HasColumnType("decimal(18,2)");
            t.Property(x => x.BalanceBefore).HasColumnType("decimal(18,2)");
            t.Property(x => x.BalanceAfter).HasColumnType("decimal(18,2)");

            // Helpful indexes for filtering and ordering
            t.HasIndex(x => x.AccountId);
            t.HasIndex(x => x.CreatedAtUtc);

            // Required fields for data integrity
            t.Property(x => x.AccountId).IsRequired();
            t.Property(x => x.Type).IsRequired();
            t.Property(x => x.CreatedAtUtc).IsRequired();

            // =========================
            // Users
            // =========================
            modelBuilder.Entity<User>()
                .HasIndex(u => u.Email)
                .IsUnique(); // emails must be unique

            // =========================
            // AdminActions (audit log)
            // =========================
            // Purpose: persist "who did what, to which target, when"
            // for security & access control auditing in the Admin dashboard.
            var a = modelBuilder.Entity<AdminAction>();

            a.HasKey(x => x.Id);

            // Reasonable max lengths to keep the row compact and queries fast
            a.Property(x => x.ActorEmail).HasMaxLength(256);
            a.Property(x => x.ActionType).HasMaxLength(64);
            a.Property(x => x.TargetType).HasMaxLength(64);
            a.Property(x => x.TargetId).HasMaxLength(64);
            a.Property(x => x.Summary).HasMaxLength(256);

            // Common filter/sort indexes:
            // - CreatedUtc    : for "newest first" lists
            // - ActorEmail    : filter by who performed the action
            // - ActionType    : filter by action kind (e.g., TransferInitiated)
            a.HasIndex(x => x.CreatedUtc);
            a.HasIndex(x => x.ActorEmail);
            a.HasIndex(x => x.ActionType);
        }
    }
}
