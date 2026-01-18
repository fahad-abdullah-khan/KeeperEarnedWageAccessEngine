# Project Requirements Document (PRD)

## Keeper Earned Wage Access (EWA) Engine

---

## 1. Project Overview

### 1.1 Purpose

The Keeper Earned Wage Access (EWA) Engine is a service that allows users to withdraw their accrued wages before the regular payday. This system provides a secure and reliable way for employees to access their earned wages on-demand.

### 1.2 Scope

This project implements:
- A repository for managing user balances (with async methods for thread safety)
- A service for processing payout requests
- A Web API for balance management (GET and PUT endpoints)
- Comprehensive logging and exception handling
- A console application for demonstration
- Unit tests with edge cases, corner cases, negative cases, and concurrent scenarios
- Postman collection for API testing

---

## 2. Functional Requirements

### 2.1 Repository (Data Store)

**FR-1: In-Memory Storage**
- Store user balances in memory using a `ConcurrentDictionary` for thread-safety
- Support retrieval and updates of user balances
- Pre-seed User ID 1 with an initial balance of $1,000.00 via `ResetForTesting()`
- Provide `public static void ResetForTesting()` method for test isolation

**FR-2: Balance Retrieval**
- Implement `GetBalanceAsync(userId)` method (asynchronous)
- Return the current balance for a given user
- Return 0 if the user doesn't exist
- Method is async to support thread-safe operations and improve scalability for API calls

**FR-3: Balance Update**
- Implement `UpdateBalanceAsync(userId, newBalance)` method returning `Task` (asynchronous)
- Update the balance for an existing user directly without validation
- Repository performs direct update - all validations are handled in the service layer
- This keeps the repository clean and focused on data persistence
- Method is async to support thread-safe operations and improve scalability for API calls

**FR-4: Thread Safety**
- Repository operations must be thread-safe (using `ConcurrentDictionary`)
- Support concurrent access from multiple threads
- Async methods support proper async/await patterns for API scalability

### 2.2 Service (Business Logic)

**FR-5: Payout Request Processing**
- Implement `RequestPayoutAsync(userId, amount)` method
- Process payout requests asynchronously
- Return a result indicating success or failure

**FR-6: Balance Validation**
- Check if user has sufficient balance before processing
- Validate that new balance after payout is not negative (`newBalance >= 0`)
- Validate that new balance does not exceed current balance (`newBalance <= currentBalance`)
- Allow zero balance (users can withdraw their entire balance)
- Return appropriate error message if balance is insufficient or validation fails

**FR-7: Input Validation**
- Validate that userId is greater than zero
- Validate that amount is greater than zero
- Return appropriate error messages for invalid inputs

**FR-8: External Payment Provider Simulation**
- Simulate latency with a 100ms delay
- Simulate external payment provider check

**FR-9: Balance Update on Success**
- Deduct the requested amount from user's balance
- Update the repository with the new balance
- Return the remaining balance in the result

**FR-10: Result Object**
- Return a result object with:
  - Status (Success/Failed)
  - Message describing the result
  - Remaining balance (only on success)

### 2.3 Web API

**FR-11: Get Balance Endpoint**
- Implement `GET /api/balance/{userId}` endpoint
- Return user balance with proper HTTP status codes (200, 400, 404, 500)
- Validate user ID (must be greater than zero)
- Return appropriate error messages for invalid requests

**FR-12: Update Balance Endpoint**
- Implement `PUT /api/balance/{userId}` endpoint
- Accept balance update request with validation
- Return updated balance with proper HTTP status codes (200, 400, 404, 500)
- Validate user ID and balance (non-negative)
- Return appropriate error messages for invalid requests

**FR-13: API Validation**
- Use data annotations for request validation
- Return 400 Bad Request for validation errors
- Return 404 Not Found for non-existent users
- Return 500 Internal Server Error for server errors

**FR-14: API Testing**
- Provide Postman collection for API testing
- Include test cases for valid requests, validation errors, and edge cases
- Include assertions for status codes, response times, and response structure

---

## 3. Technical Requirements

### 3.1 Technology Stack

- **Language**: C#
- **Framework**: .NET 10.0 (LTS)
- **Testing Framework**: xUnit
- **Mocking Framework**: Moq
- **Assertion Library**: FluentAssertions
- **Logging**: Microsoft.Extensions.Logging

### 3.2 Architecture

- **Class Library Project**: Core business logic (organized into Models, Repositories, and Services folders)
- **Web API Project**: REST API endpoints for balance management (using ASP.NET Core)
- **Console Application**: Demonstration and testing (using traditional Main method, logging stack traces)
- **Test Project**: Unit tests with comprehensive coverage (using `[Collection("Sequential")]` and `ResetForTesting()` for isolation)
- **API Test Project**: Integration tests for Web API endpoints (using `WebApplicationFactory`)

