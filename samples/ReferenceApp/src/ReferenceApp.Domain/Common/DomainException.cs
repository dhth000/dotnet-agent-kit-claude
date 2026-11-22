namespace ReferenceApp.Domain.Common;

/// <summary>A business rule was violated. Mapped to 409 Conflict by the API.</summary>
public sealed class DomainException : Exception
{
    public DomainException(string message) : base(message)
    {
    }

    public DomainException()
    {
    }

    public DomainException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
