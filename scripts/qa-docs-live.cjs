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
    await page.selectOption("select[name=versionId]", versionId);
    const saved = page.waitForResponse(r => r.request().method() === "POST" && r.url().endsWith("/workflows/docs"));
    await page.locator("form:has(input[name=subject]) button").last().click();
    const response = await saved;
    assert.equal(response.status(), 200);
    const id = await response.json();
    const digests = [];
    for (let revision = 1; revision <= 2; revision++) {
      const bytes = Buffer.from("%PDF-1.7\n" + revision + " 0 obj << /Type /Catalog >> endobj\n%%EOF\n");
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
      digests.push(hash(bytes));
    }
    const history = (await workflow("requests/" + id)).history;
    assert.deepEqual(history.map(event => event.action), ["Create", "AttachVersion", "AttachVersion"]);
    fs.writeFileSync(manifest, JSON.stringify({ id, subject, digests, history }), { flag: "wx", mode: 0o600 });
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
  for (const [i, version] of record.versions.entries()) {
    const { url } = await api("files/" + version.fileId + "/url");
    const file = await page.request.get(url);
    assert.equal(file.status(), 200);
    assert.equal(hash(await file.body()), run.digests[i]);
    assert.equal(version.digest, run.digests[i]);
    assert([401, 403, 404].includes((await page.request.get(url.split("?")[0])).status()));
  }
  console.log(mode, "passed: RTL search, history, two digests, two unsigned denials");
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
