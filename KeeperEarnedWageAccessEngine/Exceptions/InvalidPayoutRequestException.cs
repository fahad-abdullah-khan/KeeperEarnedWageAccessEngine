namespace KeeperEarnedWageAccessEngine.Exceptions;

/// <summary>
/// Exception thrown when a payout request contains invalid parameters.
/// </summary>
public class InvalidPayoutRequestException : EwaException
{
    /// <summary>
    /// Initializes a new instance of the <see cref="InvalidPayoutRequestException"/> class.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    public InvalidPayoutRequestException(string message) : base(message)
    {
    }
}
