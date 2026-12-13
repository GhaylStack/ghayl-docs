using System.Collections.ObjectModel;
using GhaylDocs.Framework.Core.Context;
using GhaylDocs.Framework.Core.Exceptions;
using GhaylDocs.Framework.Persistence;
using GhaylDocs.Framework.Storage.Services;
using GhaylDocs.Modules.Files.Contracts.v1.DTOs;
using GhaylDocs.Modules.Files.Contracts.v1.Queries;
using GhaylDocs.Modules.Files.Data;
using GhaylDocs.Modules.Files.Domain;
using GhaylDocs.Modules.Files.Features.v1.Internal;
using GhaylDocs.Modules.Files.Services;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace GhaylDocs.Modules.Files.Features.v1.ListMyFiles;

public sealed class ListMyFilesQueryHandler(
    FilesDbContext db,
    ICurrentUser currentUser,
    IStorageService storage, FileAccessPolicyRegistry? policies = null)
    : IQueryHandler<ListMyFilesQuery, ReadOnlyCollection<FileAssetDto>>
{
    public async ValueTask<ReadOnlyCollection<FileAssetDto>> Handle(ListMyFilesQuery q, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(q);
        var userId = currentUser.GetUserId().ToString();
        if (string.IsNullOrEmpty(userId) || userId == Guid.Empty.ToString())
        {
            throw new UnauthorizedException("no current user").Localized("Error.NoCurrentUser");
        }

        var page = Math.Max(1, q.Page);
        var pageSize = Math.Clamp(q.PageSize, 1, 100);

        string[] privateOwners = policies?.GetPrivateOwners() ?? [];
        var rows = await db.FileAssets.AsNoTracking()
            .Where(f => !privateOwners.Contains(f.OwnerType) && f.CreatedByUserId == userId && f.Status == FileAssetStatus.Available)
            .OrderByDescending(f => f.CreatedAtUtc)
            .Skip(PaginationExtensions.GetOffset(page, pageSize))
            .Take(pageSize)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        // Seed publicUrl for public files so the preview dialog can paint the image
        // immediately from the list data, without waiting on a metadata refetch to mint it.
        return rows
            .Select(f => FileAssetMapper.ToDto(
                f,
                f.Visibility == Visibility.Public ? storage.BuildPublicUrl(f.StorageKey) : null))
            .ToList()
            .AsReadOnly();
    }
}
