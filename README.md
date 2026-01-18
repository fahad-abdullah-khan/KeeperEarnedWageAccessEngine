# Keeper Earned Wage Access (EWA) Engine

A C# Console Application that provides an Earned Wage Access (EWA) service, allowing users to withdraw their accrued wages before the regular payday.

---

## Project Structure

```
KeeperEarnedWageAccessEngine_CR/
├── KeeperEarnedWageAccessEngine/          # Class Library (Core Business Logic: Models, Repositories, Services, Exceptions)
│   ├── Models/
│   ├── Repositories/
│   ├── Services/
│   └── Exceptions/
├── KeeperEarnedWageAccessEngine.Api/     # Web API (REST API endpoints for balance management)
│   ├── Controllers/
│   └── Models/
├── KeeperEarnedWageAccessEngine.Console/  # Console Application (traditional Main method, logging stack traces)
├── KeeperEarnedWageAccessEngine.Tests/    # Unit Tests (using [Collection("Sequential")] and InMemoryEwaRepository.ResetForTesting())
│   ├── EwaPayoutServiceTests.cs          # Normal, edge, corner, and negative test cases
│   ├── EwaPayoutServiceConcurrencyTests.cs # Comprehensive concurrency test suite (6 tests)
│   └── InMemoryEwaRepositoryTests.cs     # Repository-specific tests
├── KeeperEarnedWageAccessEngine.Api.Tests/ # API Integration Tests (using WebApplicationFactory)
├── doc/                                    # Documentation
│   └── Postman/                           # Postman collection for API testing
└── KeeperEarnedWageAccessEngine.sln       # Solution File
```

---

## Features

- **In-Memory Repository**: Thread-safe storage for user balances using `ConcurrentDictionary` with async methods (`GetBalanceAsync`, `UpdateBalanceAsync`) for scalability.
- **Payout Service**: Processes payout requests with validation and balance checks; internally creates and manages its `InMemoryEwaRepository` instance.
- **Web API**: REST API endpoints for balance management:
  - `GET /api/balance/{userId}` - Get user balance
  - `PUT /api/balance/{userId}` - Update user balance
- **Comprehensive Logging**: All operations are logged for monitoring (stack traces logged, not printed to console).
- **Exception Handling**: Graceful error handling with user-friendly messages, preventing application crashes.
- **Unit Tests**: Comprehensive test coverage including normal, edge, corner, negative cases, and concurrent scenarios, using `[Collection("Sequential")]` and `InMemoryEwaRepository.ResetForTesting()` for test isolation.
- **API Integration Tests**: Tests for Web API endpoints using `WebApplicationFactory`.
- **Postman Collection**: Ready-to-use Postman collection for API testing with various test scenarios.

---

## Requirements

- .NET 10.0 SDK or later
- Visual Studio 2022, VS Code, or JetBrains Rider (optional)

---

## Getting Started

### Build the Solution

```bash
dotnet build
```

### Run the Console Application

```bash
cd KeeperEarnedWageAccessEngine.Console
dotnet run
```

### Run the Web API

```bash
cd KeeperEarnedWageAccessEngine.Api
dotnet run
```

The API will be available at `http://localhost:5000` (or the port configured in `appsettings.json`).

### Run Tests

```bash
dotnet test
```

### Test the API with Postman

1. Import the Postman collection from `doc/Postman/Keeper_EWA_API.postman_collection.json`
2. Update the `baseUrl` variable in the collection to match your API URL
3. Run the requests to test various scenarios

---

## Usage Example

