using GhaylDocs.Modules.Files.Contracts;
using GhaylDocs.Modules.Workflows.Data;
using Microsoft.EntityFrameworkCore;

namespace GhaylDocs.Modules.Workflows.Features;

public sealed class WorkflowFilePolicy(WorkflowsDbContext db, WorkflowAccess access) : ISealedFilePolicy
{
    public string OwnerType => "WorkflowRequest";
    public bool RequiresPrivateFiles => true;

    public async Task<bool> CanAttachAsync(Guid? ownerId, string currentUserId, CancellationToken cancellationToken)
    {
        if (currentUserId != access.Actor.ToString()) return false;
        var request = await db.Requests.AsNoTracking().SingleOrDefaultAsync(r => r.Id == ownerId, cancellationToken).ConfigureAwait(false);
        return request?.Status is "Draft" or "Returned" && await access.OwnerAsync(request, cancellationToken).ConfigureAwait(false);
    }

    public async Task<bool> CanReadAsync(FileAccessContext context, string currentUserId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (currentUserId != access.Actor.ToString()) return false;
        var request = await db.Requests.AsNoTracking().SingleOrDefaultAsync(r => r.Id == context.OwnerId, cancellationToken).ConfigureAwait(false);
        return request is not null && await access.CanReadAsync(request, cancellationToken).ConfigureAwait(false);
    }

    public async Task<bool> CanDownloadAsync(FileAccessContext context, string currentUserId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (context.Visibility != 1 || !await CanReadAsync(context, currentUserId, cancellationToken).ConfigureAwait(false))
            return false;
        // Signed URLs survive a revoked grant. Sealed documents use an authenticated download instead.
        return await db.Requests.AnyAsync(r => r.TenantId == access.Tenant && r.Id == context.OwnerId &&
            r.SourceType != "GhaylDocs", cancellationToken).ConfigureAwait(false);
    }

    public async Task<bool> AcceptUploadAsync(Guid? ownerId, string extension, long bytes, CancellationToken cancellationToken)
    {
        if (bytes is >= 16 and <= 20971520 && string.Equals(extension, ".pdf", StringComparison.OrdinalIgnoreCase))
            return true;
        return await db.Requests.AnyAsync(r => r.TenantId == access.Tenant && r.Id == ownerId &&
            r.SourceType != "GhaylDocs", cancellationToken).ConfigureAwait(false);
    }

    public async Task<string?> AuthorizedDigestAsync(FileAccessContext context, string currentUserId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (context.Visibility != 1 || !await CanReadAsync(context, currentUserId, cancellationToken).ConfigureAwait(false))
            return null;
        return await db.Attachments.AsNoTracking().Where(a => a.TenantId == access.Tenant &&
            a.RequestId == context.OwnerId && a.FileId == context.FileAssetId && a.LetterVersion != null)
            .Select(a => a.Digest).SingleOrDefaultAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<bool> CanDeleteAsync(FileAccessContext context, string currentUserId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        // A deletion racing registration must never break the sealed document.
        if (await db.Requests.AnyAsync(r => r.Id == context.OwnerId && r.SourceType == "GhaylDocs", cancellationToken)
            .ConfigureAwait(false)) return false;
        return await CanAttachAsync(context.OwnerId, currentUserId, cancellationToken).ConfigureAwait(false) &&
            !await db.Attachments.AnyAsync(a => a.FileId == context.FileAssetId, cancellationToken).ConfigureAwait(false);
    }

    public Task<bool> CanChangeVisibilityAsync(FileAccessContext context, string currentUserId, CancellationToken cancellationToken)
        => Task.FromResult(false);
}
