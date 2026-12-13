# غيل دوكس

[English](README.md) · [GitHub](https://github.com/GhaylStack/ghayl-docs) · [Actions](https://github.com/GhaylStack/ghayl-docs/actions)

يربط موظف السجل مسودة صادرة بمراسلة معتمدة في الوحدة نفسها ويراجع سجل المرفقات.

**نسخة تطوير خاصة** · الوثائق والمراسلات · `/docs`

## التشغيل المحلي

استخدم نسخة المصدر المجهزة التي تتضمن الحل والترحيل. ثبّت حزمة تطوير ‎.NET بالإصدار 11.0.101 وNode.js بالإصدار 26.14.0 وشغّل Docker بحاويات لينكس.

- Windows · `.\run-local.cmd`
- Bash · `bash run-local.sh`
- رابط لوحة المؤسسة الافتراضي · `http://localhost:5174/docs` · راجع المنفذ المخصص في Aspire.

استخدم حساب مقدّم طلب يملك صلاحية سارية في الوحدة وحساب مراجع مستقل بصلاحية `Permissions.Workflows.Approve` ضمن مسار موافقات نشط. استخدم حساب اختبار بصلاحيات رفع الملفات وقراءتها.

`Permissions.Workflows.Request` · `Files` (PDF)

## أول تجربة

سجّل واردًا وتحقّق من رفض الإرسال للاعتماد دون ملف PDF خاص مستوفٍ للشروط، ثم اعتمده قبل ربط مسودة صادرة.

لا يثبت التسجيل التسليم. لا يكفي فحص بداية ملف PDF ونهايته لإثبات سلامته. بيئة التطوير تحاكي الفحص ويلزم ماسح حقيقي خارجها. سياسات الاستبقاء والإتلاف مؤجلة.

## الدليل

[مقدمة](docs/ar/introduction.md) · [التشغيل السريع](docs/ar/quickstart.md) · [دليل الاستخدام](docs/ar/product.md) · [المعمارية](docs/ar/architecture.md) · [التطوير](docs/ar/development.md) · [الاختبارات](docs/ar/testing.md) · [النشر](docs/ar/deployment.md) · [القيود المعروفة](docs/ar/known-limitations.md) · [خطة التطوير](docs/ar/roadmap.md)

لبناء الدليل المحلي استخدم `npm install --ignore-scripts` ثم `npm run docs:build`. افتح `site/index.html`.

[دراسة المنافسين](docs/research/competitors.md) · [حالة التحقق](docs/TEST-EVIDENCE.md) · [GhaylStack 1.1.0](https://github.com/GhaylStack/ghaylstack/tree/8de49efb83121816f5842628946ce6a6096fc94b)

احتفظ بالرخصة الأصلية وملف الإشعارات وإشعارات الأطراف الأخرى وتراخيص الخطوط عند توزيع المصدر.
