namespace KeeperEarnedWageAccessEngine.Repositories;

/// <summary>
/// Interface for managing user balances in the EWA system.
/// </summary>
public interface IEwaRepository
{
    /// <summary>
    /// Gets the current balance for a user.
    /// </summary>
    /// <param name="userId">The user ID.</param>
    /// <returns>The user's balance, or 0 if the user doesn't exist.</returns>
    Task<decimal> GetBalanceAsync(int userId);
    
    /// <summary>
    /// Updates the balance for a user.
    /// </summary>
    /// <param name="userId">The user ID.</param>
    /// <param name="newBalance">The new balance value.</param>
    Task UpdateBalanceAsync(int userId, decimal newBalance);
}
