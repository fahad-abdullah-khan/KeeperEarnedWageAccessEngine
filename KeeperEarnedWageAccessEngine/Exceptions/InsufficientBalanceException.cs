namespace KeeperEarnedWageAccessEngine.Exceptions;

/// <summary>
/// Exception thrown when a user's balance is insufficient for a payout request.
/// </summary>
public class InsufficientBalanceException : EwaException
{
    /// <summary>
    /// Gets the user ID associated with the exception.
    /// </summary>
    public int UserId { get; }
    
    /// <summary>
    /// Gets the requested amount.
    /// </summary>
    public decimal RequestedAmount { get; }
    
    /// <summary>
    /// Gets the current balance.
    /// </summary>
    public decimal CurrentBalance { get; }
    
    /// <summary>
    /// Initializes a new instance of the <see cref="InsufficientBalanceException"/> class.
    /// </summary>
    /// <param name="userId">The user ID.</param>
    /// <param name="requestedAmount">The requested amount.</param>
    /// <param name="currentBalance">The current balance.</param>
    public InsufficientBalanceException(int userId, decimal requestedAmount, decimal currentBalance)
        : base($"Insufficient balance for user {userId}. Requested: ${requestedAmount:F2}, Available: ${currentBalance:F2}")
    {
        UserId = userId;
        RequestedAmount = requestedAmount;
        CurrentBalance = currentBalance;
    }
}
