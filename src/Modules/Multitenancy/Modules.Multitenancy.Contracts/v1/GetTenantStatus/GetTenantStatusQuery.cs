using GhaylDocs.Modules.Multitenancy.Contracts.Dtos;
using Mediator;

namespace GhaylDocs.Modules.Multitenancy.Contracts.v1.GetTenantStatus;

public sealed record GetTenantStatusQuery(string TenantId) : IQuery<TenantStatusDto>;