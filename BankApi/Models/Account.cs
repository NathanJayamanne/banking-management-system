namespace BankApi.Models
{
    public class Account
    {
        public int Id { get; set; }
        public string AccountNumber { get; set; } = default!;
        public string HolderName { get; set; } = default!;
        public decimal Balance { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Optional relationship to User for integrity across entities
        public int? UserId { get; set; }  // nullable to keep your existing data valid
    }
}
