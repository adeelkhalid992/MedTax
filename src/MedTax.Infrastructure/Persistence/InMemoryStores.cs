using System.Collections.Concurrent;
using MedTax.Application.Abstractions.Persistence;
using MedTax.Application.Abstractions.Security;
using MedTax.Application.Reports;
using MedTax.Domain.Entities;

namespace MedTax.Infrastructure.Persistence;

public sealed class InMemoryPatientRepository(ICnicProtector cnic) : IPatientRepository
{
    private readonly ConcurrentDictionary<Guid, StoredPatient> _patients = new();

    public Task<Patient?> GetByIdAsync(Guid tenantId, Guid id, CancellationToken ct)
    {
        if (!_patients.TryGetValue(id, out var stored) || stored.TenantId != tenantId)
            return Task.FromResult<Patient?>(null);
        return Task.FromResult<Patient?>(stored.ToPatient(cnic));
    }

    public Task<IReadOnlyDictionary<Guid, Patient>> GetByIdsAsync(
        Guid tenantId,
        IReadOnlyCollection<Guid> ids,
        CancellationToken ct)
    {
        if (ids.Count == 0)
            return Task.FromResult<IReadOnlyDictionary<Guid, Patient>>(new Dictionary<Guid, Patient>());

        var map = new Dictionary<Guid, Patient>();
        foreach (var id in ids.Distinct())
        {
            if (_patients.TryGetValue(id, out var stored) && stored.TenantId == tenantId)
                map[id] = stored.ToPatient(cnic);
        }

        return Task.FromResult<IReadOnlyDictionary<Guid, Patient>>(map);
    }

    public Task<IReadOnlyList<Patient>> SearchAsync(Guid tenantId, string? query, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(query))
            return Task.FromResult<IReadOnlyList<Patient>>([]);

        var q = query.Trim();
        var list = _patients.Values
            .Where(p => p.TenantId == tenantId)
            .Select(s => s.ToPatient(cnic))
            .Where(p => p.Name.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                        p.MrNumber.Contains(q, StringComparison.OrdinalIgnoreCase))
            .ToList();
        return Task.FromResult<IReadOnlyList<Patient>>(list);
    }

    public Task<IReadOnlyList<Patient>> ListRecentAsync(Guid tenantId, int limit, CancellationToken ct)
    {
        var take = Math.Clamp(limit, 1, 50);
        var list = _patients.Values
            .Where(p => p.TenantId == tenantId)
            .Select(s => s.ToPatient(cnic))
            .OrderByDescending(p => p.CreatedAtUtc)
            .Take(take)
            .ToList();
        return Task.FromResult<IReadOnlyList<Patient>>(list);
    }

    public Task<Patient> CreateAsync(Patient patient, CancellationToken ct)
    {
        _patients[patient.Id] = StoredPatient.From(patient, cnic);
        return Task.FromResult(patient);
    }

    /// <summary>Test hook: ciphertext must not equal plaintext digits.</summary>
    internal byte[]? GetStoredCnicCipher(Guid id) =>
        _patients.TryGetValue(id, out var s) ? s.CnicEncrypted : null;

    private sealed class StoredPatient
    {
        public Guid Id { get; init; }
        public Guid TenantId { get; init; }
        public string MrNumber { get; init; } = "";
        public string Name { get; init; } = "";
        public byte[]? CnicEncrypted { get; init; }
        public string? Phone { get; init; }
        public string Province { get; init; } = "";
        public string District { get; init; } = "";
        public string? Address { get; init; }
        public DateTime CreatedAtUtc { get; init; }

        public static StoredPatient From(Patient p, ICnicProtector protector) => new()
        {
            Id = p.Id,
            TenantId = p.TenantId,
            MrNumber = p.MrNumber,
            Name = p.Name,
            CnicEncrypted = protector.Protect(p.CnicDigits),
            Phone = p.Phone,
            Province = p.Province,
            District = p.District,
            Address = p.Address,
            CreatedAtUtc = p.CreatedAtUtc,
        };

        public Patient ToPatient(ICnicProtector protector) => new()
        {
            Id = Id,
            TenantId = TenantId,
            MrNumber = MrNumber,
            Name = Name,
            CnicDigits = protector.Unprotect(CnicEncrypted),
            Phone = Phone,
            Province = Province,
            District = District,
            Address = Address,
            CreatedAtUtc = CreatedAtUtc,
        };
    }
}

