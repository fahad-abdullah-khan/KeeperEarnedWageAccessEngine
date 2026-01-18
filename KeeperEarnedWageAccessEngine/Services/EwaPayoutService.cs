using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using KeeperEarnedWageAccessEngine.Models;
using KeeperEarnedWageAccessEngine.Repositories;
using KeeperEarnedWageAccessEngine.Exceptions;

namespace KeeperEarnedWageAccessEngine.Services;

/// <summary>
/// Service for processing EWA payout requests.
/// </summary>
public class EwaPayoutService
{
    private readonly InMemoryEwaRepository _repository;
    private readonly ILogger<EwaPayoutService> _logger;
    
    // User-specific locks: Each user gets their own SemaphoreSlim (1 permit = sequential processing)
    // This ensures that concurrent requests for the same user are processed sequentially,
    // while different users can process concurrently without blocking each other.
    private static readonly ConcurrentDictionary<int, SemaphoreSlim> _userLocks = new();
    
    /// <summary>
    /// Initializes a new instance of the <see cref="EwaPayoutService"/> class.
    /// </summary>
    /// <param name="loggerFactory">The logger factory instance.</param>
    /// <exception cref="ArgumentNullException">Thrown when loggerFactory is null.</exception>
    public EwaPayoutService(ILoggerFactory loggerFactory)
    {
        if (loggerFactory == null)
            throw new ArgumentNullException(nameof(loggerFactory));
        
        _logger = loggerFactory.CreateLogger<EwaPayoutService>();
        ILogger<InMemoryEwaRepository> repositoryLogger = loggerFactory.CreateLogger<InMemoryEwaRepository>();
        _repository = new InMemoryEwaRepository(repositoryLogger);
    }
    
    /// <summary>
    /// Requests a payout for a user.
    /// </summary>
    /// <param name="userId">The user ID.</param>
    /// <param name="amount">The amount to withdraw.</param>
    /// <returns>A <see cref="PayoutResult"/> indicating success or failure with remaining balance.</returns>
    public async Task<PayoutResult> RequestPayoutAsync(int userId, decimal amount)
    {
        _logger.LogInformation("Payout request received for user {UserId}, amount: ${Amount:F2}", userId, amount);
        
        try
        {
            // Validate input parameters (before acquiring lock for better performance)
            if (userId <= 0)
            {
                _logger.LogWarning("Invalid user ID: {UserId}", userId);
                return new PayoutResult(
                    PayoutStatus.Failed,
                    $"Invalid user ID: {userId}. User ID must be greater than zero.",
                    null
                );
            }
            
            if (amount <= 0)
            {
                _logger.LogWarning("Invalid payout amount: ${Amount:F2} for user {UserId}", amount, userId);
                return new PayoutResult(
                    PayoutStatus.Failed,
                    $"Invalid payout amount: ${amount:F2}. Amount must be greater than zero.",
                    null
                );
            }
            
            // Get or create semaphore for this user (1 permit = only one operation at a time per user)
            // This ensures sequential processing for concurrent requests targeting the same user
            var userLock = _userLocks.GetOrAdd(userId, _ => new SemaphoreSlim(1, 1));
            
            // Acquire lock (wait if another request for this user is in progress)
            // Different users can process concurrently, but same user operations are serialized
            await userLock.WaitAsync();
            
            try
            {
                // Now we have exclusive access for this user - read, validate, calculate, and update atomically
                // Get current balance
                decimal currentBalance;
                try
                {
                    currentBalance = await _repository.GetBalanceAsync(userId);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error retrieving balance for user {UserId}", userId);
                    return new PayoutResult(
                        PayoutStatus.Failed,
                        $"An error occurred while retrieving balance for user {userId}. Please try again later.",
                        null
                    );
                }
                
                // Check if balance is sufficient
                if (currentBalance < amount)
                {
                    _logger.LogWarning(
                        "Insufficient balance for user {UserId}. Requested: ${Amount:F2}, Available: ${Balance:F2}",
                        userId, amount, currentBalance
                    );
                    return new PayoutResult(
                        PayoutStatus.Failed,
                        $"Insufficient balance. Requested: ${amount:F2}, Available: ${currentBalance:F2}",
                        null
                    );
                }
                
                // Calculate new balance
                decimal newBalance = currentBalance - amount;
                
                // Validation: New balance must be less than or equal to current balance (for withdrawals)
                if (newBalance > currentBalance)
                {
                    _logger.LogWarning(
                        "Invalid balance calculation for user {UserId}. New balance ${NewBalance:F2} cannot be greater than current balance ${CurrentBalance:F2}",
                        userId, newBalance, currentBalance
                    );
                    return new PayoutResult(
                        PayoutStatus.Failed,
                        "An error occurred while processing the payout. Please try again.",
                        null
                    );
                }
                
                // Validation: New balance cannot be negative
                if (newBalance < 0)
                {
                    _logger.LogWarning(
                        "Invalid balance calculation for user {UserId}. New balance ${NewBalance:F2} cannot be negative",
                        userId, newBalance
                    );
                    return new PayoutResult(
                        PayoutStatus.Failed,
                        "An error occurred while processing the payout. Please try again.",
                        null
                    );
                }
                
                // Simulate latency for external payment provider check
                try
                {
                    _logger.LogDebug("Simulating external payment provider check delay...");
                    await Task.Delay(100);
                }
                catch (TaskCanceledException ex)
                {
                    _logger.LogWarning(ex, "Payment provider check was cancelled for user {UserId}", userId);
                    return new PayoutResult(
                        PayoutStatus.Failed,
                        "Payment request was cancelled. Please try again.",
                        null
                    );
                }
                
                // Update balance (repository performs direct update without validation)
                try
                {
                    await _repository.UpdateBalanceAsync(userId, newBalance);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error updating balance for user {UserId}", userId);
                    return new PayoutResult(
                        PayoutStatus.Failed,
                        $"An error occurred while updating balance for user {userId}. Please contact support.",
                        null
                    );
                }
                
                _logger.LogInformation(
                    "Payout successful for user {UserId}. Amount: ${Amount:F2}, Remaining balance: ${RemainingBalance:F2}",
                    userId, amount, newBalance
                );
                
                return new PayoutResult(
                    PayoutStatus.Success,
                    $"Payout of ${amount:F2} processed successfully.",
                    newBalance
                );
            }
            finally
            {
                // Always release the lock, even if an exception occurs
                userLock.Release();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error processing payout for user {UserId}, amount: ${Amount:F2}", userId, amount);
            return new PayoutResult(
                PayoutStatus.Failed,
                "An unexpected error occurred while processing your payout request. Please try again later or contact support.",
                null
            );
        }
    }
}
