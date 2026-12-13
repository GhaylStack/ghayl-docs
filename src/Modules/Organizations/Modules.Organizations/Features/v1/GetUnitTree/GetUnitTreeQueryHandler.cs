using GhaylDocs.Modules.Organizations.Authorization;
using GhaylDocs.Modules.Organizations.Contracts.v1;
using Mediator;
using Microsoft.EntityFrameworkCore;
using P = GhaylDocs.Modules.Organizations.Contracts.Authorization.OrganizationsPermissions;

namespace GhaylDocs.Modules.Organizations.Features.v1.GetUnitTree;

public sealed class GetUnitTreeQueryHandler(OrganizationAccess access)
    : IQueryHandler<GetUnitTreeQuery, List<UnitDto>>
{
    public async ValueTask<List<UnitDto>> Handle(GetUnitTreeQuery query, CancellationToken cancellationToken)
    {
        var units = await access.VisibleAsync(P.View, cancellationToken).ConfigureAwait(false);
        return await UnitProjection.Select(units.OrderBy(u => u.SortOrder).ThenBy(u => u.Name).ThenBy(u => u.Id), units)
            .ToListAsync(cancellationToken).ConfigureAwait(false);
    }
}
