# Ghayl Docs scope

Registration does not confirm delivery. Header and trailer checks cannot establish PDF safety. Development uses a simulated scanner. Outside Development a real scanner is required. Legal retention and disposition are deferred.

لا يثبت التسجيل التسليم. لا يكفي فحص بداية ملف PDF ونهايته لإثبات سلامته. بيئة التطوير تحاكي الفحص ويلزم ماسح حقيقي خارجها. سياسات الاستبقاء والإتلاف مؤجلة.

[Current limits](docs/en/known-limitations.md) · [القيود المعروفة](docs/ar/known-limitations.md) · [Verification](docs/TEST-EVIDENCE.md)

## Keyboard and printed labels

Submit appears before file selection in keyboard order. Use Shift+Tab from the file picker to return to it. A live test missed it once using forward Tab. Reprint earlier Code 39 labels from the unchanged registration numbers. Only software decoding has been verified.

يأتي زر الإرسال قبل اختيار الملف في ترتيب التنقل. ارجع إليه باستخدام Shift+Tab بعد اختيار الملف. أعد طباعة الملصقات القديمة من أرقام القيد المحفوظة. اقتصر اختبار القراءة على البرمجيات.

## Candidate safeguards

The Windows Defender provider is opt-in. Production rollout requires an approved scanner policy, tested permissions, a private temp folder and attention to any automatic sample submission. Old signed URLs remain valid until expiry. New letter downloads check live access and bytes. A crash or cleanup failure can leave a private orphan requiring operator reconciliation. See [recovery](docs/en/deployment.md) and [acceptance](docs/ACCEPTANCE.md).

ماسح Windows Defender اختياري ويتطلب اعتماد إعداداته قبل الاستخدام التشغيلي. تنتهي الروابط القديمة في موعدها المحدد، وتتحقق التنزيلات الجديدة من الإذن والبصمة. قد يخلّف تعطل التنظيف نسخة خاصة تحتاج إلى مراجعة المشغّل. راجع [دليل الاستعادة](docs/ar/deployment.md).