public sealed class InMemoryBillingRepository(IPatientRepository patients) : IBillingRepository
{
    private readonly ConcurrentDictionary<Guid, BillingInvoice> _billings = new();
    private readonly ConcurrentDictionary<Guid, byte[]> _rowVersions = new();

    private static byte[] NewRowVersion() => Guid.NewGuid().ToByteArray();

    public Task<BillingInvoice?> GetByIdAsync(Guid tenantId, Guid id, CancellationToken ct)
    {
        _billings.TryGetValue(id, out var b);
        return Task.FromResult(b is not null && b.TenantId == tenantId ? CloneBilling(b) : null);
    }

    public Task<BillingInvoice?> GetByInvoiceNumberAsync(Guid tenantId, string invoiceNumber, CancellationToken ct)
    {
        var match = _billings.Values.FirstOrDefault(b =>
            b.TenantId == tenantId &&
            b.InvoiceNumber.Equals(invoiceNumber, StringComparison.OrdinalIgnoreCase));
        return Task.FromResult(match);
    }

    public Task<BillingInvoice> CreateAsync(BillingInvoice billing, CancellationToken ct)
    {
        if (billing.RowVersion.Length == 0)
            billing.RowVersion = NewRowVersion();
        if (billing.UpdatedAtUtc == default)
            billing.UpdatedAtUtc = DateTime.UtcNow;
        _billings[billing.Id] = billing;
        _rowVersions[billing.Id] = billing.RowVersion;
        return Task.FromResult(CloneBilling(billing));
    }

    public Task UpdateDraftAsync(Guid tenantId, BillingInvoice billing, byte[] expectedRowVersion, CancellationToken ct)
    {
        if (!_billings.TryGetValue(billing.Id, out var existing) || existing.TenantId != tenantId)
            throw new InvalidOperationException("billing_not_found");
        if (existing.LifecycleStatus != InvoiceLifecycleStatus.Draft)
            throw new InvalidOperationException("billing_not_draft");
        if (!_rowVersions.TryGetValue(billing.Id, out var rv) || !rv.SequenceEqual(expectedRowVersion))
            throw new InvalidOperationException("draft_concurrency_conflict");

        billing.RowVersion = NewRowVersion();
        billing.UpdatedAtUtc = DateTime.UtcNow;
        _billings[billing.Id] = CloneBilling(billing);
        _rowVersions[billing.Id] = billing.RowVersion;
        return Task.CompletedTask;
    }

    public Task DeleteDraftAsync(Guid tenantId, Guid id, CancellationToken ct)
    {
        if (!_billings.TryGetValue(id, out var existing) || existing.TenantId != tenantId)
            throw new InvalidOperationException("billing_not_found");
        if (existing.LifecycleStatus != InvoiceLifecycleStatus.Draft)
            throw new InvalidOperationException("billing_not_draft");
        _billings.TryRemove(id, out _);
        _rowVersions.TryRemove(id, out _);
        return Task.CompletedTask;
    }

    public Task FinalizeDraftAsync(Guid tenantId, BillingInvoice billing, CancellationToken ct)
    {
        if (!_billings.TryGetValue(billing.Id, out var existing) || existing.TenantId != tenantId)
            throw new InvalidOperationException("billing_not_found");
        if (existing.LifecycleStatus != InvoiceLifecycleStatus.Draft)
            throw new InvalidOperationException("billing_not_draft");

        billing.RowVersion = NewRowVersion();
        billing.UpdatedAtUtc = DateTime.UtcNow;
        _billings[billing.Id] = CloneBilling(billing);
        _rowVersions[billing.Id] = billing.RowVersion;
        return Task.CompletedTask;
    }

    private static BillingInvoice CloneBilling(BillingInvoice source) =>
        new()
        {
            Id = source.Id,
            TenantId = source.TenantId,
            OutletId = source.OutletId,
            PatientId = source.PatientId,
            InvoiceNumber = source.InvoiceNumber,
            InvoiceDate = source.InvoiceDate,
            Subtotal = source.Subtotal,
            TaxAmount = source.TaxAmount,
            GrandTotal = source.GrandTotal,
            FiscalStatus = source.FiscalStatus,
            FbrIrn = source.FbrIrn,
            LifecycleStatus = source.LifecycleStatus,
            CreatedByUserId = source.CreatedByUserId,
            UpdatedByUserId = source.UpdatedByUserId,
            UpdatedAtUtc = source.UpdatedAtUtc,
            RowVersion = source.RowVersion.ToArray(),
            Lines = source.Lines.Select(l => new BillingLine
            {
                Id = l.Id,
                Description = l.Description,
                Quantity = l.Quantity,
                Rate = l.Rate,
                Amount = l.Amount,
                TaxRatePercent = l.TaxRatePercent,
                TaxAmount = l.TaxAmount,
                HsCode = l.HsCode,
                LineType = l.LineType,
            }).ToList(),
        };

