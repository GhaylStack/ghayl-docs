using GhaylDocs.Modules.Billing.Contracts.Dtos;
using Mediator;

namespace GhaylDocs.Modules.Billing.Contracts.v1.Plans;

public sealed record GetPlansQuery(bool IncludeInactive = false) : IQuery<IReadOnlyList<BillingPlanDto>>;
