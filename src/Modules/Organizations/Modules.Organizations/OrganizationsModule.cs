using GhaylDocs.Modules.Reporting.Contracts;
using GhaylDocs.Modules.Organizations.Reporting;
using GhaylDocs.Modules.Organizations.Features.v1.RevokeScopeGrant;
using GhaylDocs.Modules.Organizations.Features.v1.AddScopeGrant;
using GhaylDocs.Modules.Organizations.Features.v1.EndMembership;
using GhaylDocs.Modules.Organizations.Features.v1.AddMembership;
using GhaylDocs.Modules.Organizations.Features.v1.SetUnitActivity;
using GhaylDocs.Modules.Organizations.Features.v1.MoveUnit;
using GhaylDocs.Modules.Organizations.Features.v1.UpdateUnit;
using GhaylDocs.Modules.Organizations.Features.v1.CreateUnit;
using GhaylDocs.Modules.Organizations.Features.v1.SaveUnitType;
using GhaylDocs.Modules.Organizations.Features.v1.GetUnitHistory;
using GhaylDocs.Modules.Organizations.Features.v1.GetScopeGrants;
using GhaylDocs.Modules.Organizations.Features.v1.GetMemberships;
using GhaylDocs.Modules.Organizations.Features.v1.GetUnit;
using GhaylDocs.Modules.Organizations.Features.v1.GetUnitTree;
using GhaylDocs.Modules.Organizations.Features.v1.SearchUnits;
using GhaylDocs.Modules.Organizations.Features.v1.ListUnitTypes;
using GhaylDocs.Modules.Organizations.Features.v1.GetOrganizationCapabilities;
using Asp.Versioning;
using GhaylDocs.Framework.Persistence;
using GhaylDocs.Framework.Shared.Constants;
using GhaylDocs.Framework.Web.Modules;
using GhaylDocs.Modules.Organizations.Authorization;
using GhaylDocs.Modules.Organizations.Contracts;
using GhaylDocs.Modules.Organizations.Contracts.Authorization;
using GhaylDocs.Modules.Organizations.Data;
using GhaylDocs.Modules.Organizations.Features;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

[assembly: GhaylModule(typeof(GhaylDocs.Modules.Organizations.OrganizationsModule), 900)]

namespace GhaylDocs.Modules.Organizations;

public sealed class OrganizationsModule : IModule
{
    public void ConfigureServices(IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Services.AddScoped<IReportDirectoryScope, DirectoryScope>();
        PermissionConstants.Register(OrganizationsPermissions.All);
        builder.Services.AddHeroDbContext<OrganizationsDbContext>();
        builder.Services.AddScoped<IDbInitializer, OrganizationsDbInitializer>();
        builder.Services.AddScoped<OrganizationAccess>();
        builder.Services.AddScoped<IOrganizationAccess>(sp => sp.GetRequiredService<OrganizationAccess>());
        builder.Services.AddScoped<IOrganizationDuty>(sp => sp.GetRequiredService<OrganizationAccess>());
        builder.Services.AddScoped<IOrganizationParticipants>(sp => sp.GetRequiredService<OrganizationAccess>());
        builder.Services.AddScoped<OrganizationWriter>();
        builder.Services.AddHealthChecks().AddDbContextCheck<OrganizationsDbContext>("db:organizations");
    }

    public void ConfigureMiddleware(IApplicationBuilder app) { }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        var versionSet = endpoints.NewApiVersionSet().HasApiVersion(new ApiVersion(1)).ReportApiVersions().Build();
        var group = endpoints.MapGroup("api/v{version:apiVersion}/organizations")
            .WithTags("Organizations").WithApiVersionSet(versionSet).RequireAuthorization();

        group.MapGetOrganizationCapabilitiesEndpoint();
        group.MapListUnitTypesEndpoint();
        group.MapSearchUnitsEndpoint();
        group.MapGetUnitTreeEndpoint();
        group.MapGetUnitEndpoint();
        group.MapGetMembershipsEndpoint();
        group.MapGetScopeGrantsEndpoint();
        group.MapGetUnitHistoryEndpoint();
        group.MapSetUnitTypeEndpoint();
        group.MapCreateUnitEndpoint();
        group.MapUpdateUnitEndpoint();
        group.MapSetUnitParentEndpoint();
        group.MapSetUnitActivityEndpoint();
        group.MapAddMembershipEndpoint();
        group.MapEndMembershipEndpoint();
        group.MapAddScopeGrantEndpoint();
        group.MapRevokeScopeGrantEndpoint();
    }
}
