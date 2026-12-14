import { useRef, useState } from "react";
import { useMutation } from "@tanstack/react-query";
import { Link, useNavigate } from "react-router-dom";
import { useTranslation } from "react-i18next";
import type { Definition } from "@/api/workflows";
import { useAuth } from "@/auth/use-auth";
import { EntityListCard, EntityPageHeader, ErrorBand } from "@/components/list";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { workflowIcons } from "@/components/workflow-icons";
import { describe } from "@/lib/list-helpers";
import { apiFetch, ApiRequestError } from "@/lib/api-client";
import { useWorkflow, useWorkflowWrite } from "@/pages/workflows/hooks";
import { DocsSummary, type Letter } from "./details";

const selectStyle = "block w-full rounded-md border bg-background p-2 text-foreground";
const canReply = (row: Letter) => !row.outgoing && !row.closed && row.request.status === "Approved";

// Match RegisterText.NumberPattern before calling the endpoint. Other terms
// would trigger full-text search across subjects and OCR.
function LabelLookup() {
  const { t } = useTranslation("workflows");
  const field = useRef<HTMLInputElement>(null);
  const [invalid, setInvalid] = useState(false);
  const lookup = useMutation({
    retry: false,
    gcTime: 0,
    mutationFn: async (number: string) => {
      try {
        const rows = await apiFetch<Letter[]>("/api/v1/workflows/docs?search=" + encodeURIComponent(number),
          { cache: "no-store" });
        return rows.length === 1 && rows[0].number === number ? rows[0].request.id : null;
      } catch (error) {
        if (error instanceof ApiRequestError && (error.status === 403 || error.status === 404)) return null;
        throw error;
      }
    },
  });
  function clearResult() {
    setInvalid(false);
    lookup.reset();
  }
  return <EntityListCard className="space-y-2 p-4">
    <h2 id="doc-label-heading" className="font-medium">{t("scanTitle")}</h2>
    <p id="doc-label-help" className="text-sm text-muted-foreground">{t("scanHelp")}</p>
    <form aria-labelledby="doc-label-heading" className="flex flex-wrap items-end gap-2"
      onReset={() => { clearResult(); field.current?.focus(); }}
      onSubmit={event => {
        event.preventDefault();
        if (lookup.isPending) return;
        const number = (field.current?.value ?? "").trim().toUpperCase()
          .replace(/[٠-٩۰-۹]/g, digit => String(digit.charCodeAt(0) & 15));
        if (number.length > 240 || !/^(IN|OUT)-(?:[0-9]{3,}-)?[0-9]{4}-[0-9]{6,}$/.test(number)) {
          lookup.reset();
          setInvalid(true);
          field.current?.focus();
          return;
        }
        setInvalid(false);
        lookup.mutate(number);
      }}>
      <label className="min-w-0 flex-auto">{t("docNumber")}
        <Input ref={field} dir="ltr" autoComplete="off" spellCheck={false} placeholder="IN-003-2032-000017"
          aria-invalid={invalid} aria-describedby="doc-label-help" onChange={clearResult} />
      </label>
      <Button type="submit" disabled={lookup.isPending}>{t("scanFind")}</Button>
      <Button type="reset" variant="outline">{t("scanClear")}</Button>
    </form>
    {invalid && <p role="alert">{t("scanInvalid")}</p>}
    {lookup.isError && <p role="alert">{t("scanFailed")}</p>}
    <div role="status" aria-atomic="true" className="[overflow-wrap:anywhere]">
      {lookup.isPending && t("loading")}
      {lookup.isSuccess && (lookup.data ?
        <Link className="underline" to={"/workflows/requests/" + lookup.data}>{t("scanOpen")} <bdi>{lookup.variables}</bdi></Link>
        : t("scanMissing"))}
    </div>
  </EntityListCard>;
}

export function DocsPage() {
  const { user, permissionsHydrated } = useAuth();
  const { t } = useTranslation("workflows");
  if (!permissionsHydrated) return <p role="status">{t("loading")}</p>;
  if (!user?.permissions.includes("Permissions.Workflows.Request")) return <ErrorBand message={t("forbidden")} />;
  const scope = JSON.stringify([user.tenant, user.id]);
  return <Workspace key={scope} scope={scope} />;
}

