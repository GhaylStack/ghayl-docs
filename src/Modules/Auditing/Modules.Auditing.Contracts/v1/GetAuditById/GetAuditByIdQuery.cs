using GhaylDocs.Modules.Auditing.Contracts.Dtos;
using Mediator;

namespace GhaylDocs.Modules.Auditing.Contracts.v1.GetAuditById;

public sealed record GetAuditByIdQuery(Guid Id) : IQuery<AuditDetailDto>;