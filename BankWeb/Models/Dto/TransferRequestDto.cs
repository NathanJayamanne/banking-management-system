namespace BankWeb.Models.Dto
{
    /// <summary>
    /// Request payload sent from MVC to the Web API /api/transactions/transfer.
    /// Matches BankApi.Models.Dto.TransferRequestDto.
    /// </summary>
    public sealed class TransferRequestDto
    {
        public string SourceAccountNumber { get; set; } = string.Empty;
        public string DestinationAccountNumber { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string? Description { get; set; }
        public int ActorUserId { get; set; }
    }
}
