import { expect, test } from "@playwright/test";
import { mockJsonResponse, mockProblemDetails } from "../helpers/api-mocks";
import { seedAuthedSession, TEST_USER } from "../helpers/auth-seed";
import { installShellMocks } from "../helpers/shell-mocks";

const id = "00000000-0000-0000-0000-000000000081";
const path = { id, familyId: id, name: "Service review", active: true, version: 1, unitId: id,
  preventSelfApproval: true, steps: [{ name: "Supervisor", assigneeKind: "User", targetId: id }] };

for (const culture of ["en-US", "ar-OM"]) {
  for (const held of [false, true]) {
    test(`Governance requires explicit keyboard activation for ${held ? "two holds" : "declaration"} in ${culture}`, async ({ page }) => {
      await seedAuthedSession(page, TEST_USER);
      await installShellMocks(page);
      await mockJsonResponse(page, "**/api/v1/identity/permissions", ["Permissions.Workflows.ManageDefinitions"]);
      const request = { id, revision: 8, status: "Approved", sourceType: "GhaylDocs", subject: "Register", unitId: id, step: 0 };
      await mockJsonResponse(page, "**/api/v1/workflows/requests/" + id, {
        request, definition: path, attachments: [], history: [], canEdit: false, canDecide: false,
      });
      const holds = [
        { id: "00000000-0000-0000-0000-000000000091", reason: "First case" },
        { id: "00000000-0000-0000-0000-000000000092", reason: "Second case" },
      ];
      await mockJsonResponse(page, "**/api/v1/workflows/docs?requestId=" + id, [{
        id, request, number: "IN-003-2032-000017", classification: "Legal", reference: "00017", party: "Office",
        due: "2032-01-01", closed: true, versions: [], governance: {
          canManage: true, canReview: false, decision: null, holds: held ? holds : [],
          schedule: held ? "PLAN-01" : null, days: held ? 30 : null, trigger: held ? "Close" : null, due: null,
        },
      }]);
      const posted: unknown[] = [];
      await page.route("**/api/v1/workflows/docs/govern", async route => {
        posted.push(route.request().postDataJSON());
        await route.fulfill({ json: { id, revision: 9 } });
      });
      await page.goto("/workflows/requests/" + id + "?culture=" + culture);
      const reason = page.locator("input[name=reason]");
      await reason.fill("Reviewed");
      await reason.press("Enter");
      await expect(reason).toBeFocused();
      const common = { id, expectedRevision: 8, reason: "Reviewed" };
      if (held) {
        const release = page.locator('button[value="LiftHold"]');
        await expect(release).toHaveCount(2);
        await expect(page.locator('button[value="ExportRecord"]')).toBeDisabled();
        expect(posted).toEqual([]);
        await release.nth(1).press("Enter");
        await expect.poll(() => posted).toEqual([{ ...common, action: "LiftHold", holdId: holds[1].id }]);
      } else {
        const schedule = page.locator("input[name=schedule]");
        const days = page.locator("input[name=days]");
        await schedule.fill("PLAN-01");
        await schedule.press("Enter");
        await days.fill("30");
        await days.press("Enter");
        await expect(days).toBeFocused();
        expect(posted).toEqual([]);
        await page.locator('button[value="DeclareRecord"]').press("Space");
        await expect.poll(() => posted).toEqual([{
          ...common, action: "DeclareRecord", schedule: "PLAN-01", days: 30, trigger: "DeclareRecord",
        }]);
      }
    });
  }
}

