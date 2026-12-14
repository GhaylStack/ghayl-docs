# Ghayl Docs | سجل المراسلات

## Replies from search · 14 December 2026

[Oracle Aconex mail dimensions](https://docs.oracle.com/cd/F49731_01/English/user/subarea_ref/98650.htm) document a unique mail number, status and response requirement. In Ghayl, preparing a reply from an older search result keeps the incoming number and deadline visible and restricts path selection to its unit. A missing parent blocks saving until the user resolves the selection. Documentation review only.

تعرض وثائق Aconex رقمًا مستقلًا للمراسلة وحالتها ووجوب الرد. في غيل يبقى رقم الوارد وموعده ظاهرين عند إعداد رد من نتائج البحث وتقتصر المسارات على وحدته. يتوقف الحفظ عند غياب الأصل حتى تُراجع المراسلة المختارة. اقتصرت المقارنة على الوثائق.

## Product decision

Registry clerks need to register an incoming letter once, assign a response deadline and later prove which outgoing reply addressed it. Department staff need a scoped queue. Records officers need preserved originals and traceable corrections. Make correspondence the first complete journey, with archival governance added under an approved policy.

## Competitive evidence

The middle column reports documented capabilities. The final column and release plan are design recommendations. No competitor runtime was tested.

| Official source | Documented behavior | Decision for Docs |
| --- | --- | --- |
| [Oracle Aconex mail dimensions](https://docs.oracle.com/cd/F49731_01/English/user/subarea_ref/98650.htm) | A mail has its own number. All messages in a thread share the initial reference number. Response-required and due-date fields are distinct. | Assign a local number to each letter and preserve the thread reference, external sender number and original due date separately. |
| [Paperless-ngx usage guide](https://github.com/paperless-ngx/paperless-ngx/blob/main/docs/usage.md) | Supports correspondents, document types, tags, physical archive serial numbers, document versions and object permissions. | Make metadata searchable before adding OCR. Keep physical location independent of digital identity. Check permissions at download and search time. |
| [Microsoft Purview records management](https://learn.microsoft.com/en-us/purview/records-management?view=o365-worldwide) | Retention labels can declare records. File plans organize retention requirements. Disposition reviews and proof of deletion support end-of-life decisions. | Separate closing a correspondence case from destruction authority. Defer disposal until retention rules, holds and review evidence are implemented. |

## Feature priorities

| Priority | Registry and search | Controls and exit criterion |
| --- | --- | --- |
| P0 | Incoming and outgoing registers, sender or recipient, bilingual subject support, assigned unit, due date, linked reply and metadata search. | Unique registration, protected original PDF, digest, scoped access and event history. Reconstruct the thread after restart. |
| P1 | Internal referrals with acknowledgment, new file versions, barcode labels for physical files, saved overdue searches and locally processed OCR. | Preserve prior bytes, record transfer history and enforce the same permissions on OCR text, snippets and downloads. Benchmark mixed Arabic and English scans before enabling OCR. |
| P2 | File plan, record declaration, retention triggers, legal holds, disposition review and controlled export. | Require approved schedules, hold precedence tests and evidence of each authorized disposal. No automatic destruction by default. |

## Proposed release and acceptance tests

These targets describe the research roadmap. See [the current English scope](../en/product.md) or [النطاق الحالي](../ar/product.md) for implementation and validation status.

A clerk registers an Arabic PDF as incoming, enters the sender’s original reference, assigns a unit and requests a response by a local calendar date. An authorized clerk registers the outgoing PDF in reply. The unit closes the case with a reason. Registering a reply records a document and does not imply external dispatch or delivery.

1. Submit two distinct letters concurrently. Allocate distinct numbers within organization, direction and register year. Retry a successful submission with its original key and receive the same number. Preserve an external reference containing leading zeroes.
2. Validate upload size and PDF type before registration. Reject invalid content. Simulate storage failure and confirm there is no visible record pointing to missing bytes. Download the accepted original and compare its SHA-256 digest.
3. Search for خطاب رقم ١٢ and its Western-digit equivalent. Return the authorized result, preserving original text. Search by exact local number and filter by unit, direction and overdue status.
4. A different unit without access cannot discover the subject through search counts, open the record by identifier or retrieve its bytes. Deny cross-organization links. Recheck both ends of every reply link.
5. Give the reply a distinct outgoing number and the same thread reference. Keep the original deadline visible. Require a linked reply to close this response-required case. Show who registered, assigned, replied and closed after restart.
6. Reject overwrite and ordinary deletion of a registered original. Verify closure preserves both files. Changing display language leaves identifiers, bytes and due dates unchanged.

## Arabic, English and local operation

Use وارد, صادر, الجهة and رقم الإشارة with English equivalents. Isolate mixed-direction reference numbers in tables and printable receipts. Normalize digits and optional Arabic diacritics for search only. Store due dates as local calendar dates so time-zone conversion never shifts the day. Keep originals, indexes and future OCR on operator-controlled infrastructure.

## Dependencies and limits

Agree on register year and numbering policy before migration. Unique numbers do not imply a gapless sequence. A digest supports integrity checks but cannot prove authorship. Production intake needs private storage, malware screening, backup restoration tests and a policy for access to restricted correspondence. Retention and legal admissibility require jurisdiction-specific review.

No competitor code or assets are proposed. The [Paperless-ngx repository](https://github.com/paperless-ngx/paperless-ngx) identifies GPL-3.0. Review distribution and source obligations before any later code reuse. Treat Oracle and Microsoft documentation as reference material only.

## Source review · 2026-12-13

Rechecked the three official references above. Aconex informed the separation of reply number and parent deadline. Paperless-ngx informed permission checks on stored versions. Purview informed the decision to keep closure separate from disposition. This review covered documentation only.

راجعت المراجع الرسمية الثلاثة أعلاه. استفدنا من Aconex في فصل رقم الرد عن موعد الأصل، ومن Paperless-ngx في فحص صلاحيات الإصدارات، ومن Purview في فصل إغلاق المعاملة عن إتلاف السجل. اقتصرت المقارنة على الوثائق المنشورة.
