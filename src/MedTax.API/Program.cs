using System.Text;
using FluentValidation;
using MedTax.API.Auth;
using MedTax.API.Logging;
using MedTax.API.Middleware;
using MedTax.Application;
using MedTax.Application.Ops;
using MedTax.Application.Abstractions.Security;
using MedTax.Infrastructure;
using MedTax.Infrastructure.Observability;
using MedTax.Infrastructure.Persistence;
using MedTax.SharedKernel.Abstractions;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, cfg) =>
{
    cfg.ReadFrom.Configuration(ctx.Configuration)
        .Enrich.FromLogContext()
        .Destructure.With<PhiDestructuringPolicy>();
    var seq = ctx.Configuration["SEQ_SERVER_URL"];
    if (!string.IsNullOrWhiteSpace(seq))
        cfg.WriteTo.Seq(seq);
});

builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.Section));
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        var jwt = builder.Configuration.GetSection(JwtOptions.Section).Get<JwtOptions>() ?? new JwtOptions();
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddFixedWindowLimiter("login", limiter =>
    {
        limiter.Window = TimeSpan.FromMinutes(1);
        limiter.PermitLimit = 20;
        limiter.QueueLimit = 0;
    });
});

builder.Services.AddSingleton<IPasswordVerifier, Pbkdf2PasswordVerifier>();
builder.Services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
builder.Services.AddSingleton<ILoginTokenFactory, JwtLoginTokenFactory>();
builder.Services.AddSingleton<TenantContext>();
builder.Services.AddSingleton<ITenantContext>(sp => sp.GetRequiredService<TenantContext>());
builder.Services.AddControllers();
builder.Services.AddMedTaxApplication();
builder.Services.AddMedTaxInfrastructure(builder.Configuration);
builder.Services.AddMedTaxOpenTelemetry(builder.Configuration, "MedTax.API");
builder.Services.AddHttpClient(nameof(WorkerHealthHandler), client => client.Timeout = TimeSpan.FromSeconds(5));
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.WithOrigins(builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? ["http://localhost:5173"])
        .AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

var sqlConnection = app.Configuration.GetConnectionString("Default");
if (!string.IsNullOrWhiteSpace(sqlConnection))
{
    var migrationOptions = app.Configuration.GetSection(DatabaseMigrationOptions.Section).Get<DatabaseMigrationOptions>()
        ?? new DatabaseMigrationOptions();
    var migrationLogger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("SqlDatabaseMigrator");
    var migrationsDir = Path.Combine(AppContext.BaseDirectory, "database", "migrations");
    await SqlDatabaseMigrator.ApplyPendingAsync(sqlConnection, migrationsDir, migrationOptions, migrationLogger);
}

ProductionConfigurationGuard.EnsureProductionReady(app.Environment, app.Configuration);
app.Use(async (context, next) =>
{
    try
    {
        await next(context);
    }
    catch (ValidationException ex)
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        await context.Response.WriteAsJsonAsync(new
        {
            title = "Validation failed",
            errors = ex.Errors.Select(e => new { e.PropertyName, e.ErrorMessage }),
        });
    }
});
app.UseSerilogRequestLogging();
app.UseCors();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<TenantMiddleware>();
app.MapControllers().RequireAuthorization();
app.MapGet("/health", () => Results.Ok(new { status = "healthy" })).AllowAnonymous();
app.MapGet("/health/live", () => Results.Ok(new { status = "alive" })).AllowAnonymous();
app.MapGet("/health/ready", () => Results.Ok(new { status = "ready" })).AllowAnonymous();
app.Run();

public partial class Program;