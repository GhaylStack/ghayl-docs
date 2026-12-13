'''Apply the GhaylDocs feature to a detached 1.1.0 dashboard and Workflows module.'''
from pathlib import Path
import json

module = Path("src/Modules/Workflows/Modules.Workflows")
dashboard = Path("clients/dashboard/src")
staged = {}


def replace(file, anchor, replacement):
    path = dashboard / file[1:] if file.startswith("@") else module / file
    source = staged.get(path, path.read_text(encoding="utf-8"))
    if source.count(replacement) == 1:
        return
    if source.count(anchor) != 1:
        raise RuntimeError(f"Unexpected upstream contents in {path}, wanted one {anchor!r}")
    staged[path] = source.replace(anchor, replacement)


replace("WorkflowsModule.cs", "using GhaylDocs.Modules.Workflows.Features;", '''using GhaylDocs.Modules.Workflows.Features;
using GhaylDocs.Modules.Workflows.Features.v1.CreateLetter;''')

replace("WorkflowsModule.cs", "        group.MapListWorkflowDelegationsEndpoint();", '''        group.MapListWorkflowDelegationsEndpoint();
        group.MapCreateLetterEndpoint();
        group.MapListLettersEndpoint();''')

replace("Data/WorkflowsDbContext.cs", "    protected override void OnModelCreating", '''    public DbSet<Letter> Letters => Set<Letter>();

    protected override void OnModelCreating''')

replace("Data/WorkflowsDbContext.cs", "        base.OnModelCreating(modelBuilder);", '''        LetterConfiguration.Configure(modelBuilder);
        base.OnModelCreating(modelBuilder);''')

replace("Features/v1/CreateWorkflowRequest/CreateWorkflowRequestCommandHandler.cs", "            var db = writer.Db;", '''            if (string.Equals(command.SourceType?.Trim(), "GhaylDocs", StringComparison.OrdinalIgnoreCase))
                throw WorkflowWriter.Conflict();
            var db = writer.Db;''')

replace("@routes.tsx", "const WorkflowsPage = lazyNamed", '''const DocsPage = lazyNamed(() => import("@/pages/docs/page"), "DocsPage", ["workflows"]);
const WorkflowsPage = lazyNamed''')

replace("@routes.tsx", "          { path: \"workflows/:section/:id?\"", '''          { path: "docs", element: withSuspense(<DocsPage />) },
          { path: "workflows/:section/:id?"''')

replace("@components/layout/nav-data.ts", "      { to: \"/workflows/definitions\"", '''      { to: "/docs", labelKey: "nav.productDocs", icon: workflowIcons.requests, perm: "Permissions.Workflows.Request" },
      { to: "/workflows/definitions"''')

replace("@pages/workflows/page.tsx", "import { useWorkflow, useWorkflowWrite }", '''import { DocsDetails } from "@/pages/docs/details";
import { useWorkflow, useWorkflowWrite }''')

replace("@pages/workflows/page.tsx", "    {r.sourceType && <p>", "    {r.sourceType === \"GhaylDocs\" ? <DocsDetails id={id} /> : r.sourceType && <p>")

replace("Features/v1/ActOnWorkflow/ActOnWorkflowCommandHandler.cs", "using Mediator;", '''using GhaylDocs.Modules.Files.Contracts.v1.Queries;
using GhaylDocs.Modules.Files.Contracts.v1.DTOs;
using Mediator;''')

replace("Features/v1/ActOnWorkflow/ActOnWorkflowCommandHandler.cs", "ActOnWorkflowCommandHandler(WorkflowWriter writer)", "ActOnWorkflowCommandHandler(WorkflowWriter writer, IMediator mediator)")

replace("Features/v1/ActOnWorkflow/ActOnWorkflowCommandHandler.cs", "                    request.Step = 0;", '''                    if (request.SourceType == "GhaylDocs")
                    {
                        var fileId = await db.Attachments.Where(a => a.RequestId == request.Id && a.TenantId == writer.Access.Tenant)
                            .Where(a => a.Digest != null).OrderByDescending(a => a.LetterVersion).Select(a => a.FileId).FirstOrDefaultAsync(cancellationToken).ConfigureAwait(false);
                        if (fileId == Guid.Empty) throw WorkflowWriter.Conflict();
                        var file = await mediator.Send(new GetFileMetadataQuery(fileId), cancellationToken).ConfigureAwait(false);
                        if (file.OwnerType != "WorkflowRequest" || file.OwnerId != request.Id || file.Visibility != Visibility.Private ||
                            file.Status != FileAssetStatus.Available || file.DeletedOnUtc.HasValue ||
                            !string.Equals(file.ContentType, "application/pdf", StringComparison.OrdinalIgnoreCase))
                            throw WorkflowWriter.Conflict();
                    }
                    request.Step = 0;''')