    public Task UpdateFiscalAsync(Guid tenantId, Guid billingId, FiscalStatus status, string? irn, CancellationToken ct)
    {
        if (_billings.TryGetValue(billingId, out var b) && b.TenantId == tenantId)
        {
            b.FiscalStatus = status;
            b.FbrIrn = irn;
        }
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<BillingInvoice>> ListLedgerAsync(
        Guid tenantId,
        DateOnly? from,
        DateOnly? to,
        Guid? outletId,
        Guid? patientId,
        string? search,
        bool includeDrafts,
        CancellationToken ct)
    {
        var list = _billings.Values.Where(b => b.TenantId == tenantId);
        if (!includeDrafts)
            list = list.Where(b => b.LifecycleStatus == InvoiceLifecycleStatus.Finalized);
        if (outletId is Guid oid)
            list = list.Where(b => b.OutletId == oid);
        if (from.HasValue)
            list = list.Where(b => b.InvoiceDate is not null && b.InvoiceDate >= from.Value);
        if (to.HasValue)
            list = list.Where(b => b.InvoiceDate is not null && b.InvoiceDate <= to.Value);
        if (patientId is Guid pid)
            list = list.Where(b => b.PatientId == pid);

        var normalizedSearch = BillingLedgerSearch.Normalize(search);
        if (normalizedSearch is not null)
        {
            var headers = list.ToList();
            var patientMap = await patients.GetByIdsAsync(
                tenantId,
                headers.Select(b => b.PatientId).Distinct().ToList(),
                ct);
            list = headers.Where(b =>
            {
                patientMap.TryGetValue(b.PatientId, out var patient);
                return b.InvoiceNumber.Contains(normalizedSearch, StringComparison.OrdinalIgnoreCase)
                    || (patient?.Name.Contains(normalizedSearch, StringComparison.OrdinalIgnoreCase) ?? false)
                    || (patient?.MrNumber.Contains(normalizedSearch, StringComparison.OrdinalIgnoreCase) ?? false);
            });
        }

        return list
            .OrderByDescending(b => b.InvoiceDate ?? DateOnly.MinValue)
            .ThenByDescending(b => b.InvoiceNumber)
            .ToList();
    }

    public async Task<(IReadOnlyList<BillingInvoice> Items, int TotalCount)> ListLedgerPageAsync(
        Guid tenantId,
        DateOnly? from,
        DateOnly? to,
        Guid? outletId,
        Guid? patientId,
        string? search,
        bool includeDrafts,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        var all = await ListLedgerAsync(tenantId, from, to, outletId, patientId, search, includeDrafts, ct);
        var total = all.Count;
        var items = all.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        return (items, total);
    }

    public async Task<(IReadOnlyList<BillingDraftListRow> Items, int TotalCount)> ListDraftsPageAsync(
        Guid tenantId,
        Guid? outletId,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        var list = _billings.Values
            .Where(b => b.TenantId == tenantId && b.LifecycleStatus == InvoiceLifecycleStatus.Draft);
        if (outletId is Guid oid)
            list = list.Where(b => b.OutletId == oid);
        var ordered = list.OrderByDescending(b => b.UpdatedAtUtc).ToList();
        var total = ordered.Count;
        var pageItems = ordered.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        var patientMap = await patients.GetByIdsAsync(
            tenantId,
            pageItems.Select(b => b.PatientId).Distinct().ToList(),
            ct);
        var rows = pageItems.Select(b =>
        {
            patientMap.TryGetValue(b.PatientId, out var patient);
            return new BillingDraftListRow(
                b.Id,
                b.InvoiceNumber,
                b.PatientId,
                patient?.Name ?? "—",
                b.GrandTotal,
                b.UpdatedAtUtc,
                b.RowVersion.ToArray());
        }).ToList();
        return (rows, total);
    }

    public Task<IReadOnlyList<BillingInvoice>> ListByPatientIdAsync(
        Guid tenantId,
        Guid patientId,
        int limit,
        CancellationToken ct)
    {
        var list = _billings.Values
            .Where(b => b.TenantId == tenantId && b.PatientId == patientId
                && b.LifecycleStatus == InvoiceLifecycleStatus.Finalized)
            .OrderByDescending(b => b.InvoiceDate)
            .ThenByDescending(b => b.InvoiceNumber)
            .Take(limit)
            .ToList();
        return Task.FromResult<IReadOnlyList<BillingInvoice>>(list);
    }

    public async Task<IReadOnlyList<ServiceRevenueRow>> ListServiceRevenueAsync(
        Guid tenantId,
        DateOnly? from,
        DateOnly? to,
        Guid? outletId,
        CancellationToken ct)
    {
        var headers = await ListLedgerAsync(tenantId, from, to, outletId, null, null, includeDrafts: false, ct);
        var buckets = new Dictionary<string, (int Qty, HashSet<Guid> Invoices, decimal Sub, decimal Tax)>(StringComparer.OrdinalIgnoreCase);
        foreach (var billing in headers)
        {
            var full = await GetByIdAsync(tenantId, billing.Id, ct);
            if (full?.Lines is not { Count: > 0 } lines)
                continue;
            foreach (var line in lines)
            {
                var key = line.Description.Trim();
                if (!buckets.TryGetValue(key, out var bucket))
                    bucket = (0, [], 0m, 0m);
                bucket.Qty += line.Quantity;
                bucket.Invoices.Add(billing.Id);
                bucket.Sub += line.Amount;
                bucket.Tax += line.TaxAmount;
                buckets[key] = bucket;
            }
        }

        var rows = buckets
            .Select(kv => new ServiceRevenueRow(
                kv.Key,
                kv.Value.Qty,
                kv.Value.Invoices.Count,
                kv.Value.Sub,
                kv.Value.Tax,
                kv.Value.Sub + kv.Value.Tax))
            .OrderByDescending(r => r.GrandTotal)
            .ToList();
        return rows;
    }
}

public sealed class InMemoryCreditNoteRepository : ICreditNoteRepository
{
    private readonly ConcurrentDictionary<Guid, CreditNote> _notes = new();

