using Application.Dtos.Users;
using FluentValidation;

namespace Application.Validators;

public sealed class CreateUserRequestValidator : AbstractValidator<CreateUserRequest>
{
    public CreateUserRequestValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(200);
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8)
            .WithMessage("Password must be at least 8 characters.");
        RuleFor(x => x.Role).NotEmpty()
            .Must(r => r is "Admin" or "Teacher" or "Student")
            .WithMessage("Role must be Admin, Teacher or Student.");
    }
}

public sealed class UpdateUserRequestValidator : AbstractValidator<UpdateUserRequest>
{
    public UpdateUserRequestValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Role).NotEmpty()
            .Must(r => r is "Admin" or "Teacher" or "Student")
            .WithMessage("Role must be Admin, Teacher or Student.");
    }
}
