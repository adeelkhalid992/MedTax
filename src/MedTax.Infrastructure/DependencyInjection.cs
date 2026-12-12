using MedTax.Application.Abstractions.Persistence;
using MedTax.Application.Abstractions.Reference;
using MedTax.Application.Reference;
using MedTax.Application.Abstractions.Security;
using MedTax.Infrastructure.Persistence;
using MedTax.Infrastructure.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MedTax.Application.Abstractions.Provincial;
using MedTax.Infrastructure.Hosting;
using MedTax.Infrastructure.Provincial;
using Pakistan.Fiscal.Core.Mapping;
using Pakistan.Fiscal.Core.Pral;

namespace MedTax.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddMedTaxInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        DapperDateOnlyConfiguration.Register();

        var connectionString = configuration.GetConnectionString("Default");
        var useInMemory = string.IsNullOrWhiteSpace(connectionString);

        services.Configure<CnicProtectionOptions>(configuration.GetSection(CnicProtectionOptions.Section));
        services.AddSingleton<ICnicProtector, AesGcmSecretProtector>();
        services.AddSingleton<ISecretProtector>(sp => sp.GetRequiredService<ICnicProtector>());
        services.AddSingleton<GeoReferenceService>();
        services.AddSingleton<IGeoReferenceService>(sp => sp.GetRequiredService<GeoReferenceService>());
        services.AddHostedService<GeoReferenceWarmupHostedService>();

        if (useInMemory)
        {
            services.AddSingleton<IGeoReferenceRepository, InMemoryGeoReferenceRepository>();
            services.AddSingleton<InMemoryPatientRepository>();
            services.AddSingleton<IPatientRepository>(sp => sp.GetRequiredService<InMemoryPatientRepository>());
            services.AddSingleton<InMemoryBillingRepository>();
            services.AddSingleton<IBillingRepository>(sp => sp.GetRequiredService<InMemoryBillingRepository>());
            services.AddSingleton<InMemoryCreditNoteRepository>();
            services.AddSingleton<ICreditNoteRepository>(sp => sp.GetRequiredService<InMemoryCreditNoteRepository>());
            services.AddSingleton<InMemoryFiscalSubmissionRepository>();
            services.AddSingleton<IFiscalSubmissionRepository>(sp => sp.GetRequiredService<InMemoryFiscalSubmissionRepository>());
            services.AddSingleton<InMemoryProvincialSubmissionRepository>();
            services.AddSingleton<IProvincialSubmissionRepository>(sp => sp.GetRequiredService<InMemoryProvincialSubmissionRepository>());
            services.AddSingleton<InMemoryOutboxRepository>();
            services.AddSingleton<IOutboxRepository>(sp => sp.GetRequiredService<InMemoryOutboxRepository>());
            services.AddSingleton<ITenantRepository, InMemoryTenantRepository>();
            services.AddSingleton<ICatalogRepository, InMemoryCatalogRepository>();
            services.AddSingleton<IUserRepository, InMemoryUserRepository>();
            services.AddSingleton<IOutletRepository, InMemoryOutletRepository>();
            services.AddHostedService<InMemoryDashboardDemoSeedHostedService>();
        }
        else
        {
            services.AddScoped<IGeoReferenceRepository, SqlGeoReferenceRepository>();
            services.AddSingleton<ISqlConnectionFactory>(_ => new SqlConnectionFactory(connectionString!));
            services.AddScoped<IPatientRepository, SqlPatientRepository>();
            services.AddScoped<IBillingRepository, SqlBillingRepository>();
            services.AddScoped<ICreditNoteRepository, SqlCreditNoteRepository>();
            services.AddScoped<IFiscalSubmissionRepository, SqlFiscalSubmissionRepository>();
            services.AddScoped<IOutboxRepository, SqlOutboxRepository>();
            services.AddScoped<ITenantRepository, SqlTenantRepository>();
            services.AddScoped<IProvincialSubmissionRepository, SqlProvincialSubmissionRepository>();
            services.AddScoped<ICatalogRepository, SqlCatalogRepository>();
            services.AddScoped<IUserRepository, SqlUserRepository>();
            services.AddScoped<IOutletRepository, SqlOutletRepository>();

            var envName = configuration["ASPNETCORE_ENVIRONMENT"];
            if (string.Equals(envName, "Development", StringComparison.OrdinalIgnoreCase)
                || string.Equals(envName, "Docker", StringComparison.OrdinalIgnoreCase))
            {
                services.AddHostedService<DevAdminUserSeeder>();
            }

            // Hosted/Staging/Production: seed initial admin only when explicitly configured.
            services.AddHostedService<SeedAdminUserHostedService>();
        }

        services.AddHttpClient("pral");
        services.AddHttpClient("pra");
        services.Configure<PraOptions>(configuration.GetSection(PraOptions.Section));
        services.AddSingleton<IProvincialFiscalClient, PraEimsClient>();
        services.Configure<PralOptions>(configuration.GetSection("Fbr:Pral"));
        services.AddSingleton<IPralDiClient, PralDiClient>();
        services.AddSingleton<IMedicalDiMapper, MedicalDiMapper>();
        return services;
    }
}