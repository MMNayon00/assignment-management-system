using Api.Auth;
using Application.Common;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public abstract class ApiControllerBase : ControllerBase
{
    private ICurrentUserAccessor? _currentUserAccessor;

    protected ICurrentUserAccessor CurrentUserAccessor =>
        _currentUserAccessor ??= HttpContext.RequestServices.GetRequiredService<ICurrentUserAccessor>();

    protected CurrentUser CurrentUser => CurrentUserAccessor.Current;
}
