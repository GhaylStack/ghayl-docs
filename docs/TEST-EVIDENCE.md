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
