using GhaylDocs.Modules.Identity.Contracts.DTOs;
using Mediator;

namespace GhaylDocs.Modules.Identity.Contracts.v1.Sessions.GetUserSessions;

public sealed record GetUserSessionsQuery(Guid UserId) : IQuery<List<UserSessionDto>>;