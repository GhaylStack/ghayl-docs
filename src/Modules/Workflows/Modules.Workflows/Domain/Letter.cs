using GhaylDocs.Framework.Core.Domain;

namespace GhaylDocs.Modules.Workflows.Domain;

public sealed class Letter : AggregateRoot<Guid>, IAuditableEntity
{
    public Letter() => Id = Guid.CreateVersion7();

    public string TenantId { get; internal set; } = default!;
    public Guid RequestId { get; internal set; }
    public Guid SubmissionKey { get; internal set; }
    public Guid RequesterId { get; internal set; }
    public string Party { get; internal set; } = default!;
    public string Reference { get; internal set; } = default!;
    public string Number { get; internal set; } = default!;
    // Legacy tenant-wide entries have no historical root. Never infer it from today's tree.
    public Guid? RegisterRootId { get; internal set; }
    public int? RegisterCode { get; internal set; }
    public int RegisterYear { get; internal set; }
    public int Sequence { get; internal set; }
    public bool Outgoing { get; internal set; }
    public string Classification { get; internal set; } = default!;
    public string SearchText { get; internal set; } = default!;
    public bool ResponseRequired { get; internal set; }
    public Guid? ReferredTo { get; internal set; }
    public bool Acknowledged { get; internal set; }
    public bool Closed { get; internal set; }
    public DateOnly Due { get; internal set; }
    public Guid? ReplyTo { get; internal set; }
    public DateTimeOffset CreatedOnUtc { get; internal set; }
    public string? CreatedBy { get; internal set; }
    public DateTimeOffset? LastModifiedOnUtc { get; internal set; }
    public string? LastModifiedBy { get; internal set; }
}
