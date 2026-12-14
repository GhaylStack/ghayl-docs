// Disposable local Aspire demo only. Supply a fresh private manifest path outside the repository.
const { chromium } = require("../clients/dashboard/node_modules/playwright");
const assert = require("node:assert/strict");
const crypto = require("node:crypto");
const fs = require("node:fs");

const [mode, manifest] = process.argv.slice(2);
const dashboard = "http://localhost:5174";
const apiRoot = "https://localhost:7030/api/v1/";
const hash = bytes => crypto.createHash("sha256").update(bytes).digest("hex").toUpperCase();

async function check(page) {
  await page.goto(dashboard + "/docs?culture=en-US");
  await page.fill("#tenant", "acme");
  await page.fill("#email", "admin@acme.com");
  await page.fill("#password", process.env.DOCS_QA_DEMO_PASSWORD);
  await page.click('button[type="submit"]');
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
  async function create() {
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
    await page.reload();
    const subject = "QA " + crypto.randomUUID().slice(0, 10);
    const fields = { party: "QA", subject, due: "2031-06-30", reference: "00017" };
    for (const [name, value] of Object.entries(fields)) await page.fill("[name=" + name + "]", value);
    await page.check("input[name=responseRequired]");
    await page.selectOption("select[name=versionId]", versionId);
    const saved = page.waitForResponse(r => r.request().method() === "POST" && r.url().endsWith("/workflows/docs"));
    await page.locator("form:has(input[name=subject]) button").last().click();
    const response = await saved;
    assert.equal(response.status(), 200);
    const id = await response.json();
    async function attach(id, revision, marker) {
      const bytes = fs.readFileSync(require("node:path").join(__dirname, "../src/Tests/Integration.Tests/Fixtures/Letters", "sample-" + marker + ".pdf"));
      const signed = await api("files/upload-url", {
        ownerType: "WorkflowRequest", ownerId: id, fileName: "letter.pdf",
        contentType: "application/pdf", sizeBytes: bytes.length, visibility: 1, category: "Document",
      });
      const put = await page.request.put(signed.uploadUrl, {
        headers: { "Content-Type": "application/pdf" }, data: bytes,
      });
      assert(put.ok());
      const fileId = signed.fileAssetId;
      await api("files/" + fileId + "/finalize", {});
      await api("files/" + fileId + "/url", null, 404);
      await workflow("requests/attachments", { id, fileId, expectedRevision: revision });
      return hash(bytes);
    }
    async function approve(id, expectedRevision) {
      await workflow("requests/act", { id, expectedRevision, action: "Submit", comment: "Ready" });
      await workflow("requests/act", { id, expectedRevision: expectedRevision + 2, action: "Approve", comment: "Reviewed" });
    }
    const digests = [await attach(id, 1, 1), await attach(id, 2, 2)];
    await approve(id, 3);
    const [incoming] = await workflow("docs?requestId=" + id);
    assert.match(incoming.number, /^IN-[0-9]{3,}-[0-9]{4}-000001$/);
    assert.equal(incoming.responseRequired, true);
    assert.equal(incoming.reference, "00017");
    const reply = await workflow("docs", { versionId, submissionKey: crypto.randomUUID(), subject: "Reply " + subject,
      party: "QA", reference: "00018", due: "2031-07-01", replyTo: incoming.id, outgoing: true });
    const replyDigest = await attach(reply, 1, 3);
    await approve(reply, 2);
    await workflow("docs/track", { id, expectedRevision: 6, action: "Close", reason: "Answered" });
    const history = (await workflow("requests/" + id)).history;
    const replyHistory = (await workflow("requests/" + reply)).history;
    assert.deepEqual(history.map(event => event.action),
      ["Create", "AttachVersion", "AttachVersion", "Submit", "Queue", "Approve", "Close"]);
    assert.deepEqual(replyHistory.map(event => event.action), ["Create", "AttachVersion", "Submit", "Queue", "Approve"]);
    fs.writeFileSync(manifest, JSON.stringify({ id, subject, digests, history, reply, replyDigest, replyHistory,
      number: incoming.number }), { flag: "wx", mode: 0o600 });
  }

  async function keyboardMatrix(run) {
    await page.emulateMedia({ reducedMotion: "reduce" });
    for (const culture of ["ar-OM", "en-US"]) for (const theme of ["light", "dark"]) for (const width of [360, 768, 1440]) {
      await page.setViewportSize({ width, height: 900 });
      await page.evaluate(value => localStorage.setItem("GhaylDocs.theme", value), theme);
      await page.goto(dashboard + "/docs?culture=" + culture);
      const subject = page.locator("input[name=subject]");
      await subject.waitFor();
      await subject.focus();
      await page.keyboard.press("Tab");
      assert(await page.locator("select[name=versionId]").evaluate(el => el.matches(":focus-visible")));
      assert.equal(await page.locator("html").getAttribute("dir"), culture === "ar-OM" ? "rtl" : "ltr");
      assert.equal(await page.evaluate(() => document.documentElement.classList.contains("dark")), theme === "dark");
      const search = page.locator("input[name=search]");
      await search.focus();
      await page.keyboard.type(run.number);
      const result = page.waitForResponse(r => new URL(r.url()).searchParams.get("search") === run.number);
      await page.keyboard.press("Enter");
      const rows = await (await result).json();
      assert.equal(rows.length, 1);
      assert.equal(rows[0].request.id, run.id);
      const link = page.locator('a[href$="/workflows/requests/' + run.id + '"]');
      await link.waitFor();
      assert(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth));
      await link.press("Enter");
      await page.locator("#docs-label").waitFor();
      assert.equal(await page.locator("#docs-label bdi").textContent(), run.number);
      assert(await page.locator('time[datetime="2031-06-30"]').count());
      assert(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth));
      console.log("Keyboard journey passed", culture, theme, width);
    }
  }

  if (mode === "create") await create();
  const run = JSON.parse(fs.readFileSync(manifest, "utf8"));
  await page.goto(dashboard + "/docs?culture=ar-OM");
  const search = page.locator("input[name=search]");
  await search.fill(run.subject);
  const result = page.waitForResponse(r => new URL(r.url()).searchParams.get("search") === run.subject);
  await search.press("Enter");
  assert.equal((await result).status(), 200);
  await page.getByText(run.subject, { exact: false }).first().waitFor();
  assert.equal(await page.locator("html").getAttribute("dir"), "rtl");
  const [record] = await workflow("docs?requestId=" + run.id);
  assert.equal(record.versions.length, 2);
  assert.deepEqual((await workflow("requests/" + run.id)).history, run.history);
  const [outgoing] = await workflow("docs?requestId=" + run.reply);
  assert.deepEqual((await workflow("requests/" + run.reply)).history, run.replyHistory);
  assert.equal(record.closed, true);
  assert.equal(record.number, run.number);
  assert.equal(record.due, "2031-06-30");
  assert.equal(outgoing.replyTo, record.id);
  assert.equal(outgoing.parentDue, record.due);
  assert.equal(outgoing.parentNumber, record.number);
  assert.equal(outgoing.number, record.number.replace(/^IN-/, "OUT-"));
  assert.equal(outgoing.versions.length, 1);
  const expected = [...run.digests, run.replyDigest];
  for (const [i, version] of [...record.versions, ...outgoing.versions].entries()) {
    const path = "files/" + version.fileId;
    await api(path + "/url", null, 404);
    const url = apiRoot + path + "/letter";
    const file = await page.request.get(url, { headers: { authorization: "Bearer " + token, tenant: "acme" } });
    assert.equal(file.status(), 200);
    assert.match(file.headers()["cache-control"], /no-store/);
    assert.equal(hash(await file.body()), expected[i]);
    assert.equal(version.digest, expected[i]);
    assert([401, 403, 404].includes((await page.request.get(url)).status()));
  }
  if (mode === "verify" && process.env.DOCS_QA_MATRIX === "yes") await keyboardMatrix(run);
  console.log(mode, "passed closed thread, RTL search, two histories, three digests and direct access denials");
}

async function main() {
  assert(["create", "verify"].includes(mode) && manifest && process.env.DOCS_QA_DEMO_PASSWORD);
  if (mode === "create") assert(!fs.existsSync(manifest));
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
  // Request failures can contain signed URLs. Report only the failing source location.
  console.error(error.name, error.stack?.split("\n").find(line => line.includes("qa-docs-live.cjs:")));
  process.exitCode = 1;
});
