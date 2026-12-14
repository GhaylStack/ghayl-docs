# Ghayl Docs | Correspondence register

## Register and reply

Open `/docs` as a requester with `Permissions.Workflows.Request` in the responsible active unit. Use a separate reviewer with an active approval assignment and Files upload and view permissions as appropriate.

1. Select Incoming or Outgoing. Choose a classification and the unit approval path. Enter the subject, correspondent, external reference and due day. Preserve leading zeros. For incoming correspondence, select Response required when applicable.
2. Save the draft. Copy the register number or print the Code 39 label. A scan supplies a number to search within the authenticated register. Each active top-level organization within the tenant has separate incoming and outgoing sequences per UTC year. IN-003-2032-000017 identifies register 003. Child units share their root’s sequence. A move changes future allocations. Existing numbers and legacy labels such as IN-2031-000017 stay unchanged. Scanning a full number finds only its authorized record. Reprint labels generated before the Code 39 correction from the unchanged human-readable numbers. Older bars may be unreadable or encode the wrong prefix. Drafts consume numbers. Gaps are possible.
3. Attach a private PDF up to 20 MiB before submission. Check the version and SHA-256. While in Draft or Returned, attach another file to add a version. Previous files remain available through the same authorization policy. Refresh after a revision conflict.
4. After incoming approval, select Outgoing and choose the parent in Reply to. Search first to find older records. The parent must be approved, open, readable and in the same unit. Registration sends nothing externally.
5. On an approved record, the requester can refer it to another active requester in that unit by user UUID. The current recipient acknowledges receipt. Reassignment replaces referral access. To close, supply a reason. A pending acknowledgment or missing approved reply for a required response prevents closure. Closure does not destroy files.

## Prepare a reply from search results

1. Find an open, approved incoming letter in the register. Choose **Prepare reply** under it. Keyboard focus moves to **Reply to** and the direction becomes outgoing. The existing subject and correspondent remain in the form. Review them before saving.
2. Check the original number, subject and due day. The form offers active paths from the original unit, including when the letter came from an older search result. Pick a path and enter the outgoing reference and due day. Preparing the reply creates no record until you save.
3. If another search removes the original from both the results and the recent list, saving stops. Find it again, select another eligible letter or clear **Reply to** for an independent outgoing letter. If the original has closed or your access changed, reload and confirm its status with the responsible unit.
4. After saving, open the outgoing draft. Confirm its own register number and the original number and deadline. Attach the reply PDF and submit for approval. A required response must be approved before closing the original.

## Search and local OCR

Search by number, letter UUID, parent UUID, subject, correspondent, reference, classification or indexed text. Digits and optional Arabic vowel marks are normalized for matching. Results include the latest 100 authorized matches from your records and referrals. Overdue uses the Muscat calendar. Remembering the overdue filter stores a flag for this account and tenant in this browser.

For a synthetic trial, download a verified version while the request is editable. In a restricted offline workspace with Poppler, Python 3, Pillow and Tesseract Arabic and English data, run:

```sh
python3 scripts/ocr-letter.py letter.pdf SHA256_FROM_VERSION private-result.json
```

Install both pdfinfo and pdftoppm from Poppler. The tool compares the expected page count with the rendered pages. If a page is missing or recognition returns no text for any page, including a blank page, the tool stops before writing a result. Review the original locally. Do not index a partial extraction.

Each page uses two mixed-script passes and two Arabic passes. The last pass closes gaps between detected text lines in a working image. The original remains unchanged. Candidate lines may repeat or contain errors. Review the JSON locally and select it under Index local OCR for that version. Delete temporary copies according to policy. Input is limited to 10 pages and 32,000 UTF-16 units. The requester supplies the derived text once. Matching the digest links it to a version but cannot prove transcription accuracy. The API returns no OCR excerpts. Keep the JSON as private as the original.

## HTTP and storage

Use the authenticated tenant context. POST `/api/v1/workflows/docs` accepts `CreateLetterCommand` and returns the request UUID. Reuse the submission key only for identical retries. A changed payload conflicts. The tenant lock serializes allocation and a unique index guards the sequence. A due date is a calendar day, independent of UI culture. Classifications are General, Finance, Legal and Operations.

GET the same path with `search`, `unitId`, `outgoing` and `overdueBefore` or use `requestId` for authorized detail. POST `/api/v1/workflows/requests/attachments` with id, fileId and expectedRevision. POST `/api/v1/workflows/docs/index` with id, fileId, expectedRevision, digest and text. POST `/api/v1/workflows/docs/track` with id, expectedRevision and action (Refer with recipient, Acknowledge or Close with reason). Read the workflow history for actors, times, actions and notes. Download a version with authenticated GET /api/v1/files/{fileId}/letter. The API checks current rights and SHA-256 on every download and refuses signed URLs for these versions.

## Operator checks

Review ProductDocsRecords and OrganizationRegisters in the Workflows migrations. Back up each tenant database with its private object store. Apply DbMigrator twice in isolation, restore into a separate environment, verify journal order and recompute every version digest. Restore the matching application, database and object snapshot together for rollback. See [limits](known-limitations.md) and [deployment](deployment.md).

## File plan, legal holds and disposition

Open an approved letter. A user who can already read it and manages approval definitions in the unit enters a reason, the **approved** schedule reference, its term (1–36,500 calendar days) and the trigger. Declare once. The classification on the letter and schedule identify the file plan. Select declaration or closure as the start. Existing closure dates count and an open record waits for closure. Dates use Muscat time. The system records the reference supplied by the manager. It does not validate the authority behind that schedule.

Place any number of legal holds, including before declaration. Record each reason and release the exact hold by its ID. A remaining hold blocks disposition review and the digest manifest. A new hold invalidates a previous recommendation. The authorized reader can still consult the original. Avoid privileged details in reasons since they form part of the letter history.

On or after the due date, a current authorized reviewer with access to the letter who is neither its requester nor its declarant can retain it or recommend disposition. This workflow never destroys files. A manager can export a JSON index of the approved versions' SHA-256 hashes, record number, classification and schedule. It contains no download links. Every action requires the latest revision. Refresh after a concurrent change.

Use POST `/api/v1/workflows/docs/govern` with `id`, `expectedRevision`, `reason`, and `action`. The available actions are `DeclareRecord` (schedule, days, trigger of DeclareRecord or Close), `HoldRecord`, `LiftHold` (holdId), `RetainRecord`, `ReviewRecord` and `ExportRecord`. The authorized request detail includes the governance state.

## Exact letter number lookup

Use the dedicated label lookup. Scan or enter a complete current or legacy number using Arabic or Latin digits. This lookup leaves saved overdue, direction and unit filters unchanged and searches outside those display filters. The server still enforces access. If no match appears, check the full number and read permission.
