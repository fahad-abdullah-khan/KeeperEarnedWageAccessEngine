# API Documentation

## Keeper Earned Wage Access (EWA) Engine

This document provides comprehensive API documentation for the Keeper EWA Engine.

---

## Namespaces

- `KeeperEarnedWageAccessEngine.Models`
- `KeeperEarnedWageAccessEngine.Repositories`
- `KeeperEarnedWageAccessEngine.Services`
- `KeeperEarnedWageAccessEngine.Exceptions`
- `KeeperEarnedWageAccessEngine.Api.Controllers`
- `KeeperEarnedWageAccessEngine.Api.Models`

---

## Types

### PayoutStatus

**Namespace:** `KeeperEarnedWageAccessEngine.Models`

Enumeration representing the status of a payout request.

**Values:**
- `Success` - The payout request was successful
- `Failed` - The payout request failed

### PayoutResult

**Namespace:** `KeeperEarnedWageAccessEngine.Models`

Represents the result of a payout request.

**Properties:**
- `PayoutStatus Status` - Gets the status of the payout request
- `string Message` - Gets the message describing the result
- `decimal? RemainingBalance` - Gets the remaining balance after the payout (only set when Status is Success)

**Constructor:**
```csharp
public PayoutResult(PayoutStatus status, string message, decimal? remainingBalance = null)
```

**Example:**
```csharp
var result = await payoutService.RequestPayoutAsync(1, 500.00m);
if (result.Status == PayoutStatus.Success)
{
    Console.WriteLine($"Remaining balance: ${result.RemainingBalance:F2}");
}
```

---

## Interfaces

### IEwaRepository

**Namespace:** `KeeperEarnedWageAccessEngine.Repositories`

Interface for managing user balances in the EWA system.

#### Methods

##### GetBalanceAsync

Gets the current balance for a user asynchronously.

**Signature:**
```csharp
Task<decimal> GetBalanceAsync(int userId)
```

**Parameters:**
- `userId` (int) - The user ID

**Returns:**
- `Task<decimal>` - The user's balance, or 0 if the user doesn't exist

**Notes:**
- This method is asynchronous to support thread-safe operations and improve scalability for API calls.
- Uses `Task.Run` to wrap the synchronous `ConcurrentDictionary` operations in an async pattern.

**Example:**
```csharp
decimal balance = await repository.GetBalanceAsync(1);
Console.WriteLine($"User balance: ${balance:F2}");
```

##### UpdateBalanceAsync

Updates the balance for a user asynchronously. This method performs a direct update without validation. All validations should be performed by the calling service.

**Signature:**
```csharp
Task UpdateBalanceAsync(int userId, decimal newBalance)
```

**Parameters:**
- `userId` (int) - The user ID
- `newBalance` (decimal) - The new balance value

**Returns:**
- `Task` - This method performs a direct update without returning a status.

**Notes:**
- This method is asynchronous to support thread-safe operations and improve scalability for API calls.
- This method performs a direct update without validation.
- All business logic validations are handled in the service layer (`EwaPayoutService`).
- The repository is kept clean and focused on data persistence.
- Uses `Task.Run` to wrap the synchronous `ConcurrentDictionary` operations in an async pattern.

**Example:**
```csharp
await repository.UpdateBalanceAsync(1, 500.00m);
decimal updatedBalance = await repository.GetBalanceAsync(1);
```

---

## Classes

### InMemoryEwaRepository

**Namespace:** `KeeperEarnedWageAccessEngine.Repositories`

In-memory implementation of the EWA repository.

**Implements:** `IEwaRepository`

**Constructor:**
```csharp
public InMemoryEwaRepository(ILogger<InMemoryEwaRepository> logger)
```

**Parameters:**
- `logger` (ILogger<InMemoryEwaRepository>) - The logger instance

**Notes:**
- Uses `ConcurrentDictionary` for thread-safe storage.
- Pre-seeded with User ID 1 having a balance of $1,000.00 via `ResetForTesting()` in its static constructor.
- Provides `public static void ResetForTesting()` method for test isolation.
- All operations are logged.
- `UpdateBalance` performs direct updates without validation (validations are in the service layer).

**Example:**
```csharp
using var loggerFactory = LoggerFactory.Create(builder => builder.AddConsole());
var logger = loggerFactory.CreateLogger<InMemoryEwaRepository>();
var repository = new InMemoryEwaRepository(logger);

decimal balance = await repository.GetBalanceAsync(1);
await repository.UpdateBalanceAsync(1, 500.00m);
decimal updatedBalance = await repository.GetBalanceAsync(1);
```

---

### EwaPayoutService

**Namespace:** `KeeperEarnedWageAccessEngine.Services`

Service for processing EWA payout requests. This service internally manages its own `InMemoryEwaRepository` instance.

