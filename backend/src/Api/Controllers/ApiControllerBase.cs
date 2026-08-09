using Api.Auth;
using Application.Common;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

/// <summary>
/// Shared base for every controller. It sets the three conventions that apply
/// everywhere and exposes the current caller, so no controller repeats them.
/// </summary>
[ApiController]
// [ApiController] gives automatic model binding from the body and 400s on malformed JSON.
// [controller] is replaced by the class name minus the "Controller" suffix, so
// ClassesController is served at /api/classes.
[Route("api/[controller]")]
[Produces("application/json")]
public abstract class ApiControllerBase : ControllerBase
{
    // Resolved lazily from the request's service provider rather than injected through
    // a constructor — that keeps every derived controller's constructor free of it.
    private ICurrentUserAccessor? _currentUserAccessor;

    protected ICurrentUserAccessor CurrentUserAccessor =>
        _currentUserAccessor ??= HttpContext.RequestServices.GetRequiredService<ICurrentUserAccessor>();

    /// <summary>
    /// The authenticated caller, for passing down into services. Only touch it on
    /// endpoints that require authentication; on an anonymous one it throws.
    /// </summary>
    protected CurrentUser CurrentUser => CurrentUserAccessor.Current;
}
