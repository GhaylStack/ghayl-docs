# Ghayl Docs | Correspondence register

## Try the first workflow

Open `/docs` in the organization dashboard with `Permissions.Workflows.Request` and an active unit grant. Use synthetic data during evaluation.

1. Select Incoming, add the correspondent and external reference as text, enter the due date and subject, then choose an active unit approval path.
2. Save the draft. With Files upload and read access, attach a PDF through the request page. Submission checks that the most recent attachment belongs to this request, is private, available and marked as PDF.
3. After approval, choose that incoming letter under Reply to and pick a path in the same unit. Register the outgoing draft and attach its own PDF. Search by either UUID, party or external reference.

Filter the latest 100 personal records on the page. Open a record for attachments, decisions and the pinned path version. The server checks workflow access on detail reads.

## API and persistence

- POST `/api/v1/workflows/docs` accepts `CreateLetterCommand` and returns a workflow request UUID. Supply a unique submission key for each intended draft. An identical retry by the same tenant and requester returns the existing ID. A changed payload conflicts.
- GET `/api/v1/workflows/docs` lists personal records. Pass `?requestId=<UUID>` for a single authorized record.
- `Modules.Workflows/Features/v1/CreateLetter/` writes the Letter and workflow request under the same transaction. The record ID is the workflow source ID. The tenant and request IDs form a composite foreign key. Workflow decisions use an expected revision.

## Deployment and verification

The integration script updates the generated Workflows module, its context and dashboard. Generate and inspect `ProductDocsRecords` using `scripts/migration-plan.json` before deployment. Back up the affected tenant databases, then use DbMigrator on disposable tenants. Check repeat migration and restoration before rollout. Restore application and database together if rollback is needed.

`LetterTests.cs` covers input validation. `DocsRecordTests.cs` covers concurrent retries, conflicting payloads, reserved source identifiers and cross-tenant denial. `tests/workflows/docs.spec.ts` uses mocked HTTP responses. The scripts passed repeat-application checks on renamed source excerpts. Client syntax was parsed. Compilation, migrations, integration and browser runs require separate CI evidence.

## Boundaries

Register IDs are UUIDs. Due dates use the browser calendar. A reply records intent only and sends nothing. MIME metadata does not verify file contents. No immutable archival copy, OCR, consecutive annual numbering, retention policy or delivery receipt is supplied.

[Competitor research and proposed roadmap](../research/competitors.md)
