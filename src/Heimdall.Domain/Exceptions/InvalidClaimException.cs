namespace Heimdall.Domain.Exceptions;

public class InvalidClaimException : DomainException
{
    public InvalidClaimException(string message) : base(message) { }
}
