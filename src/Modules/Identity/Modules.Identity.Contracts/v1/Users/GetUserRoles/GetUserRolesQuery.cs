using GhaylDocs.Modules.Identity.Contracts.DTOs;
using Mediator;

namespace GhaylDocs.Modules.Identity.Contracts.v1.Users.GetUserRoles;

public sealed record GetUserRolesQuery(string UserId) : IQuery<List<UserRoleDto>>;