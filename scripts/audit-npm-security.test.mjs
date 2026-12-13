import assert from "node:assert/strict";
import { mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { dirname, join } from "node:path";
import test from "node:test";

import {
  evaluateAuditReport,
  extractAdvisoryId,
  loadExceptions,
  main,
  renderReport
} from "./audit-npm-security.mjs";

const now = new Date("2026-12-12T00:00:00Z");

function advisory(id, severity = "high", packageName = "tar") {
  return {
    source: 1,
    name: packageName,
    dependency: packageName,
    title: `${id} test advisory`,
    url: `https://github.com/advisories/${id}`,
    severity,
    range: "<8.0.0"
  };
}

function vulnerability(via, severity = "high") {
  return {
    version: "1.0.0",
    severity,
    range: ">=1.0.0",
    nodes: ["node_modules/test"],
    effects: [],
    fixAvailable: false,
    via
  };
}

function auditReport(vulnerabilities) {
  return {
    auditReportVersion: 2,
    vulnerabilities,
    metadata: {
      vulnerabilities: {
        info: 0,
        low: 0,
        moderate: 0,
        high: 1,
        critical: 0,
        total: 1
      }
    }
  };
}

function exception(packageName, advisories, overrides = {}) {
  return {
    package: packageName,
    advisories,
    advisoryIds: new Set(advisories),
    reason: "transitive dependency without a non-breaking fix",
    dependencyPath: "root > dependency",
    createdAt: "2026-12-11",
    expiresAt: "2027-03-11",
    ...overrides
  };
}

function exceptionDocument(entry) {
  return {
    version: 1,
    exceptions: [entry]
  };
}

function validExceptionEntry(overrides = {}) {
  return {
    package: "tar",
    advisories: ["GHSA-25mm-r35j-6hgm"],
    reason: "transitive dependency without a non-breaking fix",
    dependencyPath: "semantic-release > @semantic-release/npm > npm > tar",
    createdAt: "2026-12-11",
    expiresAt: "2027-03-11",
    ...overrides
  };
}

function writeExceptionsFile(dir, data) {
  const filePath = join(dir, "npm-audit-exceptions.json");
  writeFileSync(filePath, JSON.stringify(data), "utf8");
  return filePath;
}

function withTempDir(callback) {
  const dir = mkdtempSync(join(tmpdir(), "fm-npm-audit-test-"));
  try {
    return callback(dir);
  } finally {
    rmSync(dir, { recursive: true, force: true });
  }
}

test("extractAdvisoryId extracts GHSA IDs and rejects invalid formats", () => {
  assert.equal(
    extractAdvisoryId("https://github.com/advisories/GHSA-25mm-r35j-6hgm"),
    "GHSA-25mm-r35j-6hgm"
  );
  assert.equal(
    extractAdvisoryId({ url: "https://github.com/advisories/GHSA-mhqm-9wj8-w7r4" }),
    "GHSA-mhqm-9wj8-w7r4"
  );
  assert.equal(extractAdvisoryId("https://github.com/advisories/GHSA-25mm-r35j"), null);
  assert.equal(extractAdvisoryId("https://example.test/GHSA-25mm-r35j-6hgm/extra"), null);
  assert.equal(extractAdvisoryId({ url: "not-an-advisory-url" }), null);
  assert.equal(extractAdvisoryId(null), null);
});

test("loadExceptions accepts a valid exception file", () => {
  withTempDir((dir) => {
    const filePath = writeExceptionsFile(dir, exceptionDocument(validExceptionEntry()));

    const exceptions = loadExceptions(filePath, now);

    assert.equal(exceptions.length, 1);
    assert.equal(exceptions[0].package, "tar");
    assert.deepEqual(exceptions[0].advisories, ["GHSA-25mm-r35j-6hgm"]);
    assert.equal(exceptions[0].reason, "transitive dependency without a non-breaking fix");
  });
});

test("loadExceptions accepts UTC datetimes with high-precision second fractions", () => {
  withTempDir((dir) => {
    const filePath = writeExceptionsFile(dir, exceptionDocument(validExceptionEntry({
      createdAt: "2026-12-11T00:00:00.1234Z",
      expiresAt: "2027-03-10T23:59:59.999999999Z"
    })));

    const exceptions = loadExceptions(filePath, now);

    assert.equal(exceptions.length, 1);
    assert.equal(exceptions[0].createdAt, "2026-12-11T00:00:00.1234Z");
    assert.equal(exceptions[0].expiresAt, "2027-03-10T23:59:59.999999999Z");
  });
});

test("loadExceptions rejects malformed entries", () => {
  const cases = [
    [{ package: "" }, /package must not be empty/],
    [{ reason: " " }, /reason must not be empty/],
    [{ advisories: ["not-a-ghsa"] }, /invalid GHSA ID/],
    [{ createdAt: "11.12.2026" }, /createdAt must be an ISO date/],
    [{ createdAt: "2026-11-31T00:00:00Z", expiresAt: "2027-02-28" }, /createdAt must be a valid ISO date/],
    [{ createdAt: "2026-11-31T00:00:00.1234Z", expiresAt: "2027-02-28" }, /createdAt must be a valid ISO date/],
    [{ createdAt: "2025-02-29T00:00:00.123456789Z", expiresAt: "2027-02-28" }, /createdAt must be a valid ISO date/],
    [{ createdAt: "2026-12-11T24:00:00.1234Z" }, /createdAt must be a valid ISO date/],
    [{ createdAt: "2026-12-11T00:00:60.1234Z" }, /createdAt must be a valid ISO date/],
    [{ createdAt: "2026-12-13" }, /createdAt must not be in the future/],
    [{ createdAt: "2026-01-01", expiresAt: "2026-02-01" }, /expired/],
    [{ expiresAt: "2027-03-12" }, /at most 90 days/]
  ];

  for (const [overrides, expectedError] of cases) {
    withTempDir((dir) => {
      const filePath = writeExceptionsFile(dir, exceptionDocument(validExceptionEntry(overrides)));
      assert.throws(() => loadExceptions(filePath, now), expectedError);
    });
  }
});

test("high advisory without exception fails", () => {
  const evaluation = evaluateAuditReport(auditReport({
    tar: vulnerability([advisory("GHSA-25mm-r35j-6hgm")])
  }), []);

  assert.equal(evaluation.status, "fail");
  assert.equal(evaluation.remainingFindings.length, 1);
  assert.equal(evaluation.remainingFindings[0].package, "tar");
  assert.equal(evaluation.counts.unmitigatedHighCriticalAdvisories, 1);
});

test("exact exception passes and is rendered as active", () => {
  const evaluation = evaluateAuditReport(auditReport({
    tar: vulnerability([advisory("GHSA-25mm-r35j-6hgm")])
  }), [exception("tar", ["GHSA-25mm-r35j-6hgm"])]);

  assert.equal(evaluation.status, "pass");
  assert.equal(evaluation.remainingFindings.length, 0);
  assert.equal(evaluation.activeExceptions.length, 1);
  assert.equal(evaluation.packages.tar.directExceptedAdvisories.length, 1);

  const rendered = renderReport(evaluation);
  assert.match(rendered, /Status: PASS/);
  assert.match(rendered, /GHSA-25mm-r35j-6hgm/);
  assert.match(rendered, /transitive dependency without a non-breaking fix/);
});

test("wrong package or advisory does not apply an exception", () => {
  const report = auditReport({
    tar: vulnerability([advisory("GHSA-25mm-r35j-6hgm")])
  });

  const wrongPackage = evaluateAuditReport(report, [exception("npm", ["GHSA-25mm-r35j-6hgm"])]);
  const wrongAdvisory = evaluateAuditReport(report, [exception("tar", ["GHSA-mhqm-9wj8-w7r4"])]);

  assert.equal(wrongPackage.status, "fail");
  assert.equal(wrongAdvisory.status, "fail");
  assert.equal(wrongPackage.activeExceptions.length, 0);
  assert.equal(wrongAdvisory.activeExceptions.length, 0);
});

test("dependency-chain propagation clears dependents only after the high cause is fully excepted", () => {
  const report = auditReport({
    tar: vulnerability([advisory("GHSA-25mm-r35j-6hgm")]),
    npm: vulnerability(["tar"]),
    "@semantic-release/npm": vulnerability(["npm"], "moderate"),
    "semantic-release": vulnerability(["@semantic-release/npm", "@semantic-release/github"], "moderate"),
    "@semantic-release/github": vulnerability(["semantic-release"], "moderate")
  });

  const withoutException = evaluateAuditReport(report, []);
  assert.equal(withoutException.status, "fail");
  assert.equal(withoutException.packages.npm.gateRelevant, true);
  assert.equal(withoutException.packages["@semantic-release/npm"].gateRelevant, true);

  const withException = evaluateAuditReport(report, [exception("tar", ["GHSA-25mm-r35j-6hgm"])]);
  assert.equal(withException.status, "pass");
  assert.equal(withException.packages.npm.gateRelevant, false);
  assert.equal(withException.packages["@semantic-release/npm"].gateRelevant, false);
  assert.equal(withException.packages["semantic-release"].gateRelevant, false);
});

test("moderate-only dependency cycle does not trigger the high gate", () => {
  const report = auditReport({
    "cycle-a": vulnerability(["cycle-b"], "moderate"),
    "cycle-b": vulnerability(["cycle-a"], "moderate")
  });

  const evaluation = evaluateAuditReport(report, []);

  assert.equal(evaluation.status, "pass");
  assert.equal(evaluation.packages["cycle-a"].cyclicDependency, true);
  assert.equal(evaluation.packages["cycle-b"].gateRelevant, false);
});

test("dependency cycle with an unmitigated high advisory fails until fully excepted", () => {
  const highAdvisoryId = "GHSA-25mm-r35j-6hgm";
  const report = auditReport({
    "cycle-a": vulnerability([advisory(highAdvisoryId, "high", "cycle-a"), "cycle-b"], "high"),
    "cycle-b": vulnerability(["cycle-a"], "moderate")
  });

  const withoutException = evaluateAuditReport(report, []);
  assert.equal(withoutException.status, "fail");
  assert.equal(withoutException.packages["cycle-a"].gateRelevant, true);
  assert.equal(withoutException.packages["cycle-b"].gateRelevant, true);
  assert.equal(withoutException.counts.unmitigatedHighCriticalAdvisories, 1);

  const withException = evaluateAuditReport(report, [exception("cycle-a", [highAdvisoryId])]);
  assert.equal(withException.status, "pass");
  assert.equal(withException.packages["cycle-a"].gateRelevant, false);
  assert.equal(withException.packages["cycle-b"].gateRelevant, false);
});

test("moderate-only report passes and remains visible", () => {
  const evaluation = evaluateAuditReport(auditReport({
    minimatch: vulnerability([advisory("GHSA-g3hv-75wg-m249", "moderate", "minimatch")], "moderate")
  }), []);

  assert.equal(evaluation.status, "pass");
  assert.equal(evaluation.remainingFindings.length, 0);
  assert.equal(evaluation.reportOnlyFindings.length, 1);
  assert.equal(evaluation.reportOnlyFindings[0].severity, "moderate");
});

test("unparsable audit output or missing audit data is a configuration error", () => {
  assert.throws(() => evaluateAuditReport({}), /vulnerability data/);

  withTempDir((dir) => {
    writeFileSync(join(dir, "package-lock.json"), "{}\n", "utf8");
    const exceptionsPath = join(dir, ".github/security/npm-audit-exceptions.json");
    mkdirSync(dirname(exceptionsPath), { recursive: true });
    writeFileSync(exceptionsPath, JSON.stringify(exceptionDocument(validExceptionEntry())), "utf8");

    const exitCode = main({
      cwd: dir,
      exceptionsPath: ".github/security/npm-audit-exceptions.json",
      reportPath: "npm-audit-report.json",
      logPath: "npm-audit-scan.log",
      now,
      spawn: () => ({ status: 1, stdout: "not-json", stderr: "", error: null })
    });

    assert.equal(exitCode, 1);
    const report = JSON.parse(readFileSync(join(dir, "npm-audit-report.json"), "utf8"));
    assert.equal(report.status, "fail");
    assert.match(report.error, /not valid JSON/);
    assert.match(readFileSync(join(dir, "npm-audit-scan.log"), "utf8"), /not valid JSON/);
  });
});
