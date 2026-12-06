using MedTax.Application.Users;
using MedTax.Domain.Auth;
using MedTax.SharedKernel.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedTax.API.Controllers;

public sealed record CreateTenantUserRequest(
    string Username,
    string Password,
    string Role,
    Guid DefaultOutletId);

public sealed record UpdateTenantUserRequest(
    string Role,
    Guid DefaultOutletId,
    bool IsActive,
    string? NewPassword);

[ApiController]
[Route("api/v1/users")]
[Authorize(Roles = TenantRoles.Admin)]
public sealed class UsersController(ITenantContext tenant) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] bool includeInactive,
        [FromServices] ListTenantUsersHandler handler,
        CancellationToken ct)
    {
        try
        {
            var users = await handler.HandleAsync(includeInactive, ct);
            return Ok(users);
        }
        catch (InvalidOperationException ex) when (ex.Message == "tenant_required")
        {
            return Unauthorized(ex.Message);
        }
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateTenantUserRequest request,
        [FromServices] CreateTenantUserHandler handler,
        CancellationToken ct)
    {
        try
        {
            var outletId = request.DefaultOutletId == Guid.Empty
                ? tenant.OutletId!.Value
                : request.DefaultOutletId;
            var created = await handler.HandleAsync(
                new CreateTenantUserCommand(request.Username, request.Password, request.Role, outletId),
                ct);
            return Ok(created);
        }
        catch (InvalidOperationException ex) when (ex.Message is "tenant_required")
        {
            return Unauthorized(ex.Message);
        }
        catch (InvalidOperationException ex) when (ex.Message is "username_invalid" or "password_too_short" or "role_invalid")
        {
            return BadRequest(ex.Message);
        }
        catch (InvalidOperationException ex) when (ex.Message == "user_duplicate_username")
        {
            return Conflict(ex.Message);
        }
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateTenantUserRequest request,
        [FromServices] UpdateTenantUserHandler handler,
        CancellationToken ct)
    {
        try
        {
            var outletId = request.DefaultOutletId == Guid.Empty
                ? tenant.OutletId!.Value
                : request.DefaultOutletId;
            var updated = await handler.HandleAsync(
                new UpdateTenantUserCommand(id, request.Role, outletId, request.IsActive, request.NewPassword),
                ct);
            return Ok(updated);
        }
        catch (InvalidOperationException ex) when (ex.Message is "auth_required")
        {
            return Unauthorized(ex.Message);
        }
        catch (InvalidOperationException ex) when (ex.Message is "user_not_found")
        {
            return NotFound(ex.Message);
        }
        catch (InvalidOperationException ex) when (ex.Message is "cannot_deactivate_self")
        {
            return Conflict(ex.Message);
        }
        catch (InvalidOperationException ex) when (ex.Message is "role_invalid" or "password_too_short")
        {
            return BadRequest(ex.Message);
        }
    }
}