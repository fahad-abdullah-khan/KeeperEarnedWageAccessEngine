using FluentAssertions;
using KeeperEarnedWageAccessEngine.Repositories;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Console;
using Xunit;

namespace KeeperEarnedWageAccessEngine.Tests;

[Collection("Sequential")] // Run tests sequentially to avoid shared state issues
public class InMemoryEwaRepositoryTests
{
    private readonly ILogger<InMemoryEwaRepository> _logger;

    public InMemoryEwaRepositoryTests()
    {
        // Reset the repository for each test to ensure a clean state
        InMemoryEwaRepository.ResetForTesting();
        
        // Use real logger with console output to see logs during tests
        var loggerFactory = LoggerFactory.Create(builder =>
        {
            builder
                .AddConsole()
                .SetMinimumLevel(LogLevel.Information);
        });
        _logger = loggerFactory.CreateLogger<InMemoryEwaRepository>();
    }

    #region Normal Cases

    [Fact]
    public async Task GetBalance_ExistingUser_ReturnsBalance()
    {
        // Arrange
        var repository = new InMemoryEwaRepository(_logger);
        int userId = 1;
        decimal balance = await repository.GetBalanceAsync(userId);

        // Act
        decimal retrievedBalance = await repository.GetBalanceAsync(userId);

        // Assert
        retrievedBalance.Should().Be(balance);
        retrievedBalance.Should().BeGreaterThanOrEqualTo(0);
    }

    [Fact]
    public async Task UpdateBalance_ExistingUser_UpdatesSuccessfully()
    {
        // Arrange
        var repository = new InMemoryEwaRepository(_logger);
        int userId = 1; 
        decimal newBalance = 500.00m;

        // Act
        await repository.UpdateBalanceAsync(userId, newBalance);
        decimal retrievedBalance = await repository.GetBalanceAsync(userId);

        // Assert
        retrievedBalance.Should().Be(newBalance);
    }

    [Fact]
    public async Task PreSeededData_User1_HasInitialBalance()
    {
        // Arrange
        var repository = new InMemoryEwaRepository(_logger);
        int userId = 1;

        // Act
        decimal balance = await repository.GetBalanceAsync(userId);

        // Assert - User 1 should be pre-seeded, but may be modified by other tests
        balance.Should().Be(1000.00m); // Expecting initial balance after reset
    }

    #endregion

    #region Edge Cases

    [Fact]
    public async Task GetBalance_NonExistentUser_ReturnsZero()
    {
        // Arrange
        var repository = new InMemoryEwaRepository(_logger);
        int userId = 99999;

        // Act
        decimal balance = await repository.GetBalanceAsync(userId);

        // Assert
        balance.Should().Be(0);
    }

    [Fact]
    public async Task UpdateBalance_NewUser_CanSetAnyBalance()
    {
        // Arrange
        var repository = new InMemoryEwaRepository(_logger);
        int userId = 999;
        decimal newBalance = 100.00m;

        // Act
        await repository.UpdateBalanceAsync(userId, newBalance);
        decimal retrievedBalance = await repository.GetBalanceAsync(userId);

        // Assert - Repository now allows any balance update (validations are in service layer)
        retrievedBalance.Should().Be(newBalance);
    }

    [Fact]
    public async Task UpdateBalance_ZeroBalance_Allowed()
    {
        // Arrange
        var repository = new InMemoryEwaRepository(_logger);
        int userId = 2; // New user
        decimal zeroBalance = 0.00m;

        // Act
        await repository.UpdateBalanceAsync(userId, zeroBalance);

        // Assert - Repository now allows zero balance (validations are in service layer)
        (await repository.GetBalanceAsync(userId)).Should().Be(zeroBalance);
    }

    [Fact]
    public async Task UpdateBalance_NegativeBalance_Allowed()
    {
        // Arrange
        var repository = new InMemoryEwaRepository(_logger);
        int userId = 1; // Existing user
        decimal negativeBalance = -100.00m;

        // Act
        await repository.UpdateBalanceAsync(userId, negativeBalance);
        decimal retrievedBalance = await repository.GetBalanceAsync(userId);

        // Assert - Repository now allows negative balance (validations are in service layer)
        retrievedBalance.Should().Be(negativeBalance);
    }

