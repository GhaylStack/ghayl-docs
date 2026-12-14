using FluentValidation;
using GhaylDocs.Framework.Persistence;
using System.Net;
using System.Security.Cryptography;
using GhaylDocs.Framework.Core.Context;
using GhaylDocs.Framework.Core.Exceptions;
using GhaylDocs.Framework.Storage.Services;
using GhaylDocs.Modules.Files.Contracts.v1.Commands;
using GhaylDocs.Modules.Files.Contracts.v1.DTOs;
using GhaylDocs.Modules.Files.Domain;
using GhaylDocs.Modules.Files.Services;
using Mediator;
using Microsoft.Extensions.Hosting;
using UglyToad.PdfPig;

namespace GhaylDocs.Modules.Files.Features.v1.FinalizeUpload;

// Internal mediator operation. The original presigned PUT must never target the registered bytes.
public sealed class SealLetterCommandHandler(FileStorageRelocator relocator, IStorageService storage,
    AmbientDbTransactionRegistry transactions, IHostEnvironment environment, IFileScanner scanner, ICurrentUser user, FileAccessPolicyRegistry policies) : ICommandHandler<SealLetterCommand, string>
{
    // Parse only the immutable copy after screening. Markers alone do not establish a page tree.
    private static bool HasReadablePages(byte[] bytes, CancellationToken cancellationToken)
    {
        try
        {
            using var document = PdfDocument.Open(bytes, ParsingOptions.LenientParsingOff);
            if (document.IsEncrypted || document.NumberOfPages < 1) return false;
            for (var index = 1; index <= document.NumberOfPages; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var page = document.GetPage(index);
                if (!double.IsFinite(page.Width) || !double.IsFinite(page.Height) ||
                    page.Width <= 0 || page.Height <= 0) return false;
            }
            return true;
        }
        catch (Exception ex) when (ex is not (OperationCanceledException or OutOfMemoryException))
        {
            // Invalid input must abort the copy without exposing parser details.
            return false;
        }
    }

    private static CustomException Invalid() => new("Invalid private PDF.", (IEnumerable<string>?)null, HttpStatusCode.Conflict);

    public async ValueTask<string> Handle(SealLetterCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (scanner is NoOpFileScanner && !environment.IsDevelopment()) throw Invalid();
        var actor = user.GetUserId().ToString();
        var policy = policies.Resolve("WorkflowRequest") ?? throw new ForbiddenException();
        if (!await policy.CanAttachAsync(command.RequestId, actor, cancellationToken).ConfigureAwait(false))
            throw new ForbiddenException();
        string? digest = null;
        await relocator.SealAsync(command.FileId, transactions, async (asset, ct) =>
        {
            if (asset.IsDeleted || asset.OwnerType != "WorkflowRequest" || asset.OwnerId != command.RequestId ||
                asset.Visibility != Visibility.Private || asset.Status != FileAssetStatus.Available ||
                asset.ScanStatus != ScanStatus.Clean ||
                asset.SizeBytes is < 16 or > 20971520 || !asset.ContentType.Equals("application/pdf", StringComparison.OrdinalIgnoreCase))
                throw Invalid();
            // Check the staging object under the file lock. The copy still needs independent verification.
            var source = await storage.HeadObjectAsync(asset.StorageKey, ct).ConfigureAwait(false);
            if (source?.SizeBytes != asset.SizeBytes || !string.Equals(source.ContentType, asset.ContentType, StringComparison.OrdinalIgnoreCase))
                throw Invalid();
        }, async (asset, key, ct) =>
        {
            var head = await storage.HeadObjectAsync(key, ct).ConfigureAwait(false);
            if (head?.SizeBytes != asset.SizeBytes || !string.Equals(head.ContentType, asset.ContentType, StringComparison.OrdinalIgnoreCase)
                || await scanner.ScanAsync(key, ct).ConfigureAwait(false) != ScanStatus.Clean) throw Invalid();
            var file = await storage.DownloadAsync(key, ct).ConfigureAwait(false) ?? throw Invalid();
            await using var stream = file.Stream;
            var bytes = new byte[(int)asset.SizeBytes];
            await stream.ReadExactlyAsync(bytes, ct).ConfigureAwait(false);
            if (!bytes.AsSpan().StartsWith("%PDF-"u8) || !((ReadOnlySpan<byte>)bytes).TrimEnd(" \r\n\t"u8).EndsWith("%%EOF"u8))
                throw Invalid();
            if (!HasReadablePages(bytes, ct)) throw Invalid();
            digest = Convert.ToHexString(SHA256.HashData(bytes));
        }, cancellationToken).ConfigureAwait(false);
        return digest ?? throw Invalid();
    }
}

public sealed class SealLetterCommandValidator : AbstractValidator<SealLetterCommand>
{
    public SealLetterCommandValidator()
    {
        RuleFor(x => x.FileId).NotEmpty();
        RuleFor(x => x.RequestId).NotEmpty();
    }
}
