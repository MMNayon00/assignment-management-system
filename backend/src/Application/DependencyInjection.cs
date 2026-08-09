using Application.Services;
using Application.Validators;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Application;

/// <summary>
/// Wires up everything the Application layer offers, so the API only has to call
/// services.AddApplication() in Program.cs and never names a concrete class itself.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Registers each service against its interface, and auto-discovers the validators.
    ///
    /// AddScoped = one instance per HTTP request. That matters because these services
    /// share the request's DbContext, so all the work in one request lands in the same
    /// change-tracking session and the same transaction on SaveChanges.
    /// </summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IClassService, ClassService>();
        services.AddScoped<ISubjectService, SubjectService>();
        services.AddScoped<ITeacherAssignmentService, TeacherAssignmentService>();
        services.AddScoped<IAssignmentService, AssignmentService>();
        services.AddScoped<ISubmissionService, SubmissionService>();
        services.AddScoped<ISettingsService, SettingsService>();

        // Scans this assembly and registers every AbstractValidator<T> it finds. Adding a
        // new validator class is therefore enough — no registration line to remember.
        // The type argument is just a pointer to "the assembly this class lives in".
        services.AddValidatorsFromAssemblyContaining<LoginRequestValidator>();
        return services;
    }
}
