import { Governance, type Policy } from "./governance";
import { useState } from "react";
import { useTranslation } from "react-i18next";
import type { RequestRow } from "@/api/workflows";
import { ErrorBand } from "@/components/list";
import { useAuth } from "@/auth/use-auth";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { describe } from "@/lib/list-helpers";
import { Barcode } from "./barcode";
import { useWorkflow, useWorkflowWrite } from "@/pages/workflows/hooks";

export type Letter = {
  governance?: Policy | null;
  id: string;
  request: RequestRow;
  parentNumber: string | null; parentDue: string | null;
  number: string; classification: "General" | "Finance" | "Legal" | "Operations";
  outgoing: boolean; responseRequired: boolean; closed: boolean; acknowledged: boolean; referredTo: string | null;
  versions: { fileId: string; version: number; digest: string; indexed: boolean }[];
  party: string; reference: string; due: string; replyTo: string | null;
};

export function DocsSummary({ row }: { row: Letter }) {
  const { t } = useTranslation("workflows");
  const today = new Intl.DateTimeFormat("sv-SE", { timeZone: "Asia/Muscat" }).format(new Date());
  const overdue = !row.closed && row.due < today && (["Pending", "Draft", "Returned"].includes(row.request.status)
    || (row.request.status === "Approved" && row.responseRequired));
  return <div className="flex flex-wrap gap-x-4 gap-y-1 text-sm text-muted-foreground">
    <strong dir="ltr">{row.number}</strong><span>{t(row.classification)}</span>
    {row.closed ? <strong>{t("docClosed")}</strong> : row.responseRequired && <span>{t("docRequired")}</span>}
    <span>{t(row.outgoing ? "productOutbound" : "productInbound")} · <bdi>{row.party}</bdi> · <bdi>{row.reference}</bdi></span>
    <span className="break-all">{t("source")} # <bdi>{row.id}</bdi></span>
    {row.replyTo && <span className="break-all">{t("productReply")} · <bdi>{row.parentNumber}</bdi> · <bdi>{row.replyTo}</bdi>
      {row.parentDue && <> · {t("productDue")} <time dir="ltr" dateTime={row.parentDue}>{row.parentDue}</time></>}</span>}
    <span>{t("productDue")} <time dir="ltr" dateTime={row.due}>{row.due}</time></span>
    {overdue && <strong className="text-destructive">{t("productOverdue")}</strong>}
  </div>;
}

export function DocsDetails({ id }: { id: string }) {
  const { t } = useTranslation("workflows");
  const { user } = useAuth();
  const [invalid, setInvalid] = useState(false);
  const write = useWorkflowWrite();
  const record = useWorkflow<Letter[]>("docs?requestId=" + encodeURIComponent(id));
  if (record.error) return <ErrorBand message={t("forbidden")} />;
  const row = record.data?.[0];
  if (!row) return <p role="status">{t("loading")}</p>;
  const track = (action: string, data?: FormData) => write.mutate({ path: "docs/track",
    body: { id, action, expectedRevision: row.request.revision, recipient: data?.get("recipient"), reason: data?.get("reason") } });
  const approved = !row.closed && row.request.status === "Approved";
  return <div className="space-y-3 rounded-lg border p-3 [overflow-wrap:anywhere]">
    <Barcode value={row.number} />
    {row.governance && <Governance id={id} revision={row.request.revision} state={row.governance} />}
    {invalid && <ErrorBand message={t("ocrInvalid")} />}
    {row.versions.map(v => <div key={v.fileId}>{t("version")} {v.version} · <bdi>{v.fileId}</bdi>
      <code className="block text-xs" dir="ltr">SHA-256 {v.digest}</code>
      {v.indexed ? <span>{t("ocrReady")}</span> :
        user?.id === row.request.requesterId && ["Draft", "Returned"].includes(row.request.status) &&
        <label>{t("IndexLetter")}<Input type="file" accept=".json" disabled={write.isPending} onChange={async event => {
          const file = event.currentTarget.files?.[0];
          if (!file) return;
          event.currentTarget.value = "";
          setInvalid(false);
          try {
            if (file.size > 210000) throw new Error();
            const data = JSON.parse(await file.text());
            if (data.digest !== v.digest || typeof data.text !== "string" || !data.text.trim() || data.text.length > 32000)
              throw new Error();
            write.mutate({ path: "docs/index", body: { id, fileId: v.fileId, expectedRevision: row.request.revision,
              digest: v.digest, text: data.text } });
          } catch { setInvalid(true); }
        }} /></label>}
    </div>)}
    {row.referredTo && <p>{t("Refer")} · <bdi>{row.referredTo}</bdi> {row.acknowledged && t("docReceived")}</p>}
    {approved && user?.id === row.referredTo && !row.acknowledged &&
      <Button disabled={write.isPending} onClick={() => track("Acknowledge")}>{t("Acknowledge")}</Button>}
    {approved && user?.id === row.request.requesterId && <>
      <form className="flex flex-wrap items-end gap-2" onSubmit={e => { e.preventDefault(); track("Refer", new FormData(e.currentTarget)); }}>
        <label className="grow">{t("docRecipient")}<Input dir="ltr" name="recipient" required maxLength={36} /></label>
        <Button disabled={write.isPending}>{t("Refer")}</Button>
      </form>
      <form className="flex flex-wrap items-end gap-2" onSubmit={e => { e.preventDefault(); track("Close", new FormData(e.currentTarget)); }}>
        <label className="grow">{t("docReason")}<Input name="reason" required maxLength={500} /></label>
        <Button disabled={write.isPending || (!!row.referredTo && !row.acknowledged)}>{t("Close")}</Button>
      </form>
    </>}
    {write.error && <ErrorBand message={describe(write.error)} />}
    <DocsSummary row={row} />
    {["Draft", "Returned"].includes(row.request.status) && <p>{t("productPdf")}</p>}
  </div>;
}
