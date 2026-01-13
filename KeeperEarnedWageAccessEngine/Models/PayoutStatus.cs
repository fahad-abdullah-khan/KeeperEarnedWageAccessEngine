namespace KeeperEarnedWageAccessEngine.Models;

/// <summary>
/// Represents the status of a payout request.
/// </summary>
public enum PayoutStatus
{
    /// <summary>
    /// The payout request was successful.
    /// </summary>
    Success,
    
    /// <summary>
    /// The payout request failed.
    /// </summary>
    Failed
}
