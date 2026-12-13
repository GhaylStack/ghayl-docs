# Ghayl Docs development

[English handbook](docs/en/development.md) · [دليل التطوير](docs/ar/development.md) · [Checks](docs/en/testing.md)

Use the prepared solution `src/GhaylDocs.slnx` and work on a feature branch. Check the source baseline in [product.json](product.json) and follow [AGENTS.md](AGENTS.md). The product module is `Workflows`. The tenant page starts at `clients/dashboard/src/pages/docs/page.tsx`.

```sh
dotnet restore src/GhaylDocs.slnx
dotnet build src/GhaylDocs.slnx -c Release -warnaserror
npm ci --prefix clients/dashboard
npm run build --prefix clients/dashboard
npm run lint --prefix clients/dashboard
```

## Local documentation

```sh
npm install --ignore-scripts
npm run docs:build
```

Open `site/index.html`. Keep both guides and the rendered tree in sync. Confirm source links and RTL layout after any page change. Retain the foundation and font licenses.

## Private verification

Use the pinned versions in product.json. A prepared checkout includes the source marker, solution, migration, lockfile, license notices and rendered handbook. Run the following in the repository root.

```sh
python3 scripts/validate-repository.py
python3 .github/scripts/check-product.py
dotnet restore src/GhaylDocs.slnx
dotnet build src/GhaylDocs.slnx -c Release --no-restore -warnaserror
dotnet test src/Tests/Auditing.Tests/Auditing.Tests.csproj -c Release --no-build
dotnet test src/Tests/Workflows.Tests/Workflows.Tests.csproj -c Release --no-build
dotnet test src/Tests/Architecture.Tests/Architecture.Tests.csproj -c Release --no-build
dotnet test src/Tests/Integration.Tests/Integration.Tests.csproj -c Release --no-build --filter "FullyQualifiedName~WorkflowTests.Docs_"
npm ci --ignore-scripts
node scripts/build-docs.mjs
git diff --exit-code -- site
```

For a fresh generation only, run the pinned bootstrap and integration first. Prepare-migrations restores the solution before querying EF metadata, then normalizes the new migration class name without changing the database ID. Never regenerate a migration already applied to an environment. See [test evidence](docs/TEST-EVIDENCE.md) and [operational guidance](docs/en/product.md).

## التحقق الخاص

نفّذ الأوامر أعلاه من جذر النسخة المجهزة، مع Docker بحاويات لينكس لاختبارات التكامل. عند التوليد الأول فقط شغّل التهيئة والدمج قبل إعداد الترحيل. يستعيد برنامج الترحيل الحل قبل قراءة بيانات EF ويحافظ على معرّف الترحيل. لا تُعِد توليد ترحيل سبق تطبيقه. راجع [دليل التشغيل](docs/ar/product.md) و[نتائج الاختبارات](docs/TEST-EVIDENCE.md).

### PostgreSQL recovery rehearsal

Create an isolated database named `docsqa` and set DatabaseOptions__ConnectionString in the process environment. Use temporary seed credentials and a restricted directory for the dump. Use PostgreSQL 18 client tools with PGHOST, PGPORT, PGUSER and a private password file. Never point this fixture at an operational tenant.

```sh
dotnet src/Host/GhaylDocs.DbMigrator/bin/Release/net11.0/GhaylDocs.DbMigrator.dll apply --seed
dotnet src/Host/GhaylDocs.DbMigrator/bin/Release/net11.0/GhaylDocs.DbMigrator.dll apply --seed
psql -d docsqa -f scripts/rehearse-register.sql
pg_dump -Fc docsqa > docsqa.dump
createdb docsrestored
pg_restore --exit-on-error -d docsrestored docsqa.dump
```

Run this comparison in each database. The checksum detects fixture differences only. It is independent of the SHA-256 verification needed for the private file store.

```sql
SELECT count(*), count(DISTINCT "Number"),
       md5(string_agg(l::text || d::text, '|' ORDER BY "Number"))
FROM workflows."Letters" l
JOIN workflows."Decisions" d USING ("TenantId", "RequestId");
```