    public Task<CreditNote?> GetByIdAsync(Guid tenantId, Guid id, CancellationToken ct)
    {
        _notes.TryGetValue(id, out var note);
        return Task.FromResult(note is not null && note.TenantId == tenantId ? note : null);
    }

    public Task<CreditNote?> GetByOriginalBillingIdAsync(Guid tenantId, Guid billingId, CancellationToken ct)
    {
        var note = _notes.Values
            .Where(n => n.TenantId == tenantId && n.OriginalBillingId == billingId)
            .OrderByDescending(n => n.CreditNoteDate)
            .ThenByDescending(n => n.CreditNoteNumber)
            .FirstOrDefault();
        return Task.FromResult<CreditNote?>(note);
    }

    public Task<IReadOnlyList<CreditNote>> ListByOriginalBillingIdAsync(Guid tenantId, Guid billingId, CancellationToken ct)
    {
        var list = _notes.Values
            .Where(n => n.TenantId == tenantId && n.OriginalBillingId == billingId)
            .OrderByDescending(n => n.CreditNoteDate)
            .ThenByDescending(n => n.CreditNoteNumber)
            .ToList();
        return Task.FromResult<IReadOnlyList<CreditNote>>(list);
    }

    public Task<CreditNote> CreateAsync(CreditNote creditNote, CancellationToken ct)
    {
        _notes[creditNote.Id] = creditNote;
        return Task.FromResult(creditNote);
    }

