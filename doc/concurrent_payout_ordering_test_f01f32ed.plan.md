---
name: Concurrent Payout Ordering Test
overview: Create a unit test that simulates 5 concurrent threads calling RequestPayoutAsync for the same user simultaneously, verifying that balance updates occur in the order requests were sent and that the final balance matches the expected sequential result.
todos:
  - id: create_test_method
    content: Create test method RequestPayoutAsync_ConcurrentRequests_VerifiesOrderingAndFinalBalance in EwaPayoutServiceTests.cs
    status: completed
  - id: setup_concurrent_tasks
    content: Set up 5 concurrent tasks with different payout amounts (e.g., $100, $200, $300, $400, $500) that start simultaneously
    status: completed
    dependencies:
      - create_test_method
  - id: track_ordering
    content: Implement tracking mechanism for initiation order and completion order using thread-safe collections
    status: completed
    dependencies:
      - setup_concurrent_tasks
  - id: verify_final_balance
    content: Calculate and verify final balance matches expected result (initial - sum of successful withdrawals)
    status: completed
    dependencies:
      - setup_concurrent_tasks
  - id: verify_ordering
    content: Add assertions to verify that balance updates occurred in the order requests were sent (if determinable)
    status: completed
    dependencies:
      - track_ordering
      - verify_final_balance
  - id: handle_race_conditions
    content: Document and handle race condition scenarios where ordering cannot be strictly verified
    status: completed
    dependencies:
      - verify_ordering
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

**Race Condition Note**: The current `RequestPayoutAsync` implementation has a potential race condition:

- Multiple threads may read the same initial balance
- All may pass the "sufficient balance" check
- All may update, with the last update overwriting previous ones

**Test Verification Points**:

1. All requests complete without exceptions
2. Final balance is calculated correctly (initial - sum of successful withdrawals)
3. Track completion order vs initiation order
4. Verify that successful requests reflect sequential processing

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

### Alternative Approach (If Ordering Cannot Be Guaranteed)

If the current implementation doesn't guarantee ordering due to race conditions, the test should:

1. Verify thread safety (no crashes, no exceptions)
2. Verify final balance is valid (non-negative, within expected range)
3. Verify that the sum of successful withdrawals + final balance = initial balance
4. Document the race condition behavior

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

- The current `RequestPayoutAsync` implementation may have race conditions that prevent strict ordering
- The test should document this behavior if ordering cannot be verified
- Consider using smaller amounts that sum to ≤ $1000 to ensure all requests can succeed
- The test will help identify if additional synchronization is needed in the service