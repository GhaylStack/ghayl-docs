import { useTranslation } from "react-i18next";
import type { RequestRow } from "@/api/workflows";
import { ErrorBand } from "@/components/list";
import { useWorkflow } from "@/pages/workflows/hooks";

export type Letter = {
  id: string;
  request: RequestRow;
  party: string; reference: string; due: string; replyTo: string | null;
};

export function DocsSummary({ row }: { row: Letter }) {
  const { t } = useTranslation("workflows");
  const today = new Intl.DateTimeFormat("sv-SE", { timeZone: "Asia/Muscat" }).format(new Date());
  const overdue = row.due < today && ["Pending", "Draft", "Returned"].includes(row.request.status);
  return <div className="flex flex-wrap gap-x-4 gap-y-1 text-sm text-muted-foreground">
    <span>{t(row.replyTo ? "productOutbound" : "productInbound")} · <bdi>{row.party}</bdi> · <bdi>{row.reference}</bdi></span>
    <span className="break-all">{t("source")} # <bdi>{row.id}</bdi></span>
    {row.replyTo && <span className="break-all">{t("productReply")} · <bdi>{row.replyTo}</bdi></span>}
    <span>{t("productDue")} <time dir="ltr" dateTime={row.due}>{row.due}</time></span>
    {overdue && <strong className="text-destructive">{t("productOverdue")}</strong>}
  </div>;
}

export function DocsDetails({ id }: { id: string }) {
  const { t } = useTranslation("workflows");
  const record = useWorkflow<Letter[]>("docs?requestId=" + encodeURIComponent(id));
  if (record.error) return <ErrorBand message={t("forbidden")} />;
  const row = record.data?.[0];
  if (!row) return <p role="status">{t("loading")}</p>;
  return <div className="space-y-2 rounded-lg border p-3">
    <DocsSummary row={row} />
    {["Draft", "Returned"].includes(row.request.status) && <p>{t("productPdf")}</p>}
  </div>;
}
