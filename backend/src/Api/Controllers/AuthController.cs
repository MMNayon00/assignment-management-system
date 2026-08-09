using Application.Dtos.Auth;
using Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

/// <summary>
/// The only endpoints reachable without a token (well, login is) — the way a client
/// gets one, and the way it confirms who it belongs to afterwards.
/// </summary>
[Route("api/auth")]
public sealed class AuthController : ApiControllerBase
{
    private readonly IAuthService _auth;

    public AuthController(IAuthService auth)
    {
        _auth = auth;
    }

    /// <summary>
    /// POST /api/auth/login — exchanges email and password for a JWT.
    ///
    /// The controller is deliberately one line: validation was already done by the
    /// global filter, all the logic lives in the service, and any failure is turned
    /// into the right status code by the exception middleware.
    /// </summary>
    [HttpPost("login")]
    // No token required — this is where tokens come from.
    [AllowAnonymous]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request, CancellationToken ct)
        => Ok(await _auth.LoginAsync(request, ct));

    /// <summary>
    /// GET /api/auth/me — returns the caller's own profile. The frontend calls this on
    /// page load to restore the session from a stored token.
    /// </summary>
    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<UserProfile>> Me(CancellationToken ct)
        => Ok(await _auth.GetProfileAsync(CurrentUser, ct));
}
