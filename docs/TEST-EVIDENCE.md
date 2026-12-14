# Ghayl Docs verification record

[Actions](https://github.com/GhaylStack/ghayl-docs/actions) · [English procedure](en/testing.md) · [إجراءات التحقق](ar/testing.md)

This file lists the evidence required for a candidate commit. No CI outcome is asserted here. Check the run for that exact commit and record failed or skipped jobs separately.

لا يثبت وجود أوامر الاختبار نجاحها. طابق معرّف النسخة مع تشغيل GitHub Actions وأرفق النتائج الفعلية وسجّل أي إخفاق أو تخطٍّ.

| Check | Evidence to retain |
| --- | --- |
| Foundation | Pinned commit `8de49efb83121816f5842628946ce6a6096fc94b`, prepared solution and reviewed `ProductDocsRecords` migration |
| Domain | Release build, architecture report and `Workflows.Tests` results |
| Persistence | Docker-backed integration report with `FullyQualifiedName~WorkflowTests.Docs_` and tenant isolation results |
| Browser | Chromium report and screenshots for `tests/workflows/docs.spec.ts`. HTTP is mocked. |
| Deployment | PostgreSQL upgrade, restart, second migration and backup restoration with synthetic records |

## Live acceptance

Register incoming mail. Check that submission fails without an eligible private PDF. Approve it before linking an outgoing draft.

سجّل واردًا وتحقّق من رفض الإرسال للاعتماد دون ملف PDF خاص مستوفٍ للشروط، ثم اعتمده قبل ربط مسودة صادرة.

```sh
dotnet build src/GhaylDocs.slnx -c Release -warnaserror
dotnet test src/Tests/Workflows.Tests/Workflows.Tests.csproj -c Release
dotnet test src/Tests/Architecture.Tests/Architecture.Tests.csproj -c Release
dotnet test src/Tests/Integration.Tests/Integration.Tests.csproj -c Release --filter "FullyQualifiedName~WorkflowTests.Docs_"
npm ci --prefix clients/dashboard
npm run build --prefix clients/dashboard
npm run lint --prefix clients/dashboard
cd clients/dashboard
npx --no-install playwright install chromium
npm run test:e2e -- --project=chromium tests/workflows/docs.spec.ts
```

## Local review · 2026-12-13 UTC

Linux x86-64, .NET SDK 11.0.101, EF CLI 11.0.0, runtime 11.0.1, Node 26.14.0, rootless Docker. Base c5e49bf. The earlier [preparation](https://github.com/GhaylStack/ghayl-docs/actions/runs/49101435965) and [CI](https://github.com/GhaylStack/ghayl-docs/actions/runs/49101436067) failed before running product tests according to the coordinator's billing review. Neither workflow targets pushes on this branch or a PR into the foundation branch. No hosted pass is implied.

- Checkout 8de49efb83121816f5842628946ce6a6096fc94b, then `python3 scripts/bootstrap-foundation.py .bootstrap-source` produced 2,995 owned files. Integration, repository validation, preparation and product selection checks passed. Fresh EF preparation restores the solution before tool metadata. The new migration adds Letters, three nullable attachment fields, tenant keys and unique indexes. Its Down operation drops records and version metadata. Restore a matched backup instead of running Down on data to retain.
- A clean archive of 097e3e1 restored 62 projects and installed 295 admin and 292 dashboard packages. `npm ci --ignore-scripts`, `node scripts/build-docs.mjs` and a recursive comparison reproduced 18 articles. `npm audit` for each web client found zero known vulnerabilities. `dotnet package list --project src/GhaylDocs.slnx --vulnerable --include-transitive --no-restore` reported no vulnerable packages for 62 projects.
- During work through 0d3ac3a the Release solution build above completed with zero errors and warnings after correcting analyzer findings and EF's timestamp-prefixed CLR name. Workflows 8/8 and Architecture 64/64 passed. The audit suite initially failed its new redaction test. Masking derived text independently of relational schema metadata fixed it. `dotnet test src/Tests/Auditing.Tests/Auditing.Tests.csproj -c Release --no-restore -p:BuildProjectReferences=false` passed 71/71 after rebuilding the audit module.
- Chromium 159, mocked HTTP, 12/12 passed on a clean dashboard with screenshots. Arabic RTL and English LTR, 360/768/1440 px, light and dark, tab focus, search request and horizontal overflow. Manual inspection found a clipped English navigation label at 768 px. The shorter label is Correspondence. These checks do not exercise an authenticated live browser session.
- PostgreSQL 18.7 Alpine, isolated root tenant. Both `DbMigrator apply --seed` passes exited zero. Used the [recovery procedure](../DEVELOPMENT.md) with the equivalent container commands. 10,000 synthetic letters, 10,000 unique numbers and 10,000 decisions matched before and after pg_dump/pg_restore in two databases on one server. Join checksum `11234da180fa7c0e6a54b52fe77b86bf`. Single warm SQL observations were 0.160 ms for exact number and 3.609 ms for substring search. This fixture bypasses HTTP and does not measure service throughput or restore objects.
- `TESSDATA_PREFIX=<local-model-directory> python3 scripts/benchmark-ocr.py /usr/share/fonts/truetype/noto/NotoNaskhArabic-Regular.ttf /usr/share/fonts/truetype/dejavu/DejaVuSans.ttf` with Pillow RAQM and Tesseract. Both known phrases appeared in 65/100 with single-block segmentation, 86/100 with sparse and block passes, 90/100 after adding Arabic-only fallback. Final missing pairs at zero-based indices 6, 9, 16, 19, 24, 51, 54, 64, 69, 99. Synthetic raster tests reuse five phrases per language and do not establish accuracy on operational scans. The CLI trial on one generated bilingual PDF rejected a wrong digest and produced a private mode 0600 JSON file containing both phrases with the correct digest.
- The first focused HTTP run failed 2/3 because private attachment adoption opened a nested transaction. Joining the existing transaction in c52a289 restored 3/3 passes against Testcontainers PostgreSQL and RustFS. These scenarios cover concurrent numbers and retries, tenant isolation, submission and approval, referral and closure, version integrity, unauthorized search and stale changes.
- 27/27 additional integration cases passed. Reproduce with the following filter against the Release binaries.

```sh
dotnet test src/Tests/Integration.Tests/Integration.Tests.csproj -c Release --no-build --filter 'FullyQualifiedName~SessionTenantIsolationTests|FullyQualifiedName~TokenExpiryTests|FullyQualifiedName~RefreshTokenRevocationTests|FullyQualifiedName~FileTenantIsolationTests|FullyQualifiedName~FinalizeEdgeCasesTests|FullyQualifiedName~RequestAndFinalizeUploadTests'
```

### Client verification

For each client run `npm run build --prefix clients/<client>` and `npm run lint --prefix clients/<client>`. Both passed, with 8 admin and 12 dashboard lint warnings and zero lint errors. Rechecked the shortened label in the 768 px dark English screenshot. For c7bf462, served the built dashboard with SPA fallback on loopback port 5199 using a temporary Playwright server override after a stale Vite process lock. Same Chromium spec, one worker, screenshots and mocked endpoints. The Arabic light 360 px heading exceeded the 10 s assertion timeout once (11/12). A complete rerun without changing the deadline passed 12/12 in 53.4 seconds. The 360 px case took 4.6 seconds.

### التحقق المحلي

وُلّد المصدر من التثبيت المحدد مع حفظ النسب. أُعيد تثبيت تبعيات 62 مشروعًا وبناء 18 مقالة. لم تكشف فحوص التبعيات ثغرات معروفة ضمن نطاق الفحص. نجح بناء الواجهتين مع 8 تحذيرات فحص ساكن للإدارة و12 للوحة المستخدم دون أخطاء. نجحت حالات المتصفح الـ12 بعد إعادة الاختبار دون تغيير المهلة. استخدم المتصفح استجابات محاكاة. اختبارات HTTP المنفصلة استخدمت PostgreSQL وRustFS فعليين، ونجحت بعد إصلاح تداخل المعاملات، ونجحت 27 حالة إضافية للجلسات والملفات و71 للتدقيق.

نجح تطبيق الترحيلات مرتين واستعادة بيانات 10 آلاف مراسلة في قاعدة ثانية على الخادم نفسه. لم تشمل التجربة استعادة مخزن الملفات. قياسات البحث تخص استعلامات منفردة. نجحت مطابقة العبارتين في 90 من 100 صورة اصطناعية. يلزم اختبار مسوحات حقيقية قبل التفعيل. لم تُنفذ اختبارات Windows أو بوابات GitHub المستضافة لهذه النسخة.

### Linux boot and release build

- Product source through c7bf462. `dotnet build src/GhaylDocs.slnx -c Release --no-restore -warnaserror` completed all 62 projects in 8m26s with zero warnings and errors. Release tests with `--no-build` passed 9/9 Workflows including the UTC year boundary and 64/64 Architecture.
- `LocalResources__Lifetime=Session LocalResources__Prefix=ghayldocsqa DevelopmentTools__PgAdmin=false DevelopmentTools__RedisInsight=false bash run-local.sh` in the archived Linux workspace. The first trial timed out at 300 s with Alpine TLS failures. For diagnosis only, overlaid the updated product files and mounted the host CA bundle read-only during Alpine image builds in the disposable copy. No certificates or diagnostic overrides were committed. The AWS CLI image build ignored an Amazon Linux metadata timeout. Confirm a successful repository refresh in an unrestricted build before release.
- Second trial with a 440 s process limit. Migrations, demo seed and RustFS initialization completed. HTTP 200 from localhost ports 5173 (/) and 5174 (/docs). Initial readiness probe timed out at 10 s during startup. Subsequent HTTPS probes on 7030 using the exported public development certificate returned 200 for /health/ready and /health/live and 401 for unauthenticated /api/v1/workflows/docs. The timed session was disposable. This is a diagnostic launch, not a clean-host release pass. Windows was unavailable.

اكتمل بناء 62 مشروعًا دون تحذيرات أو أخطاء. نجحت 9 اختبارات لسير العمل بينها تغيّر سنة الترقيم و64 للهندسة. في تجربة Linux الثانية احتاج بناء الحاويات إلى شهادات المضيف مؤقتًا. أعادت الواجهتان والجاهزية والحيوية 200 بعد بدء التشغيل، ورفض السجل الطلب المجهول برمز 401. يلزم تكرار الإقلاع دون تعديلات والتحقق من تحديث مستودع Amazon Linux الذي تعذر الوصول إليه.

Final application check at c7bf462. The same focused HTTP filter passed 3/3 in 33 s, including parent number and deadline and a retried acknowledgment with one history event. `python3 .github/scripts/check-product.py --results` checked the three product TRX reports. The last commit only updates review records.

نجحت اختبارات HTTP الثلاثة في 33 ثانية بعد تعديل صلاحية قراءة الأصل وإعادة تأكيد الاستلام. تحققت أداة المشروع من تقارير الهندسة وسير العمل والتكامل.

## Windows source review · 0d558ae · 2026-12-13

Python 3.13.16, Windows cp1252, UTF-8 mode off. Both source checks passed without an environment override. The handbook checker is absent on the implementation branch. Piping the read-only script from scope revision 84a66ad verified 22 existing HTML pages and 572 local references, including both search indexes and document directions.

~~~powershell
python scripts/validate-repository.py
python .github/scripts/check-product.py
git show 84a66ad:scripts/check-handbook.py | python -
git diff --check
~~~

Run WorkflowTests.Docs_ including the new missing-object case against PostgreSQL and RustFS. Private copy cleanup is best effort. A crash after sealing and before the enclosing workflow commit still requires orphan reconciliation. This entry records source checks only. No application, browser or deployment result is inferred.

نجح التحقق من المصدر وصفحات الدليل والروابط المحلية بإعدادات Windows الافتراضية. تبقى اختبارات التطبيق مستقلة عن هذا الفحص.


## Windows laptop verification · 30ce15e

Existing Windows 11 Pro, SDK 11.0.101, Docker Linux 29.10.1, PostgreSQL 18.7, RustFS 1.0.7, Node 26.13.1, Playwright 1.65.2. Tested source **30ce15e**. A repeat launcher preflight passed once the shared Aspire ports were available.

- Source and test selection passed with Python 3.13.16 using the default Windows encoding environment. Release solution build passed with -warnaserror. Workflows.Tests 9/9, Architecture.Tests 64/64, HTTP filter FullyQualifiedName~WorkflowTests.Docs_ 5/5. Separate session, file, health and organization HTTP filter 106/106. Counts are passed/total.
- Both web clients built. npm audit reported zero known vulnerabilities per client. The transitive NuGet scan returned no vulnerable packages across 62 projects.
- Chromium, one worker, tests/workflows/docs.spec.ts with mocked routes, 12 passed. The original long Windows PATH prevented command resolution. Retried with a process-local PATH and an isolated Vite port. Mocked SignalR warnings do not establish a live connection.
- Separate disposable services used random loopback ports. DbMigrator apply passed twice. pg_dump and pg_restore into another database on the same instance produced identical sorted schema/table inventories (60 tables). This checks the inventory only.
- A separate seeded run reached /health/ready HTTP 200. Chromium signed in with two independent Acme tenant administrator sessions at 360 px Arabic RTL and 1440 px English LTR, read the authenticated profile and opened /docs without horizontal overflow. On a separate empty PostgreSQL fixture, EF generated the reverse SQL and psql executed it with ON_ERROR_STOP. DbMigrator then restored the original schema, table, column name, type and nullability inventory. Result: reversed 20261213112548_ProductDocsRecords to 20261202110440_InitialWorkflows reapplied 665 columns. No operational data was downgraded. The product live script passed with endpoints mapped to the isolated stack. A second run copied a PostgreSQL dump and three RustFS objects into fresh, separate local containers with a fresh Valkey cache. The restored app reproduced the exact event history and both version digests, denied unsigned downloads and passed RTL search. Stopping the restored PostgreSQL container returned 503 for readiness and 200 for liveness.

Reproduce from the solution root using the project and filters in product.json. Use dotnet build src/GhaylDocs.slnx -c Release -warnaserror -m:2, dotnet test for each project with -c Release --no-build and the indicated filters, npm run build per client and the Chromium product spec with --workers=1. The live probe ran the Release API and Vite directly with test-only PostgreSQL, Valkey, RustFS and Mailpit. No stock Aspire startup, clean OS install, production data rollback, off-host object recovery or final CI pass is inferred.

## Organization registers and private versions · 2026-12-13

Existing Windows 11 host, .NET SDK 11.0.101, EF tooling 11.0.0, PostgreSQL 18.7, RustFS 1.0.7 and local Docker Linux. The application source was committed at 8301c79. The build started at 96d076b. The restored-browser script added at e265e40 did not change compiled code. Host checks do not imply hosted CI. Commit 8c888ba extended workflow triggers to release pushes and review targets. The earlier trigger limitation is historical.

### Register

The first incremental build reported S8969 on a redundant null assertion in the new test. Removing it resolved the analyzer finding. The subsequent full Release build with DOTNET_PROCESSOR_COUNT=2 passed in 6m17s with zero warnings and errors. Workflows 9/9, Architecture 64/64 and product HTTP 9/9 passed with no skips. The scoped integration test result included all three DocsRegisterTests, the interruption test and the five original scenarios. Reproduce with the following commands.

~~~sh
dotnet build src/GhaylDocs.slnx -c Release --no-restore -warnaserror -m:2
dotnet test src/Tests/Workflows.Tests/Workflows.Tests.csproj -c Release --no-build
dotnet test src/Tests/Architecture.Tests/Architecture.Tests.csproj -c Release --no-build
dotnet test src/Tests/Integration.Tests/Integration.Tests.csproj -c Release --no-build --filter "FullyQualifiedName~WorkflowTests.Docs_"
~~~

- [Register tests](../src/Tests/Integration.Tests/Tests/Workflows/DocsRegisterTests.cs) override only the workflow writer clock. They cross the last tick of 2031 UTC, register distinct concurrent requests from a root and child, verify an independent root and opposite direction, preserve 00017, retry across midnight, reject a different payload and move the child. Inherited access to a saved overdue query, detail and retry disappears after a move. The scanned number cannot return an unrelated subject containing the number. Search finds both Arabic and Western digits after 100 newer records and preserves original diacritics.
- [Record tests](../src/Tests/Integration.Tests/Tests/Workflows/DocsRecordTests.cs) check tenant denial, concurrent identical retry, cross-unit and draft-parent refusal, separate reviewer and recipient, single acknowledgment, required approved reply, both private digests before revocation, denial of both versions afterward, stale replacements, OCR privacy and ordinary delete rejection.
- [Letter tests](../src/Tests/Workflows.Tests/LetterTests.cs) reject unknown classifications, missing dates, subject, party, key and invalid response-direction combinations. The HTTP and browser tests exercise persisted dates.

At e265e40 the additional Files, Health, Organizations and Sessions integration filter passed 106/106. At 63b2b5f the Release build passed again in 2m47s with no warnings or errors. The integration filter below passed 22/22, including eight tenant header tests, five permission cache invalidation tests and all nine Docs tests.

~~~sh
dotnet test src/Tests/Integration.Tests/Integration.Tests.csproj -c Release --no-build --filter "FullyQualifiedName~TenantHeaderOverrideTests|FullyQualifiedName~PermissionCacheInvalidationTests|FullyQualifiedName~WorkflowTests.Docs_"
~~~

### Originals

The [fault injection test](../src/Tests/Integration.Tests/Tests/Workflows/DocsStorageTests.cs) copies real objects in RustFS. It simulates NotScanned, Infected and ScanFailed outcomes, then loses the successful copy response and deliberately fails cleanup once. Each failed adoption leaves revision 1 with no version. The orphan stays private. Calling DeleteIfUnreferencedAsync under the correct tenant and file lock removes it. A successful retry attaches the staged object. Public, unrelated and oversized files were refused. A separate test removed the staging object before attachment and succeeded with a replacement.

The live Windows stack set Files__Scanner=WindowsDefender. Six distinct MpCmdRun custom file scans were observed during the first three synthetic PDF uploads, covering staging and the sealed copy for each. No actual malware was used. Failed scans used the test double. Production policy, independent scanner qualification and automatic orphan discovery after a process crash remain outside this evidence.

### Recovery

At e265e40 a disposable PostgreSQL database named docsqa ran DbMigrator apply. EF generated the reverse SQL from 20261213133441_OrganizationRegisters to 20261213112548_ProductDocsRecords. The empty reversal ran with psql ON_ERROR_STOP. Loaded [10,000 synthetic pre-upgrade records](../scripts/rehearse-register.sql) and two successive DbMigrator apply runs reproduced the 667-column schema inventory. The legacy join contained 10,000 rows and 10,000 unique numbers before and after. The ordered MD5 comparison of letter IDs, numbers, references, dates, subjects, event IDs, times and actions matched bf99c52bdd42b850f9c060cc0a916e4b. A synthetic organization-coded row then triggered the Down guard. The schema and checksum were unchanged. This checksum verifies a fixture comparison only. File integrity checks use SHA-256.

The [live script](../scripts/qa-docs-live.cjs) created a response-required incoming register entry with 00017 through the dashboard, attached two versions, approved the request and created a separately numbered outgoing reply with its own PDF. API calls completed approval and closure. With writers stopped, the first restore attempt encountered HTTP 503 from fresh RustFS after its health probe. A new run with bounded startup retries on signed S3 operations succeeded. DbMigrator apply ran twice, followed by a demo seed. The database dump and three private objects were transferred into fresh same-host PostgreSQL and RustFS services. Each object was read back and its hash compared. A new Valkey instance was used after restart.

The exact seven-event incoming and five-event reply histories matched, including actors, dates, queue steps, version numbers and closure reason. The two numbers matched the expected root, direction and sequence. The parent deadline and closed flag survived. All three authenticated downloads reproduced SHA-256, declined signed URL creation, set no-store and denied anonymous reads. Stopping the restored PostgreSQL service returned 503 at /health/ready and 200 at /health/live. This is a same-host rehearsal. A new physical recovery host and clean OS installation remain open.

### Browser

The dashboard TypeScript and Vite build passed. Chromium mocked register checks passed 12/12 with one worker on port 16719 at both languages, themes and three widths. Mock SignalR connections produced expected negotiation warnings. Source and product checks passed. The generated handbook contains 18 articles. The read-only checker from origin/codex/release-scope validated 22 pages and 574 local references. The handbook builder normalizes Windows line endings before building descriptions.

The restored live dashboard on ports 16718–16719 passed 12/12 keyboard search and detail checks with reduced motion. Both themes, Arabic and English and widths 360, 768, 1440 px were exercised. Tab from subject reached the path with focus-visible, an exact number entered on the keyboard returned one authorized result, Enter opened the saved label and the original calendar date remained unchanged. No horizontal overflow occurred. Approvals and attachment transfer used authenticated API calls. This does not demonstrate a complete keyboard-only write journey, screen reader accessibility or printed scanner accuracy.

At 2941cad the dashboard production build passed again. The [register suite](../clients/dashboard/tests/workflows/docs.spec.ts) passed 16/16 in 41.7 seconds with one Chromium worker. In addition to the 12 layouts, it exercised two printable labels, saved overdue preference with a restricted empty result on reopen, and keyboard retry after failure. The layouts measure the path selector's text contrast against its background at a minimum 4.5:1. The saved preference test uses a mocked API. The live authorization checks are the separate HTTP tests under Register above.

The independent [decoder](../scripts/check-docs-labels.py) uses Pillow and zxing-cpp 3.2.2 on Chromium print-media PNGs at four times device density. Before 9f63ee3 the incoming label could not be read and the outgoing prefix decoded as EUJ. Correcting Code 39 patterns for I, N, O and T made both rendered barcodes decode exactly to IN-2026-000017 and OUT-003-2032-000017. Reprint older physical labels from the stored numbers. Software decoding does not test a paper printer or handheld reader.

### Keyboard authoring

On the disposable Windows stack at 9f63ee3, application source in src and clients/dashboard/src was identical through a02ea36. The [live keyboard harness](../scripts/qa-docs-keyboard.cjs) completed all 12 layouts over two runs, with reduced motion, private RustFS storage, Windows Defender and real authenticated API calls. The setup API created a dedicated self-review route for the demo administrator. The separate HTTP tests exercise different actors. Native date order was probed on a separate empty control. Playwright supplied synthetic bytes through the browser file chooser opened from the keyboard.

| Harness | Layouts completed | Result |
| --- | --- | --- |
| 69c8dba | Arabic light and dark at 360, 768 and 1440 px. English light at 360 and 768 px | 8 complete |
| a02ea36 | English light at 1440 px and dark at 360, 768 and 1440 px | 4 complete after resuming with --from=en-US-light-1440 |

In every completed layout the test registered an incoming response-required letter with reference 00017 and date 2031-04-03. It chose a route, attached a private PDF, submitted and approved. It then selected the parent in a separate outgoing draft, attached another PDF, submitted and approved the reply and closed the original with a reason. The test checked the link, statuses, six incoming actions, visible focus styles at keyboard targets and horizontal fit at action buttons.

Early attempts timed out opening the file chooser or reaching Submit. Waiting for the record and enabled action and supporting both Enter and Space on the file picker improved reliability. Forward Tab still missed the enabled Submit control once at 1440 px in English after the picker. Submit precedes the picker in document order. Resuming with Shift+Tab toward Submit completed the four remaining layouts. Track forward traversal separately. A single uninterrupted run, whole-page contrast audit, physical file picker interaction and human screen-reader review remain unverified.

### OCR

On Ubuntu 24.04 WSL, Tesseract 5.3.4 with ara and eng data, Pillow 10.2 and RAQM, [benchmark-ocr.py](../scripts/benchmark-ocr.py) called the same recognize function as [ocr-letter.py](../scripts/ocr-letter.py). Each image had to contain both labeled phrases after removing formatting and combining marks and folding English case. Each set repeats five phrases per language. The second set adds form lines, references, stamp, blur, resizing and JPEG artifacts. Rerun with the two commands below.

~~~sh
font=/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf
python3 scripts/benchmark-ocr.py "$font" "$font"
python3 scripts/benchmark-ocr.py "$font" "$font" --forms
~~~

| Source | Original layout | Mixed forms |
| --- | --- | --- |
| 96d076b | 81/100 | 70/100 |
| 2941cad | 94/100 | 93/100 |

For a direct comparison with the earlier Noto Naskh Arabic fixture, the original command with NotoNaskhArabic-Regular.ttf from Ubuntu fonts-noto-core 20201225-2 as the first font and DejaVuSans.ttf as the second recovered **95/100** at 2941cad. Zero-based misses were 9, 19, 54, 64, 99. The earlier Noto run above recorded 90/100 on a different host.

With DejaVu Sans for both languages, zero-based misses at 2941cad were 4, 14, 16, 59, 61, 94 on the original layout and 16, 26, 54, 64, 79, 84, 87 on forms. Four single-thread Tesseract calls per page now replace one to three. Arabic recognition of compacted text bands supplements the full page. Exact duplicate lines are discarded. Alternative text may introduce false positives and needs operator review. These generated rasters measure phrase recovery. They do not establish accuracy on production correspondence or the full PDF-to-search chain for 100 files. The separate authenticated record tests check version-bound indexing and denial to unauthorized users.

## Theme lifetime review · 69286b3

Rapid navigation in the related Flow application exposed two tenant-theme HTTP 500 responses while a pooled connection was still opening. Inspection found that the shared theme loader held a request-scoped context. A cache fill can continue after the initiating request disconnects. Tenant and default theme lookups now resolve an independent context per fill. Tenant-store queries without cancellation support finish before their scope is disposed. Cancellation is observed on both sides of that await.

At 69286b33fff101d37e505851579afa1aac6c13e7, dotnet build -c Release --no-restore -warnaserror -m:2 produced zero warnings and errors. The API binary contained the tested revision. Release test counts were Workflows.Tests 9 · Architecture.Tests 64 · Integration.Tests 37. Parsed the TRX files and required all selected tests to pass. HTTP and integration selection by class was WorkflowTests 9, PermissionCacheInvalidationTests 5, TenantHeaderOverrideTests 8, TenantThemeTests 12, TenantThemeCacheTests 1, SessionTenantIsolationTests 2. SharedThemeFillCompletesAfterRequestScopeDisposal delays both factories until the request has been disposed, then checks that both complete. Existing invalidation and tenant-header checks ran in the same selection.

Reproduction filter for Integration.Tests with dotnet test -c Release --no-build

    --filter "FullyQualifiedName~WorkflowTests.Docs_|FullyQualifiedName~TenantThemeCacheTests|FullyQualifiedName~TenantThemeTests|FullyQualifiedName~TenantHeaderOverrideTests|FullyQualifiedName~PermissionCacheInvalidationTests|FullyQualifiedName~SessionTenantIsolationTests"

These results supersede prior checks for this cache path only. They do not replace clean-system installation, independent-host recovery, assistive technology or required hosted checks.

## Populated recovery rehearsal Â· 69286b3

On 69286b3, strict parsing of the scanned, immutable PDF now rejects encrypted input, a catalog without pages, invalid page trees and invalid page dimensions. All three new letters have real page objects and cross-reference tables. The regression explicitly rejects the previous catalog-only sample. The NuGet report with --vulnerable --include-transitive --no-restore covered 62 projects with no reported advisories.

The keyboard authoring run passed all 12 layouts without a split run using the real one-page attachment. Both languages and themes at 360, 768 and 1440 px completed incoming and linked outgoing registration through approval and closure. History assertions included Create, AttachVersion, Submit, Queue, Approve and Close. The upload traversal uses reverse Tab. This supersedes earlier marker-only fixtures for authoring.

Used isolated Windows Release binaries, PostgreSQL 18.7, Valkey and RustFS with synthetic data. Signed in, finalized a private file, checked its downloaded SHA-256 and denied metadata and download to another tenant. Stopped the writer, captured the database with pg_dump -Fc and read the object inventory. Restored the dump to a populated rehearsal copy before executing reverse SQL only on that copy. The reverse migration was refused by PostgreSQL.

Used pg_restore --exit-on-error with a fresh empty target and a separate object store. Compared deterministic row SHA-256 values for all 72 application and infrastructure tables, 1113 rows including 312 audit entries. Manifest SHA-256 was 9d4ee46d47732510f8e7d309214e170b06c490cc47ac695e56d553dfb1774ec6. All 4 object digests matched. Reapplied migrations and restarted with fresh Valkey. Owner read and digest passed again, both cross-tenant access attempts were denied. Stopping the restored database yielded 503 on readiness and 200 on liveness. The source snapshot was unchanged.

For rollback, suspend writes and jobs. Preserve the failed state and reconcile subsequent writes before reopening. Restore the matching binaries, databases and object versions to a fresh environment and compare row digests, audit history and permission checks. Do not run destructive reverse SQL on operational data. An independent recovery host is still required.

## Button contrast and focus at f39d60c

The default button inherited bright preset fills and a translucent focus ring. The shared component now limits background lightness and chroma while retaining the hue, uses white text and offsets the solid foreground outline by 3 px. This includes the admin signal alias.

Both clients built with npm run build. Both lint processes exited 0. The existing Fast Refresh warnings remain (dashboard 12, admin 8). With production CSS and classes read from the actual Button component, a Chromium keyboard fixture used Tab and checked focus-visible with a solid 3 px outline and 3 px gap on a card. Covered 6 dashboard accents in both themes and 7 admin accents in both themes for the default and signal variants. All 40 states passed. Minimum computed text contrast 5.78 to 1, modeled at 1.05 hover brightness 5.35 to 1 and focus outline against card 15.67 to 1. This focused fixture complements connected browser evidence. It does not certify every screen, custom palette or assistive technology.

## Forward attachment traversal

With forward-only Tab after file selection the earlier layout failed at Arabic light 768 px on 50e583e. The required file picker came after the decision buttons in document order. On f39d60c the letter panel now places it before comments and submission. Unrelated request types retain their order. The keyboard script now disallows reverse traversal at submission. All 12 connected layouts passed uninterrupted with a real paged PDF, incoming and outgoing correspondence and persisted history. The product selection also passed 16/16 route-mocked Chromium tests with no retries, skips or flaky results. The dashboard was rebuilt and linted after this change. The admin result applies to its identical tree from 50e583e.

On 69286b3 before the UI-only corrections, isolated ten-service Linux Compose project verify-docs-f191c3d9 built, started, ran migration and passed /health/ready and both /config.json checks. This was Docker Desktop. The earlier populated reverse SQL returned a nonzero result. Scoped numbers trigger the protective exception requiring a matched backup. Fresh-target recovery and all four object hashes passed independently.

## PDF completeness

At a1686b9 on Windows, Python 3.13, Pillow 13 and Poppler 26.11.0, python -B scripts/test-ocr-letter.py -v passed 6/6. Synthetic PDF rendering and metadata inspection used real pdftoppm and pdfinfo. Recognition was substituted to isolate page ordering, the ten-page boundary, missing middle and last rasters, absent text on the second page, UTF-16 limits and rejection before processing on digest mismatch. The CLI now refuses the whole result when a rendered page is missing or returns no text, including a legitimately blank page. It cannot detect omitted words within a recognized page.

A separate smoke check generated a two-page synthetic PDF using Pillow under Ubuntu 24.04 WSL. Each 1800 by 2200 page used Noto Naskh Arabic at 95 px and DejaVu Sans at 74 px. Windows Poppler rendered it through extract. A local subprocess adapter routed Tesseract only to WSL with OMP_THREAD_LIMIT=1. The returned digest matched SHA-256. All four new phrases appeared after excluding combining and formatting marks. The first page used مراجعة الطلب and Water supply. The second used رقم المعاملة and Inspection report. The initial PDF generator needed a seekable memory buffer before it could write PDF bytes to stdout. This focused run did not repeat the earlier 100-image benchmarks, call the API or use operational correspondence.

### Local extension verification · 2026-12-14

Source [9530152daa](https://github.com/GhaylStack/ghayl-docs/commit/9530152daa9c51d0b97c8bc86c3941430a0fe927). Architecture.Tests 64/64, Integration.Tests 12/12, Workflows.Tests 11/11. Windows Release, isolated PostgreSQL and RustFS, no skipped cases. [Case names, finish times and SHA-256 of the local TRX logs](extension-tests.json). Local evidence does not certify CI, an off-host recovery or a clean machine. The HTTP suite checked stale revisions, concurrent duplicate holds, blocked export while one of two holds remains, scoped manager rights, closure trigger, early recommendation refusal, and SHA-256 manifest readback. No production schedule is presumed and no deletion is executed.


### Explicit records decisions · 14 December 2026

Dashboard 3b9f9b0 passed the production build, targeted ESLint and all 24 Chromium workflow cases in Windows preview, including four Arabic and English declaration and legal hold regressions. Playwright report SHA-256 97479017b31f8afe8aac3d95a0d4177a7c87d61bea0e08774d0af0ed2820f60e. Enter inside a text or number field sent no governance action. Activating the chosen button with the keyboard selected the correct second hold or declaration. These cases intercept the API. The separate live HTTP suite used 9530152, unchanged on the server since that run.
