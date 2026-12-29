using System;

namespace BankApi.Models
{
    /// <summary>
    /// Response returned by the transfer endpoint upon success.
    /// It deliberately mirrors only the key confirmation fields for the client UI.
    ///
    /// Data structure:
    ///   - Guid TransferId: a correlation id for the debit/credit pair (or synthetic transfer record).
    ///   - string SourceAccountNumber, DestinationAccountNumber
    ///   - decimal Amount
    ///   - string? Description
    ///   - DateTime CreatedUtc: when the transfer was committed on the server (UTC).
    /// </summary>
    public sealed class TransferResponseDto
    {
        public Guid TransferId { get; init; }
        public string SourceAccountNumber { get; init; } = string.Empty;
        public string DestinationAccountNumber { get; init; } = string.Empty;
        public decimal Amount { get; init; }
        public string? Description { get; init; }
        public DateTime CreatedUtc { get; init; }
    }
}
