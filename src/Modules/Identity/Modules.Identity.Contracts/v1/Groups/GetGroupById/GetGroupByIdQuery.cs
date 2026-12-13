using GhaylDocs.Modules.Identity.Contracts.DTOs;
using Mediator;

namespace GhaylDocs.Modules.Identity.Contracts.v1.Groups.GetGroupById;

public sealed record GetGroupByIdQuery(Guid Id) : IQuery<GroupDto>;