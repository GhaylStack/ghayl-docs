using System.Text.Json;
using FluentValidation;
using GhaylDocs.Modules.Workflows.Contracts.v1;
using GhaylDocs.Modules.Workflows.Data;
using GhaylDocs.Modules.Workflows.Domain;
using Mediator;
using Microsoft.EntityFrameworkCore;
using P = GhaylDocs.Modules.Workflows.Contracts.WorkflowPermissions;

namespace GhaylDocs.Modules.Workflows.Features.v1.CreateLetter;

public sealed class GovernLetterCommandValidator : AbstractValidator<GovernLetterCommand>
{
    public GovernLetterCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.ExpectedRevision).GreaterThan(0);
        RuleFor(x => x.Action).Must(a => a is "DeclareRecord" or "HoldRecord" or "LiftHold" or "RetainRecord" or "ReviewRecord" or "ExportRecord");
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(240);
        When(x => x.Action == "DeclareRecord", () =>
        {
            RuleFor(x => x.Schedule).NotEmpty().MaximumLength(80);
            RuleFor(x => x.Days).NotNull().InclusiveBetween(1, 36500);
            RuleFor(x => x.Trigger).Must(t => t is "DeclareRecord" or "Close");
        }).Otherwise(() =>
        {
            RuleFor(x => x.Schedule).Null();
            RuleFor(x => x.Days).Null();
            RuleFor(x => x.Trigger).Null();
        });
        RuleFor(x => x.HoldId).NotNull().NotEqual(Guid.Empty).When(x => x.Action == "LiftHold");
        RuleFor(x => x.HoldId).Null().Unless(x => x.Action == "LiftHold");
    }
}

internal sealed record RecordNote(string Reason, string? Schedule, int? Days, string? Trigger, Guid? HoldId);

public static class RetentionReview
{
    public static DateOnly LocalDate(DateTimeOffset time) => DateOnly.FromDateTime(time.ToOffset(TimeSpan.FromHours(4)).DateTime);

    public static bool Eligible(DateTimeOffset now, DateOnly? due, int holds, string? decision, Guid reviewer,
        Guid requester, Guid? declarant) => due.HasValue && due.Value <= LocalDate(now) && holds == 0 && decision == null &&
        declarant.HasValue && reviewer != Guid.Empty && reviewer != requester && reviewer != declarant;
}

internal static class RecordsPolicy
{

    internal static async Task<GovernanceDto> ReadAsync(WorkflowsDbContext db, WorkflowAccess access,
        WorkflowRequest request, DateTimeOffset now, CancellationToken ct)
    {
        var tenant = access.Tenant;
        var entries = await db.Decisions.AsNoTracking()
            .Where(d => d.TenantId == tenant && d.RequestId == request.Id &&
                (d.Action == "DeclareRecord" || d.Action == "HoldRecord" || d.Action == "LiftHold" ||
                 d.Action == "ReviewRecord" || d.Action == "RetainRecord" || d.Action == "Close"))
            .OrderBy(d => d.Revision).Select(d => new { d.Action, d.Comment, d.ActorId, d.At })
            .ToListAsync(ct).ConfigureAwait(false);
        var holds = new Dictionary<Guid, LegalHoldDto>();
        var declaration = entries.SingleOrDefault(e => e.Action == "DeclareRecord");
        var rule = declaration == null ? null : JsonSerializer.Deserialize<RecordNote>(declaration.Comment!);
        var start = rule == null ? null : entries.SingleOrDefault(e => e.Action == rule.Trigger);
        DateOnly? due = start == null ? null : RetentionReview.LocalDate(start.At).AddDays(rule!.Days!.Value);
        string? decision = null;
        foreach (var entry in entries)
        {
            if (entry.Action is "HoldRecord" or "LiftHold")
            {
                var note = JsonSerializer.Deserialize<RecordNote>(entry.Comment!)!;
                var key = note.HoldId!.Value;
                if (entry.Action == "HoldRecord")
                {
                    holds.Add(key, new LegalHoldDto(key, note.Reason));
                    decision = null; // A new hold invalidates a prior recommendation, even after release.
                }
                else if (!holds.Remove(key)) throw WorkflowWriter.Conflict();
            }
            else if (entry.Action is "RetainRecord" or "ReviewRecord") decision = entry.Action;
        }
        bool manager = await access.HasAsync(access.Actor, request.UnitId, P.ManageDefinitions, ct).ConfigureAwait(false);
        bool reviewer = RetentionReview.Eligible(now, due, holds.Count, decision, access.Actor,
            request.RequesterId, declaration?.ActorId) &&
            await access.HasAsync(access.Actor, request.UnitId, P.Approve, ct).ConfigureAwait(false);
        return new GovernanceDto(rule?.Schedule, rule?.Days, rule?.Trigger, due, holds.Values.ToArray(), manager, reviewer, decision);
    }
}

