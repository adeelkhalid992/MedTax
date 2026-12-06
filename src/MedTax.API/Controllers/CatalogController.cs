using MedTax.Application.Abstractions.Persistence;
using MedTax.Application.Catalog;
using MedTax.Domain.Auth;
using MedTax.SharedKernel.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedTax.API.Controllers;

[ApiController]
[Route("api/v1/catalog")]
public sealed class CatalogController(ICatalogRepository catalog, ITenantContext tenant) : ControllerBase
{
    [HttpGet("services")]
    [Authorize(Roles = TenantRoles.AdminAndBillingClerk)]
    public async Task<IActionResult> ListServices([FromQuery] bool includeInactive, CancellationToken ct)
    {
        var tenantId = tenant.TenantId!.Value;
        if (includeInactive && !User.IsInRole(TenantRoles.Admin))
            includeInactive = false;
        var services = includeInactive
            ? await catalog.ListAllAsync(tenantId, ct)
            : await catalog.ListActiveAsync(tenantId, ct);
        return Ok(services.Select(ToDto));
    }

    [HttpPost("services")]
    [Authorize(Roles = TenantRoles.Admin)]
    public async Task<IActionResult> CreateService(
        [FromBody] UpsertCatalogServiceRequest request,
        [FromServices] UpsertCatalogServiceHandler handler,
        CancellationToken ct)
    {
        try
        {
            var created = await handler.HandleAsync(request.ToCommand(null), ct);
            return Ok(ToDto(created));
        }
        catch (InvalidOperationException ex) when (ex.Message == "catalog_duplicate_name")
        {
            return Conflict(ex.Message);
        }
    }

    [HttpPut("services/{id:guid}")]
    [Authorize(Roles = TenantRoles.Admin)]
    public async Task<IActionResult> UpdateService(
        Guid id,
        [FromBody] UpsertCatalogServiceRequest request,
        [FromServices] UpsertCatalogServiceHandler handler,
        CancellationToken ct)
    {
        try
        {
            var updated = await handler.HandleAsync(request.ToCommand(id), ct);
            return Ok(ToDto(updated));
        }
        catch (InvalidOperationException ex) when (ex.Message == "catalog_service_not_found")
        {
            return NotFound(ex.Message);
        }
        catch (InvalidOperationException ex) when (ex.Message == "catalog_duplicate_name")
        {
            return Conflict(ex.Message);
        }
    }

    private static CatalogServiceDto ToDto(Domain.Entities.CatalogService s) =>
        new(s.Id, s.Name, s.DefaultRate, s.HsCode, s.LineType, s.SortOrder, s.IsActive);

    public sealed record UpsertCatalogServiceRequest(
        string Name,
        decimal DefaultRate,
        string HsCode,
        byte LineType,
        int SortOrder,
        bool IsActive = true)
    {
        public UpsertCatalogServiceCommand ToCommand(Guid? id) =>
            new(id, Name, DefaultRate, HsCode, LineType, SortOrder, IsActive);
    }
}

public sealed record CatalogServiceDto(
    Guid Id,
    string Name,
    decimal DefaultRate,
    string HsCode,
    byte LineType,
    int SortOrder,
    bool IsActive);