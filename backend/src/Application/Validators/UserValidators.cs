using Application.Dtos.Users;
using FluentValidation;

namespace Application.Validators;

/// <summary>
/// Field-level rules for creating a user. Anything needing a database lookup
/// (is the email taken? does the class exist?) lives in UserService instead —
/// validators are deliberately kept free of I/O.
/// </summary>
public sealed class CreateUserRequestValidator : AbstractValidator<CreateUserRequest>
{
    public CreateUserRequestValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(200);
        // The only place the minimum password length is defined.
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8)
            .WithMessage("Password must be at least 8 characters.");
        RuleFor(x => x.Role).NotEmpty()
            .Must(r => r is "Admin" or "Teacher" or "Student")
            .WithMessage("Role must be Admin, Teacher or Student.");
    }
}

/// <summary>
/// Rules for editing a user. Note there is no password or email rule here —
/// UpdateUserRequest deliberately does not carry those fields.
/// </summary>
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
