# Plan Transcript

## Keeper Earned Wage Access (EWA) Engine - Planning Document

---

## Planning Date

January 2026

---

## Project Overview

Build a C# Console Application for the Keeper Earned Wage Access (EWA) engine that allows users to withdraw their accrued wages.

---

## Requirements Summary

### Core Requirements

1. **Repository (InMemoryEwaRepository)**
   - In-memory storage using `ConcurrentDictionary` for thread safety
   - Pre-seed User ID 1 with $1,000.00 balance via `ResetForTesting()`
   - Methods: `GetBalanceAsync(userId)`, `UpdateBalanceAsync(userId, newBalance)` (both async, return `Task<decimal>` and `Task` respectively)
   - Methods are async to support thread-safe operations and improve scalability for API calls
   - `UpdateBalanceAsync` performs direct updates without validation (validations moved to service layer)
   - Provides `public static void ResetForTesting()` method for test isolation

2. **Service (EwaPayoutService)**
   - Method: `RequestPayoutAsync(int userId, decimal amount)`
   - Validates inputs (userId > 0, amount > 0)
   - Checks balance sufficiency (`currentBalance >= amount`)
   - Validates new balance:
     - `newBalance <= currentBalance` (prevents increasing balance)
     - `newBalance >= 0` (prevents negative balance)
   - Allows zero balance (users can withdraw entire balance)
   - Simulates 100ms latency for external payment provider
   - Updates balance on success (via internal repository)
   - Returns result with status, message, and remaining balance

3. **Console Application**
   - Uses traditional `static async Task Main(string[] args)` method
   - Demonstrates the service with a simple payout request
   - Displays results
   - Configures logging and logs stack traces (does not print to console)

4. **Test Project**
   - Normal cases
   - Edge cases
   - Corner cases
   - Negative cases
   - Uses `[Collection("Sequential")]` and `InMemoryEwaRepository.ResetForTesting()` for test isolation

5. **Class Library Project**
   - Contains core business logic, organized into `Models`, `Repositories`, and `Services` folders

6. **Web API Project**
   - REST API endpoints for balance management
   - `GET /api/balance/{userId}` - Get user balance
   - `PUT /api/balance/{userId}` - Update user balance
   - Validation and error handling
   - Uses `IEwaRepository` directly (no intermediate service layer)

7. **API Testing**
   - Integration tests using `WebApplicationFactory`
   - Postman collection for manual API testing
   - Test cases covering valid requests, validation errors, and edge cases

8. **Documentation**
   - API documentation
   - Project PRD
   - Plan transcript
   - Chat transcript
   - Postman collection

### Additional Requirements

7. **Logging**
   - Implement logging across all classes
   - Use Microsoft.Extensions.Logging
   - Log all operations

8. **Exception Handling**
   - Graceful error handling
   - No application crashes
   - Return appropriate error messages

9. **Error Messages**
   - User-friendly error messages
   - Detailed messages for debugging

---

## Architecture Decisions

### 1. Project Structure

**Decision**: Create three projects in a solution with an organized class library
- Class Library: Core business logic (organized into `Models`, `Repositories`, and `Services` folders)
- Console Application: Demonstration
- Test Project: Unit tests

**Rationale**: Separation of concerns, testability, reusability, and maintainable project structure.

### 2. Service-Repository Ownership

**Decision**: `EwaPayoutService` will create and own its `InMemoryEwaRepository` internally, rather than having it injected.

**Rationale**: Simplifies dependency graph for this specific in-memory implementation and avoids passing `ILogger<InMemoryEwaRepository>` directly into the console application's service constructor when it's not needed by the console app itself.

### 2. Result Pattern

**Decision**: Use PayoutResult class instead of exceptions for business logic errors

**Rationale**: 
- Avoids exception throwing for business logic
- Provides structured error responses
- Includes remaining balance in success case

### 3. Logging Framework

**Decision**: Use Microsoft.Extensions.Logging

**Rationale**:
- Industry standard
- Flexible and extensible
- Supports multiple logging providers

### 4. Thread Safety

**Decision**: Use `ConcurrentDictionary` in repository

