---
name: Concurrent Payout Ordering Test
overview: Create a unit test that simulates 5 concurrent threads calling RequestPayoutAsync for the same user simultaneously, verifying that balance updates occur sequentially (with user-specific locking) and that the final balance matches the expected sequential result.
todos:
  - id: implement_user_specific_locking
    content: Implement user-specific locking in EwaPayoutService using SemaphoreSlim per user to ensure sequential processing for concurrent requests targeting the same user
    status: pending
    priority: critical
  - id: create_test_method
    content: Create test method RequestPayoutAsync_ConcurrentRequests_VerifiesOrderingAndFinalBalance in EwaPayoutServiceTests.cs
    status: pending
    dependencies:
      - implement_user_specific_locking
  - id: setup_concurrent_tasks
    content: Set up 5 concurrent tasks with different payout amounts (e.g., $100, $150, $200, $250, $300) that start simultaneously
    status: pending
    dependencies:
      - create_test_method
  - id: track_ordering
    content: Implement tracking mechanism for initiation order and completion order using thread-safe collections
    status: pending
    dependencies:
      - setup_concurrent_tasks
  - id: verify_sequential_processing
    content: Add assertions to verify that requests for the same user complete in the order they were initiated (sequential processing)
    status: pending
    dependencies:
      - track_ordering
  - id: verify_final_balance
    content: Calculate and verify final balance matches expected result exactly (initial - sum of successful withdrawals)
    status: pending
    dependencies:
      - setup_concurrent_tasks
  - id: verify_no_race_conditions
    content: Verify that all requests see correct balance after previous requests complete (no race conditions)
    status: pending
    dependencies:
      - verify_sequential_processing
      - verify_final_balance
---

# Concurrent Payout Ordering Test

## Overview

Create a unit test in `EwaPayoutServiceTests.cs` that simulates 5 concurrent threads calling `RequestPayoutAsync` for the same user at the exact same time, verifying ordering and final balance correctness.

## Test Design

### Test Name

`RequestPayoutAsync_ConcurrentRequests_VerifiesOrderingAndFinalBalance`

### Test Structure

**Location**: `KeeperEarnedWageAccessEngine-main/KeeperEarnedWageAccessEngine.Tests/EwaPayoutServiceTests.cs`

**Test Setup**:

- Use pre-seeded user 1 with $1000.00 initial balance
- Create 5 different payout amounts: $100, $200, $300, $400, $500 (total = $1500, exceeds balance)
- OR use amounts that sum to ≤ $1000: $100, $150, $200, $250, $300 (total = $900)

**Implementation Approach**:

1. Create 5 tasks, each calling `RequestPayoutAsync` with a different amount
2. Use `Task.Run` or `Task.WhenAll` to start all requests simultaneously
3. Track the order of request initiation and completion
4. Verify final balance matches expected result if processed sequentially
5. Verify that operations complete in the order they were initiated (if possible with current implementation)

### Key Considerations

**CRITICAL: User-Specific Locking Required**

The current `RequestPayoutAsync` implementation has a **critical race condition** that MUST be fixed:

- Multiple threads may read the same initial balance simultaneously
- All may pass the "sufficient balance" check based on stale data
- All may update, with the last update overwriting previous ones
- **Result: Incorrect final balance, data corruption**

**Solution: Implement User-Specific Locking**

For concurrent balance updates for the **same user**, operations MUST be **sequentially processed**:

1. **User-Specific Lock**: Each user ID must have its own lock (SemaphoreSlim)
2. **Sequential Processing**: Concurrent requests for the same user must wait for previous requests to complete
3. **Read-Modify-Write Atomicity**: The entire read-check-calculate-update cycle must be atomic per user
4. **Different Users Can Process Concurrently**: Locks are per-user, so different users don't block each other

**Test Verification Points**:

1. All requests complete without exceptions
2. **Sequential Processing**: Requests for the same user complete in the order they were initiated
3. **Correct Final Balance**: Final balance = initial - sum of all successful withdrawals (MUST be exact)
4. **No Race Conditions**: All requests see the correct balance after previous requests complete
5. **Concurrent Users**: Different users can process concurrently without blocking

### Implementation Details

```csharp
[Fact]
public async Task RequestPayoutAsync_ConcurrentRequests_VerifiesOrderingAndFinalBalance()
{
    // Arrange
    int userId = 1;
    decimal initialBalance = 1000.00m;
    decimal[] amounts = { 100.00m, 200.00m, 300.00m, 400.00m, 500.00m }; // Total = 1500
    
    // Track order of initiation and completion
    var initiationOrder = new List<int>();
    var completionOrder = new List<(int index, PayoutResult result)>();
    var lockObject = new object();
    
    // Act - Start all 5 requests simultaneously
    var tasks = amounts.Select((amount, index) => Task.Run(async () =>
    {
        lock (lockObject)
        {
            initiationOrder.Add(index);
        }
        
        var result = await _service.RequestPayoutAsync(userId, amount);
        
        lock (lockObject)
        {
            completionOrder.Add((index, result));
        }
        
        return result;
    })).ToArray();
    
    PayoutResult[] results = await Task.WhenAll(tasks);
    
    // Assert
    // 1. Verify all requests completed
    results.Should().HaveCount(5);
    
    // 2. Verify final balance
    decimal finalBalance = await _repository.GetBalanceAsync(userId);
    // Calculate expected: some requests may fail due to insufficient balance
    
    // 3. Verify ordering (if applicable)
    // Note: With race conditions, exact ordering may not be guaranteed
}
```

