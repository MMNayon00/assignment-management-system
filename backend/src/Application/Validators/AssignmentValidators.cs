using Application.Dtos.Assignments;
using Application.Dtos.Submissions;
using FluentValidation;

namespace Application.Validators;

/// <summary>
/// Validators for assignment and submission payloads.
///
/// Note what is *not* here: "is the teacher allowed to do this", "is the deadline
/// past", "do the marks fit MaxMarks". Those need the database or the caller's
/// identity, so they live in the services. Validators stay pure shape checks.
/// </summary>
public sealed class CreateAssignmentRequestValidator : AbstractValidator<CreateAssignmentRequest>
{
    public CreateAssignmentRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(160);
        RuleFor(x => x.Description).NotEmpty();
        // A sane upper bound so a typo cannot create a 1,000,000-mark assignment.
        RuleFor(x => x.MaxMarks).GreaterThan(0).LessThanOrEqualTo(1000);
        RuleFor(x => x.ClassId).NotEmpty();
        RuleFor(x => x.SubjectId).NotEmpty();
    }
}

public sealed class UpdateAssignmentRequestValidator : AbstractValidator<UpdateAssignmentRequest>
{
    public UpdateAssignmentRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(160);
        RuleFor(x => x.Description).NotEmpty();
        RuleFor(x => x.MaxMarks).GreaterThan(0).LessThanOrEqualTo(1000);
    }
}

public sealed class CreateSubmissionRequestValidator : AbstractValidator<CreateSubmissionRequest>
{
    public CreateSubmissionRequestValidator()
    {
        RuleFor(x => x.AnswerText).NotEmpty().WithMessage("An answer is required.");
    }
}

public sealed class UpdateSubmissionRequestValidator : AbstractValidator<UpdateSubmissionRequest>
{
    public UpdateSubmissionRequestValidator()
    {
        RuleFor(x => x.AnswerText).NotEmpty().WithMessage("An answer is required.");
    }
}

public sealed class GradeSubmissionRequestValidator : AbstractValidator<GradeSubmissionRequest>
{
    public GradeSubmissionRequestValidator()
    {
        // Range against MaxMarks is enforced in the service; here we only reject negatives early.
        RuleFor(x => x.Marks).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Feedback).MaximumLength(2000);
    }
}
