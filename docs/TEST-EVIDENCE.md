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
