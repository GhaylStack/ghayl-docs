using GhaylDocs.Modules.Workflows.Features;
using Microsoft.AspNetCore.TestHost;
using GhaylDocs.Modules.Auditing.Contracts;
using Microsoft.AspNetCore.Routing;
using P = GhaylDocs.Modules.Workflows.Contracts.WorkflowPermissions;
using Finbuckle.MultiTenant;
using Finbuckle.MultiTenant.Abstractions;
using GhaylDocs.Framework.Shared.Multitenancy;
using GhaylDocs.Framework.Storage.Services;
using GhaylDocs.Modules.Files.Data;
using GhaylDocs.Modules.Files.Contracts.v1.DTOs;
using GhaylDocs.Modules.Workflows.Contracts.v1;
using Integration.Tests.Infrastructure;
using Integration.Tests.Infrastructure.Extensions;

namespace Integration.Tests.Tests.Workflows;

public sealed partial class WorkflowTests
{
    private static byte[] LetterPdf(int version) =>
        File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Letters", $"sample-{version}.pdf"));

    [Fact]
    public void Docs_file_and_workflow_activity_omits_bodies_but_preserves_audit_events()
    {
        var routes = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>();
        foreach (var segment in new[] { "/files/", "/workflows/" })
        {
            var endpoints = routes.Where(e => e.RoutePattern.RawText?.Contains(segment, StringComparison.Ordinal) == true).ToArray();
            endpoints.ShouldNotBeEmpty();
            foreach (var endpoint in endpoints)
                endpoint.Metadata.GetMetadata<NoAuditAttribute>().ShouldNotBeNull().BodyOnly.ShouldBeTrue();
        }
    }

