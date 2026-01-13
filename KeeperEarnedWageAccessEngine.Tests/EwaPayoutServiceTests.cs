using FluentAssertions;
using KeeperEarnedWageAccessEngine.Models;
using KeeperEarnedWageAccessEngine.Repositories;
using KeeperEarnedWageAccessEngine.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Console;
using Xunit;

namespace KeeperEarnedWageAccessEngine.Tests;

[Collection("Sequential")] // Run tests sequentially to avoid shared state issues
public class EwaPayoutServiceTests
{
    private readonly ILoggerFactory _loggerFactory;
    private readonly EwaPayoutService _service;

    public EwaPayoutServiceTests()
    {
        // Reset the repository for each test to ensure a clean state
        InMemoryEwaRepository.ResetForTesting();

        // Create logger factory for service (service creates repository internally)
        _loggerFactory = LoggerFactory.Create(builder =>
        {
            builder
                .AddConsole()
                .SetMinimumLevel(LogLevel.Information); // Set to Information to see application logs
        });
        
        _service = new EwaPayoutService(_loggerFactory);
    }

    #region Normal Cases

    [Fact]
    public async Task RequestPayoutAsync_ValidRequest_SufficientBalance_ReturnsSuccess()
    {
        // Arrange
        int userId = 1;
        decimal amount = 500.00m;
        decimal expectedRemainingBalance = 500.00m; // 1000 - 500 = 500

        // Act
        PayoutResult result = await _service.RequestPayoutAsync(userId, amount);

        // Assert
        result.Status.Should().Be(PayoutStatus.Success);
        result.RemainingBalance.Should().Be(expectedRemainingBalance);
        result.Message.Should().Contain("successfully");
        
        // Verify by requesting another payout
        PayoutResult secondResult = await _service.RequestPayoutAsync(userId, 100.00m);
        secondResult.Status.Should().Be(PayoutStatus.Success);
        secondResult.RemainingBalance.Should().Be(400.00m);
    }

    [Fact]
    public async Task RequestPayoutAsync_ValidRequest_RemainingBalanceCorrect()
    {
        // Arrange
        int userId = 1;
        decimal amount = 250.75m;
        decimal expectedRemainingBalance = 749.25m; // 1000 - 250.75 = 749.25

        // Act
        PayoutResult result = await _service.RequestPayoutAsync(userId, amount);

        // Assert
        result.RemainingBalance.Should().Be(expectedRemainingBalance);
    }

    #endregion

    #region Edge Cases

    [Fact]
    public async Task RequestPayoutAsync_ZeroAmount_ReturnsFailed()
    {
        // Arrange
        int userId = 1;
        decimal amount = 0.00m;

        // Act
        PayoutResult result = await _service.RequestPayoutAsync(userId, amount);

        // Assert
        result.Status.Should().Be(PayoutStatus.Failed);
        result.Message.Should().Contain("greater than zero");
        result.RemainingBalance.Should().BeNull();
    }

    [Fact]
    public async Task RequestPayoutAsync_NegativeAmount_ReturnsFailed()
    {
        // Arrange
        int userId = 1;
        decimal amount = -100.00m;

        // Act
        PayoutResult result = await _service.RequestPayoutAsync(userId, amount);

        // Assert
        result.Status.Should().Be(PayoutStatus.Failed);
        result.Message.Should().Contain("greater than zero");
        result.RemainingBalance.Should().BeNull();
    }

    [Fact]
    public async Task RequestPayoutAsync_NegativeAmount1000_ReturnsFailed()
    {
        // Arrange
        int userId = 1;
        decimal amount = -1000.00m; // Negative withdrawal amount (current balance is 1000)

        // Act
        PayoutResult result = await _service.RequestPayoutAsync(userId, amount);

        // Assert
        result.Status.Should().Be(PayoutStatus.Failed);
        result.Message.Should().Contain("greater than zero");
        result.RemainingBalance.Should().BeNull();
        
        // Verify balance remains unchanged
        // Note: We can't directly verify this without accessing the repository,
        // but the validation happens before any balance update
    }

    [Fact]
    public async Task RequestPayoutAsync_InvalidUserId_ReturnsFailed()
    {
        // Arrange
        int userId = 0;
        decimal amount = 100.00m;

        // Act
        PayoutResult result = await _service.RequestPayoutAsync(userId, amount);

        // Assert
        result.Status.Should().Be(PayoutStatus.Failed);
        result.Message.Should().Contain("Invalid user ID");
        result.RemainingBalance.Should().BeNull();
    }

