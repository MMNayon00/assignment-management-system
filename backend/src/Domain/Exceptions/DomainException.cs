namespace Domain.Exceptions;

/// <summary>
/// Base type for the small set of exceptions the API translates into deliberate
/// HTTP responses. Anything not derived from this is treated as an unexpected 500.
/// </summary>
public abstract class DomainException : Exception
{
    protected DomainException(string message) : base(message)
    {
    }
}

/// <summary>Requested resource does not exist. Maps to 404.</summary>
public sealed class NotFoundException : DomainException
{
    public NotFoundException(string message) : base(message)
    {
    }

    public static NotFoundException For(string resource, object id) =>
        new($"{resource} '{id}' was not found.");
}

/// <summary>Caller is authenticated but not allowed to touch this resource. Maps to 403.</summary>
public sealed class ForbiddenException : DomainException
{
    public ForbiddenException(string message) : base(message)
    {
    }
}

/// <summary>A business invariant was violated (e.g. duplicate submission). Maps to 409.</summary>
public sealed class BusinessRuleException : DomainException
{
    public BusinessRuleException(string message) : base(message)
    {
    }
}
