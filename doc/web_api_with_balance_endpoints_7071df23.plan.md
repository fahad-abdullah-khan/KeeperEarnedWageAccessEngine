---
name: Web API with Balance Endpoints
overview: Create a Web API project with Get Balance and Update Balance endpoints, using the existing InMemoryEwaRepository and service layer. Include comprehensive validation, logging, and test coverage for edge cases, corner cases, and validations.
todos: []
---

# Web API Project with Balance Endpoints

## Overview

Create a new ASP.NET Core Web API project that exposes two endpoints:

1. **GET /api/balance/{userId}** - Get user balance
2. **PUT /api/balance/{userId}** - Update user balance (absolute value)

The API will use the existing `InMemoryEwaRepository` and follow the existing service pattern with validation and logging.

## Project Structure

### New Projects

1. **KeeperEarnedWageAccessEngine.Api** - ASP.NET Core Web API project

   - Controllers: `BalanceController.cs`
   - DTOs: `BalanceResponseDto.cs`, `UpdateBalanceRequestDto.cs`
   - Services: `BalanceService.cs` (wrapper around repository with validation)

2. **KeeperEarnedWageAccessEngine.Api.Tests** - Test project for API endpoints

   - Integration tests using `WebApplicationFactory`
   - Unit tests for controller logic
   - Edge cases, corner cases, and validation tests

## Implementation Details

### 1. API Project Setup

- **Location**: `KeeperEarnedWageAccessEngine-main/KeeperEarnedWageAccessEngine.Api/`
- **Target Framework**: `net10.0` (matching existing projects)
- **Dependencies**:
  - Reference to `KeeperEarnedWageAccessEngine` class library
  - `Microsoft.AspNetCore.OpenApi` for OpenAPI/Swagger
  - `Microsoft.Extensions.Logging` (already in class library)

### 2. BalanceService

**File**: `KeeperEarnedWageAccessEngine.Api/Services/BalanceService.cs`

- Wraps `InMemoryEwaRepository` with business logic validation
- Methods:
  - `GetBalanceAsync(int userId)` - Returns balance with validation
  - `UpdateBalanceAsync(int userId, decimal newBalance)` - Updates balance with validation
- Validations:
  - UserId must be > 0
  - New balance must be >= 0
  - Log all operations

### 3. DTOs

**Files**:

- `KeeperEarnedWageAccessEngine.Api/Models/BalanceResponseDto.cs`
  ```csharp
  public class BalanceResponseDto
  {
      public int UserId { get; set; }
      public decimal Balance { get; set; }
  }
  ```

- `KeeperEarnedWageAccessEngine.Api/Models/UpdateBalanceRequestDto.cs`
  ```csharp
  public class UpdateBalanceRequestDto
  {
      [Required]
      [Range(0, double.MaxValue, ErrorMessage = "Balance must be non-negative")]
      public decimal Balance { get; set; }
  }
  ```


### 4. BalanceController

**File**: `KeeperEarnedWageAccessEngine.Api/Controllers/BalanceController.cs`

