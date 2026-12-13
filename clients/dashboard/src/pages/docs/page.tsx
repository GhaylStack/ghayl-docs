import { useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { useTranslation } from "react-i18next";
import type { Definition } from "@/api/workflows";
import { useAuth } from "@/auth/use-auth";
import { EntityListCard, EntityPageHeader, ErrorBand } from "@/components/list";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { workflowIcons } from "@/components/workflow-icons";
import { describe } from "@/lib/list-helpers";
import { useWorkflow, useWorkflowWrite } from "@/pages/workflows/hooks";
import { DocsSummary, type Letter } from "./details";

const selectStyle = "block w-full rounded-md border bg-background p-2 text-foreground";

export function DocsPage() {
  const { user, permissionsHydrated } = useAuth();
  const { t } = useTranslation("workflows");
  if (!permissionsHydrated) return <p role="status">{t("loading")}</p>;
  if (!user?.permissions.includes("Permissions.Workflows.Request")) return <ErrorBand message={t("forbidden")} />;
  return <Workspace key={JSON.stringify([user.tenant, user.id])} />;
}

function Workspace() {
  const { t } = useTranslation("workflows");
  const navigate = useNavigate();
  const paths = useWorkflow<Definition[]>("definitions");
  const rows = useWorkflow<Letter[]>("docs");
  const write = useWorkflowWrite();
  const [search, setSearch] = useState("");
  const [key] = useState(() => crypto.randomUUID());
  const [replyTo, setReplyTo] = useState("");
  const parent = rows.data?.find(r => r.id === replyTo);
  const error = rows.error || paths.error;
  if (error) return <div><ErrorBand message={describe(error)} />
    <Button onClick={() => { void rows.refetch(); void paths.refetch(); }}>{t("productRetry")}</Button></div>;
  if (!rows.data || !paths.data) return <p role="status">{t("loading")}</p>;
  const choices = paths.data.filter(path => path.active && (!parent || path.unitId === parent.request.unitId));
  const filtered = rows.data.filter(row => [row.request.subject, row.id, row.reference, row.party, row.replyTo, row.due]
    .join(" ").toLowerCase().includes(search.trim().toLowerCase()));
  return <div className="space-y-5">
    <EntityPageHeader title={t("productName")} icon={workflowIcons.requests} />
    <EntityListCard className="space-y-4 p-4">
      <p className="text-sm text-muted-foreground">{t("productHelp")}</p>
      <form className="grid gap-4 sm:grid-cols-2" onSubmit={event => {
        event.preventDefault();
        const data = new FormData(event.currentTarget);
        const body = { submissionKey: key, subject: data.get("subject"), versionId: data.get("versionId"),
          party: data.get("party"), reference: data.get("reference"), due: data.get("due"), replyTo: replyTo || null };
        write.mutate({ path: "docs", body }, { onSuccess: id => navigate("/workflows/requests/" + id) });
      }}>
        <label>{t("productReply")}<select className={selectStyle} value={replyTo} onChange={event => setReplyTo(event.target.value)}>
          <option value="">{t("productInbound")}</option>
          {rows.data.filter(r => !r.replyTo && r.request.status === "Approved").map(r =>
            <option value={r.id} key={r.id}>{r.reference} · {r.request.subject}</option>)}
        </select></label>
        <label>{t("productParty")}<Input name="party" required dir="auto" maxLength={120} /></label>
        <label>{t("productReference")}<Input name="reference" required dir="auto" maxLength={80} /></label>
        <label>{t("productDue")}<Input name="due" type="date" required /></label>
        <label>{t("subject")}<Input name="subject" required dir="auto" maxLength={240} /></label>
        <label>{t("definitions")}<select className={selectStyle} name="versionId" required defaultValue="">
          <option value="">{t("productPick")}</option>
          {choices.map(path => <option key={path.id} value={path.id}>{path.name} · {path.version}</option>)}
        </select></label>
        <div className="space-y-2 sm:col-span-2">
          {!choices.length && <p role="status">{t("productNoPath")}</p>}
          {write.error && <ErrorBand message={describe(write.error)} />}
          <Button disabled={write.isPending || !choices.length}>{t("productSave")}</Button>
        </div>
      </form>
    </EntityListCard>
    <EntityListCard className="space-y-3 p-4">
      <h2 className="font-medium">{t("productScope")}</h2>
      <label className="block">{t("productFilter")}<Input type="search" value={search} onChange={event => setSearch(event.target.value)} /></label>
      {!filtered.length && <p role="status">{t("empty")}</p>}
      {filtered.map(row => <Link className="block space-y-1 border-t py-3" key={row.id} to={"/workflows/requests/" + row.request.id}>
        <div className="flex flex-wrap justify-between gap-2"><strong><bdi>{row.request.subject}</bdi></strong><span>{t(row.request.status)}</span></div>
        <DocsSummary row={row} />
      </Link>)}
    </EntityListCard>
  </div>;
}
