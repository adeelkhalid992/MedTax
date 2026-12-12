using MedTax.Application.Reference;
using MedTax.Domain.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedTax.API.Controllers;

[ApiController]
[Route("api/v1/reference")]
[Authorize(Roles = TenantRoles.AdminAndBillingClerk)]
public sealed class ReferenceController(GeoReferenceQueryHandler queries) : ControllerBase
{
    [HttpGet("provinces")]
    public IActionResult ListProvinces() => Ok(queries.ListProvinces());

    [HttpGet("provinces/{province}/districts")]
    public IActionResult ListDistricts(string province)
    {
        var rows = queries.ListDistricts(province);
        return rows is null ? NotFound() : Ok(rows);
    }
}