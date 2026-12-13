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