for (const [language, title] of [["ar-OM", "سجل المراسلات"], ["en-US", "Correspondence register"]] as const) {
 for (const width of [360, 768, 1440]) for (const theme of ["light", "dark"]) {
  test("Docs requester workspace " + language + " " + width + " " + theme, async ({ page }) => {
    await page.addInitScript(mode => localStorage.setItem("GhaylDocs.theme", mode), theme);
    await page.setViewportSize({ width, height: 812 });
    await seedAuthedSession(page, TEST_USER);
    await installShellMocks(page);
    await mockJsonResponse(page, "**/api/v1/identity/permissions", ["Permissions.Workflows.Request", "Permissions.Workflows.ManageDefinitions"]);
    await mockJsonResponse(page, "**/api/v1/workflows/definitions", [path]);
    await mockJsonResponse(page, "**/api/v1/workflows/units*", [path]);
    await mockJsonResponse(page, "**/api/v1/workflows/docs*", [{
      id, number: "IN-2026-000017", classification: "Legal", reference: "00017", party: "جهة", due: "2025-01-01",
      request: { id, status: "Approved", subject: "خطاب رقم ١٢", unitId: id },
    }]);
    await page.goto("/docs?culture=" + language);
    await expect(page.getByRole("heading", { name: title })).toBeVisible();
    await expect(page.locator("input[name=subject]")).toBeVisible();
    await expect(page.locator("html")).toHaveAttribute("dir", language === "ar-OM" ? "rtl" : "ltr");
    expect(await page.locator("html").evaluate(root => root.classList.contains("dark"))).toBe(theme === "dark");
    await expect(page.getByText("IN-2026-000017")).toBeVisible();
    await page.locator("input[name=subject]").focus();
    await page.keyboard.press("Tab");
    await expect(page.locator("select[name=versionId]")).toBeFocused();
    const contrast = await page.locator("select[name=versionId]").evaluate(el => {
      const styles = getComputedStyle(el);
      const ctx = document.createElement("canvas").getContext("2d")!;
      function luminance(color: string) {
        ctx.clearRect(0, 0, 1, 1);
        ctx.fillStyle = color;
        ctx.fillRect(0, 0, 1, 1);
        const rgba = ctx.getImageData(0, 0, 1, 1).data;
        if (rgba[3] !== 255) throw new Error("Expected opaque select colors");
        const [r, g, b] = Array.from(rgba.slice(0, 3), c => c / 255)
          .map(c => c <= 0.04045 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4);
        return 0.2126 * r + 0.7152 * g + 0.0722 * b;
      }
      const fg = luminance(styles.color), bg = luminance(styles.backgroundColor);
      return (Math.max(fg, bg) + 0.05) / (Math.min(fg, bg) + 0.05);
    });
    expect(contrast).toBeGreaterThanOrEqual(4.5);
    await page.getByRole("searchbox").last().fill("00017");
    const search = page.waitForRequest(req => req.url().includes("/workflows/docs?search=00017"));
    await page.keyboard.press("Enter");
    await search;
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBeTruthy();
  });
}
}

