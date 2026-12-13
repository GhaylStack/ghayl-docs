using Microsoft.AspNetCore.Identity;

namespace GhaylDocs.Modules.Identity.Domain;

[GhaylDocs.Framework.Core.StoredName("FshRoleClaim")]
public class GhaylRoleClaim : IdentityRoleClaim<string>
{
    public string? CreatedBy { get; init; }
    public DateTimeOffset CreatedOn { get; init; }
}