    public Task UpdateFiscalAsync(Guid tenantId, Guid creditNoteId, FiscalStatus status, string? irn, CancellationToken ct)
    {
        if (_notes.TryGetValue(creditNoteId, out var note) && note.TenantId == tenantId)
        {
            note.FiscalStatus = status;
            note.FbrIrn = irn;
        }
        return Task.CompletedTask;
    }
}

public sealed class InMemoryProvincialSubmissionRepository(
    InMemoryBillingRepository billings,
    InMemoryCreditNoteRepository creditNotes) : IProvincialSubmissionRepository
{
    private readonly List<(Guid Id, Guid TenantId, Guid BillingId, string Rail, DateTime At, bool Ok, string? Ref, string? Err)> _rows = [];

    public async Task AddAsync(Guid tenantId, Guid billingId, string rail, string request, string? response, bool success, string? referenceNo, string? error, CancellationToken ct)
    {
        _ = await ResolveDocumentLabelAsync(tenantId, billingId, ct);
        _rows.Add((Guid.NewGuid(), tenantId, billingId, rail, DateTime.UtcNow, success, referenceNo, error));
    }

    public async Task<IReadOnlyList<ProvincialSubmissionRow>> ListAsync(Guid tenantId, DateOnly? from, DateOnly? to, CancellationToken ct)
    {
        var list = new List<ProvincialSubmissionRow>();
        foreach (var r in _rows.Where(r => r.TenantId == tenantId && ReportDateFilter.InUtcDateRange(r.At, from, to)))
        {
            var label = await ResolveDocumentLabelAsync(tenantId, r.BillingId, ct);
            var retryId = await ResolveRetryBillingIdAsync(tenantId, r.BillingId, r.Rail, ct);
            list.Add(new ProvincialSubmissionRow(
                r.Id, r.BillingId, retryId, label, r.Rail, r.At, r.Ok, r.Ref, r.Err));
        }
        return list.OrderByDescending(r => r.SubmittedAtUtc).ToList();
    }

    public async Task<ProvincialSubmissionRow?> GetLatestForBillingAsync(Guid tenantId, Guid billingId, CancellationToken ct)
    {
        var match = _rows
            .Where(r => r.TenantId == tenantId && r.BillingId == billingId)
            .OrderByDescending(r => r.At)
            .FirstOrDefault();
        if (match == default)
            return null;

        var label = await ResolveDocumentLabelAsync(tenantId, billingId, ct);
        var retryId = await ResolveRetryBillingIdAsync(tenantId, billingId, match.Rail, ct);
        return new ProvincialSubmissionRow(
            match.Id, match.BillingId, retryId, label, match.Rail, match.At, match.Ok, match.Ref, match.Err);
    }

    private async Task<Guid> ResolveRetryBillingIdAsync(
        Guid tenantId,
        Guid documentId,
        string rail,
        CancellationToken ct)
    {
        if (rail.Equals("PRA-CREDIT", StringComparison.Ordinal))
        {
            var credit = await creditNotes.GetByIdAsync(tenantId, documentId, ct);
            if (credit is not null)
                return credit.OriginalBillingId;
        }

        return documentId;
    }

    private async Task<string> ResolveDocumentLabelAsync(Guid tenantId, Guid documentId, CancellationToken ct)
    {
        var billing = await billings.GetByIdAsync(tenantId, documentId, ct);
        if (billing is not null)
            return billing.InvoiceNumber;

        var credit = await creditNotes.GetByIdAsync(tenantId, documentId, ct);
        return credit?.CreditNoteNumber ?? "";
    }
}

public sealed class InMemoryFiscalSubmissionRepository(InMemoryBillingRepository billings) : IFiscalSubmissionRepository
{
    private readonly List<(Guid Id, Guid TenantId, Guid BillingId, string InvoiceNumber, DateTime At, bool Ok, string? Irn, string? Err)> _rows = [];

    public async Task AddAsync(
        Guid tenantId,
        Guid billingId,
        string request,
        string? response,
        bool success,
        string? irn,
        string? error,
        string? invoiceNumberOverride,
        CancellationToken ct)
    {
        var billing = await billings.GetByIdAsync(tenantId, billingId, ct);
        var number = invoiceNumberOverride ?? billing?.InvoiceNumber ?? "";
        _rows.Add((Guid.NewGuid(), tenantId, billingId, number, DateTime.UtcNow, success, irn, error));
    }

    public Task<IReadOnlyList<FiscalSubmissionRow>> ListAsync(Guid tenantId, DateOnly? from, DateOnly? to, CancellationToken ct)
    {
        var list = _rows
            .Where(r => r.TenantId == tenantId && ReportDateFilter.InUtcDateRange(r.At, from, to))
            .Select(r => new FiscalSubmissionRow(r.Id, r.BillingId, r.InvoiceNumber, r.At, r.Ok, r.Irn, r.Err))
            .ToList();
        return Task.FromResult<IReadOnlyList<FiscalSubmissionRow>>(list);
    }

    public Task<IReadOnlyDictionary<Guid, string>> GetLatestFailedErrorMessagesAsync(
        Guid tenantId,
        IReadOnlyCollection<Guid> billingIds,
        CancellationToken ct)
    {
        if (billingIds.Count == 0)
            return Task.FromResult<IReadOnlyDictionary<Guid, string>>(new Dictionary<Guid, string>());

        var idSet = billingIds.ToHashSet();
        var map = _rows
            .Where(r => r.TenantId == tenantId && !r.Ok && idSet.Contains(r.BillingId) && r.Err is not null)
            .GroupBy(r => r.BillingId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.At).First().Err!);
        return Task.FromResult<IReadOnlyDictionary<Guid, string>>(map);
    }
}

