using GhaylDocs.Framework.Shared.Persistence;
using GhaylDocs.Modules.Webhooks.Contracts.Dtos;
using Mediator;

namespace GhaylDocs.Modules.Webhooks.Contracts.v1.GetWebhookSubscriptions;

public sealed record GetWebhookSubscriptionsQuery(int PageNumber = 1, int PageSize = 10)
    : IQuery<PagedResponse<WebhookSubscriptionDto>>;
