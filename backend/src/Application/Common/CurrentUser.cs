using Domain.Enums;

namespace Application.Common;

/// <summary>
/// Immutable snapshot of the caller, resolved from the JWT by the API and passed
/// explicitly into services. Keeping authorization input as a plain argument (rather
/// than reading HttpContext deep in the stack) is what makes the rules unit-testable.
/// </summary>
public sealed record CurrentUser(Guid Id, string Email, UserRole Role, Guid? ClassId)
{
    public bool IsAdmin => Role == UserRole.Admin;
    public bool IsTeacher => Role == UserRole.Teacher;
    public bool IsStudent => Role == UserRole.Student;
}
