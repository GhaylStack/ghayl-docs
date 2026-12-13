import { expect, test } from "@playwright/test";
import { mockJsonResponse } from "../helpers/api-mocks";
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
    await page.getByRole("searchbox").last().fill("00017");
    const search = page.waitForRequest(req => req.url().includes("/workflows/docs?search=00017"));
    await page.keyboard.press("Enter");
    await search;
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBeTruthy();
  });
}
}
