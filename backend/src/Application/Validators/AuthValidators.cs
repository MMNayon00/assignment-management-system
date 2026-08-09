using Application.Dtos.Auth;
using FluentValidation;

namespace Application.Validators;

/// <summary>
/// Shape checks for the login body, run by ValidationFilter before the controller
/// action executes. This is input validation only — whether the credentials are
/// *correct* is AuthService's job.
/// </summary>
public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        // Rules read as sentences: "the Email must not be empty and must look like an address".
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty();
    }
}
