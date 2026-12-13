# Ghayl Docs | Release scope and acceptance

يتتبّع موظف السجل الوارد والرد الصادر ويحفظ أصل كل ملف. لا يثبت تسجيل الرد الإرسال أو التسليم. الترقيم السنوي وحفظ النسخ من شروط الإطلاق التي لم تثبت بعد.

## Evidence and user needs

A clerk must trace an incoming letter through assignment to its outgoing reply. Records officers need the original bytes and a defensible correction history. The Letter overlay links a same-unit approved incoming request and uses UUIDs. Its PDF metadata check leaves content verification open. Search covers 100 personal records. No external delivery is implied.

The following vendor documentation was consulted on 2026-12-13. Capabilities are documented by vendors. The last column is our design judgment. No competitor runtime was evaluated or component adopted.

| Official source | Task and interaction | Setup, operation and integration | Ghayl decision |
| --- | --- | --- | --- |
| [Oracle Aconex mail dimensions](https://docs.oracle.com/cd/F49731_01/English/user/subarea_ref/98650.htm) | Staff can distinguish individual messages from a thread | Reporting fields separate mail number, shared reference and response date | Put the incoming reference and reply deadline beside each outgoing number |
| [Paperless-ngx usage](https://raw.githubusercontent.com/paperless-ngx/paperless-ngx/main/docs/usage.md) | Operators can combine documents as versions and manage permissions | Archive serials identify physical records. Optional Gmail and Outlook ingestion needs OAuth configuration | Keep physical labels independent of digital IDs. Start with controlled local intake |
| [Microsoft Purview records management](https://learn.microsoft.com/en-us/purview/records-management) | Reviewers assess disposition and can inspect deletion evidence | Microsoft 365 administrators configure retention labels and records permissions | Keep case closure independent of retention and disposal |

## First release

P0 and P1 are required for launch. P2 is deferred. This extends the [research scenarios](docs/research/competitors.md). Partial means related source exists at `c5e49bf` and the criterion still needs proof. Planned means additional work is required. Test status refers to the complete acceptance scenario at that baseline.

| Feature | Problem | Priority | Decision | Implementation target | Acceptance scenario | Source / test status |
| --- | --- | --- | --- | --- | --- | --- |
| Incoming and outgoing numbers | Collisions and lost sender references | P0 | Adopt | Keep UUIDs internally. Atomically allocate a unique sequence per organization, register year and direction on registration | Race distinct letters, retry one key, change its payload and cross the year boundary. Distinct numbers, stable retry, changed payload rejected, external 00017 preserved. Gaps permitted | Partial / unverified |
| Classification and routing | Staff cannot locate responsible unit | P0 | Adopt | Validate direction, correspondent, type, subject, authorized unit, response flag and local calendar date | Reject unknown types and foreign units. Require a date when a response is due. Locale changes leave the day unchanged | Partial / unverified |
| Private originals | Metadata can misidentify unsafe or missing bytes | P0 | Adopt | Stage size-limited PDFs through Files, verify content and screening result, bind immutable bytes and SHA-256 to the letter | Reject spoofed, oversized, public, unscanned or unrelated files. Simulate storage failure. No registered dangling link. Compare authorized download digest after restore | Partial / unverified |
| Reply and closure | False completion | P0 | Adopt | Check both ends of the same-unit link. Require approved incoming and separate outgoing number with a shared root. Close with reason | Refuse cross-unit or draft parents. Require an approved reply for response-required closure. Preserve original deadline and both documents after restart | Partial / unverified |
| Search and access | Leaked subjects or missing older items | P0 | Adopt | Authorize before counts and pagination. Index original metadata with normalized Arabic digits and diacritics for matching | Search خطاب رقم ١٢ and خطاب رقم 12 outside the first 100. Filter by direction, unit and number. Unauthorized users cannot read counts, details, previews or bytes | Partial / unverified |
| Audit history | Corrections erase accountability | P0 | Adopt | Append scoped actor, time, reason, file version and transition with each change | Reconstruct intake, assignment, reply and closure after restart. Reject ordinary overwrite and deletion | Partial / unverified |
| Referrals and revisions | Internal handoff or corrected attachment is lost | P1 | Adopt | Record source, destination, acknowledgment and due date. Add a new file version using an expected revision | Acknowledge once on retry. Refuse stale replacements. Authorized officers can verify both digests. Recheck rights on old versions | Planned / unverified |
| Physical files and overdue views | Clerks repeat searches and misfile paper | P1 | Adopt | Print separate barcode labels and persist user-specific overdue filters | Scan to authorized record only. Reopen filter after grant removal and return no restricted results | Planned / unverified |
| Local OCR | Scans lack searchable text | P1 | Adopt | Process locally, keep derived text private, index against version and grant | Benchmark 100 labeled mixed Arabic and English scans, locate at least 90 by known phrase, disclose failures, deny unauthorized snippets and counts | Planned / unverified |
| Retention and export | Policy-dependent disposal | P2 | Defer | Require approved file plan, holds and reviewed disposition before purge | Hold blocks disposal. Export verifies manifest and scoped access. Closure alone never triggers deletion | Deferred / untested |
| Installation and recovery | Unrecoverable writes | P0 | Adopt | DbMigrator, private backups, readiness check and tenant-safe logs | Install on clean Linux and Windows hosts, migrate twice, restore to an isolated host, compare records and audit events, fail readiness on lost database | Pending / unverified |
| Arabic and English journey | Direction changes and narrow layouts hide actions | P1 | Adopt | Dashboard, localized errors, licensed Tajawal, logical focus order and reduced motion | Complete the core journey with keyboard at 360, 768 and 1440 px, RTL and LTR, light and dark. Verify visible focus, contrast, empty, loading and failure states | Partial / unverified |

## Evidence required

Start with [LetterTests](src/Tests/Workflows.Tests/LetterTests.cs) and [DocsRecordTests](src/Tests/Integration.Tests/Tests/Workflows/DocsRecordTests.cs). Confirm nonzero executed tests for `WorkflowTests.Docs_` using real HTTP and PostgreSQL. The baseline browser spec uses mocked HTTP. Repeat the journey against live services with separate users, units, organizations and tenants. Include session refresh, expiry, logout and direct API denial. Record the candidate SHA, environment, commands, counts, failures and artifacts in [TEST-EVIDENCE](docs/TEST-EVIDENCE.md).

[Current behavior](docs/en/product.md) · [النطاق الحالي](docs/ar/product.md) · [Limits](KNOWN-LIMITATIONS.md)

## Initial validation · 2026-12-13

Baseline commit c5e49bf39efa29bb23ed486aae625af93afdd305

GitHub blocked runner allocation due to account payment or spending limits. No tests ran. Review billing before retrying.

- [Product CI](https://github.com/GhaylStack/ghayl-docs/actions/runs/49101436067) · attempt 1 · failure
- [Prepare foundation](https://github.com/GhaylStack/ghayl-docs/actions/runs/49101435965) · attempt 1 · failure

تعذّر بدء المهام بسبب الفوترة. لم تُنفَّذ اختبارات التطبيق في هذه التشغيلات. راجع [معايير القبول](FEATURE-MATRIX.md) قبل اعتماد الإصدار.

[Independent Windows checks by commit](WINDOWS-VERIFICATION.md) · [Implementation review](https://github.com/GhaylStack/ghayl-docs/pull/2)
