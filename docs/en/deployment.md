# Deployment

Rehearse a database upgrade on disposable tenant copies before considering a rollout.

## Migration review

`WorkflowsDbContext` · `ProductDocsRecords` · `src/Host/GhaylDocs.Migrations.PostgreSQL/Workflows`

Apply ProductDocsRecords and OrganizationRegisters in order with DbMigrator. Stop writes during the index rebuild. New registrations store the active root unit and its numeric code. Older tenant-wide rows retain their numbers and unknown historical root. Down refuses to discard organization numbers. Restore matched backups if they exist.

## Private PDFs

On a Windows service account with a private temp folder, set Files__Scanner=WindowsDefender to scan both staging and the sealed copy using MpCmdRun. Verify engine, signatures, sample submission policy, exclusions and service permissions before intake. The scanner checks for a successful exit and unchanged bytes. Failed or timed-out scans block adoption. Outside Development, a simulated scanner cannot finalize workflow files. Use an operator-approved IFileScanner on Linux.

Wait for pre-upgrade signed links to expire before relying on immediate revocation. If a copy or cleanup fails, pause writes and compare private objects with Files keys including soft-deleted rows, active uploads and pending outbox entries. Keep a matched backup. Investigate unreferenced copies with the file owner before using DeleteIfUnreferencedAsync under the correct tenant and file lock. Recheck deletion and quota. Keep storage private during recovery.

Back up the tenant catalog and every affected tenant database. Test a restore with matching application binaries. Keep secrets in the deployment secret store. Run the one-shot migrator with DDL privileges and the API with a separate restricted identity.

```sh
dotnet run --project src/Host/GhaylDocs.DbMigrator -c Release
```

## Verification and rollback

Run the migrator again and verify no pending migrations. Review role grants before testing.

`Permissions.Workflows.Request` · `Files` (PDF)

Register incoming mail. Check that submission fails without an eligible private PDF. Approve it before linking an outgoing draft.

If verification fails, stop writes. Preserve current data, reconcile changes after the backup and restore the matching application and database versions. Compare tenant record counts and access checks before reopening.
