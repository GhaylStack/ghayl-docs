# Ghayl Docs · مراجعة الإصدار | Release review

Private candidate. The coordinator owns all merge, publication and deployment decisions. Evidence and reproduction commands live in [the test log](docs/TEST-EVIDENCE.md).

- [x] Pinned source detached with licenses, notices, Tajawal OFL and dependency inventory retained.
- [x] Validate source and both rendered handbooks in Windows code page 1252 at 0d558ae.
- [ ] Run the missing-object HTTP regression and verify the draft has no recorded version until a replacement succeeds. Test a lost copy response and failed cleanup separately.
- [x] ProductDocsRecords generated, reviewed and tested twice with DbMigrator on disposable PostgreSQL 18.7.
- [x] Local Release build, architecture and unit tests through c7bf462, including UTC rollover.
- [x] Arabic and English handbook rebuilt and compared from a clean archive.
- [x] Mocked Chromium register checks at 360, 768 and 1440 pixels in both themes and languages.
- [x] Database-only backup rehearsal with 10,000 synthetic letters and 10,000 decisions.
- [x] Focused HTTP tests against PostgreSQL and RustFS, additional session and file coverage, audit redaction.
- [x] Review three official competitor sources and run the synthetic bilingual OCR benchmark.
- [ ] Rehearse coordinated database and private object recovery on an isolated host. Compare version digests and signed download permissions after restart.
- [ ] Confirm tenant as registration authority, UTC rollover, Muscat due-day policy, PDF limits and class vocabulary with the owner. Test grants across unit moves and concurrent registration through a real year transition.
- [ ] Provision an approved malware scanner. Confirm rejection on scan and object-store failure. Review private orphan reconciliation on aborted transactions and audit dead-letter handling.
- [ ] Benchmark representative labeled scans and test accessibility with real authenticated users, keyboard and a screen reader. Include contrast, empty and failure states.
- [ ] Approve performance thresholds and run a sustained mixed workload. Validate service readiness during database outages.
- [ ] Verify Amazon Linux metadata refresh in the AWS CLI image. Prove clean Windows and Linux launches and current-commit CI on the protected release path. Review all findings before distribution.

## قرارات المراجعة

النسخة خاصة. لا يعتمد الإطلاق قبل اختبار استعادة الملفات الخاصة وقاعدة البيانات معًا والتحقق من البصمات والصلاحيات بعد إعادة التشغيل. يلزم اعتماد جهة الترقيم والسنة وحدود الملفات والتصنيفات، وتشغيل ماسح فعلي، واختبار تعطل التخزين ومراجعة أحداث التدقيق المتعثرة. راجع دقة استخراج النص على مسوحات واقعية والإتاحة والأداء وإقلاع النظامين ونتائج التحقق للنسخة النهائية. يتولى المنسق الدمج والنشر.


## Windows review · 30ce15e

- [x] Release build, both clients, scoped tests, authenticated bilingual smoke and isolated database inventory restore. [Evidence](docs/TEST-EVIDENCE.md)
- [ ] Confirm clean-host startup, full P0/P1 journeys, production recovery, off-host recovery, accessibility, performance and CI at the final candidate.
