using MedTax.Workers;

namespace MedTax.UnitTests;

public sealed class WorkerHealthSnapshotTests
{
    [Fact]
    public void Fresh_dispatch_reports_healthy()
    {
        WorkerHealthSnapshot.RecordDispatch();
        var status = WorkerHealthSnapshot.Current();
        Assert.Equal("healthy", status.Status);
        Assert.Null(status.Reason);
    }
}