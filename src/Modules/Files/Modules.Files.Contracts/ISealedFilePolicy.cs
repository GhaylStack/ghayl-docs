namespace GhaylDocs.Modules.Files.Contracts;

/// <summary>Owner verifies access and supplies the digest of an immutable private document version.</summary>
public interface ISealedFilePolicy : IFileAccessPolicy
{
    Task<string?> AuthorizedDigestAsync(FileAccessContext context, string currentUserId, CancellationToken cancellationToken);
    Task<bool> AcceptUploadAsync(Guid? ownerId, string extension, long bytes, CancellationToken cancellationToken);
}
