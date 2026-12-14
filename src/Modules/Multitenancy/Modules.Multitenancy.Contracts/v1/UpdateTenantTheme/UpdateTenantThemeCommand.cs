using GhaylDocs.Modules.Multitenancy.Contracts.Dtos;
using Mediator;

namespace GhaylDocs.Modules.Multitenancy.Contracts.v1.UpdateTenantTheme;

public sealed record UpdateTenantThemeCommand(TenantThemeDto Theme) : ICommand;