using GhaylDocs.Framework.Shared.Identity.Authorization;
using GhaylDocs.Modules.Workflows.Contracts;
using GhaylDocs.Modules.Workflows.Contracts.v1;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace GhaylDocs.Modules.Workflows.Features.v1.CreateLetter;

public static class CreateLetterEndpoint
{
    // The transactional submission key compares content and rechecks scope on every retry.
    // Header-only response replay would skip both checks when a draft changes.
    internal static RouteHandlerBuilder MapCreateLetterEndpoint(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/docs", async (CreateLetterCommand command, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(command, ct).ConfigureAwait(false)))
            .WithName("CreateLetter").RequirePermission(WorkflowPermissions.Request);
}

public static class ListLettersEndpoint
{
    internal static RouteHandlerBuilder MapListLettersEndpoint(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/docs", async (Guid? requestId, string? search, Guid? unitId, bool? outgoing,
            DateOnly? overdueBefore, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new ListLettersQuery(requestId, search, unitId, outgoing, overdueBefore), ct).ConfigureAwait(false)))
            .WithName("ListLetters");
}

public static class UpdateLetterTrackingEndpoint
{
    internal static RouteHandlerBuilder MapUpdateLetterTrackingEndpoint(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/docs/track", async (TrackLetterCommand command, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(command, ct).ConfigureAwait(false)))
            .WithName("TrackLetter").RequirePermission(WorkflowPermissions.Request);
}

public static class UpdateLetterGovernanceEndpoint
{
    internal static RouteHandlerBuilder MapUpdateLetterGovernanceEndpoint(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/docs/govern", async (GovernLetterCommand command, IMediator mediator, HttpContext context, CancellationToken ct) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            return Results.Ok(await mediator.Send(command, ct).ConfigureAwait(false));
        }).WithName("UpdateLetterGovernance");
}

public static class AddLetterIndexEndpoint
{
    internal static RouteHandlerBuilder MapAddLetterIndexEndpoint(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/docs/index", async (IndexLetterCommand command, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(command, ct).ConfigureAwait(false)))
            .WithName("IndexLetter").RequirePermission(WorkflowPermissions.Request);
}
