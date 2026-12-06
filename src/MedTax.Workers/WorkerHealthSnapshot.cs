namespace MedTax.Workers;

public static class WorkerHealthSnapshot
{
    private static DateTime? _lastDispatchUtc;

    public static void RecordDispatch() => _lastDispatchUtc = DateTime.UtcNow;

    public static WorkerHealthStatus Current()
    {
        var last = _lastDispatchUtc;
        var stale = last is { } t && DateTime.UtcNow - t > TimeSpan.FromSeconds(30);
        return new WorkerHealthStatus(
            stale ? "degraded" : "healthy",
            "outbox",
            last,
            stale ? "outbox_loop_stale" : null);
    }
}

public sealed record WorkerHealthStatus(
    string Status,
    string Role,
    DateTime? LastDispatchUtc,
    string? Reason);