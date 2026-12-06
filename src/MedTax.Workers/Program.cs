using MedTax.Application;
using MedTax.Infrastructure;
using MedTax.Infrastructure.Observability;
using MedTax.Workers;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddMedTaxApplication();
builder.Services.AddMedTaxInfrastructure(builder.Configuration);
builder.Services.AddMedTaxOpenTelemetry(builder.Configuration, "MedTax.Workers");
builder.Services.AddHostedService<OutboxDispatcherWorker>();

var app = builder.Build();
app.MapGet("/health", () =>
{
    var snapshot = WorkerHealthSnapshot.Current();
    return snapshot.Status == "healthy"
        ? Results.Ok(snapshot)
        : Results.Json(snapshot, statusCode: StatusCodes.Status503ServiceUnavailable);
}).AllowAnonymous();

app.Run();