using GhaylDocs.Modules.Identity.Contracts.DTOs;
using Mediator;

namespace GhaylDocs.Modules.Identity.Contracts.v1.Groups.GetGroupMembers;

public sealed record GetGroupMembersQuery(Guid GroupId) : IQuery<IEnumerable<GroupMemberDto>>;