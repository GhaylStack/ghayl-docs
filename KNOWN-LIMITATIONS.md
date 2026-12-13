# Ghayl Docs scope

Registration does not confirm delivery. Header and trailer checks cannot establish PDF safety. Development uses a simulated scanner. Outside Development a real scanner is required. Legal retention and disposition are deferred.

لا يثبت التسجيل التسليم. لا يكفي فحص بداية ملف PDF ونهايته لإثبات سلامته. بيئة التطوير تحاكي الفحص ويلزم ماسح حقيقي خارجها. سياسات الاستبقاء والإتلاف مؤجلة.

[Current limits](docs/en/known-limitations.md) · [القيود المعروفة](docs/ar/known-limitations.md) · [Verification](docs/TEST-EVIDENCE.md)

## Keyboard and printed labels

The attachment picker now precedes the decision buttons. Use Tab to continue to Submit after the upload finishes. All twelve layouts passed [forward traversal](docs/TEST-EVIDENCE.md#forward-attachment-traversal). Reprint earlier Code 39 labels from the unchanged registration numbers. Only software decoding has been verified.

يأتي اختيار الملف الآن قبل أزرار القرار. بعد انتهاء الرفع انتقل إلى الإرسال بمفتاح Tab. نجح اختبار التنقل للأمام في الحالات الاثنتي عشرة. أعد طباعة الملصقات القديمة من أرقام القيد المحفوظة. اقتصر اختبار القراءة على البرمجيات.

## Candidate safeguards

The Windows Defender provider is opt-in. Production rollout requires an approved scanner policy, tested permissions, a private temp folder and attention to any automatic sample submission. Old signed URLs remain valid until expiry. New letter downloads check live access and bytes. A crash or cleanup failure can leave a private orphan requiring operator reconciliation. See [recovery](docs/en/deployment.md) and [acceptance](docs/ACCEPTANCE.md).

ماسح Windows Defender اختياري ويتطلب اعتماد إعداداته قبل الاستخدام التشغيلي. تنتهي الروابط القديمة في موعدها المحدد، وتتحقق التنزيلات الجديدة من الإذن والبصمة. قد يخلّف تعطل التنظيف نسخة خاصة تحتاج إلى مراجعة المشغّل. راجع [دليل الاستعادة](docs/ar/deployment.md).