public sealed class InMemoryOutboxRepository : IOutboxRepository
{
    private readonly ConcurrentDictionary<Guid, (OutboxMessage Msg, int Status)> _messages = new();

    public Task EnqueueAsync(Guid tenantId, string messageType, string payload, CancellationToken ct)
    {
        var id = Guid.NewGuid();
        _messages[id] = (new OutboxMessage(id, tenantId, messageType, payload, 0), 0);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<OutboxMessage>> ClaimPendingAsync(int batchSize, CancellationToken ct)
    {
        var pending = _messages.Values
            .Where(x => x.Status == 0)
            .Take(batchSize)
            .Select(x => x.Msg)
            .ToList();
        return Task.FromResult<IReadOnlyList<OutboxMessage>>(pending);
    }

    public Task MarkCompletedAsync(Guid id, CancellationToken ct)
    {
        if (_messages.TryGetValue(id, out var m))
            _messages[id] = (m.Msg, 2);
        return Task.CompletedTask;
    }

    public Task MarkFailedAsync(Guid id, string error, CancellationToken ct)
    {
        if (_messages.TryGetValue(id, out var m))
            _messages[id] = (m.Msg with { Attempts = m.Msg.Attempts + 1 }, 0);
        return Task.CompletedTask;
    }

    public Task<int> CountPendingAsync(Guid tenantId, CancellationToken ct) =>
        Task.FromResult(_messages.Values.Count(x => x.Status == 0 && x.Msg.TenantId == tenantId));
}

public sealed class InMemoryTenantRepository(ISecretProtector secrets) : ITenantRepository
{
    private static readonly Guid DemoTenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private byte[]? _encryptedSandboxToken;
    private byte[]? _encryptedProductionToken;
    private DateOnly? _sandboxExpiresAt;
    private DateOnly? _productionExpiresAt;
    private bool _useSandbox = true;

    public Task<Guid?> ResolveIdBySlugAsync(string slug, CancellationToken ct) =>
        Task.FromResult(
            slug.Equals("demo-medical", StringComparison.OrdinalIgnoreCase)
                ? (Guid?)DemoTenantId
                : null);

    public Task<TenantRecord?> GetAsync(Guid tenantId, CancellationToken ct)
    {
        if (tenantId != DemoTenantId)
            return Task.FromResult<TenantRecord?>(null);

        var sandbox = _encryptedSandboxToken is null
            ? Environment.GetEnvironmentVariable("FBR_SANDBOX_TOKEN")
            : SecretBlob.ReadToken(_encryptedSandboxToken, secrets);
        var production = _encryptedProductionToken is null
            ? null
            : SecretBlob.ReadToken(_encryptedProductionToken, secrets);

        return Task.FromResult<TenantRecord?>(new TenantRecord(
            DemoTenantId,
            "Demo Medical",
            "1234567",
            "Punjab",
            "Lahore",
            sandbox,
            production,
            _sandboxExpiresAt,
            _productionExpiresAt,
            _useSandbox));
    }

    public Task UpsertFbrSandboxTokenAsync(Guid tenantId, string bearerToken, DateOnly? expiresAt, CancellationToken ct)
    {
        if (tenantId != DemoTenantId)
            throw new InvalidOperationException("tenant_not_found");
        _encryptedSandboxToken = SecretBlob.WriteToken(bearerToken, secrets);
        _sandboxExpiresAt = expiresAt;
        return Task.CompletedTask;
    }

    public Task UpsertFbrProductionTokenAsync(Guid tenantId, string bearerToken, DateOnly? expiresAt, CancellationToken ct)
    {
        if (tenantId != DemoTenantId)
            throw new InvalidOperationException("tenant_not_found");
        _encryptedProductionToken = SecretBlob.WriteToken(bearerToken, secrets);
        _productionExpiresAt = expiresAt;
        return Task.CompletedTask;
    }

    public Task UpdateUseSandboxAsync(Guid tenantId, bool useSandbox, CancellationToken ct)
    {
        if (tenantId != DemoTenantId)
            throw new InvalidOperationException("tenant_not_found");
        _useSandbox = useSandbox;
        return Task.CompletedTask;
    }

    internal byte[]? GetEncryptedSandboxToken() => _encryptedSandboxToken;

