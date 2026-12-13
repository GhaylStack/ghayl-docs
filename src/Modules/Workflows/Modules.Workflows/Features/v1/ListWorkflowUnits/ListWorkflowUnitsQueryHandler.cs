using GhaylDocs.Framework.Core.Exceptions;
using GhaylDocs.Modules.Organizations.Contracts;
using GhaylDocs.Modules.Workflows.Contracts;
using GhaylDocs.Modules.Workflows.Contracts.v1;
using Mediator;

namespace GhaylDocs.Modules.Workflows.Features.v1.ListWorkflowUnits;

public sealed class ListWorkflowUnitsQueryHandler(IOrganizationParticipants organizations) : IQueryHandler<ListWorkflowUnitsQuery, IReadOnlyList<WorkflowUnitDto>>
{
    public async ValueTask<IReadOnlyList<WorkflowUnitDto>> Handle(ListWorkflowUnitsQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (query.Permission is not (WorkflowPermissions.Request or WorkflowPermissions.ManageDefinitions or WorkflowPermissions.Delegate))
            throw new ForbiddenException();
        var units = await organizations.ListActiveUnitsAsync(query.Permission, cancellationToken).ConfigureAwait(false);
        return units.Select(u => new WorkflowUnitDto(u.Id, u.Name, u.ArabicName)).ToList();
    }
}
