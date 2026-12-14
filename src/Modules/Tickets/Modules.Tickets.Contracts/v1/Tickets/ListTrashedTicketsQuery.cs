using GhaylDocs.Framework.Shared.Persistence;
using GhaylDocs.Modules.Tickets.Contracts.Dtos;
using Mediator;

namespace GhaylDocs.Modules.Tickets.Contracts.v1.Tickets;

public sealed record ListTrashedTicketsQuery(int PageNumber = 1, int PageSize = 20)
    : IQuery<PagedResponse<TicketDto>>;