**Constructor:**
```csharp
public EwaPayoutService(ILoggerFactory loggerFactory)
```

**Parameters:**
- `loggerFactory` (ILoggerFactory) - The logger factory instance used to create internal loggers.

**Exceptions:**
- `ArgumentNullException` - Thrown when `loggerFactory` is null.

#### Methods

##### RequestPayoutAsync

Requests a payout for a user.

**Signature:**
```csharp
Task<PayoutResult> RequestPayoutAsync(int userId, decimal amount)
```

**Parameters:**
- `userId` (int) - The user ID (must be greater than zero)
- `amount` (decimal) - The amount to withdraw (must be greater than zero)

**Returns:**
- `Task<PayoutResult>` - A PayoutResult indicating success or failure with remaining balance

**Behavior:**
1. Validates input parameters (userId > 0, amount > 0).
2. Retrieves current balance from the internal repository.
3. Checks if balance is sufficient (`currentBalance >= amount`).
4. Calculates new balance (`newBalance = currentBalance - amount`).
5. Validates new balance:
   - `newBalance <= currentBalance` (prevents increasing balance)
   - `newBalance >= 0` (prevents negative balance)
   - Zero balance is allowed (users can withdraw their entire balance)
6. Simulates external payment provider check (100ms delay).
7. If all checks pass, updates the internal repository with the new balance.
8. Returns `Success` result with remaining balance (which can be 0).
9. If insufficient funds, invalid input, validation failure, or an error occurs, returns `Failed` result with an appropriate message.

**Example:**
```csharp
using var loggerFactory = LoggerFactory.Create(builder => builder.AddConsole());
var service = new EwaPayoutService(loggerFactory);

PayoutResult result = await service.RequestPayoutAsync(1, 500.00m);

if (result.Status == PayoutStatus.Success)
{
    Console.WriteLine($"Success! Remaining balance: ${result.RemainingBalance:F2}");
}
else
{
    Console.WriteLine($"Failed: {result.Message}");
}
```

**Validation Errors:**
- Invalid user ID (<= 0): Returns Failed with message "Invalid user ID: {userId}. User ID must be greater than zero."
- Invalid amount (<= 0): Returns Failed with message "Invalid payout amount: ${amount:F2}. Amount must be greater than zero."

**Business Logic Errors:**
- Insufficient balance: Returns Failed with message "Insufficient balance. Requested: ${amount:F2}, Available: ${currentBalance:F2}"
- Invalid balance calculation: Returns Failed if new balance would be greater than current balance or negative

**Success Cases:**
- Valid withdrawal: Returns Success with remaining balance (can be 0 for full withdrawal)
- Full withdrawal: Users can withdraw their entire balance, resulting in a balance of $0.00

**Exception Handling:**
- All exceptions are caught and logged
- Returns Failed result with user-friendly error message
- Never throws exceptions to caller

---

## Exception Classes

### EwaException

Base exception class for EWA-related exceptions.

**Namespace:** `KeeperEarnedWageAccessEngine.Exceptions`

**Inherits:** `Exception`

### InsufficientBalanceException

Exception thrown when a user's balance is insufficient for a payout request.

**Namespace:** `KeeperEarnedWageAccessEngine.Exceptions`

**Inherits:** `EwaException`

**Properties:**
- `int UserId` - The user ID associated with the exception
- `decimal RequestedAmount` - The requested amount
- `decimal CurrentBalance` - The current balance

### InvalidPayoutRequestException

Exception thrown when a payout request contains invalid parameters.

**Namespace:** `KeeperEarnedWageAccessEngine.Exceptions`

**Inherits:** `EwaException`

### UserNotFoundException

Exception thrown when a user is not found.

**Namespace:** `KeeperEarnedWageAccessEngine.Exceptions`

**Inherits:** `EwaException`

**Properties:**
- `int UserId` - The user ID that was not found

---

## Logging

All classes use Microsoft.Extensions.Logging for logging:

- **Information**: Normal operations (method entry/exit, successful operations)
- **Warning**: Validation failures, business rule violations
- **Error**: Exceptions and error conditions
- **Debug**: Detailed debugging information

---

## Thread Safety

- `InMemoryEwaRepository` is thread-safe using `ConcurrentDictionary` for concurrent access
- `EwaPayoutService` is stateless and safe for concurrent use
- All repository operations are atomic and thread-safe

---

## Web API Endpoints

### BalanceController

**Namespace:** `KeeperEarnedWageAccessEngine.Api.Controllers`

REST API controller for managing user balances.

**Base Route:** `/api/balance`

#### GetBalance

Gets the balance for a user.

**Endpoint:** `GET /api/balance/{userId}`