    internal byte[]? GetEncryptedProductionToken() => _encryptedProductionToken;
}

public sealed class InMemoryUserRepository : IUserRepository
{
    private static readonly Guid AdminUserId = Guid.Parse("33333333-3333-3333-3333-333333333333");

    private readonly ConcurrentDictionary<Guid, StoredTenantUser> _users = new()
    {
        [AdminUserId] = new StoredTenantUser(
            new TenantUserAccount(
                AdminUserId,
                InMemorySeed.DemoTenantId,
                InMemorySeed.DemoOutletId,
                "admin",
                "Admin",
                true),
            DevCredentialHashes.Admin),
    };

    public Task<TenantUser?> FindAsync(Guid tenantId, string username, CancellationToken ct)
    {
        var user = _users.Values.FirstOrDefault(u =>
            u.Account.TenantId == tenantId
            && u.Account.IsActive
            && u.Account.Username.Equals(username, StringComparison.OrdinalIgnoreCase));
        return Task.FromResult(user is null ? null : ToCredential(user));
    }

    public Task<TenantUser?> GetByIdAsync(Guid tenantId, Guid userId, CancellationToken ct)
    {
        if (!_users.TryGetValue(userId, out var user)
            || user.Account.TenantId != tenantId
            || !user.Account.IsActive)
            return Task.FromResult<TenantUser?>(null);
        return Task.FromResult<TenantUser?>(ToCredential(user));
    }

    public Task<TenantUserAccount?> GetAccountAsync(Guid tenantId, Guid userId, CancellationToken ct)
    {
        if (!_users.TryGetValue(userId, out var user) || user.Account.TenantId != tenantId)
            return Task.FromResult<TenantUserAccount?>(null);
        return Task.FromResult<TenantUserAccount?>(user.Account);
    }

    public Task<TenantUser?> FindByUsernameAnyStateAsync(Guid tenantId, string username, CancellationToken ct)
    {
        var user = _users.Values.FirstOrDefault(u =>
            u.Account.TenantId == tenantId
            && u.Account.Username.Equals(username, StringComparison.OrdinalIgnoreCase));
        return Task.FromResult(user is null ? null : ToCredential(user));
    }

    public Task<IReadOnlyList<TenantUserAccount>> ListAccountsAsync(
        Guid tenantId,
        bool includeInactive,
        CancellationToken ct)
    {
        var list = _users.Values
            .Where(u => u.Account.TenantId == tenantId && (includeInactive || u.Account.IsActive))
            .Select(u => u.Account)
            .ToList();
        return Task.FromResult<IReadOnlyList<TenantUserAccount>>(list);
    }

    public Task CreateAsync(TenantUserAccount account, string passwordHash, CancellationToken ct)
    {
        _users[account.Id] = new StoredTenantUser(account, passwordHash);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Guid tenantId, TenantUserAccount account, CancellationToken ct)
    {
        if (!_users.TryGetValue(account.Id, out var existing) || existing.Account.TenantId != tenantId)
            throw new InvalidOperationException("user_not_found");
        _users[account.Id] = existing with { Account = account };
        return Task.CompletedTask;
    }

    public Task UpdatePasswordHashAsync(Guid tenantId, Guid userId, string passwordHash, CancellationToken ct)
    {
        if (!_users.TryGetValue(userId, out var user)
            || user.Account.TenantId != tenantId
            || !user.Account.IsActive)
            throw new InvalidOperationException("user_not_found");
        _users[userId] = user with { PasswordHash = passwordHash };
        return Task.CompletedTask;
    }

    private static TenantUser ToCredential(StoredTenantUser stored) => new(
        stored.Account.Id,
        stored.Account.TenantId,
        stored.Account.DefaultOutletId,
        stored.Account.Username,
        stored.PasswordHash,
        stored.Account.Role,
        stored.Account.IsActive);

    private sealed record StoredTenantUser(TenantUserAccount Account, string PasswordHash);
}

public sealed class InMemoryCatalogRepository : ICatalogRepository
{
    private readonly List<CatalogService> _services = [.. CatalogSeed.DemoServices()];

    private static bool ForTenant(Guid tenantId) => tenantId == InMemorySeed.DemoTenantId;

    public Task<IReadOnlyList<CatalogService>> ListActiveAsync(Guid tenantId, CancellationToken ct)
    {
        if (!ForTenant(tenantId))
            return Task.FromResult<IReadOnlyList<CatalogService>>([]);

        var list = _services.Where(s => s.IsActive).OrderBy(s => s.SortOrder).ToList();
        return Task.FromResult<IReadOnlyList<CatalogService>>(list);
    }

