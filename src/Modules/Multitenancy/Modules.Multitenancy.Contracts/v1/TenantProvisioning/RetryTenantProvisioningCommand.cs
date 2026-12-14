using GhaylDocs.Modules.Multitenancy.Contracts.Dtos;
using Mediator;

namespace GhaylDocs.Modules.Multitenancy.Contracts.v1.TenantProvisioning;

public sealed record RetryTenantProvisioningCommand(string TenantId) : ICommand<TenantProvisioningStatusDto>;