for (const locale of ["ar-OM", "en-US"]) {
  test("Reply to an older search result keeps the original unit and guards a lost selection " + locale, async ({ page }) => {
    const ar = locale === "ar-OM";
    await page.setViewportSize({ width: 360, height: 812 });
    await seedAuthedSession(page, TEST_USER);
    await installShellMocks(page);
    await mockJsonResponse(page, "**/api/v1/identity/permissions", ["Permissions.Workflows.Request"]);
    await mockJsonResponse(page, "**/api/v1/workflows/definitions", [path,
      { ...path, id: "other-path", unitId: "other-unit", name: "Other unit" }]);
    await mockJsonResponse(page, "**/api/v1/workflows/units*", []);
    const row = { id: "letter", number: "IN-2025-000021", classification: "Legal", reference: "21",
      party: "Office", due: "2025-01-01", outgoing: false, closed: false,
      request: { id, status: "Approved", subject: "Older letter", unitId: id } };
    await page.route("**/api/v1/workflows/docs*", route => {
      if (route.request().method() === "POST") return route.fulfill({ status: 409, json: {} });
      const match = new URL(route.request().url()).searchParams.get("search") === "21";
      return route.fulfill({ json: match ? [row, { ...row, id: "closed", closed: true },
        { ...row, id: "outgoing", outgoing: true }] : [] });
    });
    await page.goto("/docs?culture=" + locale);
    const search = page.getByRole("searchbox");
    await page.locator("input[name=subject]").fill("Existing subject");
    await search.fill("21");
    await search.press("Enter");
    const reply = page.getByRole("button", { name: ar ? /إعداد رد/ : /Prepare reply/ });
    await expect(reply).toHaveCount(1);
    await reply.press("Enter");
    const parent = page.locator("select").filter({ has: page.locator("option[value=letter]") });
    await expect(parent).toBeFocused();
    await expect(parent).toHaveValue(row.id);
    await expect(page.locator("input[name=subject]")).toHaveValue("Existing subject");
    const paths = page.locator("select[name=versionId]");
    await expect(paths.locator("option")).toHaveCount(2);
    await expect(paths.locator("option[value=other-path]")).toHaveCount(0);
    await search.fill("missing");
    await search.press("Enter");
    await expect(page.getByText(ar ? /ابحث مجددًا/ : /Find the original letter/)).toBeVisible();
    await expect(paths.locator("option")).toHaveCount(1);
    const save = page.locator("form").filter({ has: paths }).getByRole("button");
    await expect(save).toBeDisabled();
    await search.fill("21");
    await search.press("Enter");
    await expect(parent).toHaveValue(row.id);
    await paths.selectOption(id);
    await page.locator("input[name=party]").fill("Office");
    await page.locator("input[name=reference]").fill("R21");
    await page.locator("input[name=due]").fill("2030-10-01");
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true);
    const sent = page.waitForRequest(r => r.method() === "POST" && r.url().endsWith("/workflows/docs"));
    await save.press("Enter");
    expect((await sent).postDataJSON()).toMatchObject({ versionId: id, outgoing: true, replyTo: row.id });
  });

  test("Code 39 lookup is exact, fresh and independent of saved filters in " + locale, async ({ page }) => {
    const ar = locale === "ar-OM";
    await page.setViewportSize({ width: 360, height: 812 });
    await seedAuthedSession(page, TEST_USER);
    await installShellMocks(page);
    await mockJsonResponse(page, "**/api/v1/identity/permissions", ["Permissions.Workflows.Request"]);
    await mockJsonResponse(page, "**/api/v1/workflows/definitions", [path]);
    await mockJsonResponse(page, "**/api/v1/workflows/units*", [path]);
    const modern = "IN-003-2032-000017", legacy = "OUT-2031-000017";
    const scans: string[] = [];
    let denied = false;
    await page.route("**/api/v1/workflows/docs*", async route => {
      const params = new URL(route.request().url()).searchParams;
      const number = params.get("search");
      if (!number) return route.fulfill({ json: [] });
      scans.push(params.toString());
      if (denied) return route.fulfill({ status: 403, json: { title: "Sensitive details" } });
      return route.fulfill({ json: number === modern || number === legacy ? [{ number, request: { id } }]
        : number.endsWith("8") ? [] : [{ number: modern, request: { id } }] });
    });
    await page.goto("/docs?culture=" + locale);
    const search = page.getByRole("search");
    await search.locator("[name=unit]").selectOption(id);
    await search.locator("[name=direction]").selectOption("true");
    await search.locator("[name=overdue]").check();
    await search.locator("[name=save]").check();
    const filtered = page.waitForResponse(r => new URL(r.url()).searchParams.has("overdueBefore"));
    await search.getByRole("button").press("Enter");
    await filtered;
    const preference = () => page.evaluate(() => Object.entries(localStorage).filter(([k]) => k.startsWith("docs-overdue:")));
    const before = await preference();
    expect(before).toHaveLength(1);
    const form = page.getByRole("form", { name: /Code 39/ });
    const input = form.getByRole("textbox");
    const result = page.getByRole("link", { name: ar ? /فتح المراسلة/ : /Open letter/ });
    const submit = async (value: string) => {
      await input.fill(value);
      await input.press("Enter");
    };
    for (const invalid of ["000017", "IN-003-2032-1", "text " + modern, modern + "?other=1"]) {
      await submit(invalid);
      await expect(input).toHaveAttribute("aria-invalid", "true");
    }
    expect(scans).toEqual([]);
    await submit(ar ? "IN-٠٠٣-٢٠٣٢-٠٠٠٠١٧" : modern);
    await expect(result).toContainText(modern);
    await expect(result).toHaveAttribute("href", "/workflows/requests/" + id);
    await submit(legacy);
    await expect(result).toContainText(legacy);
    expect(scans).toEqual(["search=" + modern, "search=" + legacy]);
    const missing = page.getByText(ar ? /لا توجد مراسلة متاحة/ : /No accessible letter/);
    await submit("IN-2031-000018");
    await expect(missing).toBeVisible();
    await expect(result).toHaveCount(0);
    await submit("IN-2031-000019");
    await expect.poll(() => scans.length).toBe(4);
    await expect(missing).toBeVisible();
    await submit(modern);
    await expect(result).toContainText(modern);
    denied = true;
    await input.press("Enter");
    await expect(missing).toBeVisible();
    await expect(result).toHaveCount(0);
    await expect(page.getByText("Sensitive details")).toHaveCount(0);
    await form.locator("[type=reset]").press("Enter");
    await expect(input).toHaveValue("");
    await expect(input).toBeFocused();
    await expect(missing).toHaveCount(0);
    expect(await preference()).toEqual(before);
    await expect(search.locator("[name=unit]")).toHaveValue(id);
    await expect(search.locator("[name=direction]")).toHaveValue("true");
    await expect(search.locator("[name=overdue]")).toBeChecked();
    await expect(search.locator("[name=save]")).toBeChecked();
  });
}