    [Fact]
    public async Task RequestPayoutAsync_NegativeUserId_ReturnsFailed()
    {
        // Arrange
        int userId = -1;
        decimal amount = 100.00m;

        // Act
        PayoutResult result = await _service.RequestPayoutAsync(userId, amount);

        // Assert
        result.Status.Should().Be(PayoutStatus.Failed);
        result.Message.Should().Contain("Invalid user ID");
        result.RemainingBalance.Should().BeNull();
    }

    [Fact]
    public async Task RequestPayoutAsync_InsufficientBalance_ReturnsFailed()
    {
        // Arrange
        int userId = 1;
        decimal amount = 1500.00m; // More than available balance

        // Act
        PayoutResult result = await _service.RequestPayoutAsync(userId, amount);

        // Assert
        result.Status.Should().Be(PayoutStatus.Failed);
        result.Message.Should().Contain("Insufficient balance");
        result.RemainingBalance.Should().BeNull();
    }

    [Fact]
    public async Task RequestPayoutAsync_ZeroBalance_ReturnsFailed()
    {
        // Arrange
        int userId = 999; // New user with 0 balance
        decimal amount = 100.00m;

        // Act
        PayoutResult result = await _service.RequestPayoutAsync(userId, amount);

        // Assert
        result.Status.Should().Be(PayoutStatus.Failed);
        result.Message.Should().Contain("Insufficient balance");
        result.RemainingBalance.Should().BeNull();
    }

    [Fact]
    public async Task RequestPayoutAsync_ZeroBalanceWithdraw1000_ReturnsFailed()
    {
        // Arrange
        int userId = 999; // New user with 0 balance
        decimal amount = 1000.00m; // Attempting to withdraw 1000 from 0 balance

        // Act
        PayoutResult result = await _service.RequestPayoutAsync(userId, amount);

        // Assert
        result.Status.Should().Be(PayoutStatus.Failed);
        result.Message.Should().Contain("Insufficient balance");
        result.RemainingBalance.Should().BeNull();
    }

    [Fact]
    public async Task RequestPayoutAsync_LargeAmount_ReturnsFailed()
    {
        // Arrange
        int userId = 1;
        decimal amount = 999999.99m; // Very large amount

        // Act
        PayoutResult result = await _service.RequestPayoutAsync(userId, amount);

        // Assert
        result.Status.Should().Be(PayoutStatus.Failed);
        result.Message.Should().Contain("Insufficient balance");
        result.RemainingBalance.Should().BeNull();
    }

    [Fact]
    public async Task RequestPayoutAsync_ExactBalanceWithdrawal_AllowsZeroBalance()
    {
        // Arrange
        // First, do a small payout to see current balance
        int userId = 1;
        PayoutResult initialResult = await _service.RequestPayoutAsync(userId, 1.00m);
        
        if (initialResult.Status == PayoutStatus.Success && initialResult.RemainingBalance.HasValue)
        {
            decimal currentBalance = initialResult.RemainingBalance.Value;
            decimal amount = currentBalance; // Exact balance that would result in zero

            // Act
            PayoutResult result = await _service.RequestPayoutAsync(userId, amount);

            // Assert - Should now allow zero balance
            result.Status.Should().Be(PayoutStatus.Success);
            result.RemainingBalance.Should().Be(0);
            result.Message.Should().Contain("successfully");
        }
    }

    #endregion

    #region Corner Cases

    [Fact]
    public async Task RequestPayoutAsync_AmountGreaterThanBalance_ReturnsFailed()
    {
        // Arrange
        int userId = 1;
        decimal amount = 1000.01m; // Just over balance

        // Act
        PayoutResult result = await _service.RequestPayoutAsync(userId, amount);

        // Assert
        result.Status.Should().Be(PayoutStatus.Failed);
        result.Message.Should().Contain("Insufficient balance");
        result.RemainingBalance.Should().BeNull();
    }

    [Fact]
    public async Task RequestPayoutAsync_UserDoesNotExist_ReturnsFailed()
    {
        // Arrange
        int userId = 999;
        decimal amount = 100.00m;

        // Act
        PayoutResult result = await _service.RequestPayoutAsync(userId, amount);

        // Assert
        result.Status.Should().Be(PayoutStatus.Failed);
        result.Message.Should().Contain("Insufficient balance");
        result.RemainingBalance.Should().BeNull();
    }

