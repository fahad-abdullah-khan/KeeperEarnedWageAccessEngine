namespace KeeperEarnedWageAccessEngine.Models;

/// <summary>
/// Represents the result of a payout request.
/// </summary>
public class PayoutResult
{
    /// <summary>
    /// Gets the status of the payout request.
    /// </summary>
    public PayoutStatus Status { get; }
    
    /// <summary>
    /// Gets the message describing the result.
    /// </summary>
    public string Message { get; }
    
    /// <summary>
    /// Gets the remaining balance after the payout (only set when Status is Success).
    /// </summary>
    public decimal? RemainingBalance { get; }
    
    /// <summary>
    /// Initializes a new instance of the <see cref="PayoutResult"/> class.
    /// </summary>
    /// <param name="status">The status of the payout request.</param>
    /// <param name="message">The message describing the result.</param>
    /// <param name="remainingBalance">The remaining balance after the payout (optional).</param>
    public PayoutResult(PayoutStatus status, string message, decimal? remainingBalance = null)
    {
        Status = status;
        Message = message;
        RemainingBalance = remainingBalance;
    }
}
