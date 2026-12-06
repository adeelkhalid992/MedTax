using MedTax.Application.Ops;
using MedTax.Domain.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedTax.API.Controllers;

[ApiController]
[Route("api/v1/ops")]
[Authorize(Roles = TenantRoles.AdminAndBillingClerk)]
public sealed class OpsController : ControllerBase
{
    [HttpGet("worker-health")]
    public async Task<IActionResult> WorkerHealth(
        [FromServices] WorkerHealthHandler handler,
        CancellationToken ct)
    {
        var result = await handler.HandleAsync(ct);
        return Ok(new
        {
            reachable = result.Reachable,
            status = result.Status,
            role = result.Role,
            lastDispatchUtc = result.LastDispatchUtc,
            reason = result.Reason,
        });
    }
}