**Parameters:**
- `userId` (int, path) - The user ID (must be greater than zero)

**Returns:**
- `200 OK` - Successfully retrieved balance
  - Response Body: `BalanceResponseDto`
    ```json
    {
      "userId": 1,
      "balance": 1000.00
    }
    ```
- `400 Bad Request` - Invalid user ID
- `404 Not Found` - User not found
- `500 Internal Server Error` - Server error

**Example Request:**
```http
GET /api/balance/1 HTTP/1.1
Host: localhost:5000
```

**Example Response:**
```json
{
  "userId": 1,
  "balance": 1000.00
}
```

#### UpdateBalance

Updates the balance for a user.

**Endpoint:** `PUT /api/balance/{userId}`

**Parameters:**
- `userId` (int, path) - The user ID (must be greater than zero)
- Request Body: `UpdateBalanceRequestDto`
  ```json
  {
    "balance": 500.00
  }
  ```

**Request Body Validation:**
- `balance` (decimal, required) - The new balance value (must be non-negative)

**Returns:**
- `200 OK` - Successfully updated balance
  - Response Body: `BalanceResponseDto`
    ```json
    {
      "userId": 1,
      "balance": 500.00
    }
    ```
- `400 Bad Request` - Invalid request (validation errors or invalid user ID)
- `404 Not Found` - User not found
- `500 Internal Server Error` - Server error

**Example Request:**
```http
PUT /api/balance/1 HTTP/1.1
Host: localhost:5000
Content-Type: application/json

{
  "balance": 500.00
}
```

**Example Response:**
```json
{
  "userId": 1,
  "balance": 500.00
}
```

### DTOs (Data Transfer Objects)

#### BalanceResponseDto

**Namespace:** `KeeperEarnedWageAccessEngine.Api.Models`

Represents the balance response.

**Properties:**
- `int UserId` - The user ID
- `decimal Balance` - The user's balance

#### UpdateBalanceRequestDto

**Namespace:** `KeeperEarnedWageAccessEngine.Api.Models`

Represents the update balance request.

**Properties:**
- `decimal? Balance` - The new balance value (required, must be non-negative)

**Validation:**
- `[Required]` - Balance field is required
- `[Range(0, double.MaxValue)]` - Balance must be non-negative

---

## Testing

### Postman Collection

A Postman collection is available for API testing at:
- `doc/Postman/Keeper_EWA_API.postman_collection.json`

The collection includes:
- Get Balance requests (valid and invalid cases)
- Update Balance requests (valid cases, validation errors, edge cases)
- Test assertions for status codes, response times, and response body structure

### Concurrent Testing

A comprehensive concurrency test suite is available in `EwaPayoutServiceConcurrencyTests.cs` with 6 tests that verify user-specific locking, sequential processing, and correct balance calculations:

**Test Suite:**
1. `RequestPayoutAsync_SingleUser_MultipleBalanceUpdates_ProcessesSequentiallyWithLocking` - Verifies sequential processing with proper locking
2. `RequestPayoutAsync_ConcurrentRequests_VerifiesOrderingAndFinalBalance` - Verifies ordering and final balance
3. `RequestPayoutAsync_ConcurrentRequests_SameUser_ProcessesSequentially` - Verifies sequential processing for same user
4. `RequestPayoutAsync_ConcurrentRequests_ExceedsBalance_SomeFailCorrectly` - Verifies correct failure handling when balance is exceeded
5. `RequestPayoutAsync_ConcurrentRequests_DifferentUsers_ProcessConcurrently` - Verifies different users can process concurrently
6. `RequestPayoutAsync_MultipleFinancialTransactions_ProcessesInOrderWithTracking` - Comprehensive test with detailed transaction tracking

**Key Features:**
- All tests verify user-specific locking ensures sequential processing for the same user
- Tests verify transactions process in predictable array index order for financial visibility
- Tests include detailed transaction tables and logging for auditability
- Tests verify correct final balance calculations (initial - sum of successful withdrawals)
- Tests verify no race conditions in balance updates
- Different users can process concurrently without blocking

**Running Concurrency Tests:**
```bash
# Run all concurrency tests
dotnet test --filter "FullyQualifiedName~EwaPayoutServiceConcurrencyTests" --verbosity normal

# Shorter filter pattern
dotnet test --filter "FullyQualifiedName~ConcurrencyTests" --verbosity normal
```

**Test Results:**
- All concurrent requests for the same user process sequentially (user-specific locking)
- Final balance is always correct (initial - sum of successful withdrawals)
- No race conditions in balance updates
- Different users can process concurrently without blocking
- Transactions process in predictable array index order for financial visibility

---

## Dependencies

- Microsoft.Extensions.Logging.Abstractions
- Microsoft.AspNetCore.Mvc (for Web API)