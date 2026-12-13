using GhaylDocs.Modules.Reporting.Contracts;
using GhaylDocs.Modules.Billing.Reporting;
using Asp.Versioning;
using GhaylDocs.Framework.Eventing;
using GhaylDocs.Framework.Persistence;
using GhaylDocs.Framework.Web.Modules;
using GhaylDocs.Modules.Billing.Data;
using GhaylDocs.Modules.Billing.Features.v1.Invoices.GenerateInvoices;
using GhaylDocs.Modules.Billing.Features.v1.Invoices.GetInvoiceById;
using GhaylDocs.Modules.Billing.Features.v1.Invoices.GetInvoices;
using GhaylDocs.Modules.Billing.Features.v1.Invoices.GetInvoicePdf;
using GhaylDocs.Modules.Billing.Features.v1.Invoices.GetMyInvoices;
using GhaylDocs.Modules.Billing.Features.v1.Invoices.IssueInvoice;
using GhaylDocs.Modules.Billing.Features.v1.Invoices.MarkInvoicePaid;
using GhaylDocs.Modules.Billing.Features.v1.Invoices.VoidInvoice;
using GhaylDocs.Modules.Billing.Features.v1.Plans.CreatePlan;
using GhaylDocs.Modules.Billing.Features.v1.Plans.GetPlans;
using GhaylDocs.Modules.Billing.Features.v1.Plans.UpdatePlan;
using GhaylDocs.Modules.Billing.Features.v1.Subscriptions.AssignSubscription;
using GhaylDocs.Modules.Billing.Features.v1.Subscriptions.GetSubscription;
using GhaylDocs.Modules.Billing.Features.v1.Usage.CaptureUsageSnapshots;
using GhaylDocs.Modules.Billing.Features.v1.Usage.GetUsageSnapshots;
using GhaylDocs.Modules.Billing.Features.v1.Wallets.ApproveTopupRequest;
using GhaylDocs.Modules.Billing.Features.v1.Wallets.CreateTopupRequest;
using GhaylDocs.Modules.Billing.Features.v1.Wallets.GetMyTopupRequests;
using GhaylDocs.Modules.Billing.Features.v1.Wallets.GetMyWallet;
using GhaylDocs.Modules.Billing.Features.v1.Wallets.GetTopupRequests;
using GhaylDocs.Modules.Billing.Features.v1.Wallets.RejectTopupRequest;
using GhaylDocs.Modules.Billing.Services;
using Hangfire;
using Hangfire.Common;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;

[assembly: GhaylModule(typeof(GhaylDocs.Modules.Billing.BillingModule), 500)]

namespace GhaylDocs.Modules.Billing;

public sealed class BillingModule : IModule
{
    public void ConfigureServices(IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Services.AddScoped<IReportDataProvider, BillingReportProvider>();

        GhaylDocs.Framework.Shared.Constants.PermissionConstants.Register(
            GhaylDocs.Modules.Billing.Contracts.Authorization.BillingPermissions.All);

        builder.Services.AddOptions<BillingCurrencyOptions>()
            .Bind(builder.Configuration.GetSection(BillingCurrencyOptions.SectionName))
            .Validate(options => BillingCurrencyOptions.IsCurrencyCode(options.DefaultCurrency),
                "Billing:DefaultCurrency must be a three-letter uppercase currency code.")
            .ValidateOnStart();

        builder.Services.AddHeroDbContext<BillingDbContext>();
        builder.Services.AddScoped<IDbInitializer, BillingDbInitializer>();
        builder.Services.AddScoped<IUsageReporter, UsageReporter>();
        builder.Services.AddScoped<IBillingService, BillingService>();
        builder.Services.AddSingleton<IInvoicePdfRenderer, InvoicePdfRenderer>();

        // React to tenant create/renew events (Multitenancy.Contracts) to drive subscriptions + invoices.
        builder.Services.AddIntegrationEventHandlers(typeof(BillingModule).Assembly);

        builder.Services.AddHealthChecks()
            .AddDbContextCheck<BillingDbContext>(
                name: "db:billing",
                failureStatus: HealthStatus.Unhealthy);
    }

    public void ConfigureMiddleware(IApplicationBuilder app)
    {
        // No custom middleware needed
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var versionSet = endpoints.NewApiVersionSet()
            .HasApiVersion(new ApiVersion(1))
            .ReportApiVersions()
            .Build();

        var group = endpoints
            .MapGroup("api/v{version:apiVersion}/billing")
            .WithTags("Billing")
            .WithApiVersionSet(versionSet)
            .RequireAuthorization();

        group.MapGetPlansEndpoint();
        group.MapCreatePlanEndpoint();
        group.MapUpdatePlanEndpoint();

        group.MapGetSubscriptionEndpoint();
        group.MapGetMySubscriptionEndpoint();
        group.MapAssignSubscriptionEndpoint();

        group.MapGetInvoicesEndpoint();
        group.MapGetMyInvoicesEndpoint();
        group.MapGetInvoiceByIdEndpoint();
        group.MapGetInvoicePdfEndpoint();
        group.MapGenerateInvoicesEndpoint();
        group.MapIssueInvoiceEndpoint();
        group.MapMarkInvoicePaidEndpoint();
        group.MapVoidInvoiceEndpoint();

        group.MapGetUsageSnapshotsEndpoint();
        group.MapCaptureUsageSnapshotsEndpoint();

        group.MapGetMyWalletEndpoint();
        group.MapCreateTopupRequestEndpoint();
        group.MapGetMyTopupRequestsEndpoint();

        group.MapGetTopupRequestsEndpoint();
        group.MapApproveTopupRequestEndpoint();
        group.MapRejectTopupRequestEndpoint();

        var jobManager = endpoints.ServiceProvider.GetService<IRecurringJobManager>();
        if (jobManager is not null)
        {
            // Fire at 00:05 UTC on the 1st of every month; the job bills the previous period.
            jobManager.AddOrUpdate(
                "billing-monthly-invoices",
                Job.FromExpression<MonthlyInvoiceJob>(j => j.RunAsync(CancellationToken.None)),
                "5 0 1 * *",
                new RecurringJobOptions { TimeZone = TimeZoneInfo.Utc });
        }
    }
}
