using Application.Dtos.Classes;
using Application.Dtos.Subjects;
using Application.Dtos.TeacherAssignments;
using FluentValidation;

namespace Application.Validators;

/// <summary>
/// Validators for the admin catalogue payloads (classes, subjects, teacher
/// allocations). They only check presence and length; uniqueness and cross-entity
/// consistency are enforced in the corresponding services.
///
/// The MaximumLength values mirror the column widths set in the EF configurations,
/// so a too-long value is rejected with a clear 422 rather than a database error.
/// </summary>
public sealed class CreateClassRequestValidator : AbstractValidator<CreateClassRequest>
{
    public CreateClassRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(20);
    }
}

public sealed class UpdateClassRequestValidator : AbstractValidator<UpdateClassRequest>
{
    public UpdateClassRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(20);
    }
}

// ClassId is required here because a subject cannot exist outside a class.
public sealed class CreateSubjectRequestValidator : AbstractValidator<CreateSubjectRequest>
{
    public CreateSubjectRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(20);
        RuleFor(x => x.ClassId).NotEmpty();
    }
}

public sealed class UpdateSubjectRequestValidator : AbstractValidator<UpdateSubjectRequest>
{
    public UpdateSubjectRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(20);
        RuleFor(x => x.ClassId).NotEmpty();
    }
}

// All three ids must be present; whether they refer to real, compatible rows is
// checked by TeacherAssignmentService.
public sealed class CreateTeacherAssignmentRequestValidator : AbstractValidator<CreateTeacherAssignmentRequest>
{
    public CreateTeacherAssignmentRequestValidator()
    {
        RuleFor(x => x.TeacherId).NotEmpty();
        RuleFor(x => x.SubjectId).NotEmpty();
        RuleFor(x => x.ClassId).NotEmpty();
    }
}
