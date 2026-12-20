namespace LlmGateway.Domain.Exceptions;

/// <summary>
/// Thrown when a domain invariant is violated. Represents a programming error,
/// not an expected business outcome (use <see cref="Common.Result"/> for those).
/// </summary>
public class DomainException : Exception
{
    public DomainException()
    {
    }

    public DomainException(string message)
        : base(message)
    {
    }

    public DomainException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
