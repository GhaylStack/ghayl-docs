import { expect, test } from "@playwright/test";
import { mockJsonResponse, mockProblemDetails } from "../helpers/api-mocks";
import { seedAuthedSession, TEST_USER } from "../helpers/auth-seed";
import { installShellMocks } from "../helpers/shell-mocks";

const id = "00000000-0000-0000-0000-000000000081";
const path = { id, familyId: id, name: "Service review", active: true, version: 1, unitId: id,
  preventSelfApproval: true, steps: [{ name: "Supervisor", assigneeKind: "User", targetId: id }] };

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
