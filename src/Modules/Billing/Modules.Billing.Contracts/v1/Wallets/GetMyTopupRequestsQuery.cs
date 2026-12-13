using GhaylDocs.Framework.Shared.Persistence;
using GhaylDocs.Modules.Billing.Contracts.Dtos;
using Mediator;

namespace GhaylDocs.Modules.Billing.Contracts.v1.Wallets;

public sealed record GetMyTopupRequestsQuery(
    TopupRequestStatus? Status = null,
    int PageNumber = 1,
    int PageSize = 20) : IQuery<PagedResponse<TopupRequestDto>>;
