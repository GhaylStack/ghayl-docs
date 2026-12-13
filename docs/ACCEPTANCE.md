# Ghayl Docs acceptance register

The [scope review](https://github.com/GhaylStack/ghayl-docs/pull/1) has seven P0 and four P1 criteria. This register uses their row order. P2 retention and disposal remain deferred. A proved criterion covers the recorded conditions only. Release approval and hosted CI remain separate.

| ID | Priority | Criterion | Status | Remaining work | Owner | Tested SHA | Evidence path | Blocker |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| DOC-01 | P0 | Independent organization, UTC year and direction sequences under concurrency, stable identical retries, conflict on changes and preserved 00017 | proved | None for this scenario | Docs backend | 96d076b | [Register](TEST-EVIDENCE.md#register) | None |
| DOC-02 | P0 | Check approved routing path, classification, party, subject, response flag and calendar day across languages | proved | None for this scenario | Docs backend | e265e40 | [Register](TEST-EVIDENCE.md#register) and [Browser](TEST-EVIDENCE.md#browser) | None |
| DOC-03 | P0 | Deny public, missing, unrelated, spoofed, oversized or unscanned originals. No dangling version on failure. Match authorized bytes after restore | proved | None for this scenario | Files | e265e40, 69286b3 | [Originals](TEST-EVIDENCE.md#originals) and [Recovery](TEST-EVIDENCE.md#recovery) | None |
| DOC-04 | P0 | Require same-unit approved incoming, separate outgoing number and approved reply before reasoned closure. Restore both documents and parent deadline | proved | None for this scenario | Docs backend | e265e40 | [Recovery](TEST-EVIDENCE.md#recovery) | None |
| DOC-05 | P0 | Match Arabic variants beyond the latest 100, filter by unit, direction and exact number, deny unauthorized detail, counts and downloads | proved | None for this scenario | Docs backend | 96d076b | [Register](TEST-EVIDENCE.md#register) | None |
| DOC-06 | P0 | Preserve actor, time, assignment, version, transition and reason through restart. Refuse ordinary overwrite and delete | proved | None for this scenario | Docs backend | e265e40 | [Recovery](TEST-EVIDENCE.md#recovery) | None |
| DOC-07 | P1 | Preserve referral sender, recipient, due date and one acknowledgment. Reject stale changes and recheck both version downloads | proved | None for this scenario | Docs backend | 96d076b | [Originals](TEST-EVIDENCE.md#originals) | None |
| DOC-08 | P1 | Print Code 39, authorize exact scans and reapply personal overdue filter after revocation | proved | Qualify physical media separately. Live HTTP authorization and mocked filter reopening tested separately | Dashboard QA | 63b2b5f, 2941cad | [Register](TEST-EVIDENCE.md#register) and [Browser](TEST-EVIDENCE.md#browser) | None for software decoding |
| DOC-09 | P1 | Index private local OCR per version, locate 90 of 100 labeled mixed-language documents and disclose misses | proved | Validate independently on operational scans before relying on accuracy estimates | OCR QA | 63b2b5f, 2941cad, a1686b9 | [OCR](TEST-EVIDENCE.md#ocr) and [PDF completeness](TEST-EVIDENCE.md#pdf-completeness) | None for synthetic benchmark |
| DOC-10 | P0 | Clean Windows and Linux installs, repeat migration, restore database and private objects on another host, compare audit and readiness | externally blocked | Repeat on fresh hosts and an independent recovery machine | Operations | e265e40, 69286b3 | [Recovery](TEST-EVIDENCE.md#recovery) | Only existing Windows host with Docker and WSL available |
| DOC-11 | P1 | Keyboard journey in both languages and themes at 360, 768 and 1440 px with visible focus, contrast and loading, empty and error states | proved | Confirm assistive technology with operational users | Dashboard QA | 9f63ee3, 2941cad, 69c8dba, a02ea36, 69286b3, f39d60c | [Browser](TEST-EVIDENCE.md#browser) and [Keyboard authoring](TEST-EVIDENCE.md#keyboard-authoring) | All twelve passed together with forward Tab after upload |

## Registration policy under review

Multiple independent roots can exist in a single tenant. The active top-level ancestor of the authorized unit defines the organization at registration. A tenant-wide sequence would combine those roots. Independent department sequences would split a single organization. Record numbers start at draft creation. The date boundary remains UTC and overdue views use Muscat calendar dates. The organization code is internal to the tenant. Legacy entries have no known historical root and keep their existing unique numbers. A unit move affects future allocations and live access. It never rewrites history. A new reply to a numbered organization record must still match the original root and unit.

## قرار الترقيم

تُحدّد المؤسسة بجذر الوحدة النشطة ضمن المستأجر وقت تسجيل المسودة. يظل رقم القيد ثابتًا عند انتقال الوحدة وتتغير صلاحيات الاطلاع حسب المنح الحالية. لا ننسب القيود القديمة إلى مؤسسة بأثر رجعي. تتجدد التسلسلات مع السنة بالتوقيت العالمي وتُحسب المهل بتقويم مسقط. لا يثبت تسجيل الرد إرساله أو تسليمه.
