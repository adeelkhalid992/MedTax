using MedTax.Application.Abstractions.Persistence;

namespace MedTax.Application.Reports;

public sealed class ProvincialLogHandler(IProvincialSubmissionRepository submissions)
{
    public Task<IReadOnlyList<ProvincialSubmissionRow>> HandleAsync(
        Guid tenantId,
        DateOnly? from,
        DateOnly? to,
        CancellationToken ct) => submissions.ListAsync(tenantId, from, to, ct);
}