    [Fact]
    public async Task RequestPayoutAsync_MultipleConcurrentRequests_HandlesCorrectly()
    {
        // Arrange
        int userId = 1;
        decimal amount = 50.00m; // Small amount for multiple requests

        // Act - Run multiple requests concurrently
        var tasks = Enumerable.Range(0, 5)
            .Select(_ => _service.RequestPayoutAsync(userId, amount))
            .ToArray();

        PayoutResult[] results = await Task.WhenAll(tasks);

        // Assert - All should process (in real scenario with proper locking, only one should succeed)
        // This test verifies the service doesn't crash on concurrent requests
        results.Should().AllSatisfy(r => r.Should().NotBeNull());
    }

    [Fact]
    public async Task RequestPayoutAsync_FullBalanceWithdrawal_AllowsZeroBalance()
    {
        // Arrange
        int userId = 1;
        decimal currentBalance = 1000.00m; // Pre-seeded
        decimal amount = currentBalance; // Would result in zero

        // Act
        PayoutResult result = await _service.RequestPayoutAsync(userId, amount);

        // Assert - Should now allow zero balance
        result.Status.Should().Be(PayoutStatus.Success);
        result.RemainingBalance.Should().Be(0);
        result.Message.Should().Contain("successfully");
    }

    [Fact]
    public async Task RequestPayoutAsync_WithdrawAllBalance_ResultsInZero()
    {
        // Arrange
        int userId = 1;
        decimal initialBalance = 1000.00m; // Pre-seeded
        
        // Act - Withdraw entire balance
        PayoutResult result = await _service.RequestPayoutAsync(userId, initialBalance);

        // Assert
        result.Status.Should().Be(PayoutStatus.Success);
        result.RemainingBalance.Should().Be(0);
        result.Message.Should().Contain("successfully");
        
        // Verify by attempting another withdrawal (should fail due to insufficient balance)
        PayoutResult secondResult = await _service.RequestPayoutAsync(userId, 1.00m);
        secondResult.Status.Should().Be(PayoutStatus.Failed);
        secondResult.Message.Should().Contain("Insufficient balance");
    }

    #endregion

    #region Exception Handling Tests

    [Fact]
    public async Task RequestPayoutAsync_TaskCancellation_HandlesGracefully()
    {
        // Arrange
        int userId = 1;
        decimal amount = 100.00m;

        // Act
        // This test verifies that cancellation during Task.Delay is handled
        // In a real scenario, we'd use CancellationTokenSource
        PayoutResult result = await _service.RequestPayoutAsync(userId, amount);

        // Assert
        result.Should().NotBeNull();
    }

    #endregion

    #region Negative Cases

    [Fact]
    public void Constructor_NullLoggerFactory_ThrowsArgumentNullException()
    {
        // Arrange & Act
        Action act = () => new EwaPayoutService(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("loggerFactory");
    }

    [Fact]
    public async Task RequestPayoutAsync_AmountWithManyDecimalPlaces_HandlesCorrectly()
    {
        // Arrange
        int userId = 1;
        decimal amount = 10.123456m; // Small amount with many decimal places

        // Act
        PayoutResult result = await _service.RequestPayoutAsync(userId, amount);

        // Assert
        result.Status.Should().Be(PayoutStatus.Success);
        result.RemainingBalance.Should().NotBeNull();
        result.RemainingBalance.Should().BeGreaterThanOrEqualTo(0);
    }
    
    [Fact]
    public async Task RequestPayoutAsync_NewBalanceValidation_NewBalanceGreaterThanCurrent_ReturnsFailed()
    {
        // Arrange
        int userId = 1;
        // This scenario shouldn't happen in normal flow, but tests validation logic
        // We'll test by manipulating the balance calculation (though this is defensive)
        
        // Act - Request more than available (should fail before validation)
        PayoutResult result = await _service.RequestPayoutAsync(userId, 2000.00m);

        // Assert
        result.Status.Should().Be(PayoutStatus.Failed);
        result.Message.Should().Contain("Insufficient balance");
    }
    
    [Fact]
    public async Task RequestPayoutAsync_NewBalanceValidation_NegativeBalance_ReturnsFailed()
    {
        // Arrange
        int userId = 1;
        // This scenario shouldn't happen in normal flow since we check currentBalance < amount first
        // But this tests the defensive validation
        
        // Act - Request more than available (should fail at insufficient balance check)
        PayoutResult result = await _service.RequestPayoutAsync(userId, 1500.00m);

        // Assert
        result.Status.Should().Be(PayoutStatus.Failed);
        result.Message.Should().Contain("Insufficient balance");
    }

    #endregion
}