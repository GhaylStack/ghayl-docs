# Ghayl Docs · QA cycle 2 · 2026-12-13

Private [draft #2](https://github.com/GhaylStack/ghayl-docs/pull/2), branch `codex/docs-release`. Started at aa20b9b7d9228a21d32345d315475c19e6a8d9d1. Read [progress](../PROGRESS.md) and the [scope matrix](https://github.com/GhaylStack/ghayl-docs/blob/84a66ad/FEATURE-MATRIX.md) without changing coordinator files. Earlier evidence remains in [cycle 1](TEST-EVIDENCE.md).

## Decisions and focused checks

- **8755bc19526896d82f88f59c100872f9e9d46559**. The incoming requester closes the case. A response-required case accepts an approved same-unit outgoing reply by the requester or the currently acknowledged recipient with an active request grant. A pending reply cannot close the case. Reassignment does not grant the previous recipient continuing authority.
- Checking metadata during attachment remains possible. Issuing a download URL now requires a clean, available, undeleted asset, current access and a sealed private version for that tenant and request. Already issued signed URLs remain usable until expiry. Keep the TTL short.
- Files domain tests **14/14**. Infected, unscanned, failed and unknown verdicts quarantine the asset. Outside Development the built-in dummy scanner blocks workflow finalization and sealing. This proves verdict handling at the domain boundary. No approved production scanner was connected.
- Audit tests **26/26** initially. The version event records the ordinal instead of its digest. Entity changes and JSON mask digest, original filename and storage key in addition to derived text. **46b965d7d9728c79a045a796a209065c81c421f6** extended masking to sanitized filenames and added five JSON cases. **31/31** in the expanded selection, including the earlier cases. Historical audit rows were not rewritten.

## Reproduction

Linux, .NET 11.0.101 and Node 26.14.0 with the restored workspace from cycle 1. Build of Integration.Tests including references succeeded with zero warnings and errors.

```sh
dotnet build src/Tests/Integration.Tests/Integration.Tests.csproj -c Release --no-restore -warnaserror
dotnet test src/Tests/Files.Tests/Files.Tests.csproj -c Release --no-restore -p:BuildProjectReferences=false --filter 'FullyQualifiedName~FileAssetTests|FullyQualifiedName~AuditingSaveChangesInterceptorTests|FullyQualifiedName~JsonMaskingServiceTests'
dotnet test src/Tests/Integration.Tests/Integration.Tests.csproj -c Release --no-build --filter 'FullyQualifiedName~WorkflowTests.Docs_'
dotnet build src/Modules/Auditing/Modules.Auditing/Modules.Auditing.csproj -c Release --no-restore --no-dependencies -warnaserror
dotnet test src/Tests/Auditing.Tests/Auditing.Tests.csproj -c Release --no-restore -p:BuildProjectReferences=false --filter 'FullyQualifiedName~AuditingSaveChangesInterceptorTests|FullyQualifiedName~JsonMaskingServiceTests'
```

## Live investigation

The first HTTP suite on 8755bc1 passed **3/3** in 61 s with Testcontainers PostgreSQL and RustFS. The extended versions case checks a finalized file cannot be downloaded before sealing, both versions download for an authorized recipient, unrelated users are denied, a pending staff reply cannot close a required response and the owner's retry after staff reply approval succeeds. Workflow history shows version numbers 1 and 2.

In a disposable development tenant, Chromium initially rejected the local API certificate. The ephemeral test browser then pinned its exported public key. A root login to the tenant dashboard returned 403 as designed. The Acme tenant admin successfully signed in, saved a draft, searched in Arabic and read both versions. Browser UI actions cover login, draft entry and search. Organization setup, version uploads and downloads use Playwright's HTTP client with the real session. The two small synthetic PDF-shaped payloads exercise storage and digest behavior, not PDF parsing.

**Regression found during live verification.** On the first fixture, matching across 114 audit records found zero digest matches but 8 filename matches, 4 current key matches and 4 signed query matches. Categories overlap. The source included HTTP previews and serialized relocation messages. Filename masking alone was insufficient. No historical audit data was edited. Keep previous test volumes isolated and restrict access to any old previews until signed links expire.

**72da9bfdbe0fa8b8bd6cf49c2b30e937a7b1273c** retains activity events and omits bodies for Files and Workflows. It masks OutboxMessages.Payload at the entity audit boundary without changing message delivery. The added route test checks the body-only metadata for both groups. **7919664449e618df7cfcb1ceccb0b5e893963d5b** adds the reusable [live runner](../scripts/qa-docs-live.cjs) without changing the application.

```sh
dotnet build src/Tests/Integration.Tests/Integration.Tests.csproj -c Release -warnaserror
dotnet test src/Tests/Integration.Tests/Integration.Tests.csproj -c Release --no-build --filter 'FullyQualifiedName~WorkflowTests.Docs_'
# In the disposable Aspire checkout with the earlier local CA mounts
LocalResources__Lifetime=Session LocalResources__Prefix=docsqaevents DevelopmentTools__PgAdmin=false DevelopmentTools__RedisInsight=false bash run-local.sh
# From the branch checkout in another shell with the same dev certificate
dotnet dev-certs https --export-path ../devqa.pem --format PEM
export NODE_EXTRA_CA_CERTS="$PWD/../devqa.pem"
# Provide DOCS_QA_DEMO_PASSWORD from the local demo seed through the environment
node scripts/qa-docs-live.cjs create ../cycle2.json
```

Use a fresh manifest path accessible only to the test operator. No network mocks, production data or external endpoints are required. The two clients use loopback. A development scanner stub is active.

### Inspect without exporting payloads

Run the following on the disposable database after audit delivery. Use aggregate counts only. Test data uses the name letter.pdf. Compare event counts against the original database separately from additional login activity after restart.

```sql
SELECT count(*) FROM audit."AuditRecords";
SELECT count(*) FROM audit."AuditRecords" a
WHERE EXISTS (SELECT 1 FROM workflows."Attachments" v WHERE v."LetterVersion" IS NOT NULL
  AND strpos(a::text, v."Digest") > 0);
SELECT count(*) FROM audit."AuditRecords" a
WHERE EXISTS (SELECT 1 FROM files."FileAssets" f JOIN workflows."Attachments" v ON f."Id" = v."FileId"
  WHERE v."LetterVersion" IS NOT NULL AND strpos(a::text, f."StorageKey") > 0);
SELECT count(*) FROM audit."AuditRecords" WHERE "PayloadJson"::text LIKE '%letter.pdf%';
SELECT count(*) FROM audit."AuditRecords" WHERE "PayloadJson"::text LIKE '%X-Amz-Signature%';
SELECT count(*) FROM audit."AuditRecords" WHERE "PayloadJson"::text LIKE '%/workflows/%'
  OR "PayloadJson"::text LIKE '%/files/%';
SELECT count(*), count(DISTINCT "Digest") FROM workflows."Attachments" WHERE "LetterVersion" IS NOT NULL;
SELECT count(*) FROM workflows."Decisions";
```

### Results and coordinated cold restore

Final focused HTTP selection **4/4** in 42 seconds, including endpoint audit metadata. Rebuild 3m40s with zero warnings or errors. Two fresh authenticated fixture runs against the corrected code created two drafts and four version bindings. The first used the scratch Playwright harness and the second used the checked-in runner. Both used the same two byte samples. Each denied both pre-seal URL requests, verified both signed downloads and denied both unsigned object reads. A sample of 214 audit rows returned zero matches for each of the filename, signed query, storage key and digest checks. 62 rows matched the Files or Workflows activity paths. These are point-in-time counts during asynchronous audit writes.

Captured a sorted list of 228 audit IDs shortly before stopping the source. Stopped the entire session and verified neither volume was mounted by a running container. Created two **new** Docker volumes on the same Linux engine. No live database file copying, overwrite of original volumes, Redis restore or production data. Cold copies retained ownership and file modes. The following is the copy and compare procedure. Only run it after stopping the isolated source.

```sh
set -eu
for suffix in postgres18-alpine-data rustfs-data; do
  src=docsqaevents-$suffix
  dst=docsqarestored-$suffix
  docker volume inspect "$src" >/dev/null
  test -z "$(docker ps -q --filter volume="$src")"
  if docker volume inspect "$dst" >/dev/null 2>&1; then exit 3; fi
  docker volume create "$dst"
  docker run --rm --network none --user 0 --entrypoint sh \
    -v "$src":/source:ro -v "$dst":/target postgres:18.7-alpine -ec '
      test -z "$(ls -A /target)"
      test -n "$(ls -A /source)"
      cp -a /source/. /target/
      for path in source target; do
        (cd /$path; find . -type f -exec sha256sum {} + | sort > /tmp/$path)
      done
      cmp /tmp/source /tmp/target
      wc -l /tmp/source
      sha256sum /tmp/source'
done
LocalResources__Lifetime=Session LocalResources__Prefix=docsqarestored DevelopmentTools__PgAdmin=false DevelopmentTools__RedisInsight=false bash run-local.sh
# In a separate shell after readiness, with the same demo environment
node scripts/qa-docs-live.cjs verify ../cycle2.json
node scripts/qa-docs-live.cjs verify ../qa2manifest.json
```

The second verify command uses the scratch run's private manifest. To reproduce both runs, use create with two different filenames before shutdown. Both source and target file inventories matched before restart.

| Volume | Files | SHA-256 of sorted file inventory |
| --- | ---: | --- |
| PostgreSQL | 1,718 | 878e0e8248230437a75a5c57a33218a3aa7f65cae22f642b8ac7761bc83f2918 |
| RustFS | 21 | b9acf2cd77ada0855d63f7360bfe81c9b04c2331e96a46842dd44c988ddd4010 |

Before post-restore browser traffic, the database returned **228/228** original audit IDs with no missing or extra rows. Sorted ID files matched byte for byte (SHA-256 `318316c6c2216cf9bd113c6504614be55452e931bcc89dbed41d9f0539a05e5b`). The aggregate queries returned 62 activity matches, 6 workflow decisions, 4 versions, 2 distinct digests and zero sensitive matches on all 228 rows. The comparison was performed on the source before shutdown and on the restored database before login.

```sh
docker exec "$pg" psql -U postgres -d ghayldocs-db -Atc 'select "Id" from audit."AuditRecords" order by "Id"' > ../eventids
# Repeat on the restored container to ../afterids
cmp ../eventids ../afterids
sha256sum ../afterids
```

**Restored live verification passed twice** with fresh Chromium sessions. Both Arabic searches returned the corresponding draft, both three-event histories matched, all four signed reads returned the expected digests and four unsigned reads were denied. A subsequent sample showed 309 audit rows, zero missing original IDs, 84 activity matches and still zero matches for the tested private values. Stopped the disposable session.

## Remaining scope

- The Development scanner is a stub. Live malicious-content detection, scanner outages and a production scanner integration remain unverified. PDF header and trailer checks do not validate an entire PDF. Existing issued URLs are not revoked on a grant change.
- The cold restore used separate volumes on the same Docker engine. It covers two draft histories and version bytes. A separate host, disaster recovery with lost credentials, online backups, orphan cleanup and revoked-user download after restore remain unproven. The referral reply and closure were exercised in HTTP integration separately.
- Timings above are test durations. No load benchmark or recovery time objective was measured. Earlier environment limitations apply. Windows, independent validation, hosted gates and merge decisions remain with the coordinator.

## خلاصة الدورة الثانية

احتسب الإغلاق رد المستلم الحالي بعد تأكيد الإحالة واعتماد الرد والتحقق من صلاحيات الوحدة. مُنع تنزيل الملف قبل ربطه بإصدار خاص مفحوص، وأصبحت نتائج الفحص غير السليمة تؤدي إلى الحجر. كشف الاختبار الحي بقاء روابط موقّعة ومسارات خاصة في سجل التدقيق. حجب الإصلاح محتوى الطلب والاستجابة ورسائل النقل مع حفظ أحداث النشاط. لم نعدّل السجلات السابقة.

نجحت 14 حالة للملفات و31 للتدقيق و4 للتكامل. شملت التجربة الحية تسجيل الدخول وإنشاء المسودة والبحث العربي، مع رفع الملفات عبر HTTP. بعد استعادة قاعدة البيانات ومخزن الملفات في وحدات جديدة على المضيف نفسه، تطابقت معرّفات التدقيق الـ228 وسجلا المسودتين وبصمات الإصدارات الأربعة، ورُفض التنزيل دون توقيع. يبقى اختبار الماسح الحقيقي والاستعادة على مضيف مستقل وإلغاء الصلاحيات بعد الاستعادة. لم نقس أداء الإنتاج أو زمن التعافي.

## Follow-up after concurrent branch updates

While the recovery report was being prepared, 0d558ae and 7a03df2 arrived on the implementation branch. Reapplied only the report over those commits. At **1a8e510e1b204b318db2746e3556058dd6d42a30**, rebuilt the two affected projects against the already built dependencies. Both succeeded with zero warnings and errors. The expanded selection passed **5/5** in 32 s against PostgreSQL and RustFS. This supersedes the 4-case HTTP count. Removing a staged object produced a conflict, left revision 1 with no versions, prevented submission and allowed a fresh replacement. The earlier live browser and cold recovery evidence predates the additional staging check. No additional browser or recovery pass is claimed for this SHA.

```sh
dotnet build src/Modules/Files/Modules.Files/Modules.Files.csproj -c Release --no-dependencies --no-restore -warnaserror
dotnet build src/Tests/Integration.Tests/Integration.Tests.csproj -c Release --no-dependencies --no-restore -warnaserror
dotnet test src/Tests/Integration.Tests/Integration.Tests.csproj -c Release --no-build --filter 'FullyQualifiedName~WorkflowTests.Docs_'
```

بعد تحديث المنسق نجحت حالات التكامل الخمس في 32 ثانية، ومنها فقدان الملف المرحلي وإعادة الرفع دون إنشاء إصدار معلّق. تحل هذه النتيجة محل العدد السابق. تجربة المتصفح والاستعادة تخص النسخة التي سبقت تحديث المنسق.
