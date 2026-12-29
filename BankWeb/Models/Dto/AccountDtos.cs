namespace BankWeb.Models.Dto
{
    public class AccountDtos
    {
        public int Id { get; set; }
        public string AccountNumber { get; set; } = "";
        public decimal Balance { get; set; }
    }

}
