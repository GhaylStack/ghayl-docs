using GhaylDocs.Modules.Organizations.Authorization;
using GhaylDocs.Modules.Organizations.Contracts.v1;
using Mediator;
using Microsoft.EntityFrameworkCore;
using P = GhaylDocs.Modules.Organizations.Contracts.Authorization.OrganizationsPermissions;

namespace GhaylDocs.Modules.Organizations.Features.v1.GetUnit;

public sealed class GetUnitQueryHandler(OrganizationAccess access)
    : IQueryHandler<GetUnitQuery, UnitDto>
{
    public async ValueTask<UnitDto> Handle(GetUnitQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var units = await access.VisibleAsync(P.View, cancellationToken).ConfigureAwait(false);
        return await UnitProjection.Select(units.Where(u => u.Id == query.Id), units)
            .SingleOrDefaultAsync(cancellationToken).ConfigureAwait(false) ?? throw OrganizationErrors.Missing();
    }
}
