namespace BankWeb.Models.Dto
{
    public class TransactionVm
    {
        public int Id { get; set; }
        public string AccountNumber { get; set; } = "";

        // FIX: Changed Type from string to int to match the integer value
        // being sent by the BankApi (likely an enum value).
        public int Type { get; set; }

        public decimal Amount { get; set; }
        public decimal BalanceBefore { get; set; }
        public decimal BalanceAfter { get; set; }
        public string? Reference { get; set; }
        public DateTime CreatedAtUtc { get; set; }
    }
}