public sealed class GovernLetterCommandHandler(WorkflowWriter writer) : ICommandHandler<GovernLetterCommand, GovernanceReceipt>
{
    public async ValueTask<GovernanceReceipt> Handle(GovernLetterCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var ct = cancellationToken;
        GovernanceReceipt? result = null;
        await writer.WriteAsync(async () =>
        {
            var db = writer.Db;
            var access = writer.Access;
            var tenant = access.Tenant;
            var request = await db.Requests.SingleOrDefaultAsync(r => r.Id == command.Id && r.TenantId == tenant &&
                r.SourceType == "GhaylDocs", ct).ConfigureAwait(false) ?? throw WorkflowWriter.Missing();
            if (!await access.CanReadAsync(request, ct).ConfigureAwait(false)) throw WorkflowWriter.Missing();
            if (request.Status != "Approved" || request.Revision != command.ExpectedRevision) throw WorkflowWriter.Conflict();
            var state = await RecordsPolicy.ReadAsync(db, access, request, writer.Now, ct).ConfigureAwait(false);
            if (command.Action is "ReviewRecord" or "RetainRecord")
            {
                if (!state.CanReview) throw WorkflowWriter.Conflict();
            }
            else if (!state.CanManage) throw WorkflowWriter.Missing();
            var allowed = command.Action switch
            {
                "DeclareRecord" => state.Schedule == null,
                "HoldRecord" => true,
                "LiftHold" => state.Holds.Any(h => h.Id == command.HoldId),
                "ExportRecord" => state.Schedule != null && state.Holds.Count == 0,
                "ReviewRecord" or "RetainRecord" => state.CanReview,
                _ => false
            };
            if (!allowed) throw WorkflowWriter.Conflict();
            var record = await db.Letters.SingleAsync(l => l.TenantId == tenant && l.RequestId == request.Id, ct).ConfigureAwait(false);
            var note = new RecordNote(command.Reason.Trim(), command.Schedule?.Trim(), command.Days, command.Trigger,
                command.Action == "HoldRecord" ? Guid.NewGuid() : command.HoldId);
            writer.Record(request, command.Action, request.Status, JsonSerializer.Serialize(note));
            if (command.Action == "DeclareRecord")
            {
                // Project the exact event timestamp and any earlier closure under the same tenant lock.
                // The surrounding writer commits only after the receipt has been constructed.
                await db.SaveChangesAsync(ct).ConfigureAwait(false);
                state = await RecordsPolicy.ReadAsync(db, access, request, writer.Now, ct).ConfigureAwait(false);
            }
            // A review is a recommendation only. Never delete an original or expose a file URL.
            string[] hashes = command.Action == "ExportRecord"
                ? await db.Attachments.Where(a => a.TenantId == tenant && a.RequestId == request.Id && a.LetterVersion != null)
                    .OrderBy(a => a.LetterVersion).Select(a => a.Digest!).ToArrayAsync(ct).ConfigureAwait(false)
                : [];
            result = new GovernanceReceipt(request.Id, request.Revision, record.Number, record.Classification,
                command.Schedule?.Trim() ?? state.Schedule, state.Due, hashes);
            return request.Id;
        }, ct).ConfigureAwait(false);
        return result!;
    }
}
