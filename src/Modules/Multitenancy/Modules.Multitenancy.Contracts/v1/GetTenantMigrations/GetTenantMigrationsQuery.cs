using GhaylDocs.Modules.Multitenancy.Contracts.Dtos;
using Mediator;

namespace GhaylDocs.Modules.Multitenancy.Contracts.v1.GetTenantMigrations;

public sealed record GetTenantMigrationsQuery : IQuery<IReadOnlyCollection<TenantMigrationStatusDto>>;