استخدم قاعدة اختبار معزولة وفارغة باسم docsqa وشغّل الأوامر أعلاه مرة واحدة لكل تجربة. احمِ ملف النسخة الاحتياطية وقارن عدد السجلات وبصمة بيانات الاختبار في القاعدتين. افحص مخزن المرفقات الخاصة وبصمات SHA-256 في تجربة استعادة منفصلة.

## Organization register upgrade

Use DbMigrator for every tenant. Keep backups of the previous application, database, private objects and tenant configuration together. Pause writes during index replacement. Before upgrading a disposable ProductDocsRecords fixture run scripts/rehearse-register.sql in docsqa and record the count, distinct Number values and ordered digest of the joined Letters, Requests and Decisions. After two DbMigrator apply runs repeat that check. Legacy numbers have null RegisterRootId and RegisterCode. PostgreSQL NULLS NOT DISTINCT protects their original sequence. Current numbers use the root of the authorized active unit at draft creation. The tenant advisory lock serializes registration with hierarchy changes. Existing labels and retry keys keep their original identity.

An empty rehearsal may reverse OrganizationRegisters. Down rejects any organization-scoped registration because reverting would lose its authority and could merge equal sequences. In that case coordinate a matched backup restoration and reconcile newer writes before reopening.

## Private version recovery

On an isolated Windows service account use Files__Scanner=WindowsDefender, private temporary storage, and synthetic inputs. Check service rights and Defender policy including sample submission before allowing any sensitive data. Non-Windows production deployments require an approved IFileScanner implementation. A positive scan alone does not prove that a PDF is well formed or safe.

Run scripts/qa-docs-live.cjs create with a fresh private manifest path on the disposable stack. Stop writers, back up PostgreSQL and private objects together, and restore to fresh services with an empty cache. Run the same script with verify and the existing manifest. DOCS_QA_MATRIX=yes adds 12 authenticated keyboard checks after restore. The file endpoint GET /api/v1/files/{id}/letter validates current authorization and digest for every request. GET /api/v1/files/{id}/url rejects sealed letters. Allow older signed links to expire before relying on immediate revocation. Preserve the local certificate and demo configuration requirements in the script. Keep manifests outside source control.

## Keyboard and print rehearsal

Start only a disposable demo with an empty register, localhost dashboard and HTTPS API, private storage with the dashboard origin allowed for direct PUT, and a supported scanner. Set DOCS_QA_URL and DOCS_QA_API to their respective localhost origins including ports and without trailing slashes. Use NODE_EXTRA_CA_CERTS for the public localhost development certificate and inject DOCS_QA_DEMO_PASSWORD from the disposable seed configuration. Install dashboard dependencies and Playwright Chromium. Run node --use-system-ca scripts/qa-docs-keyboard.cjs once per disposable environment. It creates an isolated self-review path via API, then uses the keyboard for both documents and the file chooser for PDF selection. A successful full run leaves 12 closed test threads with 24 versions. To resume a layout add --from=en-US-light-1440 with the desired locale, theme and width. Keep evidence for each completed layout and distinguish resumed runs from full runs. Separate HTTP tests exercise reviewer boundaries. Stop and discard the disposable environment when done.

Run the dashboard Playwright Docs suite with one worker. Preserve the two print PNGs in the results folder. In an isolated Python environment with Pillow and zxing-cpp run python scripts/check-docs-labels.py against that folder. Reprint older labels and verify with the intended printer and reader before operational use.

## اختبار لوحة المفاتيح والطباعة

استخدم بيئة مؤقتة خالية من البيانات الحقيقية. تختبر الرحلة اثنتي عشرة حالة وتنشئ أربعًا وعشرين نسخة تجريبية. لا تسجل كلمة المرور أو روابط التخزين. افحص صور الطباعة بقارئ برمجي ثم تحقّق من الملصقات الورقية بالطابعة والقارئ المخصصين للعمل.
