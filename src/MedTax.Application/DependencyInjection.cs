using FluentValidation;
using MedTax.Application.Auth;
using MedTax.Application.Billing;
using MedTax.Application.Catalog;
using MedTax.Application.Fiscal;
using MedTax.Application.Org;
using MedTax.Application.Patients;
using MedTax.Application.Reference;
using MedTax.Application.Ops;
using MedTax.Application.Reports;
using MedTax.Application.Users;
using MedTax.Application.Validation;
using Microsoft.Extensions.DependencyInjection;

namespace MedTax.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddMedTaxApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<RegisterPatientCommandValidator>();
        services.AddScoped<LoginHandler>();
        services.AddScoped<ChangePasswordHandler>();
        services.AddScoped<ListTenantUsersHandler>();
        services.AddScoped<CreateTenantUserHandler>();
        services.AddScoped<UpdateTenantUserHandler>();
        services.AddScoped<ListTenantOutletsHandler>();
        services.AddScoped<ListTenantOutletsAdminHandler>();
        services.AddScoped<CreateOutletHandler>();
        services.AddScoped<UpdateOutletHandler>();
        services.AddScoped<RegisterPatientHandler>();
        services.AddScoped<GeoReferenceQueryHandler>();
        services.AddScoped<ListPatientBillingsHandler>();
        services.AddScoped<UpsertCatalogServiceHandler>();
        services.AddScoped<CreateBillingHandler>();
        services.AddScoped<SaveBillingDraftHandler>();
        services.AddScoped<UpdateBillingDraftHandler>();
        services.AddScoped<DeleteBillingDraftHandler>();
        services.AddScoped<FinalizeBillingHandler>();
        services.AddScoped<ListBillingDraftsPageHandler>();
        services.AddScoped<CreateCreditNoteHandler>();
        services.AddScoped<GetBillingDetailHandler>();
        services.AddScoped<ProcessFiscalPostHandler>();
        services.AddScoped<ProcessFiscalCreditPostHandler>();
        services.AddScoped<RetryFiscalPostHandler>();
        services.AddScoped<RetryFiscalCreditPostHandler>();
        services.AddScoped<RetryProvincialPostHandler>();
        services.AddScoped<RetryProvincialCreditPostHandler>();
        services.AddScoped<ProcessProvincialPostHandler>();
        services.AddScoped<ProcessProvincialCreditPostHandler>();
        services.AddScoped<BillingLedgerHandler>();
        services.AddScoped<FiscalLogHandler>();
        services.AddScoped<ProvincialLogHandler>();
        services.AddScoped<DashboardHandler>();
        services.AddScoped<ServiceRevenueHandler>();
        services.AddScoped<WorkerHealthHandler>();
        return services;
    }
}