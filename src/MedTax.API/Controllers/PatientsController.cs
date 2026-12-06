using MedTax.Application.Abstractions.Persistence;
using MedTax.Application.Patients;
using MedTax.Domain.Auth;
using MedTax.SharedKernel.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedTax.API.Controllers;

[ApiController]
[Route("api/v1/patients")]
[Authorize(Roles = TenantRoles.AdminAndBillingClerk)]
public sealed class PatientsController(RegisterPatientHandler handler, ITenantContext tenant) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Register([FromBody] RegisterPatientCommand command, CancellationToken ct)
    {
        var patient = await handler.HandleAsync(command, ct);
        return Ok(new PatientDto(patient.Id, patient.MrNumber, patient.Name, patient.Province));
    }

    [HttpGet]
    public async Task<IActionResult> Search([FromQuery] string? q, [FromServices] IPatientRepository repo, CancellationToken ct)
    {
        var list = await repo.SearchAsync(tenant.TenantId!.Value, q, ct);
        return Ok(list.Select(p => new PatientDto(p.Id, p.MrNumber, p.Name, p.Province)));
    }

    [HttpGet("recent")]
    public async Task<IActionResult> Recent(
        [FromQuery] int limit,
        [FromServices] IPatientRepository repo,
        CancellationToken ct)
    {
        var take = limit <= 0 ? 20 : limit;
        var list = await repo.ListRecentAsync(tenant.TenantId!.Value, take, ct);
        return Ok(list.Select(p => new PatientDto(p.Id, p.MrNumber, p.Name, p.Province)));
    }

    [HttpGet("{id:guid}/billings")]
    public async Task<IActionResult> ListBillings(
        Guid id,
        [FromQuery] int limit,
        [FromServices] ListPatientBillingsHandler listBillings,
        CancellationToken ct)
    {
        try
        {
            var rows = await listBillings.HandleAsync(id, limit, ct);
            return rows is null ? NotFound() : Ok(rows);
        }
        catch (InvalidOperationException ex) when (ex.Message is "tenant_required")
        {
            return Unauthorized(ex.Message);
        }
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, [FromServices] IPatientRepository repo, CancellationToken ct)
    {
        var patient = await repo.GetByIdAsync(tenant.TenantId!.Value, id, ct);
        return patient is null
            ? NotFound()
            : Ok(new PatientDto(patient.Id, patient.MrNumber, patient.Name, patient.Province));
    }
}

public sealed record PatientDto(Guid Id, string MrNumber, string Name, string Province);