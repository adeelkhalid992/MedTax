using System.Text;
using MedTax.Application.Reports;
using MedTax.Domain.Auth;
using MedTax.SharedKernel.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedTax.API.Controllers;

[ApiController]
[Route("api/v1/reports")]
[Authorize(Roles = TenantRoles.AdminAndBillingClerk)]
public sealed class ReportsController(ITenantContext tenant) : ControllerBase
{
    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard(
        [FromServices] DashboardHandler handler,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery] Guid? outletId,
        CancellationToken ct)
    {
        try
        {
            var summary = await handler.HandleAsync(tenant.TenantId!.Value, from, to, outletId, ct);
            return Ok(summary);
        }
        catch (InvalidOperationException ex) when (ex.Message is "report_date_range_invalid")
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpGet("billing-ledger")]
    public async Task<IActionResult> BillingLedger(
        [FromServices] BillingLedgerHandler handler,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery] Guid? outletId,
        [FromQuery] Guid? patientId,
        [FromQuery] string? search,
        [FromQuery] bool includeDrafts = false,
        CancellationToken ct = default)
    {
        var rows = await handler.HandleAsync(tenant.TenantId!.Value, from, to, outletId, patientId, search, includeDrafts, ct);
        return Ok(rows);
    }

    [HttpGet("billing-ledger/page")]
    public async Task<IActionResult> BillingLedgerPage(
        [FromServices] BillingLedgerHandler handler,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery] Guid? outletId,
        [FromQuery] Guid? patientId,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] bool includeDrafts = false,
        CancellationToken ct = default)
    {
        var result = await handler.HandlePageAsync(
            tenant.TenantId!.Value,
            from,
            to,
            outletId,
            patientId,
            search,
            includeDrafts,
            page,
            pageSize,
            ct);
        return Ok(result);
    }

    [HttpGet("service-revenue")]
    public async Task<IActionResult> ServiceRevenue(
        [FromServices] ServiceRevenueHandler handler,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery] Guid? outletId,
        CancellationToken ct)
    {
        var rows = await handler.HandleAsync(tenant.TenantId!.Value, from, to, outletId, ct);
        return Ok(rows);
    }

    [HttpGet("service-revenue/export")]
    public async Task<IActionResult> ExportServiceRevenue(
        [FromServices] ServiceRevenueHandler handler,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery] Guid? outletId,
        CancellationToken ct)
    {
        var rows = await handler.HandleAsync(tenant.TenantId!.Value, from, to, outletId, ct);
        var csv = ServiceRevenueCsv.Format(rows);
        var fileName = $"service-revenue-{MedTax.Application.Common.BusinessCalendar.TodayInPakistan():yyyy-MM-dd}.csv";
        return File(Encoding.UTF8.GetBytes(csv), "text/csv", fileName);
    }

    [HttpGet("billing-ledger/export")]
    public async Task<IActionResult> ExportBillingLedger(
        [FromServices] BillingLedgerHandler handler,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery] Guid? outletId,
        [FromQuery] Guid? patientId,
        [FromQuery] string? search,
        CancellationToken ct)
    {
        var rows = await handler.HandleAsync(tenant.TenantId!.Value, from, to, outletId, patientId, search, includeDrafts: false, ct);
        var csv = BillingLedgerCsv.Format(rows);
        var fileName = $"billing-ledger-{MedTax.Application.Common.BusinessCalendar.TodayInPakistan():yyyy-MM-dd}.csv";
        return File(Encoding.UTF8.GetBytes(csv), "text/csv", fileName);
    }

    [HttpGet("fiscal-log")]
    public async Task<IActionResult> FiscalLog(
        [FromServices] FiscalLogHandler handler,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        CancellationToken ct)
    {
        var rows = await handler.HandleAsync(tenant.TenantId!.Value, from, to, ct);
        return Ok(rows);
    }

    [HttpGet("fiscal-log/export")]
    public async Task<IActionResult> ExportFiscalLog(
        [FromServices] FiscalLogHandler handler,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        CancellationToken ct)
    {
        var rows = await handler.HandleAsync(tenant.TenantId!.Value, from, to, ct);
        var csv = SubmissionLogsCsv.FormatFiscal(rows);
        var fileName = $"fbr-submission-log-{MedTax.Application.Common.BusinessCalendar.TodayInPakistan():yyyy-MM-dd}.csv";
        return File(Encoding.UTF8.GetBytes(csv), "text/csv", fileName);
    }

    [HttpGet("provincial-log")]
    public async Task<IActionResult> ProvincialLog(
        [FromServices] ProvincialLogHandler handler,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        CancellationToken ct)
    {
        var rows = await handler.HandleAsync(tenant.TenantId!.Value, from, to, ct);
        return Ok(rows);
    }

    [HttpGet("provincial-log/export")]
    public async Task<IActionResult> ExportProvincialLog(
        [FromServices] ProvincialLogHandler handler,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        CancellationToken ct)
    {
        var rows = await handler.HandleAsync(tenant.TenantId!.Value, from, to, ct);
        var csv = SubmissionLogsCsv.FormatProvincial(rows);
        var fileName = $"pra-submission-log-{MedTax.Application.Common.BusinessCalendar.TodayInPakistan():yyyy-MM-dd}.csv";
        return File(Encoding.UTF8.GetBytes(csv), "text/csv", fileName);
    }
}