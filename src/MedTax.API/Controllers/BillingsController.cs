using MedTax.Application.Abstractions.Persistence;
using MedTax.Application.Billing;
using MedTax.Application.Fiscal;
using MedTax.Domain.Auth;
using MedTax.SharedKernel.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedTax.API.Controllers;

[ApiController]
[Route("api/v1/billings")]
[Authorize(Roles = TenantRoles.AdminAndBillingClerk)]
public sealed class BillingsController(
    CreateBillingHandler create,
    CreateCreditNoteHandler createCredit,
    GetBillingDetailHandler getDetail,
    ITenantContext tenant) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateBillingCommand command, CancellationToken ct)
    {
        try
        {
            var billing = await create.HandleAsync(command, ct);
            return Ok(billing);
        }
        catch (InvalidOperationException ex) when (ex.Message is "outlet_not_found" or "patient_not_found")
        {
            return NotFound(ex.Message);
        }
    }

    [HttpGet("by-invoice/{invoiceNumber}")]
    public async Task<IActionResult> GetByInvoiceNumber(
        string invoiceNumber,
        [FromServices] IBillingRepository billings,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(invoiceNumber))
            return BadRequest("invoice_number_required");

        var tenantId = tenant.TenantId!.Value;
        var header = await billings.GetByInvoiceNumberAsync(tenantId, invoiceNumber.Trim(), ct);
        if (header is null)
            return NotFound();

        var billing = await getDetail.HandleAsync(tenantId, header.Id, ct);
        return billing is null ? NotFound() : Ok(billing);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        var billing = await getDetail.HandleAsync(tenant.TenantId!.Value, id, ct);
        return billing is null ? NotFound() : Ok(billing);
    }

    [HttpPost("{id:guid}/credit-note")]
    public async Task<IActionResult> CreateCreditNote(Guid id, [FromBody] CreateCreditNoteRequest request, CancellationToken ct)
    {
        try
        {
            var lineSelections = request.Lines?
                .Select(l => new CreditNoteLineSelection(l.BillingLineId, l.Quantity))
                .ToList();
            var credit = await createCredit.HandleAsync(new CreateCreditNoteCommand(id, request.Reason, lineSelections), ct);
            return Ok(credit);
        }
        catch (InvalidOperationException ex) when (ex.Message is "auth_required")
        {
            return Unauthorized(ex.Message);
        }
        catch (InvalidOperationException ex) when (ex.Message is "billing_not_found")
        {
            return NotFound(ex.Message);
        }
        catch (InvalidOperationException ex) when (ex.Message is "credit_nothing_remaining")
        {
            return Conflict(ex.Message);
        }
        catch (InvalidOperationException ex) when (ex.Message is "credit_reason_required" or "credit_reason_too_long"
            or "credit_lines_required" or "credit_line_not_found" or "credit_line_quantity_invalid" or "credit_line_duplicate")
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpPost("{id:guid}/credit-note/retry-fbr")]
    public async Task<IActionResult> RetryCreditFbr(
        Guid id,
        [FromServices] RetryFiscalCreditPostHandler retry,
        CancellationToken ct)
    {
        try
        {
            await retry.HandleAsync(id, ct);
            return Accepted();
        }
        catch (InvalidOperationException ex) when (ex.Message is "billing_not_found" or "credit_note_not_found")
        {
            return NotFound(ex.Message);
        }
        catch (InvalidOperationException ex) when (ex.Message is "fiscal_already_posted" or "fiscal_not_applicable" or "fiscal_not_retryable")
        {
            return Conflict(ex.Message);
        }
    }

    [HttpPost("{id:guid}/retry-fbr")]
    public async Task<IActionResult> RetryFbr(Guid id, [FromServices] RetryFiscalPostHandler retry, CancellationToken ct)
    {
        try
        {
            await retry.HandleAsync(id, ct);
            return Accepted();
        }
        catch (InvalidOperationException ex) when (ex.Message == "billing_not_found")
        {
            return NotFound(ex.Message);
        }
        catch (InvalidOperationException ex) when (ex.Message is "fiscal_already_posted" or "fiscal_not_applicable" or "fiscal_not_retryable")
        {
            return Conflict(ex.Message);
        }
    }

    [HttpPost("{id:guid}/credit-note/retry-pra")]
    public async Task<IActionResult> RetryCreditPra(
        Guid id,
        [FromServices] RetryProvincialCreditPostHandler retry,
        CancellationToken ct)
    {
        try
        {
            await retry.HandleAsync(id, ct);
            return Accepted();
        }
        catch (InvalidOperationException ex) when (ex.Message is "billing_not_found" or "credit_note_not_found")
        {
            return NotFound(ex.Message);
        }
        catch (InvalidOperationException ex) when (ex.Message is "provincial_already_posted" or "provincial_not_applicable" or "provincial_not_retryable")
        {
            return Conflict(ex.Message);
        }
    }

    [HttpPost("{id:guid}/retry-pra")]
    public async Task<IActionResult> RetryPra(Guid id, [FromServices] RetryProvincialPostHandler retry, CancellationToken ct)
    {
        try
        {
            await retry.HandleAsync(id, ct);
            return Accepted();
        }
        catch (InvalidOperationException ex) when (ex.Message == "billing_not_found")
        {
            return NotFound(ex.Message);
        }
        catch (InvalidOperationException ex) when (ex.Message is "provincial_already_posted" or "provincial_not_applicable" or "provincial_not_retryable")
        {
            return Conflict(ex.Message);
        }
    }
}

public sealed record CreditNoteLineRequest(Guid BillingLineId, int Quantity);

public sealed record CreateCreditNoteRequest(string Reason, IReadOnlyList<CreditNoteLineRequest>? Lines);