using GhaylDocs.Modules.Identity.Contracts.DTOs;
using Mediator;

namespace GhaylDocs.Modules.Identity.Contracts.v1.Users.GetUser;

public sealed record GetUserQuery(string Id) : IQuery<UserDto>;