    [Fact]
    public async Task UpdateBalance_NewBalanceEqualsCurrent_Allowed()
    {
        // Arrange
        var repository = new InMemoryEwaRepository(_logger);
        int userId = 1;
        decimal currentBalance = await repository.GetBalanceAsync(userId);

        // Act
        await repository.UpdateBalanceAsync(userId, currentBalance);
        decimal retrievedBalance = await repository.GetBalanceAsync(userId);

        // Assert - Repository now allows same balance (validations are in service layer)
        retrievedBalance.Should().Be(currentBalance);
    }

    [Fact]
    public async Task UpdateBalance_NewBalanceGreaterThanCurrent_Allowed()
    {
        // Arrange
        var repository = new InMemoryEwaRepository(_logger);
        int userId = 1;
        decimal currentBalance = await repository.GetBalanceAsync(userId);
        decimal newBalance = currentBalance + 1.00m; // Greater than current

        // Act
        await repository.UpdateBalanceAsync(userId, newBalance);
        decimal retrievedBalance = await repository.GetBalanceAsync(userId);

        // Assert - Repository now allows greater balance (validations are in service layer)
        retrievedBalance.Should().Be(newBalance);
    }

    [Fact]
    public async Task UpdateBalance_VerySmallBalance_UpdatesCorrectly()
    {
        // Arrange
        var repository = new InMemoryEwaRepository(_logger);
        int userId = 1;
        decimal verySmallBalance = 0.01m;

        // Act
        await repository.UpdateBalanceAsync(userId, verySmallBalance);
        decimal retrievedBalance = await repository.GetBalanceAsync(userId);

        // Assert
        retrievedBalance.Should().Be(verySmallBalance);
    }

    [Fact]
    public async Task UpdateBalance_DecimalPrecision_HandlesCorrectly()
    {
        // Arrange
        var repository = new InMemoryEwaRepository(_logger);
        int userId = 1;
        decimal preciseBalance = 999.876544m; // Valid decimal precision

        // Act
        await repository.UpdateBalanceAsync(userId, preciseBalance);
        decimal retrievedBalance = await repository.GetBalanceAsync(userId);

        // Assert
        retrievedBalance.Should().Be(preciseBalance);
    }

    #endregion

    #region Corner Cases

    [Fact]
    public async Task PreSeededData_OnlyUser1Exists()
    {
        // Arrange
        var repository = new InMemoryEwaRepository(_logger);

        // Act & Assert
        (await repository.GetBalanceAsync(1)).Should().BeGreaterThanOrEqualTo(0);
        (await repository.GetBalanceAsync(2)).Should().Be(0);
        (await repository.GetBalanceAsync(3)).Should().Be(0);
    }

    [Fact]
    public async Task GetBalance_AfterMultipleUpdates_ReturnsLatestBalance()
    {
        // Arrange
        var repository = new InMemoryEwaRepository(_logger);
        int userId = 1;
        decimal balance1 = 900.00m;
        decimal balance2 = 850.00m;
        decimal balance3 = 825.00m;

        // Act
        await repository.UpdateBalanceAsync(userId, balance1);
        await repository.UpdateBalanceAsync(userId, balance2);
        await repository.UpdateBalanceAsync(userId, balance3);
        decimal finalBalance = await repository.GetBalanceAsync(userId);

        // Assert
        finalBalance.Should().Be(balance3);
    }

    [Fact]
    public async Task MultipleUsers_DifferentBalances_HandlesCorrectly()
    {
        // Arrange
        var repository = new InMemoryEwaRepository(_logger);
        int userId1 = 1;
        int userId2 = 100; // A new user
        
        // Update user 1
        decimal newBalance1 = 900.00m;
        await repository.UpdateBalanceAsync(userId1, newBalance1);

        // Update new user (repository now allows any balance update)
        decimal newBalance2 = 500.00m;
        await repository.UpdateBalanceAsync(userId2, newBalance2);

        // Assert
        (await repository.GetBalanceAsync(userId1)).Should().Be(newBalance1);
        (await repository.GetBalanceAsync(userId2)).Should().Be(newBalance2);
    }

    #endregion

    #region Repository Behavior Tests (No Validations - Validations are in Service Layer)

