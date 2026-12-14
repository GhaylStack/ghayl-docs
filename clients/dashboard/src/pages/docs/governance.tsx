import { useMutation, useQueryClient } from "@tanstack/react-query";
import { useTranslation } from "react-i18next";
import { apiFetch } from "@/lib/api-client";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { ErrorBand } from "@/components/list";

export type Policy = {
  schedule: string | null; days: number | null; trigger: "DeclareRecord" | "Close" | null; due: string | null;
  holds: { id: string; reason: string }[]; canManage: boolean; canReview: boolean; decision: "RetainRecord" | "ReviewRecord" | null;
};

export function Governance({ id, revision, state }: { id: string; revision: number; state: Policy }) {
  const { t } = useTranslation("workflows");
  const query = useQueryClient();
  const write = useMutation({
    mutationFn: (body: { action: string; reason: string; holdId?: string; [key: string]: unknown }) =>
      apiFetch<unknown>("/api/v1/workflows/docs/govern", {
        method: "POST", body: JSON.stringify({ ...body, id, expectedRevision: revision }),
      }),
    onSuccess: async (receipt, values) => {
      if (values.action === "ExportRecord") {
        const link = document.createElement("a");
        link.download = "manifest-" + id + ".json";
        link.href = URL.createObjectURL(new Blob([JSON.stringify(receipt, null, 2)], { type: "application/json" }));
        link.click();
        setTimeout(() => URL.revokeObjectURL(link.href), 1000);
      }
      await query.invalidateQueries({ queryKey: ["workflows"] });
    },
  });
  return <section className="space-y-3 rounded-lg border bg-muted/30 p-4">
    <h3 className="font-semibold">{t("filePlan")}</h3>
    <p className="text-sm text-muted-foreground">{t("noDestruction")}</p>
    {state.schedule && <p><bdi>{state.schedule}</bdi> · {state.days} {t("retentionDays")} · {state.trigger && t(state.trigger)}
      {" · "}{t("reviewOn")} <bdi>{state.due ?? t("awaitClose")}</bdi></p>}
    {state.decision && <p role="status">{t(state.decision)}</p>}
    {state.holds.length > 0 && <strong role="status">{t("exportHeld")} ({state.holds.length})</strong>}
    {write.error && <ErrorBand message={t("policyFailed")} />}
    <form className="space-y-3" key={revision} onSubmit={event => {
      event.preventDefault();
      const button = (event.nativeEvent as SubmitEvent).submitter;
      if (!(button instanceof HTMLButtonElement) || !button.value || write.isPending) return;
      const data = new FormData(event.currentTarget);
      const action = button.value;
      const reason = String(data.get("reason") ?? "").trim();
      if (!reason) { event.currentTarget.querySelector<HTMLInputElement>("[name=reason]")?.reportValidity(); return; }
      write.mutate({ action, reason, holdId: button.dataset.hold,
        ...(action === "DeclareRecord" && { schedule: String(data.get("schedule")).trim(), days: Number(data.get("days")), trigger: data.get("trigger") }) });
    }}>
      {(state.canManage || state.canReview) && <label className="block">{t("recordReason")}
        <Input name="reason" required maxLength={240} pattern=".*[^ ].*" /></label>}
      {state.holds.map(hold => <div key={hold.id} className="flex flex-wrap items-center gap-2">
        <bdi>{hold.reason}</bdi><code className="text-xs">{hold.id}</code>
        {state.canManage && <Button type="submit" formNoValidate variant="outline" disabled={write.isPending}
          data-hold={hold.id} value="LiftHold">{t("LiftHold")}</Button>}
      </div>)}
      {state.canManage && <div className="flex flex-wrap gap-2">
        <Button type="submit" formNoValidate variant="outline" disabled={write.isPending} value="HoldRecord">{t("HoldRecord")}</Button>
        {state.schedule && <Button type="submit" disabled={write.isPending || state.holds.length > 0}
          value="ExportRecord">{t("ExportRecord")}</Button>}
      </div>}
      {state.canManage && !state.schedule && <fieldset className="grid gap-2 sm:grid-cols-2">
        <label>{t("scheduleId")}<Input name="schedule" required maxLength={80} pattern=".*[^ ].*" /></label>
        <label>{t("retentionDays")}<Input name="days" type="number" required min={1} max={36500} /></label>
        <label>{t("startAt")}<select name="trigger" className="block w-full rounded border bg-background p-2">
          <option value="DeclareRecord">{t("DeclareRecord")}</option><option value="Close">{t("Close")}</option>
        </select></label>
        <Button type="submit" disabled={write.isPending} value="DeclareRecord">{t("DeclareRecord")}</Button>
      </fieldset>}
      {state.canReview && <div className="flex flex-wrap gap-2">
        <Button type="submit" disabled={write.isPending} value="RetainRecord">{t("RetainRecord")}</Button>
        <Button type="submit" disabled={write.isPending} value="ReviewRecord">{t("ReviewRecord")}</Button>
      </div>}
    </form>
  </section>;
}
