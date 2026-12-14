using GhaylDocs.Modules.Billing.Contracts.Dtos;
using Mediator;

namespace GhaylDocs.Modules.Billing.Contracts.v1.Invoices;

public sealed record GetInvoiceByIdQuery(Guid InvoiceId) : IQuery<InvoiceDto>;
