// Disposable local Aspire demo only. Never log credentials or request URLs.
const { chromium } = require("../clients/dashboard/node_modules/playwright");
const assert = require("node:assert/strict");
const crypto = require("node:crypto");
const fs = require("node:fs");

const dashboard = process.env.DOCS_QA_URL;
const apiRoot = process.env.DOCS_QA_API + "/api/v1/";
let stage = "setup";
async function tabTo(page, target) {
  await target.waitFor();
  const marks = new Set();
  // The letter upload must lead to Submit with forward Tab, including after a refetch.
  for (let i = 0; i < 160; i++) {
    const reverse = stage !== "submit" && i >= 80;
    await page.keyboard.press(reverse ? "Shift+Tab" : "Tab");
    marks.add(await page.evaluate(() => Array.from(document.querySelectorAll("*")).indexOf(document.activeElement)));
    if (await target.evaluate(el => el === document.activeElement)) {
      assert(await target.evaluate(el => el.matches(":focus-visible") &&
        (getComputedStyle(el).outlineStyle !== "none" || getComputedStyle(el).boxShadow !== "none")));
      return;
    }
  }
  console.log("Docs QA inaccessible", stage, marks.size, await target.isEnabled(), await target.isVisible());
  throw new Error("Keyboard cannot reach " + target);
}

// Chromium can use the Windows short-date order even when navigator.language is en-US.
// Probe a separate native control so the purchase itself is still entered only by keyboard.
async function dueDateKeys(context) {
  const probe = await context.browser().newPage();
  try {
    await probe.setContent('<input type="date">');
    const input = probe.locator("input");
    for (const keys of ["04032031", "03042031", "20310403"]) {
      await input.fill("");
      await input.focus();
      await probe.keyboard.type(keys);
      if (await input.inputValue() === "2031-04-03") return keys;
      await input.blur();
    }
    throw new Error("Unsupported native date input order");
  } finally {
    await probe.close();
  }
}