test.describe("Printed register and saved search", () => {
  test.use({ deviceScaleFactor: 4 });

  for (const number of ["IN-2026-000017", "OUT-003-2032-000017"]) {
    test("Prints the exact authorized label " + number, async ({ page }, testInfo) => {
      await seedAuthedSession(page, TEST_USER);
      await installShellMocks(page);
      await mockJsonResponse(page, "**/api/v1/identity/permissions", ["Permissions.Workflows.Request"]);
      const request = { id, status: "Approved", sourceType: "GhaylDocs", subject: "Synthetic", unitId: id };
      await mockJsonResponse(page, "**/api/v1/workflows/requests/" + id, {
        request, definition: path, history: [], attachments: [], canEdit: false, canDecide: false,
      });
      await mockJsonResponse(page, "**/api/v1/workflows/docs*", [{
        id, number, request, classification: "Legal", reference: "00017", party: "جهة", due: "2032-01-01",
        versions: [], outgoing: number.startsWith("OUT"),
      }]);
      await page.goto("/workflows/requests/" + id + "?culture=ar-OM");
      await expect(page.locator("#docs-label bdi")).toHaveText(number);
      await page.emulateMedia({ media: "print" });
      await expect(page.locator("#docs-label")).toBeVisible();
      await expect(page.getByRole("heading", { name: "Synthetic" })).toBeHidden();
      // Assert the bars as well as the caption. Ignore the leading Code 39 start symbol.
      const runs = await page.locator("#docs-label svg rect").evaluateAll(rects => {
        const elements = rects.slice(5, 20);
        return elements.map((rect, i) => {
          const width = Number(rect.getAttribute("width"));
          const gap = Number(rects[i + 6].getAttribute("x")) - Number(rect.getAttribute("x")) - width;
          return (width === 3 ? "W" : "n") + (gap === 3 ? "W" : "n");
        }).join("");
      });
      const prefix = number.startsWith("IN") ? "nnWnnWWnnn" + "nnnnWnnWWn" :
        "WnnnWnnWnn" + "WWnnnnnnWn" + "nnnnWnWWnn";
      expect(runs.startsWith(prefix)).toBe(true);
      await page.locator("#docs-label svg").screenshot({ path: testInfo.outputPath(number + ".png") });
    });
  }
});

test("Overdue preference survives reload without retaining a revoked result", async ({ page }) => {
  await seedAuthedSession(page, TEST_USER);
  await installShellMocks(page);
  await mockJsonResponse(page, "**/api/v1/identity/permissions", ["Permissions.Workflows.Request"]);
  await mockJsonResponse(page, "**/api/v1/workflows/definitions", [path]);
  await mockJsonResponse(page, "**/api/v1/workflows/units*", [path]);
  let denied = false;
  let release!: () => void;
  const loading = new Promise<void>(resolve => { release = resolve; });
  await page.route("**/api/v1/workflows/docs*", async route => {
    await loading;
    await route.fulfill({ json: denied ? [] : [{
      id, number: "IN-003-2032-000017", classification: "Legal", reference: "00017", party: "جهة", due: "2025-01-01",
      request: { id, status: "Draft", subject: "Synthetic", unitId: id },
    }] });
  });
  await page.goto("/docs?culture=en-US");
  await expect(page.getByText("Loading…", { exact: true }).first()).toBeVisible();
  release();
  await expect(page.getByText("IN-003-2032-000017")).toBeVisible();
  await page.locator("input[name=overdue]").press("Space");
  await page.locator("input[name=save]").press("Space");
  const filtered = page.waitForResponse(r => new URL(r.url()).searchParams.has("overdueBefore"));
  await page.getByRole("search").getByRole("button").press("Enter");
  await filtered;
  denied = true;
  const reapplied = page.waitForResponse(r => new URL(r.url()).searchParams.has("overdueBefore"));
  await page.reload();
  await reapplied;
  await expect(page.locator("input[name=overdue]")).toBeChecked();
  await expect(page.locator("input[name=save]")).toBeChecked();
  await expect(page.getByText("No records to show")).toBeVisible();
  await expect(page.getByText("IN-003-2032-000017")).toHaveCount(0);
});

test("Register failure offers a keyboard retry", async ({ page }) => {
  await seedAuthedSession(page, TEST_USER);
  await installShellMocks(page);
  await mockJsonResponse(page, "**/api/v1/identity/permissions", ["Permissions.Workflows.Request"]);
  await mockJsonResponse(page, "**/api/v1/workflows/definitions", [path]);
  await mockJsonResponse(page, "**/api/v1/workflows/units*", [path]);
  await mockProblemDetails(page, "**/api/v1/workflows/docs*", 503, { title: "Unavailable" });
  await page.goto("/docs?culture=en-US");
  const retry = page.getByRole("button", { name: "Retry", exact: true });
  await expect(retry).toBeVisible();
  await mockJsonResponse(page, "**/api/v1/workflows/docs*", []);
  await retry.press("Enter");
  await expect(page.getByText("No records to show")).toBeVisible();
  await expect(retry).toHaveCount(0);
});
