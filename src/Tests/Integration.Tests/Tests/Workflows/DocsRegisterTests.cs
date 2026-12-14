using GhaylDocs.Modules.Workflows.Contracts.v1;
using GhaylDocs.Modules.Workflows.Features;
using Integration.Tests.Infrastructure;
using Microsoft.AspNetCore.TestHost;
using P = GhaylDocs.Modules.Workflows.Contracts.WorkflowPermissions;

namespace Integration.Tests.Tests.Workflows;

public sealed partial class WorkflowTests
{
    private sealed class RegisterClock : TimeProvider
    {
        public DateTimeOffset Instant { get; set; } = new(2032, 1, 1, 0, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Instant;
    }

    [Fact]
    public async Task Docs_roots_share_only_with_descendants_and_roll_over_at_UTC_midnight()
    {
        using var admin = await _auth.CreateRootAdminClientAsync();
        var type = await OrganizationScenario.TypeAsync(admin);
        var a = await OrganizationScenario.UnitAsync(admin, type);
        var child = await OrganizationScenario.UnitAsync(admin, type, a);
        var b = await OrganizationScenario.UnitAsync(admin, type);
        var actor = await ActorAsync(admin);
        var path = await PathAsync(admin, a, actor);
        var nested = await PathAsync(admin, child, actor);
        var other = await PathAsync(admin, b, actor);
        var clock = new RegisterClock();
        clock.Instant = clock.Instant.AddTicks(-1);
        using var host = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddScoped(sp => ActivatorUtilities.CreateInstance<WorkflowWriter>(sp, clock))));
        using var client = host.CreateClient();
        client.DefaultRequestHeaders.Authorization = admin.DefaultRequestHeaders.Authorization;
        client.DefaultRequestHeaders.Add("tenant", TestConstants.RootTenantId);
        var original = new CreateLetterCommand(nested, Guid.NewGuid(), "Synthetic", "Registry", "00017",
            new DateOnly(2032, 2, 29), null);
        async Task<LetterDto> Register(CreateLetterCommand command)
        {
            var id = await PostAsync(client, "docs", command);
            return (await client.GetFromJsonAsync<List<LetterDto>>($"{Base}/docs?requestId={id}"))!.Single();
        }
        var first = await Register(original);
        first.Reference.ShouldBe("00017");
        var code = first.Number.Split('-')[1];
        first.Number.ShouldBe($"IN-{code}-2031-000001");
        var concurrent = await Task.WhenAll(Register(original with { VersionId = path, SubmissionKey = Guid.NewGuid() }),
            Register(original with { SubmissionKey = Guid.NewGuid() }));
        concurrent.Select(l => l.Number).Order().ShouldBe([$"IN-{code}-2031-000002", $"IN-{code}-2031-000003"]);
        var second = await Register(original with { VersionId = other, SubmissionKey = Guid.NewGuid() });
        second.Number.ShouldEndWith("-2031-000001");
        second.Number.ShouldNotBe(first.Number);
        (await Register(original with { SubmissionKey = Guid.NewGuid(), Outgoing = true }))
            .Number.ShouldBe($"OUT-{code}-2031-000001");
        clock.Instant = clock.Instant.AddTicks(1);
        (await Register(original)).Id.ShouldBe(first.Id);
        (await client.PostAsJsonAsync($"{Base}/docs", original with { Reference = "17" })).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await Register(original with { SubmissionKey = Guid.NewGuid() })).Number.ShouldBe($"IN-{code}-2032-000001");
        (await OrganizationScenario.MoveAsync(admin, child, b)).EnsureSuccessStatusCode();
        (await Register(original)).Number.ShouldBe(first.Number);
        (await Register(original with { SubmissionKey = Guid.NewGuid() })).Number.ShouldBe($"IN-{second.Number.Split('-')[1]}-2032-000001");
    }

    [Fact]
    public async Task Docs_metadata_filters_match_beyond_first_hundred_without_altering_original()
    {
        using var admin = await _auth.CreateRootAdminClientAsync();
        var unit = await NewUnitAsync(admin);
        var path = await PathAsync(admin, unit, await ActorAsync(admin));
        var command = new CreateLetterCommand(path, Guid.NewGuid(), "خِطاب رقم ١٢", "Registry", "00017", new DateOnly(2031, 4, 3), null);
        var id = await PostAsync(admin, "docs", command);
        for (int i = 0; i < 100; i++)
            await PostAsync(admin, "docs", command with { SubmissionKey = Guid.NewGuid(), Subject = "Newer" });

        var query = $"{Base}/docs?unitId={unit}&outgoing=false";
        var page = await admin.GetFromJsonAsync<List<LetterDto>>(query);
        page!.Count.ShouldBe(100);
        page.Any(x => x.Request.Id == id).ShouldBeFalse();
        foreach (var phrase in new[] { "خطاب رقم ١٢", "خطاب رقم 12" })
        {
            var match = (await admin.GetFromJsonAsync<List<LetterDto>>(query + "&search=" + Uri.EscapeDataString(phrase)))!.Single();
            match.Request.Id.ShouldBe(id);
            match.Request.Subject.ShouldBe(command.Subject);
            match.Reference.ShouldBe("00017");
        }
    }

    [Fact]
    public async Task Docs_old_barcode_and_overdue_filters_recheck_live_grants_after_unit_move()
    {
        using var admin = await _auth.CreateRootAdminClientAsync();
        var type = await OrganizationScenario.TypeAsync(admin);
        var root = await OrganizationScenario.UnitAsync(admin, type);
        var child = await OrganizationScenario.UnitAsync(admin, type, root);
        var other = await OrganizationScenario.UnitAsync(admin, type);
        var path = await PathAsync(admin, child, await ActorAsync(admin));
        var (staffId, email) = await _scenario.CreateUserAsync(admin, P.Request);
        await ScopeAsync(admin, root, staffId, P.Request);
        using var staff = await _auth.CreateAuthenticatedClientAsync(email, TestConstants.DefaultPassword);
        var command = new CreateLetterCommand(path, Guid.NewGuid(), "خِطاب رقم ١٢", "جهة", "00017", new DateOnly(2025, 12, 31), null);
        var id = await PostAsync(staff, "docs", command);
        var url = $"{Base}/docs?requestId={id}";
        var row = (await staff.GetFromJsonAsync<List<LetterDto>>(url))!.Single();
        await PostAsync(staff, "docs", command with { SubmissionKey = Guid.NewGuid(), Subject = row.Number });
        var query = $"{Base}/docs?overdueBefore=2026-01-01&unitId={child}&outgoing=false&search={row.Number}";
        (await staff.GetFromJsonAsync<List<LetterDto>>(query))!.Single().Id.ShouldBe(row.Id);
        (await OrganizationScenario.MoveAsync(admin, child, other)).EnsureSuccessStatusCode();
        (await staff.GetFromJsonAsync<List<LetterDto>>(query))!.ShouldBeEmpty();
        (await staff.GetAsync(url)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await staff.PostAsJsonAsync($"{Base}/docs", command)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }
}
