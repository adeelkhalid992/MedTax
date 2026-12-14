using MedTax.API.Auth;
using MedTax.Application.Auth;
using MedTax.Domain.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace MedTax.API.Controllers;

public sealed record LoginRequest(string Username, string Password, string? TenantSlug);

public sealed record LoginResponse(
    string AccessToken,
    DateTime ExpiresAtUtc,
    Guid TenantId,
    Guid OutletId,
    string Role);

public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);

[ApiController]
[Route("api/v1/auth")]
public sealed class AuthController(LoginHandler login, ChangePasswordHandler changePassword, IHostEnvironment environment)
    : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        if (!environment.IsDevelopment()
            && !string.Equals(environment.EnvironmentName, "Docker", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(environment.EnvironmentName, "Testing", StringComparison.OrdinalIgnoreCase)
            && ProductionConfigurationGuard.IsDemoLogin(request.Username, request.Password))
        {
            return StatusCode(StatusCodes.Status403Forbidden, "demo_login_disabled");
        }

        var result = await login.HandleAsync(
            new LoginCommand(request.Username, request.Password, request.TenantSlug ?? "demo-medical"),
            ct);
        if (result is null)
            return Unauthorized();

        return Ok(new LoginResponse(
            result.AccessToken,
            result.ExpiresAtUtc,
            result.TenantId,
            result.OutletId,
            result.Role));
    }

    [HttpPut("password")]
    [Authorize(Roles = TenantRoles.AdminAndBillingClerk)]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request, CancellationToken ct)
    {
        try
        {
            await changePassword.HandleAsync(
                new ChangePasswordCommand(request.CurrentPassword, request.NewPassword),
                ct);
            return NoContent();
        }
        catch (InvalidOperationException ex) when (ex.Message is "auth_required" or "user_not_found")
        {
            return Unauthorized(ex.Message);
        }
        catch (InvalidOperationException ex) when (ex.Message is "password_required" or "password_too_short")
        {
            return BadRequest(ex.Message);
        }
        catch (InvalidOperationException ex) when (ex.Message == "current_password_invalid")
        {
            return Conflict(ex.Message);
        }
    }
}