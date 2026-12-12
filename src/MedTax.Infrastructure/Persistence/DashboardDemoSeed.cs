using MedTax.Application.Abstractions.Persistence;
using MedTax.Application.Common;
using MedTax.Domain.Entities;

namespace MedTax.Infrastructure.Persistence;

/// <summary>Demo-tenant dashboard sample data (parity with 014_dashboard_sample_data.sql).</summary>
internal static class DashboardDemoSeed
{
    private static readonly Guid[] PatientIds =
    [
        Guid.Parse("44444444-4444-4444-4444-444444444401"),
        Guid.Parse("44444444-4444-4444-4444-444444444402"),
        Guid.Parse("44444444-4444-4444-4444-444444444403"),
        Guid.Parse("44444444-4444-4444-4444-444444444404"),
        Guid.Parse("44444444-4444-4444-4444-444444444405"),
        Guid.Parse("44444444-4444-4444-4444-444444444406"),
        Guid.Parse("44444444-4444-4444-4444-444444444407"),
    ];

    private static readonly string[] PatientNames =
    [
        "Ayesha Khan", "Hamza Ali", "Sana Malik", "Omar Sheikh", "Fatima Noor", "Bilal Ahmed", "Zara Iqbal",
    ];

    public static async Task ApplyAsync(
        Guid tenantId,
        InMemoryPatientRepository patients,
        InMemoryBillingRepository billings,
        InMemoryFiscalSubmissionRepository fiscal,
        InMemoryProvincialSubmissionRepository provincial,
        InMemoryOutboxRepository outbox,
        CancellationToken ct)
    {
        var today = BusinessCalendar.TodayInPakistan();
        for (var i = 0; i < PatientNames.Length; i++)
        {
            await patients.CreateAsync(
                new Patient
                {
                    Id = PatientIds[i],
                    TenantId = tenantId,
                    MrNumber = $"MR-{2400 + i}",
                    Name = PatientNames[i],
                    Province = "Punjab",
                    District = "Lahore",
                    CreatedAtUtc = DateTime.UtcNow,
                },
                ct);
        }

        await SeedShowcaseInvoice(
            tenantId, billings, fiscal, provincial, ct,
            Guid.Parse("55555555-5555-5555-5555-555555555544"), "INV-2044", today, InMemorySeed.OutletLahoreMain,
            PatientIds[0], 4500m, 0m, FiscalStatus.Posted, postedPra: true);
        await SeedShowcaseInvoice(
            tenantId, billings, fiscal, provincial, ct,
            Guid.Parse("55555555-5555-5555-5555-555555555543"), "INV-2043", today.AddDays(-1), InMemorySeed.OutletGulberg,
            PatientIds[1], 1500m, 225m, FiscalStatus.NotRequired, praPending: true);
        await SeedShowcaseInvoice(
            tenantId, billings, fiscal, provincial, ct,
            Guid.Parse("55555555-5555-5555-5555-555555555542"), "INV-2042", today.AddDays(-1), InMemorySeed.OutletLahoreMain,
            PatientIds[2], 920m, 0m, FiscalStatus.NotRequired, postedPra: false);
        await SeedShowcaseInvoice(
            tenantId, billings, fiscal, provincial, ct,
            Guid.Parse("55555555-5555-5555-5555-555555555541"), "INV-2041", today.AddDays(-2), InMemorySeed.OutletDha,
            PatientIds[3], 3200m, 480m, FiscalStatus.Failed, postedPra: true, fiscalError: "endpoint did not respond");
        await SeedShowcaseInvoice(
            tenantId, billings, fiscal, provincial, ct,
            Guid.Parse("55555555-5555-5555-5555-555555555540"), "INV-2040", today.AddDays(-2), InMemorySeed.OutletGulberg,
            PatientIds[4], 2100m, 315m, FiscalStatus.Posted, praPending: true);
        await SeedShowcaseInvoice(
            tenantId, billings, fiscal, provincial, ct,
            Guid.Parse("55555555-5555-5555-5555-555555555538"), "INV-2038", today.AddDays(-3), InMemorySeed.OutletDha,
            PatientIds[5], 1840m, 276m, FiscalStatus.Posted, praFailed: true, praError: "tax code rejected");
        await SeedShowcaseInvoice(
            tenantId, billings, fiscal, provincial, ct,
            Guid.Parse("55555555-5555-5555-5555-555555555536"), "INV-2036", today.AddDays(-4), InMemorySeed.OutletLahoreMain,
            PatientIds[6], 610m, 0m, FiscalStatus.NotRequired, postedPra: false);

        var todayTotals = new[] { 3800m, 4100m, 2950m, 5200m, 3100m, 2800m, 3600m, 2900m, 2400m, 3300m, 2700m, 2500m, 3800m, 5100m };
        for (var n = 0; n < todayTotals.Length; n++)
        {
            var amount = todayTotals[n];
            var tax = Math.Round(amount * 0.15m, 2);
            var sub = amount - tax;
            var bid = Guid.Parse($"66666666-6666-6666-6666-{(n + 1):D012}");
            await CreateBillingAsync(
                billings, ct,
                bid,
                tenantId,
                InMemorySeed.OutletLahoreMain,
                PatientIds[n % PatientIds.Length],
                $"INV-T{n + 1:00}",
                today,
                sub,
                tax,
                amount,
                FiscalStatus.Posted);
            await fiscal.AddAsync(tenantId, bid, "{}", null, true, "IRN-DEMO", null, null, ct);
            await provincial.AddAsync(tenantId, bid, "PRA", "{}", null, true, "PRA-OK", null, ct);
        }

        for (var d = 1; d <= 28; d++)
        {
            var invDate = today.AddDays(-d);
            var id = Guid.Parse($"77777777-7777-7777-7777-{d:D012}");
            var grand = 4200m + d * 37m;
            var tax = Math.Round(grand * 0.15m, 2);
            await CreateBillingAsync(
                billings, ct, id, tenantId, InMemorySeed.OutletGulberg, PatientIds[d % PatientIds.Length],
                $"INV-P{d:00}", invDate, grand - tax, tax, grand, FiscalStatus.Posted);
            await fiscal.AddAsync(tenantId, id, "{}", null, true, $"IRN-P{d}", null, null, ct);
            await provincial.AddAsync(tenantId, id, "PRA", "{}", null, true, $"PRA-P{d}", null, ct);
        }

        for (var i = 0; i < 3; i++)
        {
            await outbox.EnqueueAsync(tenantId, "FiscalPost", $"{{\"seed\":{i}}}", ct);
        }
    }