replace("@pages/workflows/page.tsx", "        key={action} disabled={write.isPending}", "        key={action} disabled={write.isPending || (action === \"Submit\" && r.sourceType === \"GhaylDocs\" && !attachments.length)}")

labels = {
  "IndexLetter": ["Index local OCR", "فهرسة النص المستخرج محليًا"],
  "ocrInvalid": ["Check the local OCR file and version digest.", "تحقق من ملف النص وبصمة النسخة."],
  "ocrReady": ["Indexed", "مفهرس"],
  "General": ["General", "عام"],
  "Legal": ["Legal", "قانوني"],
  "Finance": ["Finance", "مالي"],
  "Operations": ["Operations", "تشغيلي"],
  "docCategory": ["Classification", "التصنيف"],
  "docRequired": ["Response required", "يتطلب ردًا"],
  "docDirection": ["Direction", "الاتجاه"],
  "docAll": ["All", "الكل"],
  "docClosed": ["Closed", "مغلق"],
  "docSaved": ["Remember overdue filter", "تذكر تصفية المتأخر"],
  "docSearch": ["Search register", "بحث في السجل"],
  "docRecipient": ["Recipient user ID", "معرّف المستخدم المحال إليه"],
  "Refer": ["Refer", "إحالة"],
  "Close": ["Close case", "إغلاق المعاملة"],
  "Acknowledge": ["Acknowledge receipt", "تأكيد الاستلام"],
  "docReason": ["Closure reason", "سبب الإغلاق"],
  "docReceived": ["Receipt acknowledged", "تم تأكيد الاستلام"],
  "AttachVersion": ["PDF version attached", "أُرفقت نسخة PDF"],
  "docPrint": ["Print barcode", "طباعة الرمز الشريطي"],
  "docUnit": ["Filter by approval unit", "تصفية بوحدة الموافقة"],
  "docNumber": ["Registration number", "رقم القيد"],
  "docResults": ["Latest 100 matches including referrals", "أحدث ١٠٠ نتيجة تشمل الإحالات"],

  "productName": [
    "Correspondence register",
    "سجل المراسلات"
  ],
  "productHelp": [
    "Register incoming letters or reply to an approved letter. Attach a private PDF to the draft before submitting.",
    "سجّل خطابًا واردًا أو ردّ على خطاب معتمد. أرفق بالمسودة ملف PDF خاصًا قبل الإرسال."
  ],
  "productRetry": [
    "Retry",
    "إعادة المحاولة"
  ],
  "productSave": [
    "Save draft",
    "حفظ المسودة"
  ],
  "productFilter": [
    "Filter recent records",
    "تصفية السجلات الأخيرة"
  ],
  "productScope": [
    "My latest 100 records",
    "آخر ١٠٠ سجل لي"
  ],
  "productPick": [
    "Select an option",
    "اختر أحد الخيارات"
  ],
  "productNoPath": [
    "No eligible approval path is active. Contact your unit administrator.",
    "لا يوجد مسار موافقة نشط ومناسب. تواصل مع مسؤول الوحدة."
  ],
  "productDue": [
    "Due date",
    "تاريخ الاستحقاق"
  ],
  "productOverdue": [
    "Overdue",
    "متأخر"
  ],
  "productParty": [
    "Correspondent",
    "الجهة"
  ],
  "productReference": [
    "External reference",
    "المرجع الخارجي"
  ],
  "productReply": [
    "Reply to",
    "ردّ على"
  ],
  "productInbound": [
    "Incoming",
    "وارد"
  ],
  "productOutbound": [
    "Outgoing",
    "صادر"
  ],
  "productPdf": [
    "Attach a private PDF before submitting.",
    "أرفق ملف PDF خاصًا قبل الإرسال."
  ]
}
for index, language in enumerate(["en-US", "ar-OM"]):
    for catalog in ["common", "workflows"]:
        path = dashboard / "locales" / language / f"{catalog}.json"
        original = path.read_text(encoding="utf-8")
        strings = json.loads(original)
        additions = ({"nav.productDocs": ["Correspondence", "سجل المراسلات"][index]} if catalog == "common"
                     else {key: values[index] for key, values in labels.items()})
        for key, value in additions.items():
            if key in strings and strings[key] != value:
                raise RuntimeError(f"Translation collision {path}: {key}")
        if not additions.keys() <= strings.keys():
            strings.update(additions)
            staged[path] = json.dumps(strings, ensure_ascii=False, indent=2) + "\n"

for path, contents in staged.items():
    path.write_text(contents, encoding="utf-8")
