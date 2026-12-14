using GhaylDocs.Framework.Web.Idempotency;
using GhaylDocs.Framework.Shared.Identity.Authorization;
using GhaylDocs.Modules.Workflows.Contracts;
using GhaylDocs.Modules.Workflows.Contracts.v1;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace GhaylDocs.Modules.Workflows.Features.v1.RevokeWorkflowDelegation;

public static class DeleteWorkflowDelegationEndpoint
{
    internal static RouteHandlerBuilder MapDeleteWorkflowDelegationEndpoint(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/delegations/revoke", async (RevokeWorkflowDelegationCommand command, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(command, ct).ConfigureAwait(false)))
            .WithName("DeleteWorkflowDelegation").RequirePermission(WorkflowPermissions.Delegate)
            .WithIdempotency();
}