    private static async Task SeedShowcaseInvoice(
        Guid tenantId,
        InMemoryBillingRepository billings,
        InMemoryFiscalSubmissionRepository fiscal,
        InMemoryProvincialSubmissionRepository provincial,
        CancellationToken ct,
        Guid id,
        string invoiceNumber,
        DateOnly invoiceDate,
        Guid outletId,
        Guid patientId,
        decimal grandTotal,
        decimal taxAmount,
        FiscalStatus fiscalStatus,
        bool postedPra = false,
        bool praPending = false,
        bool praFailed = false,
        string? fiscalError = null,
        string? praError = null)
    {
        var subtotal = grandTotal - taxAmount;
        await CreateBillingAsync(
            billings, ct, id, tenantId, outletId, patientId, invoiceNumber, invoiceDate,
            subtotal, taxAmount, grandTotal, fiscalStatus);

        if (fiscalStatus == FiscalStatus.Posted)
            await fiscal.AddAsync(tenantId, id, "{}", "{}", true, "IRN-SHOW", null, invoiceNumber, ct);
        if (fiscalStatus == FiscalStatus.Failed)
            await fiscal.AddAsync(tenantId, id, "{}", "{}", false, null, fiscalError, invoiceNumber, ct);

        if (taxAmount > 0)
        {
            if (postedPra)
                await provincial.AddAsync(tenantId, id, "PRA", "{}", "{}", true, "PRA-SHOW", null, ct);
            else if (praFailed)
                await provincial.AddAsync(tenantId, id, "PRA", "{}", "{}", false, null, praError, ct);
            else if (!praPending)
            {
                /* not required handled by zero tax */
            }
        }
    }

    private static async Task CreateBillingAsync(
        InMemoryBillingRepository billings,
        CancellationToken ct,
        Guid id,
        Guid tenantId,
        Guid outletId,
        Guid patientId,
        string invoiceNumber,
        DateOnly invoiceDate,
        decimal subtotal,
        decimal taxAmount,
        decimal grandTotal,
        FiscalStatus fiscalStatus)
    {
        await billings.CreateAsync(
            new BillingInvoice
            {
                Id = id,
                TenantId = tenantId,
                OutletId = outletId,
                PatientId = patientId,
                InvoiceNumber = invoiceNumber,
                InvoiceDate = invoiceDate,
                Subtotal = subtotal,
                TaxAmount = taxAmount,
                GrandTotal = grandTotal,
                FiscalStatus = fiscalStatus,
                FbrIrn = fiscalStatus == FiscalStatus.Posted ? "IRN-DEMO" : null,
                Lines =
                [
                    new BillingLine
                    {
                        Id = Guid.NewGuid(),
                        Description = "Consultation",
                        Quantity = 1,
                        Rate = subtotal,
                        Amount = subtotal,
                        TaxRatePercent = taxAmount > 0 ? 15m : 0m,
                        TaxAmount = taxAmount,
                    },
                ],
            },
            ct);
    }
}