**Rationale**:
- Thread-safe out-of-the-box
- No need for explicit locking
- Efficient for concurrent access
- Suitable for single-process application

### 5. Async/Await

**Decision**: Use async/await for payout service method

**Rationale**:
- Simulates external API calls
- Non-blocking operations
- Modern C# best practices

### 6. Testing Framework

**Decision**: Use xUnit, Moq, and FluentAssertions

**Rationale**:
- Industry standard tools
- Comprehensive assertion library
- Easy mocking

### 7. Target Framework

**Decision**: .NET 10.0 (LTS)

**Rationale**:
- Long-term support
- Latest features
- Performance improvements

---

## Design Decisions

### 1. Repository Pattern

**Decision**: Use interface (IEwaRepository) for repository abstraction

**Rationale**:
- Enables dependency injection
- Makes testing easier
- Allows future implementation changes

### 2. Pre-seeded Data

**Decision**: Use static constructor to pre-seed data

**Rationale**:
- Ensures data exists at startup
- Simple and effective
- No external dependencies

### 3. Balance Storage

**Decision**: Use `ConcurrentDictionary<int, decimal>` for balance storage

**Rationale**:
- O(1) lookup and update
- Simple structure
- Efficient for in-memory storage
- Provides thread-safety out-of-the-box

### 8. Async Repository Methods

**Decision**: Make repository methods async (`GetBalanceAsync`, `UpdateBalanceAsync`)

**Rationale**:
- Supports proper async/await patterns for API scalability
- Improves thread safety in concurrent scenarios
- Better integration with ASP.NET Core async pipeline
- Uses `Task.Run` to wrap synchronous `ConcurrentDictionary` operations

### 9. Web API Architecture

**Decision**: Use `IEwaRepository` directly in `BalanceController`, removing intermediate service layer

**Rationale**:
- Simplifies architecture for balance management endpoints
- Direct repository access is appropriate for simple CRUD operations
- `EwaPayoutService` remains for business logic (payout processing)
- Reduces unnecessary abstraction layers

### 4. Error Handling Strategy

**Decision**: Catch all exceptions and return Failed result

**Rationale**:
- No application crashes
- User-friendly error messages
- Proper logging for debugging

### 5. Input Validation

**Decision**: Validate inputs early and return Failed result

**Rationale**:
- Fail fast principle
- Clear error messages
- Prevents unnecessary processing

### 6. Validation Layer Separation

**Decision**: Move all validations from repository to service layer

**Rationale**:
- Repository stays clean and focused on data persistence
- Business logic validations belong in the service layer
- Easier to test and maintain
- Better separation of concerns

### 7. Zero Balance Policy

**Decision**: Allow zero balance (users can withdraw entire balance)

**Rationale**:
- Users should be able to withdraw all their earned wages
- More flexible and user-friendly
- Validation still prevents negative balances

---

## Implementation Plan

### Phase 1: Core Classes
1. Create solution and projects
2. Reorganize class library into `Models`, `Repositories`, `Services` folders
3. Implement PayoutStatus enum (in `Models`)
4. Implement PayoutResult class (in `Models`)
5. Create exception classes (in `Exceptions`)
6. Implement IEwaRepository interface (in `Repositories`, with async methods)
7. Implement InMemoryEwaRepository (in `Repositories`, using `ConcurrentDictionary` and `ResetForTesting()`, async methods `GetBalanceAsync` and `UpdateBalanceAsync` with no validation)
8. Implement EwaPayoutService (in `Services`, creating its own `InMemoryEwaRepository` internally, all validations in service layer, using async repository methods)

### Phase 2: Console Application
1. Create console project
2. Implement Program.cs (using traditional `Main` method)
3. Configure logging (logging stack traces, not printing to console)
4. Test basic functionality

### Phase 3: Testing
1. Create test project
2. Implement EwaPayoutService tests (using `InMemoryEwaRepository.ResetForTesting()` for isolation)
3. Implement InMemoryEwaRepository tests (using `[Collection("Sequential")]` for isolation)
4. Run and verify all tests

