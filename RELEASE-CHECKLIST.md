# Ghayl Docs · مراجعة الإصدار | Release review

Private candidate. The coordinator owns all merge, publication and deployment decisions. Evidence and reproduction commands live in [the test log](docs/TEST-EVIDENCE.md).

- [x] Pinned source detached with licenses, notices, Tajawal OFL and dependency inventory retained.
- [x] Validate source and both rendered handbooks in Windows code page 1252 at 0d558ae.
- [x] Run the missing-object HTTP regression and verify the draft has no recorded version until a replacement succeeds. Test a lost copy response and failed cleanup separately.
- [x] ProductDocsRecords generated, reviewed and tested twice with DbMigrator on disposable PostgreSQL 18.7.
- [x] Local Release build, architecture and unit tests through c7bf462, including UTC rollover.
- [x] Arabic and English handbook rebuilt and compared from a clean archive.
- [x] Mocked Chromium register checks at 360, 768 and 1440 pixels in both themes and languages.
- [x] Database-only backup rehearsal with 10,000 synthetic letters and 10,000 decisions.
- [x] Focused HTTP tests against PostgreSQL and RustFS, additional session and file coverage, audit redaction.
- [x] Review three official competitor sources and run the synthetic bilingual OCR benchmark.
- [x] Upgrade 10,000 legacy records twice, compare the ordered checksum, reject destructive downgrade, exercise separate organizations, concurrent registration, clock-controlled year rollover and access after a unit move.
- [x] Run Windows Defender on synthetic staged and sealed PDFs. Simulate scan rejection, storage loss and failed cleanup. Remove the private orphan with the tenant-aware cleanup operation.
- [x] Restore database and private objects to fresh services on the same host. Verify all three digests, history and denied anonymous downloads. Stop PostgreSQL and observe ready 503 and live 200.
- [x] Decode both print-media labels in software. Exercise saved overdue preference and access revocation. Exceed 90/100 exact bilingual phrase pairs on both generated layouts.
- [x] Complete 12 live keyboard layouts across two runs, with intake, PDF upload, approval, reply and closure. Check focus, selector contrast and mocked loading, empty and retry states.
- [x] Forward Tab reached Submit in 12/12 uninterrupted connected journeys on f39d60c after moving mandatory attachments before the action.
- [ ] Complete [DOC-10](docs/ACCEPTANCE.md) on clean Windows and Linux hosts and restore on an independent host.
- [ ] Confirm use of the active organization root at registration, UTC rollover, Muscat due-day policy, PDF limits and classifications with the owner.
- [ ] Qualify production scanner policy including the Linux provider, crash reconciliation and audit dead-letter handling.
- [ ] Reprint legacy labels and check physical hardware, representative operational scans and assistive technology.
- [ ] Approve performance thresholds and run a sustained mixed workload.
- [ ] Verify AWS CLI image metadata refresh and protected hosted CI on the final candidate. Review all findings before distribution.

## قرارات المراجعة

النسخة خاصة. نجح التحقق من الترقيم والنسخ والاستعادة على المضيف نفسه وتعطل التخزين. يبقى اختبار الاستعادة على مضيف مستقل والإقلاع على نظامين نظيفين واعتماد سياسات الفحص والترقيم. يلزم التحقق من الملصقات الورقية بعد إعادة طباعتها واختبار المسوحات الواقعية والإتاحة والأداء ومراجعة نتائج التحقق للنسخة النهائية. يتولى المنسق الدمج والنشر.

## Windows review · 30ce15e

- [x] Release build, both clients, scoped tests, authenticated bilingual smoke and isolated database inventory restore. [Evidence](docs/TEST-EVIDENCE.md)
- [ ] Confirm clean-host startup, independent recovery, assistive technology, the operational performance budget and hosted CI at the final candidate.

- [x] Theme lifetime review · 69286b3. Release compiled with zero warnings. Passed the scoped product, tenant, permissions and cache-lifetime tests. [Evidence](docs/TEST-EVIDENCE.md)

- [x] Populated rollback impact and same-host database and object-store restore with tenant denials at 69286b3. [Evidence](docs/TEST-EVIDENCE.md)
- [ ] Verify independent-host recovery and the exact reviewed commit in CI.

- [x] Both client builds and lint exited 0 at f39d60c. All 40 primary button color and focus states passed. [Details](docs/TEST-EVIDENCE.md)
- [x] Local OCR input and page completeness checks at a1686b9. Six tests passed and a separate generated PDF returned all four known phrases.
