using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using KeeperEarnedWageAccessEngine.Api.Models;
using KeeperEarnedWageAccessEngine.Repositories;

namespace KeeperEarnedWageAccessEngine.Api.Controllers;

/// <summary>
/// Controller for managing user balances.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class BalanceController : ControllerBase
{
    private readonly IEwaRepository _repository;
    private readonly ILogger<BalanceController> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="BalanceController"/> class.
    /// </summary>
    /// <param name="repository">The EWA repository instance.</param>
    /// <param name="logger">The logger instance.</param>
    public BalanceController(IEwaRepository repository, ILogger<BalanceController> logger)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Gets the balance for a user.
    /// </summary>
    /// <param name="userId">The user ID.</param>
    /// <returns>The balance information.</returns>
    /// <response code="200">Returns the balance successfully.</response>
    /// <response code="400">Invalid user ID.</response>
    /// <response code="404">User not found.</response>
    /// <response code="500">Internal server error.</response>
    [HttpGet("{userId}")]
    [ProducesResponseType(typeof(BalanceResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<BalanceResponseDto>> GetBalance(int userId)
    {
        _logger.LogInformation("GET /api/balance/{UserId} requested", userId);

        try
        {
            // Validate userId
            if (userId <= 0)
            {
                _logger.LogWarning("Invalid user ID: {UserId}", userId);
                return BadRequest(new { error = $"Invalid user ID: {userId}. User ID must be greater than zero." });
            }

            // Get balance from repository
            decimal balance = await _repository.GetBalanceAsync(userId);

            // Check if user exists (repository returns 0 for non-existent users)
            // User 1 always exists (pre-seeded), for others: if balance is 0, assume user doesn't exist
            if (balance == 0 && userId != 1)
            {
                _logger.LogWarning("User {UserId} not found", userId);
                return NotFound(new { error = $"User {userId} not found." });
            }

            var response = new BalanceResponseDto
            {
                UserId = userId,
                Balance = balance
            };

            _logger.LogInformation("Balance retrieved successfully for user {UserId}: ${Balance:F2}", userId, balance);
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting balance for user {UserId}", userId);
            return StatusCode(500, new { error = "An error occurred while retrieving the balance. Please try again later." });
        }
    }

    /// <summary>
    /// Updates the balance for a user.
    /// </summary>
    /// <param name="userId">The user ID.</param>
    /// <param name="request">The update balance request.</param>
    /// <returns>The updated balance information.</returns>
    /// <response code="200">Balance updated successfully.</response>
    /// <response code="400">Invalid request (validation errors or invalid user ID).</response>
    /// <response code="404">User not found.</response>
    /// <response code="500">Internal server error.</response>
    [HttpPut("{userId}")]
    [ProducesResponseType(typeof(BalanceResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<BalanceResponseDto>> UpdateBalance(int userId, [FromBody] UpdateBalanceRequestDto? request)
    {
        if (request == null)
        {
            _logger.LogWarning("Update balance request body is null for user {UserId}", userId);
            return BadRequest(new { error = "Request body is required." });
        }

        _logger.LogInformation("PUT /api/balance/{UserId} requested with balance: ${Balance:F2}", userId, request.Balance);

        try
        {
            // Validate model state (data annotations)
            if (!ModelState.IsValid)
            {
                _logger.LogWarning("Model validation failed for user {UserId}", userId);
                return BadRequest(ModelState);
            }

            // Validate userId
            if (userId <= 0)
            {
                _logger.LogWarning("Invalid user ID: {UserId}", userId);
                return BadRequest(new { error = $"Invalid user ID: {userId}. User ID must be greater than zero." });
            }

            // Validate balance
            if (request.Balance!.Value < 0)
            {
                _logger.LogWarning("Invalid balance: ${Balance:F2} for user {UserId}", request.Balance.Value, userId);
                return BadRequest(new { error = $"Invalid balance: ${request.Balance.Value:F2}. Balance must be non-negative." });
            }

            // Check if user exists before updating
            decimal currentBalance = await _repository.GetBalanceAsync(userId);
            
            // If user doesn't exist (balance is 0 and not user 1), return 404
            if (currentBalance == 0 && userId != 1)
            {
                _logger.LogWarning("User {UserId} not found. Cannot update balance.", userId);
                return NotFound(new { error = $"User {userId} not found." });
            }

            // Update balance
            await _repository.UpdateBalanceAsync(userId, request.Balance.Value);

            var response = new BalanceResponseDto
            {
                UserId = userId,
                Balance = request.Balance!.Value
            };

            _logger.LogInformation("Balance updated successfully for user {UserId} to ${Balance:F2}", userId, request.Balance.Value);
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating balance for user {UserId}", userId);
            return StatusCode(500, new { error = "An error occurred while updating the balance. Please try again later." });
        }
    }
}
