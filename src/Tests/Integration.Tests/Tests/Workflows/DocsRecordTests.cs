using P = GhaylDocs.Modules.Workflows.Contracts.WorkflowPermissions;
using GhaylDocs.Modules.Files.Contracts.v1.DTOs;
using GhaylDocs.Modules.Workflows.Contracts.v1;
using Integration.Tests.Infrastructure;
using Integration.Tests.Infrastructure.Extensions;

namespace Integration.Tests.Tests.Workflows;

public sealed partial class WorkflowTests
{
    [Fact]
    public async Task Docs_draft_retries_are_atomic_and_foreign_tenants_cannot_access_the_record()
    {
        using var admin = await _auth.CreateRootAdminClientAsync();
        var path = await PathAsync(admin, await NewUnitAsync(admin), await ActorAsync(admin), preventSelf: true);
        var command = new CreateLetterCommand(path, Guid.NewGuid(), "Synthetic", "مؤسسة", "A-001", new DateOnly(2031, 4, 3), null);
        var ids = await Task.WhenAll(PostAsync(admin, "docs", command), PostAsync(admin, "docs", command));
        ids[0].ShouldBe(ids[1]);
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
    public async Task Docs_reviewer_can_read_and_approve_only_after_submission()
    {
        using var admin = await _auth.CreateRootAdminClientAsync();
        var unit = await NewUnitAsync(admin);
        var (reviewerId, email) = await _scenario.CreateUserAsync(admin, P.Approve);
        await ScopeAsync(admin, unit, reviewerId, P.Approve);
        using var reviewer = await _auth.CreateAuthenticatedClientAsync(email, TestConstants.DefaultPassword);
        var path = await PathAsync(admin, unit, reviewerId, preventSelf: true);
        var command = new CreateLetterCommand(path, Guid.NewGuid(), "Synthetic", "مؤسسة", "A-001", new DateOnly(2031, 4, 3), null);
        var id = await PostAsync(admin, "docs", command);
        var url = $"{Base}/docs?requestId={id}";
        (await reviewer.GetAsync(url)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        using var upload = await admin.PostAsJsonAsync("/api/v1/files/upload-url",
            new { ownerType = "WorkflowRequest", ownerId = id, fileName = "letter.pdf", contentType = "application/pdf",
                sizeBytes = 3, visibility = 1, category = "Document" });
        var signed = await upload.DeserializeAsync<PresignedUploadResponse>();
        using var raw = new HttpClient();
        using var content = new ByteArrayContent([80, 68, 70]);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        (await raw.PutAsync(signed.UploadUrl, content)).EnsureSuccessStatusCode();
        (await admin.PostAsync($"/api/v1/files/{signed.FileAssetId}/finalize", null)).EnsureSuccessStatusCode();
        await PostAsync(admin, "requests/attachments", new { id, fileId = signed.FileAssetId });
        (await ActAsync(admin, id, 1, "Submit")).EnsureSuccessStatusCode();
        var record = (await reviewer.GetFromJsonAsync<List<LetterDto>>(url))!.Single();
        record.Request.Status.ShouldBe("Pending");
        (await ActAsync(reviewer, id, 3, "Approve")).EnsureSuccessStatusCode();
        (await DetailsAsync(admin, id)).Request.Status.ShouldBe("Approved");
        var reply = await PostAsync(admin, "docs", command with { SubmissionKey = Guid.NewGuid(), ReplyTo = record.Id });
        var outgoing = (await admin.GetFromJsonAsync<List<LetterDto>>($"{Base}/docs?requestId={reply}"))!.Single();
        outgoing.ReplyTo.ShouldBe(record.Id);
        outgoing.Id.ShouldNotBe(record.Id);
    }
}
