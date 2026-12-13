using Finbuckle.MultiTenant;
using Finbuckle.MultiTenant.Abstractions;
using GhaylDocs.Framework.Shared.Multitenancy;
using GhaylDocs.Framework.Storage.Services;
using GhaylDocs.Modules.Files.Domain;
using GhaylDocs.Modules.Files.Services;
using GhaylDocs.Modules.Workflows.Contracts.v1;
using Integration.Tests.Infrastructure;
using Microsoft.AspNetCore.TestHost;

namespace Integration.Tests.Tests.Workflows;

public sealed partial class WorkflowTests
{
    [Fact]
    public async Task Docs_sealing_rejects_failed_scan_lost_copy_response_and_survives_failed_cleanup()
    {
        using var admin = await _auth.CreateRootAdminClientAsync();
        var path = await PathAsync(admin, await NewUnitAsync(admin), await ActorAsync(admin));
        var command = new CreateLetterCommand(path, Guid.NewGuid(), "Storage", "Registry", "00017",
            new DateOnly(2032, 2, 29), null);
        var id = await PostAsync(admin, "docs", command);
        var unrelated = await PostAsync(admin, "docs", command with { SubmissionKey = Guid.NewGuid() });
        var bytes = "%PDF-1.7\n1 0 obj << /Type /Catalog >> endobj\n%%EOF"u8.ToArray();
        var upload = await UploadLetterAsync(admin, id, bytes);
        var fileId = upload.FileAssetId;
        var attach = new { id, fileId, expectedRevision = 1 };
        var route = $"{Base}/requests/attachments";
        (await admin.PostAsJsonAsync(route, new { id = unrelated, fileId, expectedRevision = 1 }))
            .StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await admin.PostAsJsonAsync("/api/v1/files/upload-url", new { ownerType = "WorkflowRequest", ownerId = id,
            fileName = "letter.pdf", contentType = "application/pdf", sizeBytes = bytes.Length, visibility = 0, category = "Document" }))
            .StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await admin.PostAsJsonAsync("/api/v1/files/upload-url", new { ownerType = "WorkflowRequest", ownerId = id,
            fileName = "letter.pdf", contentType = "application/pdf", sizeBytes = 20971521, visibility = 1, category = "Document" }))
            .StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await admin.GetAsync($"/api/v1/files/{fileId}/letter")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        using var scope = factory.Services.CreateScope();
        var services = scope.ServiceProvider;
        var tenant = await services.GetRequiredService<IMultiTenantStore<AppTenantInfo>>().GetAsync(TestConstants.RootTenantId);
        services.GetRequiredService<IMultiTenantContextSetter>().MultiTenantContext = new MultiTenantContext<AppTenantInfo>(tenant);
        var storage = services.GetRequiredService<IStorageService>();
        var failures = new InterruptedStorage(storage);
        var scanner = new TestScanner();
        using var host = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(collection =>
        {
            collection.AddSingleton<IFileScanner>(scanner);
            collection.AddSingleton<IStorageService>(failures);
        }));
        using var client = host.CreateClient();
        client.DefaultRequestHeaders.Authorization = admin.DefaultRequestHeaders.Authorization;
        client.DefaultRequestHeaders.Add("tenant", TestConstants.RootTenantId);
        foreach (var status in new[] { ScanStatus.NotScanned, ScanStatus.Infected, ScanStatus.ScanFailed })
        {
            scanner.Status = status;
            (await client.PostAsJsonAsync(route, attach)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
            (await storage.ExistsAsync(failures.Destination.ShouldNotBeNull())).ShouldBeFalse();
        }
        scanner.Status = ScanStatus.Clean;
        failures.LoseResponse = true;
        foreach (bool failDelete in new[] { false, true })
        {
            failures.FailDelete = failDelete;
            (await client.PostAsJsonAsync(route, attach)).IsSuccessStatusCode.ShouldBeFalse();
            var copy = failures.Destination.ShouldNotBeNull();
            copy.ShouldStartWith("private/tenants/root/");
            (await storage.ExistsAsync(copy)).ShouldBe(failDelete);
            var row = (await admin.GetFromJsonAsync<List<LetterDto>>($"{Base}/docs?requestId={id}"))!.Single();
            row.Request.Revision.ShouldBe(1);
            row.Versions.ShouldBeEmpty();
            (await admin.GetAsync($"/api/v1/files/{fileId}/url")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
            if (failDelete)
            {
                await services.GetRequiredService<FileStorageRelocator>().DeleteIfUnreferencedAsync(fileId, copy);
                (await storage.ExistsAsync(copy)).ShouldBeFalse();
            }
        }
        await PostAsync(admin, "requests/attachments", attach);
        (await admin.GetFromJsonAsync<List<LetterDto>>($"{Base}/docs?requestId={id}"))!.Single()
            .Versions.Single().FileId.ShouldBe(fileId);
    }

    private sealed class TestScanner : IFileScanner
    {
        public ScanStatus Status { get; set; }
        public ValueTask<ScanStatus> ScanAsync(string storageKey, CancellationToken cancellationToken = default)
            => ValueTask.FromResult(Status);
    }

    private sealed class InterruptedStorage(IStorageService inner) : IStorageService
    {
        public bool LoseResponse { get; set; }
        public bool FailDelete { get; set; }
        public string? Destination { get; private set; }

        public async Task CopyAsync(string sourceKey, string destinationKey, CancellationToken cancellationToken = default)
        {
            await inner.CopyAsync(sourceKey, destinationKey, cancellationToken);
            Destination = destinationKey;
            if (LoseResponse) throw new IOException("Lost storage response");
        }

        public Task RemoveAsync(string path, CancellationToken cancellationToken = default) =>
            FailDelete ? throw new IOException("Delete unavailable") : inner.RemoveAsync(path, cancellationToken);
        public Task<string> UploadAsync<T>(GhaylDocs.Framework.Shared.Storage.FileUploadRequest request, GhaylDocs.Framework.Storage.FileType fileType, CancellationToken cancellationToken = default)
            where T : class => inner.UploadAsync<T>(request, fileType, cancellationToken);
        public Task<GhaylDocs.Framework.Storage.DTOs.FileDownloadResponse?> DownloadAsync(string path, CancellationToken cancellationToken = default) => inner.DownloadAsync(path, cancellationToken);
        public Task<bool> ExistsAsync(string path, CancellationToken cancellationToken = default) => inner.ExistsAsync(path, cancellationToken);
        public Task<long> GetSizeAsync(string path, CancellationToken cancellationToken = default) => inner.GetSizeAsync(path, cancellationToken);
        public Task<GhaylDocs.Framework.Shared.Storage.PresignedUploadUrl> GenerateUploadUrlAsync(string storageKey, string contentType, long maxBytes, TimeSpan ttl, CancellationToken cancellationToken = default)
            => inner.GenerateUploadUrlAsync(storageKey, contentType, maxBytes, ttl, cancellationToken);
        public Task<Uri> GenerateDownloadUrlAsync(string storageKey, TimeSpan ttl, string? responseContentDisposition = null, CancellationToken cancellationToken = default)
            => inner.GenerateDownloadUrlAsync(storageKey, ttl, responseContentDisposition, cancellationToken);
        public Task<GhaylDocs.Framework.Shared.Storage.StoredObjectMetadata?> HeadObjectAsync(string storageKey, CancellationToken cancellationToken = default) => inner.HeadObjectAsync(storageKey, cancellationToken);
        public string BuildPublicUrl(string storageKey) => inner.BuildPublicUrl(storageKey);
    }

}
