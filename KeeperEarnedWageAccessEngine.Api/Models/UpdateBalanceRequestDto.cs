using System.ComponentModel.DataAnnotations;

namespace KeeperEarnedWageAccessEngine.Api.Models;

/// <summary>
/// Request DTO for updating balance.
/// </summary>
public class UpdateBalanceRequestDto
{
    /// <summary>
    /// Gets or sets the new balance value.
    /// </summary>
    [Required(ErrorMessage = "Balance is required")]
    [Range(0, double.MaxValue, ErrorMessage = "Balance must be non-negative")]
    public decimal? Balance { get; set; }
}