async function check(page) {
  const due = await dueDateKeys(page.context());
  const press = key => page.keyboard.press(key);
  await page.emulateMedia({ reducedMotion: "reduce" });
  await page.goto(dashboard + "/docs?culture=en-US");
  for (const [name, value] of Object.entries({ tenant: "acme", email: "admin@acme.com", password: process.env.DOCS_QA_DEMO_PASSWORD })) {
    stage = name;
    await tabTo(page, page.locator("#" + name));
    await press("Control+a");
    await page.keyboard.type(value);
  }
  stage = "login";
  await press("Enter");
  await page.waitForSelector("input[name=subject]");
  const token = await page.evaluate(() => localStorage.getItem("GhaylDocs.dashboard.accessToken"));
  assert(token);

  async function api(path, data, expected = 200) {
    const response = await page.request.fetch(apiRoot + path, {
      headers: { authorization: "Bearer " + token, tenant: "acme" },
      method: data ? "POST" : "GET", data, maxRedirects: 0,
    });
    assert.equal(response.status(), expected, path.split("?")[0]);
    if (expected === 200) {
      const body = await response.text();
      if (body) return JSON.parse(body);
    }
  }

  const workflow = (path, data) => api("workflows/" + path, data);
  const typeId = await api("organizations/types", { name: "QA" + crypto.randomUUID().slice(0, 10) });
  const unitId = await api("organizations/units", {
    typeId, name: "QA unit", code: crypto.randomUUID().replaceAll("-", ""),
  });
  const targetId = (await api("identity/profile")).id;
  const versionId = await workflow("definitions", {
    unitId, name: "QA path", preventSelfApproval: false,
    steps: [{ name: "Review", assigneeKind: "User", targetId }],
  });
  await workflow("definitions/activate", { id: versionId });
  async function choose(select, value) {
    await select.locator('option[value="' + value + '"]').waitFor({ state: "attached" });
    await tabTo(page, select);
    await press("Home");
    for (let i = 0, n = await select.locator("option").count(); i < n && await select.inputValue() !== value; i++)
      await press("ArrowDown");
    assert.equal(await select.inputValue(), value);
  }
  async function activate(name) {
    const target = page.getByRole("button", { name, exact: true });
    await target.and(page.locator("button:enabled")).waitFor();
    await tabTo(page, target);
    assert(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth));
    await press("Enter");
  }
  const start = process.argv.find(arg => arg.startsWith("--from="))?.slice(7);
  let running = !start;
  for (const culture of ["ar-OM", "en-US"]) for (const theme of ["light", "dark"]) for (const width of [360, 768, 1440]) {
    if ([culture, theme, width].join("-") === start) running = true;
    if (!running) continue;
    const t = require("../clients/dashboard/src/locales/" + culture + "/workflows.json");
    await page.setViewportSize({ width, height: 900 });
    await page.evaluate(value => localStorage.setItem("GhaylDocs.theme", value), theme);
    const open = path => page.goto(dashboard + path + "?culture=" + culture);
    async function letter(parent) {
      stage = "direction";
      await open("/docs");
      await page.locator("input[name=subject]").waitFor();
      assert.equal(await page.locator("html").getAttribute("dir"), culture === "ar-OM" ? "rtl" : "ltr");
      assert.equal(await page.evaluate(() => document.documentElement.classList.contains("dark")), theme === "dark");
      if (parent) {
        const choices = page.locator("form:has(input[name=subject]) select:not([name])");
        await choose(choices.first(), "out");
        stage = "reply";
        await choose(choices.nth(1), parent.id);
      } else {
        await tabTo(page, page.locator("input[name=responseRequired]"));
        await press("Space");
      }
      const subject = "QA " + crypto.randomUUID().slice(0, 10);
      for (const [name, value] of Object.entries({ party: "QA", reference: "00017", due, subject })) {
        stage = name;
        const input = page.locator("input[name=" + name + "]");
        await tabTo(page, input);
        await page.keyboard.type(value);
        assert.equal(await input.inputValue(), name === "due" ? "2031-04-03" : value);
      }
      stage = "route";
      await choose(page.locator("select[name=versionId]"), versionId);
      stage = "save";
      await activate(t.productSave);
      await page.waitForURL(/workflows\/requests\//);
      const id = new URL(page.url()).pathname.split("/").pop();
      stage = "attach";
      const upload = page.locator('[role=button]:has(input[accept=".pdf"])');
      await page.locator("#docs-label").waitFor();
      await tabTo(page, upload);
      let chooser;
      for (const key of ["Enter", "Space"]) {
        if (!await upload.evaluate(el => el === document.activeElement)) await tabTo(page, upload);
        const selected = page.waitForEvent("filechooser", { timeout: 10000 }).catch(error => {
          if (error.name !== "TimeoutError") throw error;
        });
        await press(key);
        chooser = await selected;
        if (chooser) break;
      }
      assert(chooser);
      stage = "upload";
      const attached = page.waitForResponse(r => r.url().endsWith("/workflows/requests/attachments") && r.request().method() === "POST");
      await chooser.setFiles({ name: "letter.pdf", mimeType: "application/pdf",
        buffer: fs.readFileSync(require("node:path").join(__dirname, "../src/Tests/Integration.Tests/Fixtures/Letters", "sample-1.pdf")) });
      assert.equal((await attached).status(), 200);
      stage = "submit";
      await page.locator("code").first().waitFor();
      await activate(t.Submit);
      stage = "approve";
      await activate(t.Approve);
      await page.getByText(t.Approved).first().waitFor();
      const [row] = await workflow("docs?requestId=" + id);
      assert.equal(row.request.status, "Approved");
      assert.equal(row.outgoing, !!parent);
      assert.equal(row.reference, "00017");
      assert.equal(row.responseRequired, !parent);
      if (parent) assert.equal(row.replyTo, parent.id);
      return row;
    }
    const incoming = await letter();
    await letter(incoming);
    stage = "close";
    await open("/workflows/requests/" + incoming.request.id);
    await tabTo(page, page.locator("input[name=reason]"));
    await page.keyboard.type("Answered");
    await activate(t.Close);
    await page.getByText(t.docClosed).first().waitFor();
    const history = (await workflow("requests/" + incoming.request.id)).history;
    assert.deepEqual(history.map(event => event.action), ["Create", "AttachVersion", "Submit", "Queue", "Approve", "Close"]);
    console.log("Docs QA passed", culture, theme, width);
  }
  assert(running, "Unrecognized starting layout");
}

async function main() {
  assert(/^http:\/\/localhost:\d+$/.test(dashboard) && /^https:\/\/localhost:\d+$/.test(process.env.DOCS_QA_API));
  assert(process.env.DOCS_QA_DEMO_PASSWORD);
  const cert = new crypto.X509Certificate(fs.readFileSync(process.env.NODE_EXTRA_CA_CERTS));
  assert(cert.checkHost("localhost"));
  const key = cert.publicKey.export({ type: "spki", format: "der" });
  const pin = crypto.createHash("sha256").update(key).digest("base64");
  const browser = await chromium.launch({ args: ["--ignore-certificate-errors-spki-list=" + pin] });
  try {
    const page = await browser.newPage({ viewport: { width: 1440, height: 940 } });
    page.setDefaultTimeout(60000);
    await check(page);
  } finally {
    await browser.close();
  }
}

main().catch(error => {
  console.log("Docs QA failed", stage, error.name, error.stack?.match(/(?:qa-docs-keyboard.cjs|\[stdin\]):\d+:\d+/)?.[0]);
  process.exitCode = 1;
});
