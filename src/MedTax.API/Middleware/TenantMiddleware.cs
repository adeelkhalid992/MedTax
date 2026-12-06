using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using MedTax.Infrastructure.Persistence;
using MedTax.SharedKernel.Abstractions;

namespace MedTax.API.Middleware;

public sealed class TenantMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, TenantContext tenantContext)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            if (Guid.TryParse(context.User.FindFirstValue("tenant_id"), out var tenantId))
                tenantContext.TenantId = tenantId;
            if (Guid.TryParse(context.User.FindFirstValue("outlet_id"), out var outletId))
                tenantContext.OutletId = outletId;
            var userIdClaim = context.User.FindFirstValue(JwtRegisteredClaimNames.Sub)
                ?? context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (Guid.TryParse(userIdClaim, out var userId))
                tenantContext.UserId = userId;
        }

        if (tenantContext.TenantId is null
            && context.Request.Headers.TryGetValue("X-Tenant-Id", out var tenantHeader)
            && Guid.TryParse(tenantHeader, out var headerTenant))
        {
            tenantContext.TenantId = headerTenant;
        }
        else if (tenantContext.TenantId is null)
        {
            tenantContext.TenantId = InMemorySeed.DemoTenantId;
        }

        if (tenantContext.OutletId is null
            && context.Request.Headers.TryGetValue("X-Outlet-Id", out var outletHeader)
            && Guid.TryParse(outletHeader, out var headerOutlet))
        {
            tenantContext.OutletId = headerOutlet;
        }
        else if (tenantContext.OutletId is null)
        {
            tenantContext.OutletId = InMemorySeed.DemoOutletId;
        }

        await next(context);
    }
}