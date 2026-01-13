using KeeperEarnedWageAccessEngine.Models;
using KeeperEarnedWageAccessEngine.Services;
using Microsoft.Extensions.Logging;

namespace KeeperEarnedWageAccessEngine.Console;

class Program
{
    static async Task Main(string[] args)
    {
        // Configure logging
        using ILoggerFactory loggerFactory = LoggerFactory.Create(builder =>
        {
            builder
                .AddConsole()
                .SetMinimumLevel(LogLevel.Information);
        });

        ILogger<Program> programLogger = loggerFactory.CreateLogger<Program>();

        try
        {
            // Create service instance (service creates repository internally)
            EwaPayoutService payoutService = new EwaPayoutService(loggerFactory);

            System.Console.WriteLine("=== Keeper Earned Wage Access (EWA) Engine ===");
            System.Console.WriteLine();

            // Request a payout
            int userId = 1;
            decimal payoutAmount = 500.00m;
            System.Console.WriteLine($"Requesting payout of ${payoutAmount:F2} for User {userId}...");
            System.Console.WriteLine();

            try
            {
                PayoutResult result = await payoutService.RequestPayoutAsync(userId, payoutAmount);

                System.Console.WriteLine("=== Payout Result ===");
                System.Console.WriteLine($"Status: {result.Status}");
                System.Console.WriteLine($"Message: {result.Message}");
                
                if (result.Status == PayoutStatus.Success && result.RemainingBalance.HasValue)
                {
                    System.Console.WriteLine($"Remaining Balance: ${result.RemainingBalance.Value:F2}");
                }
                
                System.Console.WriteLine();

                if (result.Status == PayoutStatus.Success)
                {
                    System.Console.WriteLine("✓ Payout processed successfully!");
                }
                else
                {
                    System.Console.WriteLine("✗ Payout failed. Please check the error message above.");
                }
            }
            catch (Exception ex)
            {
                programLogger.LogError(ex, "An unexpected error occurred during payout processing");
                System.Console.WriteLine($"An unexpected error occurred: {ex.Message}");
            }
        }
        catch (Exception ex)
        {
            programLogger.LogError(ex, "Fatal error in application");
            System.Console.WriteLine($"Fatal error: {ex.Message}");
            Environment.ExitCode = 1;
        }
    }
}
