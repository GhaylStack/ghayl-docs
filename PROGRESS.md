# Ghayl Docs · حالة التنفيذ | Implementation status

[Draft PR 2](https://github.com/GhaylStack/ghayl-docs/pull/2) targets `build/initial-foundation` at c5e49bf. Only `codex/docs-release` receives product commits. [Scope PR 1](https://github.com/GhaylStack/ghayl-docs/pull/1) remains with the coordinator.

| Commit | Change |
| --- | --- |
| 2428c8b | Detached source, bilingual register, protected versions and history |
| 097e3e1 | Migration, restore before EF, local OCR indexing and access checks |
| 729e754 | EF naming and audit redaction |
| 0d3ac3a | Command validation, masking and mixed-script OCR |
| c52a289 | Transaction fix for protected copies, recovery instructions and navigation |
| c7bf462 | Parent authorization, acknowledgment retry and UTC boundary |
| 8755bc1, 46b965d | Approved referral replies, clean sealed downloads and audit masking |
| 0d558ae | Staging checks under the file lock, interrupted copy cleanup and Windows UTF-8 validation |

| 8301c79 | Organization-scoped registers, guarded migration, scanned private copies, permission checks on every letter download |
| 96d076b, e265e40 | Form benchmark and restored-register keyboard checks |
| 63b2b5f | Tenant permission cache isolation |
| 9f63ee3, 2941cad | Code 39 correction, saved filter and retry tests, contrast checks and mixed-script text extraction |
| 2aaf1df, 69c8dba, a02ea36 | Bilingual handbook and live keyboard authoring harness |

## Resume

Six P0 and four P1 criteria have local evidence. DOC-10 needs clean hosts and independent recovery. Keyboard authoring completed 12 layouts in two runs. Both generated bilingual benchmarks exceeded 90/100. Start with the [acceptance register](docs/ACCEPTANCE.md), [test evidence](docs/TEST-EVIDENCE.md) and [release checks](RELEASE-CHECKLIST.md). The Windows rehearsal preserved 10,000 legacy entries through upgrade. A separate paired same-host recovery verified three private versions, two histories and database outage behavior. Use [the runbook](DEVELOPMENT.md) on clean Windows and Linux installations and an independent recovery host. Approve the organization policy and scanner configuration with the owners. Reprint earlier labels. No merge or deployment is authorized here.

## نقطة الاستئناف

نجحت ترقية عشرة آلاف قيد تجريبي واستعادة النسخ الثلاث وسجلّي الحركات على المضيف نفسه. ابدأ من [سجل القبول](docs/ACCEPTANCE.md) ثم اختبر الإقلاع على نظامين نظيفين والاستعادة على مضيف مستقل. راجع [دليل المنتج](docs/ar/product.md) قبل اعتماد جذر المؤسسة للترقيم ومواعيد الاستحقاق. أعد طباعة الملصقات القديمة من الأرقام المحفوظة. تبقى بوابات الإصدار والدمج والنشر لدى المنسق.

## Earlier Windows checkpoint · 30ce15e

Release build, 9/9 unit, 64/64 architecture, 5/5 product HTTP and 106/106 additional HTTP tests passed. Chromium mocked suite, 12 passed. Connected login passed in both languages. See [test evidence](docs/TEST-EVIDENCE.md). Resume with clean Windows startup, data-preserving recovery, paired off-host recovery and remaining scope scenarios. Keep the draft open.

## Theme lifetime review · 69286b3

Workflows.Tests 9 · Architecture.Tests 64 · Integration.Tests 37. Verified both theme loaders after request disposal and checked tenant boundaries. See [test evidence](docs/TEST-EVIDENCE.md) for reproduction. Keep the remaining operational gates open.

## Paired recovery at 69286b3

On 69286b3, strict parsing of the scanned, immutable PDF now rejects encrypted input, a catalog without pages, invalid page trees and invalid page dimensions. All three new letters have real page objects and cross-reference tables. The regression explicitly rejects the previous catalog-only sample. The NuGet report with --vulnerable --include-transitive --no-restore covered 62 projects with no reported advisories.

The keyboard authoring run passed all 12 layouts without a split run using the real one-page attachment. Both languages and themes at 360, 768 and 1440 px completed incoming and linked outgoing registration through approval and closure. History assertions included Create, AttachVersion, Submit, Queue, Approve and Close. The upload traversal uses reverse Tab. This supersedes earlier marker-only fixtures for authoring.

72 tables and 4 private objects matched on the same host. See [rollback impact](docs/TEST-EVIDENCE.md). Next verify independent-host recovery and hosted checks at the final commit.

## Primary button accessibility · f39d60c

Rebuilt both clients after the contrast correction. Forward Tab now reaches Submit in all 12 connected layouts. Linux Compose passed on 69286b3. The focused 40-state Chromium check passed. [Evidence](docs/TEST-EVIDENCE.md)

## PDF indexing · a1686b9

The local extraction command checks for missing page images and empty per-page results before producing a version-bound file. Six regression tests and a separate two-page smoke check passed. [Evidence](docs/TEST-EVIDENCE.md#pdf-completeness)

### Local extension verification · 2026-12-14

Source [9530152daa](https://github.com/GhaylStack/ghayl-docs/commit/9530152daa9c51d0b97c8bc86c3941430a0fe927). Architecture.Tests 64/64, Integration.Tests 12/12, Workflows.Tests 11/11. Windows Release, isolated PostgreSQL and RustFS, no skipped cases. [Case names, finish times and SHA-256 of the local TRX logs](docs/extension-tests.json). Local evidence does not certify CI, an off-host recovery or a clean machine. The HTTP suite checked stale revisions, concurrent duplicate holds, blocked export while one of two holds remains, scoped manager rights, closure trigger, early recommendation refusal, and SHA-256 manifest readback. No production schedule is presumed and no deletion is executed.


### Explicit records decisions · 14 December 2026

Dashboard 3b9f9b0 passed the production build, targeted ESLint and all 24 Chromium workflow cases in Windows preview, including four Arabic and English declaration and legal hold regressions. Playwright report SHA-256 97479017b31f8afe8aac3d95a0d4177a7c87d61bea0e08774d0af0ed2820f60e. Enter inside a text or number field sent no governance action. Activating the chosen button with the keyboard selected the correct second hold or declaration. These cases intercept the API. The separate live HTTP suite used 9530152, unchanged on the server since that run.
