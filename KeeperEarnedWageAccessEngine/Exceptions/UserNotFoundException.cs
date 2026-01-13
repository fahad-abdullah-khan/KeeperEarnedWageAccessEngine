namespace KeeperEarnedWageAccessEngine.Exceptions;

/// <summary>
/// Exception thrown when a user is not found.
/// </summary>
public class UserNotFoundException : EwaException
{
    /// <summary>
    /// Gets the user ID that was not found.
    /// </summary>
    public int UserId { get; }
    
    /// <summary>
    /// Initializes a new instance of the <see cref="UserNotFoundException"/> class.
    /// </summary>
    /// <param name="userId">The user ID that was not found.</param>
    public UserNotFoundException(int userId)
        : base($"User with ID {userId} was not found.")
    {
        UserId = userId;
    }
}