#### Service-Repository Ownership

- **Decision**: `EwaPayoutService` internally creates and owns its `InMemoryEwaRepository` instance, rather than having it injected.
- **Rationale**: This simplifies the dependency graph for this specific in-memory implementation and avoids passing `ILogger<InMemoryEwaRepository>` directly into the console application's service constructor when it's not needed by the console app itself.

### 3.3 Code Quality Requirements

**TR-1: Logging**
- Log all operations (entry, exit, success, failure)
- Use appropriate log levels (Information, Warning, Error)
- Include relevant context in log messages

**TR-2: Exception Handling**
- All exceptions must be caught and handled gracefully
- Never crash the application
- Return user-friendly error messages
- Log all exceptions with full context (stack traces should be logged, not printed to console)

**TR-3: Thread Safety**
- Repository must be thread-safe (using `ConcurrentDictionary`)
- Use appropriate synchronization mechanisms

**TR-4: Error Handling**
- All errors must return appropriate result objects
- No exceptions should propagate to callers
- Provide clear, actionable error messages

### 3.4 Testing Requirements

**TR-5: Test Coverage**
- Normal cases: Valid requests with sufficient balance
- Edge cases: Zero amounts, negative amounts, exact balance, full withdrawal (to $0)
- Corner cases: Large amounts, non-existent users, concurrent requests
- Negative cases: Invalid inputs, null parameters, exceptions
- Concurrent testing: 5 concurrent threads calling `RequestPayoutAsync` for the same user
- API integration tests: Test all API endpoints with various scenarios
- Specific test cases:
  - Current balance 1000, withdraw 1000, balance becomes 0 ✅
  - Current balance 1000, withdraw 2000, prevent withdraw ✅
  - Current balance 1000, withdraw -1000, prevent withdraw ✅
  - Current balance 0, withdraw 1000, prevent withdraw ✅
  - 5 concurrent requests for same user, verify ordering and final balance ✅

**TR-6: Test Quality**
- Tests must be isolated and independent
- Use mocking for dependencies
- Assert both success and failure scenarios

---

## 4. Non-Functional Requirements

### 4.1 Performance

- Payout requests should process within reasonable time (simulated 100ms delay)
- Repository operations should be efficient (O(1) dictionary lookups)

### 4.2 Reliability

- No application crashes
- Graceful handling of all error conditions
- Proper logging for debugging and monitoring

### 4.3 Maintainability

- Clean, readable code
- Comprehensive documentation
- Well-structured project organization

### 4.4 Security

- Input validation for all user inputs
- Thread-safe operations
- No exposure of sensitive data in error messages

---

## 5. User Stories

### 5.1 As a System Administrator

- I want to see logs of all payout requests
- I want the system to handle errors gracefully
- I want the system to be thread-safe

### 5.2 As a Developer

- I want clear error messages when requests fail
- I want comprehensive test coverage
- I want well-documented APIs

### 5.3 As a User (via Service)

- I want to request a payout of my earned wages
- I want to know if my request succeeded or failed
- I want to know my remaining balance after a successful payout

---

## 6. Success Criteria

1. ✅ Console application demonstrates successful payout request
2. ✅ All unit tests pass (normal, edge, corner, negative cases, concurrent scenarios)
3. ✅ Logging is implemented throughout the application
4. ✅ Exception handling prevents application crashes
5. ✅ Code is well-documented
6. ✅ Repository is thread-safe with async methods
7. ✅ Service returns appropriate result objects
8. ✅ Web API endpoints implemented (GET and PUT for balance)
9. ✅ API integration tests pass
10. ✅ Postman collection created for API testing
11. ✅ Comprehensive concurrency test suite (6 tests) verifies user-specific locking, sequential processing, and correct balance calculations
12. ✅ Concurrency tests organized in dedicated file (`EwaPayoutServiceConcurrencyTests.cs`) for better maintainability

---

## 7. Out of Scope

- Persistent storage (database integration)
- Real payment processing integration
- User authentication and authorization
- User interface (GUI)
- Multi-currency support
- Transaction history
- Rate limiting
- API versioning

---

## 8. Future Enhancements

- Database persistence
- Real payment provider integration
- User authentication and authorization
- Transaction history
- Multi-currency support
- Admin dashboard
- Reporting and analytics
- API rate limiting
- API versioning
- Swagger/OpenAPI documentation
- API authentication (JWT, OAuth)

---

## 9. Constraints

- Must use .NET 10.0
- Must use in-memory storage (no database)
- Must include comprehensive tests
- Must include logging and exception handling
- Repository methods must be asynchronous for thread safety and API scalability

---

## 10. Assumptions

- User IDs are positive integers
- Amounts are positive decimal values
- System runs in a single process (in-memory storage)
- No external dependencies required for basic operation
- Logging will be configured at application startup
