using Asp.Versioning;
using GhaylDocs.Modules.Auditing.Contracts;
using GhaylDocs.Framework.Persistence;
using GhaylDocs.Framework.Shared.Constants;
using GhaylDocs.Framework.Web.Modules;
using GhaylDocs.Modules.Files.Contracts;
using GhaylDocs.Modules.Organizations.Contracts;
using GhaylDocs.Modules.Workflows.Contracts;
using GhaylDocs.Modules.Workflows.Data;
using GhaylDocs.Modules.Workflows.Features;
using GhaylDocs.Modules.Workflows.Features.v1.CreateLetter;
using GhaylDocs.Modules.Workflows.Features.v1.SaveWorkflowVersion;
using GhaylDocs.Modules.Workflows.Features.v1.ActivateWorkflowVersion;
using GhaylDocs.Modules.Workflows.Features.v1.CreateWorkflowRequest;
using GhaylDocs.Modules.Workflows.Features.v1.ActOnWorkflow;
using GhaylDocs.Modules.Workflows.Features.v1.GrantWorkflowDelegation;
using GhaylDocs.Modules.Workflows.Features.v1.RevokeWorkflowDelegation;
using GhaylDocs.Modules.Workflows.Features.v1.AttachWorkflowFile;
using GhaylDocs.Modules.Workflows.Features.v1.ListWorkflowDefinitions;
using GhaylDocs.Modules.Workflows.Features.v1.ListMyWorkflowRequests;
using GhaylDocs.Modules.Workflows.Features.v1.ListWorkflowUnits;
using GhaylDocs.Modules.Workflows.Features.v1.ListWorkflowTasks;
using GhaylDocs.Modules.Workflows.Features.v1.GetWorkflowRequest;
using GhaylDocs.Modules.Workflows.Features.v1.ListWorkflowDelegations;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

[assembly: GhaylModule(typeof(GhaylDocs.Modules.Workflows.WorkflowsModule), 910)]

namespace GhaylDocs.Modules.Workflows;

public sealed class WorkflowsModule : IModule
{
    public void ConfigureServices(IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        PermissionConstants.Register(WorkflowPermissions.All);
        builder.Services.AddSingleton<IOrganizationScopePermissions, WorkflowScopePermissions>();
        builder.Services.AddScoped<IFileAccessPolicy, WorkflowFilePolicy>();
        builder.Services.AddHeroDbContext<WorkflowsDbContext>();
        builder.Services.AddScoped<IDbInitializer, WorkflowsDbInitializer>();
        builder.Services.AddScoped<WorkflowAccess>();
        builder.Services.AddScoped<WorkflowWriter>();
        builder.Services.AddHealthChecks().AddDbContextCheck<WorkflowsDbContext>("db:workflows");
    }

    public void ConfigureMiddleware(IApplicationBuilder app) { }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        var versions = endpoints.NewApiVersionSet().HasApiVersion(new ApiVersion(1)).ReportApiVersions().Build();
        var group = endpoints.MapGroup("api/v{version:apiVersion}/workflows")
            .WithMetadata(new NoAuditAttribute { BodyOnly = true })
            .WithTags("Workflows").WithApiVersionSet(versions).RequireAuthorization();
        group.MapCreateWorkflowVersionEndpoint();
        group.MapSetActiveWorkflowVersionEndpoint();
        group.MapCreateWorkflowRequestEndpoint();
        group.MapSetWorkflowDecisionEndpoint();
        group.MapCreateWorkflowDelegationEndpoint();
        group.MapDeleteWorkflowDelegationEndpoint();
        group.MapAddWorkflowFileEndpoint();
        group.MapListWorkflowDefinitionsEndpoint();
        group.MapListMyWorkflowRequestsEndpoint();
        group.MapListWorkflowTasksEndpoint();
        group.MapListWorkflowUnitsEndpoint();
        group.MapGetWorkflowRequestEndpoint();
        group.MapListWorkflowDelegationsEndpoint();
        group.MapCreateLetterEndpoint();
        group.MapListLettersEndpoint();
        group.MapUpdateLetterTrackingEndpoint();
        group.MapUpdateLetterGovernanceEndpoint();
        group.MapAddLetterIndexEndpoint();
    }
}

internal sealed class WorkflowScopePermissions : IOrganizationScopePermissions
{
    public IReadOnlyCollection<string> Permissions { get; } = WorkflowPermissions.All.Select(p => p.Name).ToArray();
}