### Implementation Requirement: User-Specific Locking

**MANDATORY**: The service MUST implement user-specific locking before this test can pass correctly.

**Implementation Pattern**:

```csharp
public class EwaPayoutService
{
    // User-specific locks: ConcurrentDictionary of SemaphoreSlim (1 permit = sequential processing)
    private static readonly ConcurrentDictionary<int, SemaphoreSlim> _userLocks = new();
    
    public async Task<PayoutResult> RequestPayoutAsync(int userId, decimal amount)
    {
        // Get or create semaphore for this user (1 permit = only one operation at a time)
        var userLock = _userLocks.GetOrAdd(userId, _ => new SemaphoreSlim(1, 1));
        
        // Acquire lock (wait if another request for this user is in progress)
        await userLock.WaitAsync();
        
        try
        {
            // Now we have exclusive access for this user
            // Read, validate, calculate, and update atomically
            decimal currentBalance = await _repository.GetBalanceAsync(userId);
            
            if (currentBalance < amount)
            {
                return new PayoutResult(PayoutStatus.Failed, "Insufficient balance", null);
            }
            
            decimal newBalance = currentBalance - amount;
            await _repository.UpdateBalanceAsync(userId, newBalance);
            
            return new PayoutResult(PayoutStatus.Success, "Payout successful", newBalance);
        }
        finally
        {
            // Always release the lock
            userLock.Release();
        }
    }
}
```

**Why This Is Required**:

1. **Financial Integrity**: Balance calculations must be accurate - race conditions cause incorrect balances
2. **Sequential Processing**: For the same user, requests must process one at a time
3. **Correct Final Balance**: Without locking, final balance will be incorrect when concurrent requests occur
4. **Test Verification**: The test will FAIL if locking is not implemented correctly

### Files to Modify

1. **`KeeperEarnedWageAccessEngine-main/KeeperEarnedWageAccessEngine.Tests/EwaPayoutServiceTests.cs`**

   - Add new test method in appropriate region (likely "Edge Cases" or new "Concurrency Tests" region)
   - May need to access repository directly to verify final balance (service creates its own repository instance)

### Challenge: Repository Instance

**Issue**: `EwaPayoutService` creates its own `InMemoryEwaRepository` instance internally, so the test cannot directly access the repository to verify final balance.

**Solution Options**:

1. Use a shared repository instance (modify service to accept repository via DI)
2. Calculate expected balance from `PayoutResult.RemainingBalance` values
3. Add a method to service to get current balance
4. Use reflection to access private repository field (not recommended)

**Recommended**: Track the `RemainingBalance` from each `PayoutResult` and verify the final result matches expectations.

### Expected Test Behavior

**Scenario 1: All amounts sum to ≤ initial balance**

- All 5 requests should succeed
- Final balance = initial - sum of all amounts
- Verify ordering if possible

**Scenario 2: Amounts sum to > initial balance**

- Some requests will fail with "Insufficient balance"
- Final balance = initial - sum of successful withdrawals
- Verify that failed requests occurred after balance was depleted

### Test Assertions

1. All tasks complete successfully (no exceptions)
2. Results array has 5 elements
3. Final balance verification:

   - If all succeed: `finalBalance = initialBalance - sum(amounts)`
   - If some fail: `finalBalance = initialBalance - sum(successful amounts)`

4. Ordering verification (if determinable):

   - Completion order matches initiation order (may not be possible with current implementation)
   - OR document that ordering cannot be guaranteed due to race conditions

## Implementation Steps

1. Add test method to `EwaPayoutServiceTests.cs`
2. Set up 5 concurrent tasks with different amounts
3. Use synchronization primitives to track initiation and completion order
4. Wait for all tasks to complete
5. Verify results and final balance
6. Add appropriate assertions for ordering (if applicable)

## Notes

- **CRITICAL**: User-specific locking MUST be implemented in `EwaPayoutService` before this test can pass
- The test will **FAIL** if race conditions exist - this is intentional to force correct implementation
- Sequential processing for the same user is **mandatory** for financial integrity
- Different users can process concurrently (locks are per-user)
- Consider using amounts that sum to ≤ $1000 to ensure all requests can succeed in test scenarios
- See `concurrency_evaluation_and_fix_plan.md` for detailed analysis of flaws and solution

## Related Documents

- **`concurrency_evaluation_and_fix_plan.md`**: Detailed evaluation of concurrency flaws and implementation guide