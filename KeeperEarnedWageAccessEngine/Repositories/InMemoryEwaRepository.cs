using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace KeeperEarnedWageAccessEngine.Repositories;

/// <summary>
/// In-memory implementation of the EWA repository.
/// </summary>
public class InMemoryEwaRepository : IEwaRepository
{
    private static ConcurrentDictionary<int, decimal> _balances = new();
    private readonly ILogger<InMemoryEwaRepository> _logger;
    
    /// <summary>
    /// Static constructor to pre-seed data.
    /// </summary>
    static InMemoryEwaRepository()
    {
        ResetForTesting(); // Call reset to ensure initial state
    }

    /// <summary>
    /// Resets the repository to its initial pre-seeded state for testing purposes.
    /// </summary>
    public static void ResetForTesting()
    {
        _balances.Clear();
        _balances[1] = 1000.00m;
    }
    
    /// <summary>
    /// Initializes a new instance of the <see cref="InMemoryEwaRepository"/> class.
    /// </summary>
    /// <param name="logger">The logger instance.</param>
    public InMemoryEwaRepository(ILogger<InMemoryEwaRepository> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }
    
    /// <summary>
    /// Gets the current balance for a user.
    /// </summary>
    /// <param name="userId">The user ID.</param>
    /// <returns>The user's balance, or 0 if the user doesn't exist.</returns>
    public async Task<decimal> GetBalanceAsync(int userId)
    {
        _logger.LogInformation("Getting balance for user {UserId}", userId);
        
        try
        {
            // Use Task.Run to make the operation async for proper async/await patterns in API calls
            // ConcurrentDictionary is already thread-safe, but async pattern helps with scalability
            return await Task.Run(() =>
            {
                if (_balances.TryGetValue(userId, out decimal balance))
                {
                    _logger.LogInformation("Balance retrieved for user {UserId}: ${Balance:F2}", userId, balance);
                    return balance;
                }
                
                _logger.LogWarning("User {UserId} not found, returning 0", userId);
                return 0;
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting balance for user {UserId}", userId);
            throw;
        }
    }
    
    /// <summary>
    /// Updates the balance for a user.
    /// This method performs a direct update without validation. All validations should be performed by the calling service.
    /// </summary>
    /// <param name="userId">The user ID.</param>
    /// <param name="newBalance">The new balance value.</param>
    public async Task UpdateBalanceAsync(int userId, decimal newBalance)
    {
        _logger.LogInformation("Updating balance for user {UserId} to ${NewBalance:F2}", userId, newBalance);
        
        try
        {
            // Use Task.Run to make the operation async for proper async/await patterns in API calls
            // ConcurrentDictionary.AddOrUpdate is already thread-safe, but async pattern helps with scalability
            await Task.Run(() =>
            {
                // Atomically update the balance
                _balances.AddOrUpdate(userId, newBalance, (key, oldValue) => newBalance);
                _logger.LogInformation("Balance updated for user {UserId}: ${NewBalance:F2}", userId, newBalance);
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating balance for user {UserId}", userId);
            throw;
        }
    }
}