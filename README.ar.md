<p align="center">
  <a href="https://ghaylstack.github.io/ghayl-docs/"><img src="branding/showcase/cover-ar.svg" width="100%" alt="غيل دوكس — الوثائق والمراسلات"></a>
</p>

<p align="center" dir="rtl"><strong>اربط كل ردّ بخطابه الأصلي.</strong><br>
سجّل الوارد والصادر مع مراجع المراسلات ونسخ المرفقات. يستطيع الموظف الذي يستلم المعاملة تتبّع ما أُرسل وما بقي للردّ دون البحث في صناديق بريد متفرقة.</p>

<p align="center" dir="rtl">
  <a href="https://ghaylstack.github.io/ghayl-docs/#case"><strong>جرّب المثال ←</strong></a> ·
  <a href="https://github.com/GhaylStack/ghayl-docs/releases/download/source-2026.12/ghayl-docs-2026.12-source.zip"><strong>نزّل المصدر ZIP</strong></a> ·
  <a href="https://ghaylstack.github.io/ghayl-docs/#start"><strong>شغّل التطبيق محليًا ←</strong></a>
  · <a href="https://github.com/GhaylStack/ghayl-docs/releases/download/source-2026.12/ghayl-docs-2026.12-source.zip.sha256">SHA-256</a>
</p>

<p align="center" dir="rtl">
  <a href="https://ghaylstack.github.io/ghayl-docs/#modules">المميزات</a> ·
  <a href="https://ghaylstack.github.io/ghayl-docs/#records">بيانات المثال</a> ·
  <a href="https://ghaylstack.github.io/ghayl-docs/#architecture">بنية النظام</a> ·
  <a href="https://ghaylstack.github.io/ghayl-docs/docs/ar/">دليل المطوّر</a> ·
  <a href="START-HERE.md">التجربة دون اتصال</a>
</p>

<p align="center">
  <a href="https://github.com/GhaylStack/ghayl-docs/actions/workflows/ci.yml"><img alt="اختبارات المنتج" src="https://github.com/GhaylStack/ghayl-docs/actions/workflows/ci.yml/badge.svg?branch=main"></a>
  <a href="https://github.com/GhaylStack/ghayl-docs/actions/workflows/compose-acceptance.yml"><img alt="قبول الحاويات" src="https://github.com/GhaylStack/ghayl-docs/actions/workflows/compose-acceptance.yml/badge.svg?event=pull_request"></a>
  <a href="https://github.com/GhaylStack/ghayl-docs/actions/workflows/pages/pages-build-deployment"><img alt="نشر الصفحات" src="https://github.com/GhaylStack/ghayl-docs/actions/workflows/pages/pages-build-deployment/badge.svg?branch=main"></a>
</p>

<p align="center"><strong>العربية</strong> · <a href="README.md">English</a> · <a href="RELEASE-CHECKLIST.md">قائمة الإصدار</a></p>

<div dir="rtl" lang="ar">

## استكشف غيل دوكس

<p align="center">
  <a href="https://ghaylstack.github.io/ghayl-docs/#tour">
    <picture>
      <source media="(prefers-color-scheme: dark)" srcset="site/showcase/desktop-ar-dark.png">
      <img src="site/showcase/desktop-ar-light.png" width="100%" alt="غيل دوكس · الوثائق والمراسلات">
    </picture>
  </a>
</p>

<p align="center" dir="rtl">
  <a href="site/showcase/desktop-en-light.png">English</a> ·
  <a href="site/showcase/desktop-ar-light.png">العربية</a> ·
  <a href="docs/ar/architecture.md">بنية النظام</a>
</p>

استخدم **لوحة الإدارة** لإعدادات المستأجر و**لوحة المؤسسة** للعمل اليومي. افتح `/docs` بعد تسجيل الدخول.

### جرّب التطبيق في المتصفّح

