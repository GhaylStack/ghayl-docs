using GhaylDocs.Modules.Workflows.Domain;
using Microsoft.EntityFrameworkCore;

namespace GhaylDocs.Modules.Workflows.Data;

internal static class LetterConfiguration
{
    internal static void Configure(ModelBuilder modelBuilder)
    {
        var records = modelBuilder.Entity<Letter>();
        records.HasIndex(x => new { x.TenantId, x.RegisterRootId, x.Outgoing, x.RegisterYear, x.Sequence })
            .HasDatabaseName("IX_Letters_RegisterSequence").IsUnique().AreNullsDistinct(false);
        records.HasIndex(x => new { x.TenantId, x.RegisterCode });
        records.HasIndex(x => new { x.TenantId, x.Number }).IsUnique();
        records.HasIndex(x => new { x.TenantId, x.ReferredTo, x.Due });
        records.Property(x => x.Classification).HasMaxLength(32);
        modelBuilder.Entity<WorkflowAttachment>().HasIndex(x => new { x.TenantId, x.RequestId, x.LetterVersion }).IsUnique();
        records.Ignore(x => x.DomainEvents);
        records.HasIndex(x => new { x.TenantId, x.RequesterId, x.SubmissionKey }).IsUnique();
        records.HasIndex(x => new { x.TenantId, x.RequestId }).IsUnique();
        records.HasOne<WorkflowRequest>().WithMany().HasForeignKey(x => new { x.TenantId, x.RequestId })
            .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        records.Property(x => x.Party).HasMaxLength(120);
        records.Property(x => x.Reference).HasMaxLength(80);
        records.HasOne<Letter>().WithMany().HasForeignKey(x => new { x.TenantId, x.ReplyTo })
            .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
