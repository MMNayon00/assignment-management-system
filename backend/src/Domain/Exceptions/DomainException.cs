namespace Domain.Exceptions;

/// <summary>
/// Base type for the small set of exceptions the API translates into deliberate
/// HTTP responses. Anything not derived from this is treated as an unexpected 500.
///
/// The pattern: services throw one of these instead of returning error codes, and
/// ExceptionHandlingMiddleware catches them at the edge and maps each type to a
/// status code. Business rules therefore read as plain "if wrong, throw" logic and
/// no controller needs error-handling boilerplate.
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

    /// <summary>Shortcut for the usual message, e.g. For("Assignment", id).</summary>
    public static NotFoundException For(string resource, object id) =>
        new($"{resource} '{id}' was not found.");
}

/// <summary>
/// Caller is authenticated but not allowed to touch this resource. Maps to 403.
/// (401 "not logged in at all" is handled earlier, by the JWT middleware.)
/// </summary>
public sealed class ForbiddenException : DomainException
{
    public ForbiddenException(string message) : base(message)
    {
    }
}

/// <summary>
/// A business invariant was violated — e.g. submitting twice, or grading above
/// MaxMarks. Maps to 409 Conflict. Contrast with input validation (FluentValidation),
/// which rejects malformed requests with 400 before a service is ever called.
/// </summary>
public sealed class BusinessRuleException : DomainException
{
    public BusinessRuleException(string message) : base(message)
    {
    }
}
