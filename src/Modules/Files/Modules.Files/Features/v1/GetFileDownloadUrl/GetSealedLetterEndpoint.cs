using System.Security.Cryptography;
using GhaylDocs.Framework.Core.Context;
using GhaylDocs.Framework.Storage.Services;
using GhaylDocs.Modules.Auditing.Contracts;
using GhaylDocs.Modules.Files.Contracts;
using GhaylDocs.Modules.Files.Contracts.v1.DTOs;
using GhaylDocs.Modules.Files.Data;
using GhaylDocs.Modules.Files.Domain;
using GhaylDocs.Modules.Files.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace GhaylDocs.Modules.Files.Features.v1.GetFileDownloadUrl;

internal static class GetSealedLetterEndpoint
{
    internal static RouteHandlerBuilder MapGetSealedLetterEndpoint(this IEndpointRouteBuilder routes) =>
        routes.MapGet("/{id:guid}/letter", DownloadAsync)
            .NoAuditBody().WithName("DownloadSealedLetter").RequireAuthorization();

    private static async Task<IResult> DownloadAsync(Guid id, FilesDbContext db, FileAccessPolicyRegistry policies,
        ICurrentUser user, IStorageService storage, HttpResponse response, CancellationToken ct)
    {
        response.Headers.CacheControl = "private, no-store";
        response.Headers.XContentTypeOptions = "nosniff";
        var file = await db.FileAssets.AsNoTracking().SingleOrDefaultAsync(f => f.Id == id, ct).ConfigureAwait(false);
        if (file is null || file.IsDeleted || file.Visibility != Visibility.Private ||
            file.Status != FileAssetStatus.Available || file.ScanStatus != ScanStatus.Clean ||
            file.SizeBytes is < 16 or > 20971520 || file.ContentType != "application/pdf" ||
            policies.Resolve(file.OwnerType) is not ISealedFilePolicy policy)
            return Results.NotFound();

        var context = new FileAccessContext(id, file.OwnerType, file.OwnerId, file.CreatedByUserId, (int)file.Visibility);
        var expected = await policy.AuthorizedDigestAsync(context, user.GetUserId().ToString(), ct).ConfigureAwait(false);
        if (string.IsNullOrEmpty(expected)) return Results.NotFound();

        var obj = await storage.DownloadAsync(file.StorageKey, ct).ConfigureAwait(false);
        if (obj is null) return Results.NotFound();
        await using var stream = obj.Stream;
        if (obj.ContentLength != file.SizeBytes || obj.ContentType != file.ContentType) return Results.NotFound();
        var bytes = new byte[file.SizeBytes];
        await stream.ReadExactlyAsync(bytes, ct).ConfigureAwait(false);
        if (!string.Equals(Convert.ToHexString(SHA256.HashData(bytes)), expected, StringComparison.Ordinal))
            return Results.Conflict();
        return Results.File(bytes, file.ContentType, "letter.pdf");
    }
}