    [Fact]
    public async Task UpdateBalance_CanSetAnyValue_NoValidations()
    {
        // Arrange
        var repository = new InMemoryEwaRepository(_logger);
        int userId = 1;
        decimal newBalance = 5000.00m; // Greater than current, but repository allows it

        // Act
        await repository.UpdateBalanceAsync(userId, newBalance);
        decimal retrievedBalance = await repository.GetBalanceAsync(userId);

        // Assert - Repository performs direct update without validation
        retrievedBalance.Should().Be(newBalance);
    }

    [Fact]
    public async Task UpdateBalance_CanSetZeroBalance()
    {
        // Arrange
        var repository = new InMemoryEwaRepository(_logger);
        int userId = 1;
        decimal zeroBalance = 0.00m;

        // Act
        await repository.UpdateBalanceAsync(userId, zeroBalance);
        decimal retrievedBalance = await repository.GetBalanceAsync(userId);

        // Assert - Repository allows zero balance
        retrievedBalance.Should().Be(zeroBalance);
    }

    [Fact]
    public async Task UpdateBalance_CanSetNegativeBalance()
    {
        // Arrange
        var repository = new InMemoryEwaRepository(_logger);
        int userId = 1;
        decimal negativeBalance = -50.00m;

        // Act
        await repository.UpdateBalanceAsync(userId, negativeBalance);
        decimal retrievedBalance = await repository.GetBalanceAsync(userId);

        // Assert - Repository allows negative balance (validations are in service layer)
        retrievedBalance.Should().Be(negativeBalance);
    }

    #endregion

    #region Exception Handling Tests

    [Fact]
    public void Constructor_NullLogger_ThrowsArgumentNullException()
    {
        // Arrange & Act
        Action act = () => new InMemoryEwaRepository(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("logger");
    }

    #endregion

    #region Negative Cases

    [Fact]
    public async Task UpdateBalance_InvalidUserId_UpdatesSuccessfully()
    {
        // Arrange
        var repository = new InMemoryEwaRepository(_logger);
        int userId = 0; // Invalid user ID
        decimal balance = 100.00m;

        // Act
        await repository.UpdateBalanceAsync(userId, balance);
        decimal retrievedBalance = await repository.GetBalanceAsync(userId);

        // Assert - Repository allows update (validations are in service layer)
        retrievedBalance.Should().Be(balance);
    }

    [Fact]
    public async Task UpdateBalance_NegativeUserId_UpdatesSuccessfully()
    {
        // Arrange
        var repository = new InMemoryEwaRepository(_logger);
        int userId = -1;
        decimal balance = 100.00m;

        // Act
        await repository.UpdateBalanceAsync(userId, balance);
        decimal retrievedBalance = await repository.GetBalanceAsync(userId);

        // Assert - Repository allows update (validations are in service layer)
        retrievedBalance.Should().Be(balance);
    }

    [Fact]
    public async Task ConcurrentAccess_MultipleThreads_ThreadSafe()
    {
        // Arrange
        var repository = new InMemoryEwaRepository(_logger);
        int userId = 1;
        int numberOfThreads = 10;
        var tasks = new List<Task>();
        decimal initialBalance = await repository.GetBalanceAsync(userId); // Should be 1000

        // Act - Multiple threads reading balance
        for (int i = 0; i < numberOfThreads; i++)
        {
            tasks.Add(Task.Run(async () =>
            {
                for (int j = 0; j < 100; j++)
                {
                    await repository.GetBalanceAsync(userId);
                }
            }));
        }

        await Task.WhenAll(tasks.ToArray());

        // Assert - Repository should handle concurrent access without crashing
        decimal finalBalance = await repository.GetBalanceAsync(userId);
        finalBalance.Should().Be(initialBalance); // Balance should not change with reads
    }

    [Fact]
    public async Task GetBalance_AfterUpdate_ImmediatelyReflectsChange()
    {
        // Arrange
        var repository = new InMemoryEwaRepository(_logger);
        int userId = 1;
        decimal initialBalance = await repository.GetBalanceAsync(userId); // Should be 1000
        decimal updatedBalance = 500.00m;

        // Act
        decimal balanceBefore = await repository.GetBalanceAsync(userId);
        await repository.UpdateBalanceAsync(userId, updatedBalance);
        decimal balanceAfter = await repository.GetBalanceAsync(userId);

        // Assert
        balanceBefore.Should().Be(initialBalance);
        balanceAfter.Should().Be(updatedBalance);
    }

    #endregion
}