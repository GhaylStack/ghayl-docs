# Ghayl Docs · Windows verification

2026-12-13 · Windows, .NET SDK 11.0.101, Python 3.13.16, Docker Engine 29.10.1. Independent checkouts from the private implementation branch. Each result below applies only to its linked revision.

تخص النتائج الالتزام المحدد في كل قسم. لا تثبت هذه الفحوص نجاح GitHub Actions أو اكتمال متطلبات الإصدار.

## Commands

Run from a clean repository root with Python UTF-8 mode enabled. The HTTP step requires the source gate and a successful unit suite.

```powershell
$env:PYTHONUTF8=1
$env:DOTNET_PROCESSOR_COUNT=4
python scripts/validate-repository.py
python .github/scripts/check-product.py
dotnet test src/Tests/Workflows.Tests/Workflows.Tests.csproj -c Release --logger 'trx;LogFileName=unit.trx'
dotnet test src/Tests/Integration.Tests/Integration.Tests.csproj -c Release --filter 'FullyQualifiedName~WorkflowTests.Docs_' --blame-hang-timeout 8min --blame-hang-dump-type none --logger 'trx;LogFileName=http.trx'
```

## [c52a2897742b](https://github.com/GhaylStack/ghayl-docs/commit/c52a2897742bdbe3f8e5e3f99d7c64d613e3c20e)

Bilingual documentation, product metadata, XML and source provenance validated.
Verified GhaylDocs source, migration and test selection.

**unit** · 8/8 passed. Exit code 0.

- Passed · `Workflows.Tests.WorkflowValidationTests.Invalid_action_or_revision_is_rejected(action: "Approve", revision: 0)`
- Passed · `Workflows.Tests.LetterTests.Validate_required_identity_and_product_fields`
- Passed · `Workflows.Tests.LetterTests.Search_preserves_leading_zeroes_and_normalizes_mixed_text(input: " خِطاب رقم ١٢ ", expected: "خطاب رقم 12")`
- Passed · `Workflows.Tests.LetterTests.Search_preserves_leading_zeroes_and_normalizes_mixed_text(input: "ab-۰۰۱", expected: "AB-001")`
- Passed · `Workflows.Tests.WorkflowValidationTests.Path_requires_an_ordered_step_with_a_supported_assignee`
- Passed · `Workflows.Tests.LetterTests.Tracking_requires_revision_recipient_and_closure_reason`
- Passed · `Workflows.Tests.LetterTests.Search_preserves_leading_zeroes_and_normalizes_mixed_text(input: "IN-2026-000123", expected: "IN-2026-000123")`
- Passed · `Workflows.Tests.WorkflowValidationTests.Invalid_action_or_revision_is_rejected(action: "Skip", revision: 1)`

**http** · 3/3 passed. Exit code 0.

- Passed · `Integration.Tests.Tests.Workflows.WorkflowTests.Docs_reviewer_can_read_and_approve_only_after_submission`
- Passed · `Integration.Tests.Tests.Workflows.WorkflowTests.Docs_draft_retries_are_atomic_and_foreign_tenants_cannot_access_the_record`
- Passed · `Integration.Tests.Tests.Workflows.WorkflowTests.Docs_private_versions_reject_spoofed_bytes_stale_writes_and_unauthorized_search`

## [0d3ac3a89678](https://github.com/GhaylStack/ghayl-docs/commit/0d3ac3a89678152d628cb0306a996342db4dec29)

Bilingual documentation, product metadata, XML and source provenance validated.
Verified GhaylDocs source, migration and test selection.

**unit** · 8/8 passed. Exit code 0.

- Passed · `Workflows.Tests.WorkflowValidationTests.Invalid_action_or_revision_is_rejected(action: "Approve", revision: 0)`
- Passed · `Workflows.Tests.LetterTests.Search_preserves_leading_zeroes_and_normalizes_mixed_text(input: " خِطاب رقم ١٢ ", expected: "خطاب رقم 12")`
- Passed · `Workflows.Tests.WorkflowValidationTests.Invalid_action_or_revision_is_rejected(action: "Skip", revision: 1)`
- Passed · `Workflows.Tests.LetterTests.Search_preserves_leading_zeroes_and_normalizes_mixed_text(input: "IN-2026-000123", expected: "IN-2026-000123")`
- Passed · `Workflows.Tests.WorkflowValidationTests.Path_requires_an_ordered_step_with_a_supported_assignee`
- Passed · `Workflows.Tests.LetterTests.Validate_required_identity_and_product_fields`
- Passed · `Workflows.Tests.LetterTests.Search_preserves_leading_zeroes_and_normalizes_mixed_text(input: "ab-۰۰۱", expected: "AB-001")`
- Passed · `Workflows.Tests.LetterTests.Tracking_requires_revision_recipient_and_closure_reason`

