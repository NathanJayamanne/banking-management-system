namespace BankApi.Services
{
    /// <summary>Thrown when an account cannot be found by number.</summary>
    public sealed class AccountNotFoundException : Exception
    {
        public string AccountNumber { get; }
        public AccountNotFoundException(string accountNumber)
            : base($"Account '{accountNumber}' was not found.")
        {
            AccountNumber = accountNumber;
        }
    }

    /// <summary>Thrown when a withdrawal would overdraw the account.</summary>
    public sealed class InsufficientFundsException : Exception
    {
        public decimal CurrentBalance { get; }
        public decimal RequestedAmount { get; }
        public InsufficientFundsException(decimal currentBalance, decimal requestedAmount)
            : base($"Insufficient funds. Balance={currentBalance:F2}, Requested={requestedAmount:F2}")
        {
            CurrentBalance = currentBalance;
            RequestedAmount = requestedAmount;
        }
    }

    /// <summary>Thrown when a provided amount is invalid (<= 0).</summary>
    public sealed class InvalidAmountException : Exception
    {
        public decimal Amount { get; }
        public InvalidAmountException(decimal amount)
            : base($"Amount must be greater than 0. Provided={amount:F2}")
        {
            Amount = amount;
        }
    }
}
