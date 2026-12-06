using MedTax.Application.Org;
using MedTax.Domain.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedTax.API.Controllers;

public sealed record CreateOutletRequest(string Name);

public sealed record UpdateOutletRequest(string Name, bool IsActive);

[ApiController]
[Route("api/v1/outlets")]
public sealed class OutletsController : ControllerBase
{
    [HttpGet]
    [Authorize(Roles = TenantRoles.AdminAndBillingClerk)]
    public async Task<IActionResult> List(
        [FromQuery] bool includeInactive,
        [FromServices] ListTenantOutletsHandler handler,
        [FromServices] ListTenantOutletsAdminHandler adminHandler,
        CancellationToken ct)
    {
        try
        {
            if (includeInactive)
            {
                if (!User.IsInRole(TenantRoles.Admin))
                    includeInactive = false;
                var adminRows = await adminHandler.HandleAsync(includeInactive, ct);
                return Ok(adminRows);
            }

            var outlets = await handler.HandleAsync(ct);
            return Ok(outlets);
        }
        catch (InvalidOperationException ex) when (ex.Message == "tenant_required")
        {
            return Unauthorized(ex.Message);
        }
    }

    [HttpPost]
    [Authorize(Roles = TenantRoles.Admin)]
    public async Task<IActionResult> Create(
        [FromBody] CreateOutletRequest request,
        [FromServices] CreateOutletHandler handler,
        CancellationToken ct)
    {
        try
        {
            var created = await handler.HandleAsync(new CreateOutletCommand(request.Name), ct);
            return Ok(created);
        }
        catch (InvalidOperationException ex) when (ex.Message == "tenant_required")
        {
            return Unauthorized(ex.Message);
        }
        catch (InvalidOperationException ex) when (ex.Message is "outlet_name_invalid")
        {
            return BadRequest(ex.Message);
        }
        catch (InvalidOperationException ex) when (ex.Message == "outlet_duplicate_name")
        {
            return Conflict(ex.Message);
        }
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = TenantRoles.Admin)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateOutletRequest request,
        [FromServices] UpdateOutletHandler handler,
        CancellationToken ct)
    {
        try
        {
            var updated = await handler.HandleAsync(
                new UpdateOutletCommand(id, request.Name, request.IsActive),
                ct);
            return Ok(updated);
        }
        catch (InvalidOperationException ex) when (ex.Message == "tenant_required")
        {
            return Unauthorized(ex.Message);
        }
        catch (InvalidOperationException ex) when (ex.Message is "outlet_not_found")
        {
            return NotFound(ex.Message);
        }
        catch (InvalidOperationException ex) when (ex.Message is "outlet_name_invalid")
        {
            return BadRequest(ex.Message);
        }
        catch (InvalidOperationException ex) when (ex.Message is "outlet_duplicate_name" or "cannot_deactivate_last_outlet")
        {
            return Conflict(ex.Message);
        }
    }
}