    [Fact]
    public async Task Docs_draft_retries_are_atomic_and_foreign_tenants_cannot_access_the_record()
    {
        using var admin = await _auth.CreateRootAdminClientAsync();
        var path = await PathAsync(admin, await NewUnitAsync(admin), await ActorAsync(admin), preventSelf: true);
        var command = new CreateLetterCommand(path, Guid.NewGuid(), "Synthetic", "مؤسسة", "A-001", new DateOnly(2031, 4, 3), null);
        var ids = await Task.WhenAll(PostAsync(admin, "docs", command), PostAsync(admin, "docs", command));
        ids[0].ShouldBe(ids[1]);
        var unique = Guid.NewGuid().ToString("N");
        var distinct = command with { Subject = unique + " خِطاب ١٢", Reference = "0007" };
        await Task.WhenAll(PostAsync(admin, "docs", distinct with { SubmissionKey = Guid.NewGuid() }),
            PostAsync(admin, "docs", distinct with { SubmissionKey = Guid.NewGuid() }));
        var matches = await admin.GetFromJsonAsync<List<LetterDto>>($"{Base}/docs?outgoing=false&search={unique}%20خطاب%2012");
        matches!.Select(x => x.Number).Distinct().Count().ShouldBe(2);
        matches!.All(x => x.Reference == "0007").ShouldBeTrue();
        var url = $"{Base}/docs?requestId={ids[0]}";
        var rows = await admin.GetFromJsonAsync<List<LetterDto>>(url);
        rows!.Single().Request.Status.ShouldBe("Draft");
        admin.DefaultRequestHeaders.Add("Idempotency-Key", Guid.NewGuid().ToString("N"));
        (await PostAsync(admin, "docs", command)).ShouldBe(ids[0]);
        (await admin.PostAsJsonAsync($"{Base}/docs", command with { Subject = "Another" }))
            .StatusCode.ShouldBe(HttpStatusCode.Conflict);
        admin.DefaultRequestHeaders.Remove("Idempotency-Key");
        (await admin.PostAsJsonAsync($"{Base}/requests", new CreateWorkflowRequestCommand(path, "Spoof", "GhaylDocs", "X")))
            .StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await ActAsync(admin, ids[0], 1, "Submit")).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await admin.PostAsJsonAsync($"{Base}/docs", command with { SubmissionKey = Guid.NewGuid(), ReplyTo = rows!.Single().Id }))
            .StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var tenant = "wf" + Guid.NewGuid().ToString("N")[..10];
        string email = tenant + "@example.com";
        (await admin.PostAsJsonAsync(TestConstants.TenantsBasePath, new { id = tenant, name = tenant, adminEmail = email,
            adminPassword = TestConstants.DefaultPassword, issuer = tenant })).EnsureSuccessStatusCode();
        await TenantProvisioningWait.WaitForProvisioningAsync(admin, tenant);
        using var other = await _auth.CreateAuthenticatedClientAsync(email, TestConstants.DefaultPassword, tenant);
        (await other.GetAsync(url)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await other.PostAsJsonAsync($"{Base}/docs", command)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Docs_retention_holds_compose_and_export_only_the_approved_manifest()
    {
        using var admin = await _auth.CreateRootAdminClientAsync();
        var unit = await NewUnitAsync(admin);
        var (reviewerId, email) = await _scenario.CreateUserAsync(admin, P.Approve, "Permissions.Files.View");
        await ScopeAsync(admin, unit, reviewerId, P.Approve);
        using var reviewer = await _auth.CreateAuthenticatedClientAsync(email, TestConstants.DefaultPassword);
        var path = await PathAsync(admin, unit, reviewerId, preventSelf: true);
        var command = new CreateLetterCommand(path, Guid.NewGuid(), "Synthetic", "مؤسسة", "A-001", new DateOnly(2031, 4, 3), null);
        var id = await PostAsync(admin, "docs", command);
        var url = $"{Base}/docs?requestId={id}";
        (await reviewer.GetAsync(url)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var bytes = LetterPdf(1);
        var signed = await UploadLetterAsync(admin, id, bytes);
        await PostAsync(admin, "requests/attachments", new { id, fileId = signed.FileAssetId, expectedRevision = 1 });
        (await ActAsync(admin, id, 2, "Submit")).EnsureSuccessStatusCode();
        var record = (await reviewer.GetFromJsonAsync<List<LetterDto>>(url))!.Single();
        record.Request.Status.ShouldBe("Pending");
        record.Versions.Single().Digest.ShouldBe(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)));
        (await admin.GetAsync($"/api/v1/files/{signed.FileAssetId}/url")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        using var download = await reviewer.GetAsync($"/api/v1/files/{signed.FileAssetId}/letter");
        download.Headers.CacheControl!.NoStore.ShouldBeTrue();
        (await download.Content.ReadAsByteArrayAsync()).ShouldBe(bytes);
        (await ActAsync(reviewer, id, 4, "Approve")).EnsureSuccessStatusCode();
        (await DetailsAsync(admin, id)).Request.Status.ShouldBe("Approved");
        var gate = $"{Base}/docs/govern";
        var declare = new GovernLetterCommand(id, 5, "DeclareRecord", "approved reference", "TEST-01", 7, "Close");
        (await reviewer.PostAsJsonAsync(gate, declare)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await admin.PostAsJsonAsync(gate, declare)).EnsureSuccessStatusCode();
        (await admin.PostAsJsonAsync(gate, declare)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var hold = new GovernLetterCommand(id, 6, "HoldRecord", "first");
        var race = await Task.WhenAll(admin.PostAsJsonAsync(gate, hold), admin.PostAsJsonAsync(gate, hold));
        race.Count(r => r.IsSuccessStatusCode).ShouldBe(1);
        race.Count(r => r.StatusCode == HttpStatusCode.Conflict).ShouldBe(1);
        (await admin.PostAsJsonAsync(gate, hold with { ExpectedRevision = 7, Reason = "second" })).EnsureSuccessStatusCode();
        async Task<GovernanceDto> State() => (await admin.GetFromJsonAsync<List<LetterDto>>(url))!.Single().Governance!;
        var state = await State();
        state.Due.ShouldBeNull();
        state.Holds.Count.ShouldBe(2);
        var lift = new GovernLetterCommand(id, 8, "LiftHold", "authorized", HoldId: state.Holds[0].Id);
        (await admin.PostAsJsonAsync(gate, lift)).EnsureSuccessStatusCode();
        (await admin.PostAsJsonAsync(gate, lift with { ExpectedRevision = 9 })).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var export = new GovernLetterCommand(id, 9, "ExportRecord", "index");
        (await admin.PostAsJsonAsync(gate, export)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await admin.PostAsJsonAsync(gate, lift with { ExpectedRevision = 9, HoldId = state.Holds[1].Id })).EnsureSuccessStatusCode();
        (await admin.PostAsJsonAsync($"{Base}/docs/track", new TrackLetterCommand(id, 10, "Close", Reason: "done"))).EnsureSuccessStatusCode();
        (await State()).Due.ShouldNotBeNull();
        (await reviewer.PostAsJsonAsync(gate, new GovernLetterCommand(id, 11, "ReviewRecord", "early"))).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        using var manifest = await admin.PostAsJsonAsync(gate, export with { ExpectedRevision = 11 });
        manifest.EnsureSuccessStatusCode();
        manifest.Headers.CacheControl!.NoStore.ShouldBeTrue();
        (await manifest.Content.ReadFromJsonAsync<GovernanceReceipt>())!.Digests.Single().ShouldBe(record.Versions.Single().Digest);

        // Advance only the command clock. Authorization and JWT lifetimes remain real.
        var clock = new RegisterClock { Instant = DateTimeOffset.UtcNow.AddDays(14) };
        using var host = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddScoped(sp => ActivatorUtilities.CreateInstance<WorkflowWriter>(sp, clock))));
        using var independent = host.CreateClient();
        independent.DefaultRequestHeaders.Authorization = reviewer.DefaultRequestHeaders.Authorization;
        independent.DefaultRequestHeaders.Add("tenant", TestConstants.RootTenantId);
        using var manager = host.CreateClient();
        manager.DefaultRequestHeaders.Authorization = admin.DefaultRequestHeaders.Authorization;
        manager.DefaultRequestHeaders.Add("tenant", TestConstants.RootTenantId);
        var review = new GovernLetterCommand(id, 12, "ReviewRecord", "review after due date");
        (await manager.PostAsJsonAsync(gate, review)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await independent.PostAsJsonAsync(gate, review)).EnsureSuccessStatusCode();
        (await State()).Decision.ShouldBe("ReviewRecord");
        (await manager.PostAsJsonAsync(gate, hold with { ExpectedRevision = 13, Reason = "new matter" })).EnsureSuccessStatusCode();
        var frozen = await State();
        frozen.Decision.ShouldBeNull();
        (await independent.PostAsJsonAsync(gate, review with { ExpectedRevision = 14 })).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await manager.PostAsJsonAsync(gate, lift with { ExpectedRevision = 14, HoldId = frozen.Holds.Single().Id })).EnsureSuccessStatusCode();
        (await independent.PostAsJsonAsync(gate, review with { ExpectedRevision = 15, Action = "RetainRecord" })).EnsureSuccessStatusCode();
        (await State()).Decision.ShouldBe("RetainRecord");
    }

    [Theory]
    [InlineData("Close")]
    [InlineData("DeclareRecord")]
    public async Task Docs_declaration_receipt_includes_due_date_for_an_immediate_or_past_trigger(string trigger)
    {
        using var admin = await _auth.CreateRootAdminClientAsync();
        var unit = await NewUnitAsync(admin);
        var (reviewerId, email) = await _scenario.CreateUserAsync(admin, P.Approve, "Permissions.Files.View");
        await ScopeAsync(admin, unit, reviewerId, P.Approve);
        using var reviewer = await _auth.CreateAuthenticatedClientAsync(email, TestConstants.DefaultPassword);
        var path = await PathAsync(admin, unit, reviewerId, preventSelf: true);
        var id = await PostAsync(admin, "docs", new CreateLetterCommand(path, Guid.NewGuid(), "Retention", "Office", "T-01", new DateOnly(2031, 4, 3), null));
        var signed = await UploadLetterAsync(admin, id, LetterPdf(1));
        await PostAsync(admin, "requests/attachments", new { id, fileId = signed.FileAssetId, expectedRevision = 1 });
        (await ActAsync(admin, id, 2, "Submit")).EnsureSuccessStatusCode();
        (await ActAsync(reviewer, id, 4, "Approve")).EnsureSuccessStatusCode();
        if (trigger == "Close")
            (await admin.PostAsJsonAsync($"{Base}/docs/track", new TrackLetterCommand(id, 5, "Close", Reason: "complete"))).EnsureSuccessStatusCode();
        var declare = new GovernLetterCommand(id, trigger == "Close" ? 6 : 5, "DeclareRecord", "reference", "TEST-02", 10, trigger);
        using var response = await admin.PostAsJsonAsync($"{Base}/docs/govern", declare);
        response.EnsureSuccessStatusCode();
        var due = (await response.Content.ReadFromJsonAsync<GovernanceReceipt>())!.Due;
        due.ShouldNotBeNull();
        var saved = (await admin.GetFromJsonAsync<List<LetterDto>>($"{Base}/docs?requestId={id}"))!.Single();
        saved.Governance!.Due.ShouldBe(due);
    }

    [Fact]
    public async Task Docs_reviewer_can_read_and_approve_only_after_submission()
    {
        using var admin = await _auth.CreateRootAdminClientAsync();
        var unit = await NewUnitAsync(admin);
        var (reviewerId, email) = await _scenario.CreateUserAsync(admin, P.Approve, "Permissions.Files.View");
        await ScopeAsync(admin, unit, reviewerId, P.Approve);
        using var reviewer = await _auth.CreateAuthenticatedClientAsync(email, TestConstants.DefaultPassword);
        var path = await PathAsync(admin, unit, reviewerId, preventSelf: true);
        var command = new CreateLetterCommand(path, Guid.NewGuid(), "Synthetic", "مؤسسة", "A-001", new DateOnly(2031, 4, 3), null);
        var id = await PostAsync(admin, "docs", command);
        var url = $"{Base}/docs?requestId={id}";
        (await reviewer.GetAsync(url)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var bytes = LetterPdf(1);
        var signed = await UploadLetterAsync(admin, id, bytes);
        await PostAsync(admin, "requests/attachments", new { id, fileId = signed.FileAssetId, expectedRevision = 1 });
        (await ActAsync(admin, id, 2, "Submit")).EnsureSuccessStatusCode();
        var record = (await reviewer.GetFromJsonAsync<List<LetterDto>>(url))!.Single();
        record.Request.Status.ShouldBe("Pending");
        record.Versions.Single().Digest.ShouldBe(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)));
        (await admin.GetAsync($"/api/v1/files/{signed.FileAssetId}/url")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        using var download = await reviewer.GetAsync($"/api/v1/files/{signed.FileAssetId}/letter");
        download.Headers.CacheControl!.NoStore.ShouldBeTrue();
        (await download.Content.ReadAsByteArrayAsync()).ShouldBe(bytes);
        (await ActAsync(reviewer, id, 4, "Approve")).EnsureSuccessStatusCode();
        (await DetailsAsync(admin, id)).Request.Status.ShouldBe("Approved");
        var other = await PathAsync(admin, await NewUnitAsync(admin), await ActorAsync(admin));
        (await admin.PostAsJsonAsync($"{Base}/docs", command with
        {
            SubmissionKey = Guid.NewGuid(), ReplyTo = record.Id, VersionId = other
        })).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var reply = await PostAsync(admin, "docs", command with { SubmissionKey = Guid.NewGuid(), ReplyTo = record.Id });
        var outgoing = (await admin.GetFromJsonAsync<List<LetterDto>>($"{Base}/docs?requestId={reply}"))!.Single();
        outgoing.ReplyTo.ShouldBe(record.Id);
        outgoing.Id.ShouldNotBe(record.Id);
        outgoing.ParentNumber.ShouldBe(record.Number);
        outgoing.ParentDue.ShouldBe(record.Due);
        outgoing.Number.ShouldStartWith("OUT-");
        var (recipient, address) = await _scenario.CreateUserAsync(admin, P.Request);
        using var staff = await _auth.CreateAuthenticatedClientAsync(address, TestConstants.DefaultPassword);
        var refer = new TrackLetterCommand(id, 5, "Refer", recipient);
        (await admin.PostAsJsonAsync($"{Base}/docs/track", refer)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        await ScopeAsync(admin, unit, recipient, P.Request);
        await PostAsync(admin, "docs/track", refer);
        (await admin.PostAsJsonAsync($"{Base}/docs/track", refer)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await staff.GetAsync(url)).EnsureSuccessStatusCode();
        var acknowledgment = new TrackLetterCommand(id, 6, "Acknowledge");
        await PostAsync(staff, "docs/track", acknowledgment);
        await PostAsync(staff, "docs/track", acknowledgment);
        (await DetailsAsync(admin, id)).History.Count(d => d.Action == "Acknowledge").ShouldBe(1);
        await PostAsync(admin, "docs/track", new TrackLetterCommand(id, 7, "Close", Reason: "Resolved"));
        (await admin.GetFromJsonAsync<List<LetterDto>>(url))!.Single().Closed.ShouldBeTrue();
    }

    [Fact]
    public async Task Docs_private_versions_reject_spoofed_bytes_stale_writes_and_unauthorized_search()
    {
        using var admin = await _auth.CreateRootAdminClientAsync();
        var unit = await NewUnitAsync(admin);
        var path = await PathAsync(admin, unit, await ActorAsync(admin));
        var command = new CreateLetterCommand(path, Guid.NewGuid(), "Versions", "جهة", "00017",
            new DateOnly(2025, 2, 1), null, ResponseRequired: true);
        var id = await PostAsync(admin, "docs", command);
        var bad = await UploadLetterAsync(admin, id, "This is a text file pretending to be a PDF"u8.ToArray());
        async Task<HttpStatusCode> Attach(Guid fileId, int expectedRevision)
        {
            using var response = await admin.PostAsJsonAsync($"{Base}/requests/attachments", new { id, fileId, expectedRevision });
            return response.StatusCode;
        }
        (await Attach(bad.FileAssetId, 1)).ShouldBe(HttpStatusCode.Conflict);
        var catalogOnly = await UploadLetterAsync(admin, id,
            "%PDF-1.7\n1 0 obj << /Type /Catalog >> endobj\n%%EOF"u8.ToArray());
        (await Attach(catalogOnly.FileAssetId, 1)).ShouldBe(HttpStatusCode.Conflict);
        var first = LetterPdf(1);
        var second = LetterPdf(2);
        var original = await UploadLetterAsync(admin, id, first);
        var correction = await UploadLetterAsync(admin, id, second);
        var originalUrl = $"/api/v1/files/{original.FileAssetId}/url";
        (await admin.GetAsync(originalUrl)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await Attach(original.FileAssetId, 1)).ShouldBe(HttpStatusCode.OK);
        (await Attach(correction.FileAssetId, 1)).ShouldBe(HttpStatusCode.Conflict);
        (await Attach(correction.FileAssetId, 2)).ShouldBe(HttpStatusCode.OK);
        var url = $"{Base}/docs?requestId={id}";
        var versions = (await admin.GetFromJsonAsync<List<LetterDto>>(url))!.Single().Versions;
        versions.Select(v => v.Version).ShouldBe([1, 2]);
        versions[0].Digest.ShouldBe(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(first)));
        versions[1].Digest.ShouldBe(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(second)));
        var phrase = Guid.NewGuid().ToString("N");
        var index = new IndexLetterCommand(id, original.FileAssetId, 3, versions[0].Digest, phrase);
        await PostAsync(admin, "docs/index", index);
        var search = $"{Base}/docs?search={phrase}";
        (await admin.GetFromJsonAsync<List<LetterDto>>(search))!.Single().Request.Id.ShouldBe(id);
        var (_, address) = await _scenario.CreateUserAsync(admin, P.Request, "Permissions.Files.View");
        using var outsider = await _auth.CreateAuthenticatedClientAsync(address, TestConstants.DefaultPassword);
        (await outsider.GetFromJsonAsync<List<LetterDto>>(search))!.ShouldBeEmpty();
        (await outsider.GetAsync(url)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await outsider.GetAsync($"/api/v1/files/{original.FileAssetId}/url")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await outsider.GetAsync($"/api/v1/files/{original.FileAssetId}/letter")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await admin.DeleteAsync($"/api/v1/files/{original.FileAssetId}")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await ActAsync(admin, id, 4, "Submit")).EnsureSuccessStatusCode();
        (await ActAsync(admin, id, 6, "Approve")).EnsureSuccessStatusCode();
        var close = new TrackLetterCommand(id, 7, "Close", Reason: "Missing reply");
        (await admin.PostAsJsonAsync($"{Base}/docs/track", close)).StatusCode.ShouldBe(HttpStatusCode.Conflict);

        var (recipient, staffEmail) = await _scenario.CreateUserAsync(admin, P.Request, "Permissions.Files.View", "Permissions.Files.Upload");
        var grant = await OrganizationScenario.PostIdAsync(admin, $"units/{unit}/grants", new { id = unit,
            userId = recipient, permission = P.Request, includeDescendants = false, validFromUtc = DateTimeOffset.UtcNow.AddHours(-1) });
        using var staff = await _auth.CreateAuthenticatedClientAsync(staffEmail, TestConstants.DefaultPassword);
        await PostAsync(admin, "docs/track", new TrackLetterCommand(id, 7, "Refer", recipient));
        await PostAsync(staff, "docs/track", new TrackLetterCommand(id, 8, "Acknowledge"));
        foreach (var version in versions)
        {
            (await staff.GetAsync($"/api/v1/files/{version.FileId}/url")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
            var bytes = await staff.GetByteArrayAsync($"/api/v1/files/{version.FileId}/letter");
            Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)).ShouldBe(version.Digest);
        }
        var parent = (await staff.GetFromJsonAsync<List<LetterDto>>(url))!.Single();
        var reply = await PostAsync(staff, "docs", command with
        {
            SubmissionKey = Guid.NewGuid(), ResponseRequired = false, ReplyTo = parent.Id
        });
        var answer = await UploadLetterAsync(staff, reply, second);
        await PostAsync(staff, "requests/attachments", new { id = reply, fileId = answer.FileAssetId, expectedRevision = 1 });
        (await ActAsync(staff, reply, 2, "Submit")).EnsureSuccessStatusCode();
        var resolved = new TrackLetterCommand(id, 9, "Close", Reason: "Approved staff reply");
        (await admin.PostAsJsonAsync($"{Base}/docs/track", resolved)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await ActAsync(admin, reply, 4, "Approve")).EnsureSuccessStatusCode();
        await PostAsync(admin, "docs/track", resolved);
        (await admin.GetFromJsonAsync<List<LetterDto>>(url))!.Single().Closed.ShouldBeTrue();
        (await admin.PostAsync($"/api/v1/organizations/units/{unit}/grants/{grant}/revoke", null)).EnsureSuccessStatusCode();
        foreach (var version in versions)
            (await staff.GetAsync($"/api/v1/files/{version.FileId}/letter")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var history = (await DetailsAsync(admin, id)).History;
        history.Where(d => d.Action == "AttachVersion").Select(d => d.Comment).ShouldBe(["1", "2"]);
    }

    [Fact]
    public async Task Docs_missing_staged_object_leaves_no_version_and_a_fresh_upload_can_retry()
    {
        using var admin = await _auth.CreateRootAdminClientAsync();
        var path = await PathAsync(admin, await NewUnitAsync(admin), await ActorAsync(admin));
        var id = await PostAsync(admin, "docs", new CreateLetterCommand(path, Guid.NewGuid(), "Recovery",
            "جهة", "00017", new DateOnly(2031, 4, 3), null));
        var bytes = LetterPdf(1);
        var upload = await UploadLetterAsync(admin, id, bytes);
        using (var scope = factory.Services.CreateScope())
        {
            var services = scope.ServiceProvider;
            var tenant = await services.GetRequiredService<IMultiTenantStore<AppTenantInfo>>().GetAsync(TestConstants.RootTenantId);
            services.GetRequiredService<IMultiTenantContextSetter>().MultiTenantContext = new MultiTenantContext<AppTenantInfo>(tenant);
            var db = services.GetRequiredService<FilesDbContext>();
            var key = await db.FileAssets.Where(f => f.Id == upload.FileAssetId).Select(f => f.StorageKey).SingleAsync();
            var storage = services.GetRequiredService<IStorageService>();
            await storage.RemoveAsync(key);
            (await storage.ExistsAsync(key)).ShouldBeFalse();
        }
        using var failed = await admin.PostAsJsonAsync($"{Base}/requests/attachments",
            new { id, fileId = upload.FileAssetId, expectedRevision = 1 });
        failed.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var url = $"{Base}/docs?requestId={id}";
        var draft = (await admin.GetFromJsonAsync<List<LetterDto>>(url))!.Single();
        draft.Request.Revision.ShouldBe(1);
        draft.Versions.ShouldBeEmpty();
        (await ActAsync(admin, id, 1, "Submit")).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var replacement = await UploadLetterAsync(admin, id, bytes);
        await PostAsync(admin, "requests/attachments", new { id, fileId = replacement.FileAssetId, expectedRevision = 1 });
        var saved = (await admin.GetFromJsonAsync<List<LetterDto>>(url))!.Single();
        saved.Versions.Single().FileId.ShouldBe(replacement.FileAssetId);
    }

    private static async Task<PresignedUploadResponse> UploadLetterAsync(HttpClient admin, Guid id, byte[] bytes)
    {
        using var upload = await admin.PostAsJsonAsync("/api/v1/files/upload-url",
            new { ownerType = "WorkflowRequest", ownerId = id, fileName = "letter.pdf", contentType = "application/pdf",
                sizeBytes = bytes.Length, visibility = 1, category = "Document" });
        var signed = await upload.DeserializeAsync<PresignedUploadResponse>();
        using var raw = new HttpClient();
        using var content = new ByteArrayContent(bytes);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        (await raw.PutAsync(signed.UploadUrl, content)).EnsureSuccessStatusCode();
        (await admin.PostAsync($"/api/v1/files/{signed.FileAssetId}/finalize", null)).EnsureSuccessStatusCode();
        return signed;
    }
}