function Workspace({ scope }: { scope: string }) {
  const { t } = useTranslation("workflows");
  const navigate = useNavigate();
  const paths = useWorkflow<Definition[]>("definitions");
  const units = useWorkflow<{ id: string; name: string; arabicName?: string }[]>("units?permission=Permissions.Workflows.Request");
  const rows = useWorkflow<Letter[]>("docs");
  const write = useWorkflowWrite();
  const preference = "docs-overdue:" + scope;
  const [saved, setSaved] = useState(() => localStorage.getItem(preference) === "1");
  const [outgoing, setOutgoing] = useState(false);
  const [filters, setFilters] = useState(() => ({ search: "", unit: "", direction: "", overdue: saved }));
  const query = new URLSearchParams();
  if (filters.search) query.set("search", filters.search);
  if (filters.unit) query.set("unitId", filters.unit);
  if (filters.direction) query.set("outgoing", filters.direction);
  if (filters.overdue) query.set("overdueBefore", new Intl.DateTimeFormat("sv-SE", { timeZone: "Asia/Muscat" }).format(new Date()));
  const results = useWorkflow<Letter[]>(query.size ? "docs?" + query : "docs");
  const [key] = useState(() => crypto.randomUUID());
  const [replyTo, setReplyTo] = useState("");
  const replyField = useRef<HTMLSelectElement>(null);
  const error = rows.error || paths.error;
  if (error) return <div><ErrorBand message={describe(error)} />
    <Button onClick={() => { void rows.refetch(); void paths.refetch(); }}>{t("productRetry")}</Button></div>;
  if (!rows.data || !paths.data) return <p role="status">{t("loading")}</p>;
  const filtered = results.error ? [] : results.data ?? [];
  const letters = new Map([...rows.data, ...filtered].map(row => [row.id, row]));
  const parents = [...letters.values()].filter(canReply);
  const parent = parents.find(row => row.id === replyTo);
  // A changed search may remove a selected letter. Never silently send an unlinked reply.
  const unavailable = !!replyTo && !parent;
  const choices = paths.data.filter(path => path.active && (!replyTo || path.unitId === parent?.request.unitId));

  return <div className="space-y-5">
    <EntityPageHeader title={t("productName")} icon={workflowIcons.requests} />
    <LabelLookup />
    <EntityListCard className="space-y-4 p-4">
      <p className="text-sm text-muted-foreground">{t("productHelp")}</p>
      <form className="grid gap-4 sm:grid-cols-2" onSubmit={event => {
        event.preventDefault();
        if (unavailable || write.isPending) return;
        const data = new FormData(event.currentTarget);
        const body = { submissionKey: key, subject: data.get("subject"), versionId: data.get("versionId"),
          classification: data.get("classification"), outgoing: outgoing || !!replyTo,
          responseRequired: data.has("responseRequired"), party: data.get("party"), reference: data.get("reference"), due: data.get("due"), replyTo: replyTo || null };
        write.mutate({ path: "docs", body }, { onSuccess: id => navigate("/workflows/requests/" + id) });
      }}>
        <label>{t("docDirection")}<select className={selectStyle} value={outgoing ? "out" : "in"}
          onChange={event => { setOutgoing(event.target.value === "out"); setReplyTo(""); }}>
          <option value="in">{t("productInbound")}</option><option value="out">{t("productOutbound")}</option>
        </select></label>
        <label>{t("docCategory")}<select className={selectStyle} name="classification">
          {(["General","Legal","Finance","Operations"] as const).map(key => <option value={key} key={key}>{t(key)}</option>)}
        </select></label>
        {outgoing ? <label className="min-w-0">{t("productReply")}<select className={selectStyle} ref={replyField} value={replyTo}
          onChange={event => setReplyTo(event.target.value)}>
          <option value="">{t("productPick")}</option>
          {unavailable && <option value={replyTo} disabled>{t("replyUnavailable")}</option>}
          {parents.map(r => <option value={r.id} key={r.id}>{r.number} · {r.reference} · {r.request.subject}</option>)}
        </select></label> : <label className="flex items-center gap-2">
          <input type="checkbox" name="responseRequired" />{t("docRequired")}</label>}
        <label>{t("productParty")}<Input name="party" required dir="auto" maxLength={120} /></label>
        <label>{t("productReference")}<Input name="reference" required dir="auto" maxLength={80} /></label>
        <label>{t("productDue")}<Input name="due" type="date" required /></label>
        <label>{t("subject")}<Input name="subject" required dir="auto" maxLength={240} /></label>
        <label>{t("definitions")}<select key={replyTo} className={selectStyle} name="versionId" required defaultValue="">
          <option value="">{t("productPick")}</option>
          {choices.map(path => <option key={path.id} value={path.id}>{path.name} · {path.version}</option>)}
        </select></label>
        <div className="space-y-2 sm:col-span-2">
          {parent && <p role="status" className="[overflow-wrap:anywhere]">{t("productReply")} <bdi>{parent.number}</bdi> · <bdi>{parent.request.subject}</bdi> · {t("productDue")} <time dir="ltr" dateTime={parent.due}>{parent.due}</time></p>}
          {unavailable ? <p role="alert">{t("replyHelp")}</p> : !choices.length && <p role="status">{t("productNoPath")}</p>}
          {write.error && <ErrorBand message={describe(write.error)} />}
          <Button disabled={write.isPending || unavailable || !choices.length}>{t("productSave")}</Button>
        </div>
      </form>
    </EntityListCard>
    <EntityListCard className="space-y-3 p-4">
      <h2 className="font-medium">{t("docResults")}</h2>
      <form className="grid gap-3 sm:grid-cols-2" role="search" onSubmit={event => {
        event.preventDefault();
        const data = new FormData(event.currentTarget);
        setFilters({ search: String(data.get("search")).trim(), unit: String(data.get("unit")),
          direction: String(data.get("direction")), overdue: data.has("overdue") });
        if (data.has("save") && data.has("overdue")) localStorage.setItem(preference, "1");
        else localStorage.removeItem(preference);
        setSaved(data.has("save") && data.has("overdue"));
      }}>
        <label>{t("docSearch")}<Input type="search" name="search" dir="auto" maxLength={240} /></label>
        <label>{t("docUnit")}<select className={selectStyle} name="unit"><option value="">{t("docAll")}</option>
          {units.data?.map(unit => <option key={unit.id} value={unit.id}>{unit.name}</option>)}</select></label>
        <label>{t("docDirection")}<select className={selectStyle} name="direction"><option value="">{t("docAll")}</option>
          <option value="false">{t("productInbound")}</option><option value="true">{t("productOutbound")}</option></select></label>
        <div className="flex flex-wrap items-center gap-3">
          <label><input name="overdue" type="checkbox" defaultChecked={saved} /> {t("productOverdue")}</label>
          <label><input name="save" type="checkbox" defaultChecked={saved} /> {t("docSaved")}</label>
        </div>
        <Button disabled={results.isFetching}>{t("docSearch")}</Button>
      </form>
      {results.error ? <ErrorBand message={describe(results.error)} /> : results.isPending ? <p role="status">{t("loading")}</p> : !filtered.length && <p role="status">{t("empty")}</p>}
      {filtered.map(row => <div className="space-y-2 border-t py-3 [overflow-wrap:anywhere]" key={row.id}>
        <Link className="block space-y-1" to={"/workflows/requests/" + row.request.id}>
          <div className="flex flex-wrap justify-between gap-2"><strong><bdi>{row.request.subject}</bdi></strong><span>{t(row.request.status)}</span></div>
          <DocsSummary row={row} />
        </Link>
        {canReply(row) && <Button type="button" variant="outline" disabled={write.isPending}
          aria-label={t("replyStart") + " " + row.number} onClick={() => {
            setOutgoing(true);
            setReplyTo(row.id);
            requestAnimationFrame(() => replyField.current?.focus());
          }}>{t("replyStart")}</Button>}
      </div>)}
    </EntityListCard>
  </div>;
}
