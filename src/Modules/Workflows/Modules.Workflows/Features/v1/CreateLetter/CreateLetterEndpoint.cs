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
            .WithName("CreateLetter");
}

public static class ListLettersEndpoint
{
    internal static RouteHandlerBuilder MapListLettersEndpoint(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/docs", async (Guid? requestId, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new ListLettersQuery(requestId), ct).ConfigureAwait(false)))
            .WithName("ListLetters");
}