### Phase 4: Web API
1. Create Web API project
2. Implement BalanceController with GET and PUT endpoints
3. Create DTOs (BalanceResponseDto, UpdateBalanceRequestDto)
4. Configure dependency injection for IEwaRepository
5. Add validation and error handling
6. Create API integration tests
7. Create Postman collection for API testing

### Phase 5: Async Repository Methods
1. Update IEwaRepository interface to use async methods
2. Update InMemoryEwaRepository to implement async methods
3. Update EwaPayoutService to use async repository methods
4. Update BalanceController to use async repository methods
5. Update all tests to use async methods

### Phase 6: Concurrent Testing
1. Create concurrent test for RequestPayoutAsync
2. Simulate 5 concurrent threads calling the same user
3. Verify ordering and final balance
4. Document race condition behavior

### Phase 7: Documentation
1. Create doc folder
2. Write API documentation (including Web API endpoints)
3. Write Project PRD (including Web API requirements)
4. Write Plan transcript (including Web API implementation)
5. Write Chat transcript (including all conversation history)
6. Update README with Web API information

---

## Key Considerations

### Thread Safety
- Repository now uses `ConcurrentDictionary` for thread-safe concurrent access
- `EwaPayoutService` is stateless and safe for concurrent use

### Error Handling
- All errors must be handled gracefully
- No exceptions should propagate
- Clear error messages for users

### Logging
- Log all operations
- Include relevant context
- Use appropriate log levels

### Testing
- Cover all scenarios
- Test edge cases
- Test error conditions
- Test concurrent access

---

## Decisions Made During Planning

1. **Result Class vs Exceptions**: Chose result class pattern for better control flow
2. **Logging Level**: Information for normal ops, Warning for validation failures, Error for exceptions
3. **Thread Safety**: Use `ConcurrentDictionary` in repository for thread-safety
4. **Async Pattern**: Use async/await for service method and repository methods
5. **Test Coverage**: Comprehensive tests including edge, corner, negative cases, and concurrent scenarios, with `InMemoryEwaRepository.ResetForTesting()` for test isolation
6. **Documentation**: Create comprehensive documentation in doc folder
7. **Service-Repository Ownership**: `EwaPayoutService` now internally manages its `InMemoryEwaRepository`
8. **Validation Layer**: All validations moved from repository to service layer - repository performs direct updates (async methods)
9. **Zero Balance Policy**: Allow zero balance - users can withdraw their entire balance
10. **Test Cases**: Explicit tests for:
    - Current balance 1000, withdraw 1000, balance becomes 0
    - Current balance 1000, withdraw 2000, prevent withdraw
    - Current balance 1000, withdraw -1000, prevent withdraw
    - Current balance 0, withdraw 1000, prevent withdraw
    - 5 concurrent requests for same user, verify ordering and final balance
11. **Web API Architecture**: Use `IEwaRepository` directly in `BalanceController`, no intermediate service layer
12. **Async Repository**: Repository methods are async for better scalability and thread safety
13. **API Testing**: Use `WebApplicationFactory` for integration tests and Postman collection for manual testing

---

## Next Steps

1. ✅ Implement core classes
2. ✅ Create console application
3. ✅ Write comprehensive tests
4. ✅ Create Web API project
5. ✅ Implement async repository methods
6. ✅ Create concurrent test
7. ✅ Create API integration tests
8. ✅ Create Postman collection
9. ✅ Create documentation
10. ✅ Verify all requirements are met
11. ✅ Implement user-specific locking for concurrency control
12. ✅ Create comprehensive concurrency test suite (6 tests)
13. ✅ Organize concurrency tests into dedicated file (`EwaPayoutServiceConcurrencyTests.cs`)

---

## Notes

- All financial calculations use decimal type (not float/double)
- Pre-seeded data ensures User ID 1 has $1,000.00 balance
- Service method simulates 100ms delay for external payment provider
- All errors return Failed status with descriptive messages
- Logging is implemented throughout for monitoring and debugging
- User-specific locking implemented using `SemaphoreSlim` per user to ensure sequential processing for same user
- Concurrency tests organized in dedicated file for better maintainability
- All concurrency tests verify sequential processing, correct final balances, and predictable transaction ordering