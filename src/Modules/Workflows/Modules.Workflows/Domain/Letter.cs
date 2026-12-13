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
    public DateOnly Due { get; internal set; }
    public Guid? ReplyTo { get; internal set; }
    public DateTimeOffset CreatedOnUtc { get; internal set; }
    public string? CreatedBy { get; internal set; }
    public DateTimeOffset? LastModifiedOnUtc { get; internal set; }
    public string? LastModifiedBy { get; internal set; }
}
