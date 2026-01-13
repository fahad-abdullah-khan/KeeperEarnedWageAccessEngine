using System.ComponentModel.DataAnnotations;

namespace KeeperEarnedWageAccessEngine.Api.Models;

/// <summary>
/// Response DTO for balance operations.
/// </summary>
public class BalanceResponseDto
{
    /// <summary>
    /// Gets or sets the user ID.
    /// </summary>
    [Required]
    public int UserId { get; set; }

    /// <summary>
    /// Gets or sets the balance amount.
    /// </summary>
    [Required]
    public decimal Balance { get; set; }
}