**[مراسلات مناقصة](https://ghaylstack.github.io/ghayl-docs/#case)** · ورد طلب توضيح لمناقصة، ثم عدّل الفريق جدول الكميات. انتقل بين الخطاب ونسختي الملحق ومسودة الرد لتحدّد المستند المرتبط بالمراسلة.

[تمرين إضافي](https://ghaylstack.github.io/ghayl-docs/#example). اترك إحالة بانتظار إقرار الاستلام وتحقّق من إمكانية إغلاق المراسلة، ثم أقرّ الاستلام وقارن النتيجة. استخدم زر الإعادة للبدء من جديد. تعمل التجربة ببيانات افتراضية دون حساب.

### أول مهمة بعد التشغيل المحلي

سجّل واردًا وتحقّق من رفض الإرسال للاعتماد دون ملف PDF خاص مستوفٍ للشروط، ثم اعتمده قبل ربط مسودة صادرة.

## ما الذي يمكنك إنجازه؟

| المجال | جرّب بنفسك |
| --- | --- |
| السجل | افصل ترقيم الوارد والصادر حسب المؤسسة والسنة |
| الملصقات | اطبع رمز Code 39 أو ابحث برقم القيد |
| المرفقات | قارن نسخ ملفات PDF الخاصة وبصماتها الرقمية |
| الإحالات | تابع إقرار المستلم داخل الوحدة بالاستلام |
| الإغلاق | تحقّق من الردود المعلّقة وسجّل سبب الإغلاق |

[دليل الاستخدام](docs/ar/product.md) · [القيود الحالية](docs/ar/known-limitations.md) · [خطة التطوير](docs/ar/roadmap.md)

### من تسجيل الوارد إلى ربط الرد

لا يثبت التسجيل التسليم. لا يكفي فحص بداية ملف PDF ونهايته لإثبات سلامته. بيئة التطوير تحاكي الفحص ويلزم ماسح حقيقي خارجها. سياسات الاستبقاء والإتلاف مؤجلة.

![من تسجيل الوارد إلى ربط الرد · التسجيل · الرقم · المرفق · الاعتماد · الرد](branding/showcase/request-ar.svg)

## بنية النظام

![تتصل لوحة الإدارة ولوحة المؤسسة والهاتف الاختياري بواجهة الخادم](branding/showcase/architecture-ar.svg)

تتصل واجهتا الويب بخادم ASP.NET Core 11 الذي يعزل المستأجرين ويتحقق من الصلاحيات. تُحفظ البيانات في PostgreSQL والملفات في RustFS ويُستخدم Valkey للتخزين المؤقت. ينسّق Aspire تشغيل الخدمات محليًا.

[تعرّف على بنية التطبيق](docs/ar/architecture.md)

## ابدأ العمل · غيل دوكس

### 1. جهّز بيئة العمل

نزّل [مصدر 2026.12](https://github.com/GhaylStack/ghayl-docs/releases/download/source-2026.12/ghayl-docs-2026.12-source.zip) و[ملف التحقق](https://github.com/GhaylStack/ghayl-docs/releases/download/source-2026.12/ghayl-docs-2026.12-source.zip.sha256). قارن بصمة الملف قبل فكّه وفق [خطوات البدء](START-HERE.md).

فكّ ملف المصدر في مسار قصير. افتح `site/index.html` لتجربة المثال دون اتصال. لتشغيل التطبيق كاملًا استخدم بيئة تطوير معزولة. ثبّت حزمة تطوير ‎.NET بالإصدار 11.0.101 وNode.js بالإصدار 26.14.0 وشغّل Docker بحاويات لينكس. يعكس الدليل المضمّن في الملف نسخة الإصدار. يتوفّر [المثال الأحدث](https://ghaylstack.github.io/ghayl-docs/#case) على الموقع.

شغّل Docker أولًا. قبل الترقية، احتفظ بنسخة احتياطية من البيانات الدائمة والمفاتيح وراجع [تعليمات ملكية قاعدة البيانات](deploy/docker/README.md).

### 2. افحص نسخة المصدر وشغّلها

من جذر المستودع في PowerShell، افحص المتطلبات ثم شغّل Aspire.

~~~powershell
.\run-local.cmd -CheckOnly
if ($LASTEXITCODE) { throw "Preflight" }
.\run-local.cmd
~~~

- Windows · `.\run-local.cmd`
- Bash · `bash run-local.sh`
- رابط لوحة المؤسسة الافتراضي · `http://localhost:5174/docs` · راجع المنفذ المخصص في Aspire.

### 3. اضبط صلاحيات الوصول

استخدم حساب مقدّم طلب يملك صلاحية سارية في الوحدة وحساب مراجع مستقل بصلاحية `Permissions.Workflows.Approve` ضمن مسار موافقات نشط. استخدم حساب اختبار بصلاحيات رفع الملفات وقراءتها.

`Permissions.Workflows.Request` · `Files` (PDF)

## جودة الإصدار والتحقق

اجتاز [إصدار المصدر 2026.12](https://github.com/GhaylStack/ghayl-docs/releases/tag/source-2026.12) سبعة فحوص معزولة، منها صلاحيات قاعدة البيانات والكتابة بعد الاستعادة. لم تشمل الفحوص تكاملات موقعك أو الأجهزة الميدانية أو بيئة الإنتاج.

[اختبارات التطبيق](https://github.com/GhaylStack/ghayl-docs/actions/runs/49370775754) · [النشر والاستعادة](https://github.com/GhaylStack/ghayl-docs/actions/runs/49370775967)

[GitHub Actions](https://github.com/GhaylStack/ghayl-docs/actions) · [معايير القبول](docs/ACCEPTANCE.md) · [سجل الاختبارات السابق](docs/TEST-EVIDENCE.md) · [قائمة الإصدار](RELEASE-CHECKLIST.md)

قبل النشر، راجع [القيود المعروفة](KNOWN-LIMITATIONS.md) و[دليل النشر الآمن](docs/DEPLOY-HTTPS.md). تحقّق من إعدادات الأسرار والنسخ الاحتياطي والاستعادة في بيئة التشغيل المستهدفة.

## الأدلة والمجتمع

| المهمة | الدليل |
| --- | --- |
| البدء وحل المشكلات | [المقدمة](docs/ar/introduction.md) · [التشغيل السريع](https://ghaylstack.github.io/ghayl-docs/docs/ar/quickstart/) · [دليل ويندوز](docs/WINDOWS-LOCAL.md) |
| استخدام التطبيق | [دليل الاستخدام](docs/ar/product.md) · [الدليل المنشور](https://ghaylstack.github.io/ghayl-docs/docs/ar/) |
| التطوير والاختبار | [التطوير](docs/ar/development.md) · [الاختبارات](docs/ar/testing.md) |
| النشر والاستعادة | [النشر](docs/ar/deployment.md) · [التقدّم](PROGRESS.md) |
| الإبلاغ عن مشكلة | [المشكلات](https://github.com/GhaylStack/ghayl-docs/issues) · [الأمان](SECURITY.md) |

لبناء الدليل المحلي استخدم `npm ci --ignore-scripts` ثم `npm run docs:build`. افتح `site/index.html`.

[دراسة المنافسين](docs/research/competitors.md) · [سجل الاختبارات السابق](docs/TEST-EVIDENCE.md) · [GhaylStack 1.1.0](https://github.com/GhaylStack/ghaylstack/tree/8de49efb83121816f5842628946ce6a6096fc94b)

[رخصة MIT](LICENSE) · [NOTICE](NOTICE) · [إشعارات الأطراف الأخرى](THIRD-PARTY-NOTICES.md)

احتفظ بالرخصة الأصلية وملف الإشعارات وإشعارات الأطراف الأخرى وتراخيص الخطوط عند توزيع المصدر.

</div>