```csharp
// Configure logging
using Microsoft.Extensions.Logging;
using KeeperEarnedWageAccessEngine.Services;
using KeeperEarnedWageAccessEngine.Models;
using System;
using System.Threading.Tasks;

// In a traditional Main method:
// static async Task Main(string[] args)
// {
    using ILoggerFactory loggerFactory = LoggerFactory.Create(builder =>
    {
        builder
            .AddConsole()
            .SetMinimumLevel(LogLevel.Information);
    });

    // The EwaPayoutService now creates its own repository internally, so we only need to pass the logger factory.
    EwaPayoutService payoutService = new EwaPayoutService(loggerFactory);

    int userId = 1;
    decimal payoutAmount = 500.00m;
    Console.WriteLine($"Requesting payout of ${payoutAmount:F2} for User {userId}...");

    PayoutResult result = await payoutService.RequestPayoutAsync(userId, payoutAmount);

    Console.WriteLine("=== Payout Result ===");
    Console.WriteLine($"Status: {result.Status}");
    Console.WriteLine($"Message: {result.Message}");

    if (result.Status == PayoutStatus.Success && result.RemainingBalance.HasValue)
    {
        Console.WriteLine($"Remaining Balance: ${result.RemainingBalance.Value:F2}");
    }
// }

---

## Pre-seeded Data

The `InMemoryEwaRepository` is pre-seeded with:
- **User ID 1**: $1,000.00 balance

For testing purposes, the `InMemoryEwaRepository` includes a `public static void ResetForTesting()` method to clear and re-seed this data, ensuring test isolation.

---

## API Documentation

See [doc/API_Documentation.md](doc/API_Documentation.md) for complete API reference, including:
- Class library API (Repository, Service)
- Web API endpoints (GET and PUT for balance)
- DTOs and request/response formats
- Postman collection information
- Concurrent testing details

---

## Project Requirements

See [doc/Project_PRD.md](doc/Project_PRD.md) for detailed requirements and specifications, including:
- Functional requirements for repository, service, and Web API
- Technical requirements and architecture decisions
- Testing requirements including concurrent scenarios
- Success criteria

---

## Testing

The test projects include comprehensive tests covering:

**Unit Tests (`KeeperEarnedWageAccessEngine.Tests`):**
- **Normal Cases**: Valid requests with sufficient balance.
- **Edge Cases**: Zero amounts, negative amounts, exact balance.
- **Corner Cases**: Large amounts, non-existent users, concurrent requests, and how the system prevents payouts that would result in a zero or negative balance.
- **Negative Cases**: Invalid inputs, null parameters, exceptions.
- **Concurrent Tests**: Comprehensive concurrency test suite in `EwaPayoutServiceConcurrencyTests.cs`:
  - 6 concurrency tests verifying user-specific locking, sequential processing, and correct final balances
  - Tests verify transactions process in predictable array index order for financial visibility
  - All tests include detailed transaction tables and logging for auditability

**API Integration Tests (`KeeperEarnedWageAccessEngine.Api.Tests`):**
- **Get Balance**: Valid and invalid user IDs, non-existent users.
- **Update Balance**: Valid updates, validation errors, edge cases.

Tests are configured to run sequentially (`[Collection("Sequential")]`) and reset the in-memory repository state (`InMemoryEwaRepository.ResetForTesting()`) before each test to ensure isolation and consistent results.

Run tests with:
```bash
# Run all tests
dotnet test

# Run only concurrency tests
dotnet test --filter "FullyQualifiedName~EwaPayoutServiceConcurrencyTests" --verbosity normal
```

---

## Logging

The application uses Microsoft.Extensions.Logging for logging. Log levels:

- **Information**: Normal operations
- **Warning**: Validation failures, business rule violations
- **Error**: Exceptions and error conditions
- **Debug**: Detailed debugging information

---

## Error Handling

- All exceptions are caught and handled gracefully, returning user-friendly messages.
- No application crashes; stack traces are logged (not printed to console).
- All errors are logged for debugging and monitoring.

---

## Thread Safety

The `InMemoryEwaRepository` utilizes a `ConcurrentDictionary` to ensure thread-safe operations and supports concurrent access from multiple threads without data corruption. Repository methods (`GetBalanceAsync`, `UpdateBalanceAsync`) are asynchronous to support proper async/await patterns and improve scalability for API calls.

## Web API Endpoints

### Get Balance
```http
GET /api/balance/{userId}
```

Returns the balance for a user.

**Example:**
```bash
curl http://localhost:5000/api/balance/1
```

**Response:**
```json
{
  "userId": 1,
  "balance": 1000.00
}
```

### Update Balance
```http
PUT /api/balance/{userId}
Content-Type: application/json

{
  "balance": 500.00
}
```

Updates the balance for a user.

**Example:**
```bash
curl -X PUT http://localhost:5000/api/balance/1 \
  -H "Content-Type: application/json" \
  -d '{"balance": 500.00}'
```

**Response:**
```json
{
  "userId": 1,
  "balance": 500.00
}
```

For more details, see the [API Documentation](doc/API_Documentation.md).

---

## License

This project is provided as-is for demonstration purposes.

---

## Contact

For questions or issues, please refer to the documentation in the `doc/` folder.
