using GhaylDocs.Modules.Billing.Contracts.Dtos;
using Mediator;

namespace GhaylDocs.Modules.Billing.Contracts.v1.Usage;

public sealed record GetUsageSnapshotsQuery(
    string? TenantId = null,
    int? PeriodYear = null,
    int? PeriodMonth = null) : IQuery<IReadOnlyList<UsageSnapshotDto>>;
