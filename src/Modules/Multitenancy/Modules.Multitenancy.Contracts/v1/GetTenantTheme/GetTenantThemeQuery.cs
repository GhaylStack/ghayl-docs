using GhaylDocs.Modules.Multitenancy.Contracts.Dtos;
using Mediator;

namespace GhaylDocs.Modules.Multitenancy.Contracts.v1.GetTenantTheme;

public sealed record GetTenantThemeQuery : IQuery<TenantThemeDto>;