**http** · 1/3 passed. Exit code 1.

- Failed · `Integration.Tests.Tests.Workflows.WorkflowTests.Docs_reviewer_can_read_and_approve_only_after_submission`
- Passed · `Integration.Tests.Tests.Workflows.WorkflowTests.Docs_draft_retries_are_atomic_and_foreign_tenants_cannot_access_the_record`
- Failed · `Integration.Tests.Tests.Workflows.WorkflowTests.Docs_private_versions_reject_spoofed_bytes_stale_writes_and_unauthorized_search`

## [097e3e18a626](https://github.com/GhaylStack/ghayl-docs/commit/097e3e18a626598e0ff00111d00426eb8f39f6d8)

Bilingual documentation, product metadata, XML and source provenance validated.
Verified GhaylDocs source, migration and test selection.

**unit** · 8/8 passed. Exit code 0.

- Passed · `Workflows.Tests.LetterTests.Validate_required_identity_and_product_fields`
- Passed · `Workflows.Tests.WorkflowValidationTests.Invalid_action_or_revision_is_rejected(action: "Skip", revision: 1)`
- Passed · `Workflows.Tests.LetterTests.Search_preserves_leading_zeroes_and_normalizes_mixed_text(input: " خِطاب رقم ١٢ ", expected: "خطاب رقم 12")`
- Passed · `Workflows.Tests.WorkflowValidationTests.Path_requires_an_ordered_step_with_a_supported_assignee`
- Passed · `Workflows.Tests.LetterTests.Search_preserves_leading_zeroes_and_normalizes_mixed_text(input: "IN-2026-000123", expected: "IN-2026-000123")`
- Passed · `Workflows.Tests.LetterTests.Search_preserves_leading_zeroes_and_normalizes_mixed_text(input: "ab-۰۰۱", expected: "AB-001")`
- Passed · `Workflows.Tests.LetterTests.Tracking_requires_revision_recipient_and_closure_reason`
- Passed · `Workflows.Tests.WorkflowValidationTests.Invalid_action_or_revision_is_rejected(action: "Approve", revision: 0)`

http · failed before a TRX report was produced. CA1707, S101

## [2428c8bb8f8c](https://github.com/GhaylStack/ghayl-docs/commit/2428c8bb8f8cc2791b34509def049bd96be79c0e)

Bilingual documentation, product metadata, XML and source provenance validated.
Missing ProductDocsRecords.

unit · failed before a TRX report was produced. S6618

http · no completed run recorded.

## Remaining checks

Re-run on the integrated head. Complete architecture, both web builds, live bilingual browser journeys, backup and restore, load tests and release verification. See [release scope](FEATURE-MATRIX.md).

## Handbook and launcher preflight

[Implementation 0d3ac3a89678](https://github.com/GhaylStack/ghayl-docs/commit/0d3ac3a89678152d628cb0306a996342db4dec29) with the docs/.gitattributes LF rule from this review. Windows, Node 26.14.0, npm 11.21.3. The archive SHA-256 matched the Node distribution manifest.

CheckOnly detected the SDK, Node and Docker Linux engine. It warned about PATH length. It starts no services.

Generated 22 HTML pages. Checked 572 local references, Arabic RTL and English LTR markup, and coverage of both search indexes. No changed or untracked site files after regeneration. External links and browser interactions need separate checks.

Use a fresh checkout containing both branches so the line-ending rule applies.

```powershell
.\run-local.cmd -CheckOnly
npm ci --ignore-scripts --no-audit --no-fund
node scripts/build-docs.mjs
python -X utf8 scripts/check-handbook.py
git diff --exit-code -- site
git ls-files --others --exclude-standard -- site
```