- **GET /api/balance/{userId}**
  - Returns: `200 OK` with `BalanceResponseDto`
  - Errors: `400 Bad Request` (invalid userId), `404 Not Found` (user doesn't exist), `500 Internal Server Error`

- **PUT /api/balance/{userId}**
  - Request Body: `UpdateBalanceRequestDto`
  - Returns: `200 OK` with `BalanceResponseDto`
  - Errors: `400 Bad Request` (validation errors), `500 Internal Server Error`

- Features:
  - Model validation using data annotations
  - Comprehensive logging (entry, exit, errors)
  - Proper HTTP status codes
  - Error responses with meaningful messages

### 5. Program.cs Configuration

- Register `InMemoryEwaRepository` as singleton (shared state)
- Register `BalanceService` as scoped
- Configure logging
- Enable Swagger/OpenAPI
- Configure JSON serialization

### 6. Test Project

**Location**: `KeeperEarnedWageAccessEngine-main/KeeperEarnedWageAccessEngine.Api.Tests/`

#### Test Categories

**A. Edge Cases:**

- Get balance for user with zero balance
- Get balance for user with very large balance
- Update balance to zero
- Update balance to very large value
- Get balance immediately after update

**B. Corner Cases:**

- Get balance for non-existent user (404)
- Update balance for non-existent user (error)
- Concurrent requests for same user
- Very small decimal values (0.01)
- Maximum decimal precision

**C. Validation Tests:**

- Invalid userId (negative, zero, non-integer in route)
- Invalid balance (negative, null, missing in request body)
- Malformed JSON
- Missing required fields
- Type mismatches

**D. Integration Tests:**

- Full request/response cycle
- Status code verification
- Response body structure
- Error response format

#### Test Structure

- Use `WebApplicationFactory<Program>` for integration tests
- Use `HttpClient` to make actual HTTP requests
- Verify logs are written correctly
- Test repository state changes

## Files to Create

1. `KeeperEarnedWageAccessEngine.Api/KeeperEarnedWageAccessEngine.Api.csproj`
2. `KeeperEarnedWageAccessEngine.Api/Program.cs`
3. `KeeperEarnedWageAccessEngine.Api/appsettings.json`
4. `KeeperEarnedWageAccessEngine.Api/Controllers/BalanceController.cs`
5. `KeeperEarnedWageAccessEngine.Api/Services/BalanceService.cs`
6. `KeeperEarnedWageAccessEngine.Api/Models/BalanceResponseDto.cs`
7. `KeeperEarnedWageAccessEngine.Api/Models/UpdateBalanceRequestDto.cs`
8. `KeeperEarnedWageAccessEngine.Api.Tests/KeeperEarnedWageAccessEngine.Api.Tests.csproj`
9. `KeeperEarnedWageAccessEngine.Api.Tests/BalanceControllerTests.cs`
10. `KeeperEarnedWageAccessEngine.Api.Tests/BalanceServiceTests.cs`
11. `doc/Postman/Keeper_EWA_API.postman_collection.json` - Postman collection with test scenarios

## Solution Updates

- Add new projects to `KeeperEarnedWageAccessEngine.slnx`

## Postman Collection

**File**: `doc/Postman/Keeper_EWA_API.postman_collection.json`

### Collection Structure

#### Folder: "Get Balance"

1. **Get Balance - Valid User (User 1)**

   - Method: GET
   - URL: `{{baseUrl}}/api/balance/1`
   - Expected: 200 OK, balance = 1000.00

2. **Get Balance - Non-existent User**

   - Method: GET
   - URL: `{{baseUrl}}/api/balance/999`
   - Expected: 404 Not Found

3. **Get Balance - Invalid User ID (Negative)**

   - Method: GET
   - URL: `{{baseUrl}}/api/balance/-1`
   - Expected: 400 Bad Request

4. **Get Balance - Invalid User ID (Zero)**

   - Method: GET
   - URL: `{{baseUrl}}/api/balance/0`
   - Expected: 400 Bad Request

5. **Get Balance - Large User ID**

   - Method: GET
   - URL: `{{baseUrl}}/api/balance/999999`
   - Expected: 200 OK with balance 0

#### Folder: "Update Balance - Valid Cases"

1. **Update Balance - Set to Zero**

   - Method: PUT
   - URL: `{{baseUrl}}/api/balance/1`
   - Body: `{"balance": 0}`
   - Expected: 200 OK

2. **Update Balance - Small Amount**

   - Method: PUT
   - URL: `{{baseUrl}}/api/balance/1`
   - Body: `{"balance": 0.01}`
   - Expected: 200 OK

3. **Update Balance - Normal Amount**

   - Method: PUT
   - URL: `{{baseUrl}}/api/balance/1`
   - Body: `{"balance": 500.50}`
   - Expected: 200 OK

4. **Update Balance - Large Amount**

   - Method: PUT
   - URL: `{{baseUrl}}/api/balance/1`
   - Body: `{"balance": 999999.99}`
   - Expected: 200 OK

5. **Update Balance - Decimal Precision**

   - Method: PUT
   - URL: `{{baseUrl}}/api/balance/1`
   - Body: `{"balance": 123.456789}`
   - Expected: 200 OK

6. **Update Balance - Create New User**

   - Method: PUT
   - URL: `{{baseUrl}}/api/balance/2`
   - Body: `{"balance": 250.00}`
   - Expected:  404 (if not allowed)

#### Folder: "Update Balance - Validation Errors"

1. **Update Balance - Negative Balance**

   - Method: PUT
   - URL: `{{baseUrl}}/api/balance/1`
   - Body: `{"balance": -100}`
   - Expected: 400 Bad Request

2. **Update Balance - Missing Balance Field**

   - Method: PUT
   - URL: `{{baseUrl}}/api/balance/1`
   - Body: `{}`
   - Expected: 400 Bad Request

3. **Update Balance - Null Balance**

   - Method: PUT
   - URL: `{{baseUrl}}/api/balance/1`
   - Body: `{"balance": null}`
   - Expected: 400 Bad Request

4. **Update Balance - Invalid Type (String)**

   - Method: PUT
   - URL: `{{baseUrl}}/api/balance/1`
   - Body: `{"balance": "invalid"}`
   - Expected: 400 Bad Request

5. **Update Balance - Invalid Type (Array)**

   - Method: PUT
   - URL: `{{baseUrl}}/api/balance/1`
   - Body: `{"balance": [100]}`
   - Expected: 400 Bad Request

6. **Update Balance - Malformed JSON**

   - Method: PUT
   - URL: `{{baseUrl}}/api/balance/1`
   - Body: `{"balance": 100` (missing closing brace)
   - Expected: 400 Bad Request

7. **Update Balance - Invalid User ID (Negative)**

   - Method: PUT
   - URL: `{{baseUrl}}/api/balance/-1`
   - Body: `{"balance": 100}`
   - Expected: 400 Bad Request

8. **Update Balance - Invalid User ID (Zero)**

   - Method: PUT
   - URL: `{{baseUrl}}/api/balance/0`
   - Body: `{"balance": 100}`
   - Expected: 400 Bad Request

#### Folder: "Edge Cases"

1. **Get Balance - After Update**

   - Sequence: Update balance to 750.00, then GET
   - Expected: 200 OK with balance 750.00

2. **Update Balance - Multiple Updates**

   - Sequence: Update to 100, then 200, then 300
   - Expected: Each returns 200 OK, final balance 300

3. **Update Balance - Very Small Decimal**

   - Method: PUT
   - URL: `{{baseUrl}}/api/balance/1`
   - Body: `{"balance": 0.00000001}`
   - Expected: 200 OK

4. **Get Balance - User with Zero Balance**

   - Sequence: Update to 0, then GET
   - Expected: 200 OK with balance 0

#### Collection Variables

- `baseUrl`: `http://localhost:5000` (default, can be changed per environment)
- Environment variables for different test environments (Local, Dev, Staging)

#### Test Scripts (Postman Tests)

Each request includes assertions:

- Status code validation
- Response time < 2000ms
- Response body structure validation
- Balance value validation (where applicable)
- Error message validation (for error cases)

## Architecture Flow

```
HTTP Request → BalanceController → BalanceService → InMemoryEwaRepository
                    ↓                    ↓                    ↓
              Validation          Business Logic        Data Access
                    ↓                    ↓                    ↓
              Logging              Logging              Logging
                    ↓
              HTTP Response
```

## Key Design Decisions

1. **Service Layer**: Create `BalanceService` to encapsulate business logic and validation, keeping controller thin
2. **Error Handling**: Use standard HTTP status codes with detailed error messages
3. **Logging**: Log at Information level for normal operations, Warning for validation failures, Error for exceptions
4. **Validation**: Use both data annotations (DTOs) and service-level validation
5. **Testing**: Comprehensive coverage including integration tests with actual HTTP requests
6. **Repository State**: Use singleton for repository to maintain shared state across requests (matching existing pattern)

## Open Questions to Resolve

1. **Non-existent user behavior**:

   - GET: Return 404
   - PUT: return 404

2. **Update Balance validation**:

   - Should we prevent balance from going negative? (Yes)
   - Should we allow balance to increase? (Yes)