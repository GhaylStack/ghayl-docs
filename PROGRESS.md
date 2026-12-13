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

Windows source and handbook validation passed at 0d558ae. The new HTTP test removes a synthetic upload before attachment and retries with a fresh file. Run it with the full Docs filter and verify production scanning separately.

نجح التحقق من المصدر والدليل على Windows. يغطي الاختبار الجديد فقدان الملف المؤقت وإعادة المحاولة. يلزم تشغيله والتحقق من ماسح فعلي.

## Resume

Read [test evidence](docs/TEST-EVIDENCE.md) and [open checks](RELEASE-CHECKLIST.md) first. Use the PR head and disposable data. Repeat [setup and recovery](DEVELOPMENT.md), including private object recovery with hashes and access checks after restart. Confirm failure handling with a real scanner. Run authenticated browser journeys and clean Windows and Linux checks. Submit the evidence to the coordinator for release gates. No merge or deployment is authorized here.

## نقطة الاستئناف

ابدأ من آخر نسخة في المسودة واقرأ [سجل الاختبارات](docs/TEST-EVIDENCE.md) و[الفحوص المتبقية](RELEASE-CHECKLIST.md). أعد تجربة الاستعادة مع التخزين الخاص وقارن البصمات وصلاحيات التنزيل بعد إعادة التشغيل. اختبر تعطل التخزين والماسح الحقيقي، ثم رحلة مستخدم مسجّل وإقلاع النظامين من بيئة نظيفة. راجع [دليل المنتج](docs/ar/product.md) قبل اعتماد الترقيم ومواعيد الاستحقاق. تبقى بوابات الإصدار والدمج والنشر لدى المنسق.


## Windows checkpoint · 30ce15e

Release build, 9/9 unit, 64/64 architecture, 5/5 product HTTP and 106/106 additional HTTP tests passed. Chromium mocked suite, 12 passed. Connected login passed in both languages. See [test evidence](docs/TEST-EVIDENCE.md). Resume with clean Windows startup, data-preserving recovery, paired off-host recovery and remaining scope scenarios. Keep the draft open.