    public Task<IReadOnlyList<CatalogService>> ListAllAsync(Guid tenantId, CancellationToken ct)
    {
        if (!ForTenant(tenantId))
            return Task.FromResult<IReadOnlyList<CatalogService>>([]);

        return Task.FromResult<IReadOnlyList<CatalogService>>(_services.OrderBy(s => s.SortOrder).ToList());
    }

    public Task<CatalogService?> GetByIdAsync(Guid tenantId, Guid id, CancellationToken ct)
    {
        if (!ForTenant(tenantId))
            return Task.FromResult<CatalogService?>(null);
        return Task.FromResult(_services.FirstOrDefault(s => s.Id == id));
    }

    public Task<CatalogService> CreateAsync(CatalogService service, CancellationToken ct)
    {
        if (!ForTenant(service.TenantId))
            throw new InvalidOperationException("tenant_not_found");
        if (_services.Any(s => s.TenantId == service.TenantId && s.Name.Equals(service.Name, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("catalog_duplicate_name");
        _services.Add(service);
        return Task.FromResult(service);
    }

    public Task UpdateAsync(CatalogService service, CancellationToken ct)
    {
        if (!ForTenant(service.TenantId))
            throw new InvalidOperationException("tenant_not_found");
        var index = _services.FindIndex(s => s.Id == service.Id);
        if (index < 0)
            throw new InvalidOperationException("catalog_service_not_found");
        if (_services.Any(s => s.Id != service.Id && s.Name.Equals(service.Name, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("catalog_duplicate_name");
        _services[index] = service;
        return Task.CompletedTask;
    }
}

public sealed class InMemoryOutletRepository : IOutletRepository
{
    private readonly List<TenantOutlet> _outlets =
    [
        new(InMemorySeed.DemoOutletId, "OPD", true),
        new(InMemorySeed.DemoEmergencyOutletId, "Emergency", true),
        new(InMemorySeed.OutletLahoreMain, "Lahore Main", true),
        new(InMemorySeed.OutletGulberg, "Gulberg", true),
        new(InMemorySeed.OutletDha, "DHA", true),
    ];

    private IReadOnlyList<TenantOutlet> ForTenant(Guid tenantId) =>
        tenantId == InMemorySeed.DemoTenantId ? _outlets : [];

    public Task<TenantOutlet?> GetAsync(Guid tenantId, Guid outletId, CancellationToken ct)
    {
        var outlet = ForTenant(tenantId).FirstOrDefault(o => o.Id == outletId && o.IsActive);
        return Task.FromResult(outlet);
    }

    public Task<TenantOutlet?> GetByIdAsync(Guid tenantId, Guid outletId, CancellationToken ct)
    {
        var outlet = ForTenant(tenantId).FirstOrDefault(o => o.Id == outletId);
        return Task.FromResult(outlet);
    }

    public Task<TenantOutlet?> FindByNameAsync(Guid tenantId, string name, CancellationToken ct)
    {
        var outlet = ForTenant(tenantId)
            .FirstOrDefault(o => o.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        return Task.FromResult(outlet);
    }

    public Task<IReadOnlyList<TenantOutlet>> ListActiveAsync(Guid tenantId, CancellationToken ct) =>
        ListAsync(tenantId, includeInactive: false, ct);

    public Task<IReadOnlyList<TenantOutlet>> ListAsync(Guid tenantId, bool includeInactive, CancellationToken ct)
    {
        var list = ForTenant(tenantId);
        if (!includeInactive)
            list = list.Where(o => o.IsActive).ToList();
        return Task.FromResult<IReadOnlyList<TenantOutlet>>(list.OrderBy(o => o.Name).ToList());
    }

    public Task CreateAsync(Guid tenantId, TenantOutlet outlet, CancellationToken ct)
    {
        if (tenantId != InMemorySeed.DemoTenantId)
            throw new InvalidOperationException("tenant_not_found");
        _outlets.Add(outlet);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Guid tenantId, TenantOutlet outlet, CancellationToken ct)
    {
        if (tenantId != InMemorySeed.DemoTenantId)
            throw new InvalidOperationException("tenant_not_found");
        var index = _outlets.FindIndex(o => o.Id == outlet.Id);
        if (index < 0)
            throw new InvalidOperationException("outlet_not_found");
        _outlets[index] = outlet;
        return Task.CompletedTask;
    }
}
