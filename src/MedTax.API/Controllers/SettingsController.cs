using MedTax.Application.Abstractions.Persistence;
using MedTax.Application.Settings;
using MedTax.Domain.Auth;
using MedTax.SharedKernel.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedTax.API.Controllers;

public sealed record SetFbrTokenRequest(string Token, DateOnly? ExpiresAt);

public sealed record SetFbrEnvironmentRequest(bool UseSandbox);

public sealed record FbrSettingsDto(
    bool UseSandbox,
    bool SandboxTokenReady,
    bool ProductionTokenReady,
    DateOnly? SandboxTokenExpiresAt,
    DateOnly? ProductionTokenExpiresAt,
    DateOnly? ActiveTokenExpiresAt,
    string? ActiveTokenAlert);

public sealed record FbrSandboxSettingsDto(bool UseSandbox, bool SandboxTokenReady);

[ApiController]
[Route("api/v1/settings")]
[Authorize(Roles = TenantRoles.Admin)]
public sealed class SettingsController(ITenantContext tenant, ITenantRepository tenants) : ControllerBase
{
    [HttpGet("fbr")]
    public async Task<IActionResult> GetFbrSettings(CancellationToken ct)
    {
        var record = await tenants.GetAsync(tenant.TenantId!.Value, ct);
        if (record is null)
            return NotFound("tenant_not_found");

        return Ok(ToDto(record));
    }

    [HttpGet("fbr-sandbox")]
    public async Task<IActionResult> GetFbrSandboxSettings(CancellationToken ct)
    {
        var record = await tenants.GetAsync(tenant.TenantId!.Value, ct);
        if (record is null)
            return NotFound("tenant_not_found");

        var dto = ToDto(record);
        return Ok(new FbrSandboxSettingsDto(dto.UseSandbox, dto.SandboxTokenReady));
    }

    [HttpPut("fbr-sandbox-token")]
    public async Task<IActionResult> SetFbrSandboxToken([FromBody] SetFbrTokenRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Token))
            return BadRequest("token_required");

        await tenants.UpsertFbrSandboxTokenAsync(tenant.TenantId!.Value, request.Token, request.ExpiresAt, ct);
        return NoContent();
    }

    [HttpPut("fbr-production-token")]
    public async Task<IActionResult> SetFbrProductionToken([FromBody] SetFbrTokenRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Token))
            return BadRequest("token_required");

        await tenants.UpsertFbrProductionTokenAsync(tenant.TenantId!.Value, request.Token, request.ExpiresAt, ct);
        return NoContent();
    }

    [HttpPut("fbr-environment")]
    public async Task<IActionResult> SetFbrEnvironment([FromBody] SetFbrEnvironmentRequest request, CancellationToken ct)
    {
        await tenants.UpdateUseSandboxAsync(tenant.TenantId!.Value, request.UseSandbox, ct);
        return NoContent();
    }

    private static FbrSettingsDto ToDto(TenantRecord record)
    {
        var asOf = MedTax.Application.Common.BusinessCalendar.TodayInPakistan();
        var activeReady = FbrTokenExpiry.ActiveTokenReady(record);
        var activeExpires = FbrTokenExpiry.ActiveExpiresAt(record);
        return new FbrSettingsDto(
            record.UseSandbox,
            !string.IsNullOrWhiteSpace(record.FbrBearerTokenSandbox),
            !string.IsNullOrWhiteSpace(record.FbrBearerTokenProduction),
            record.FbrSandboxTokenExpiresAt,
            record.FbrProductionTokenExpiresAt,
            activeExpires,
            FbrTokenExpiry.AlertCode(activeReady, activeExpires, asOf));
    }
}