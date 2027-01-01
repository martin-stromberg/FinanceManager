import assert from "node:assert/strict";
import { spawnSync } from "node:child_process";
import { mkdtempSync, readdirSync, readFileSync, rmSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import path from "node:path";
import { fileURLToPath } from "node:url";
import test from "node:test";

const repositoryRoot = path.resolve(path.dirname(fileURLToPath(import.meta.url)), "..");

function ciFiles() {
  const workflowDir = path.join(repositoryRoot, ".github", "workflows");
  const actionDir = path.join(repositoryRoot, ".github", "actions");
  const files = readdirSync(workflowDir)
    .filter((file) => file.endsWith(".yml"))
    .map((file) => `.github/workflows/${file}`);

  for (const directory of readdirSync(actionDir, { withFileTypes: true })) {
    if (!directory.isDirectory()) {
      continue;
    }

    const actionFile = path.join(actionDir, directory.name, "action.yml");
    try {
      readFileSync(actionFile, "utf8");
      files.push(`.github/actions/${directory.name}/action.yml`);
    } catch (error) {
      if (error.code !== "ENOENT") {
        throw error;
      }
    }
  }

  return files.sort();
}

function validateUse(target, comment, file, lineNumber) {
  if (target.startsWith("./.github/actions/")) {
    return [];
  }

  const violations = [];
  if (!/^[^/\s]+\/[^/\s]+@[0-9a-f]{40}$/.test(target)) {
    violations.push(`${file}:${lineNumber}: external uses is not pinned to a 40-character commit SHA: ${target}`);
  }

  if (!comment || !/^v\d+\.\d+\.\d+$/.test(comment)) {
    violations.push(`${file}:${lineNumber}: external uses does not end with an exact # vX.Y.Z version comment: ${target}`);
  }

  return violations;
}

function usesEntries(file, text) {
  return text.split(/\r?\n/).flatMap((line, index) => {
    const usesIndex = line.indexOf("uses:");
    if (usesIndex < 0) {
      return [];
    }

    const value = line.slice(usesIndex + "uses:".length).trim();
    if (!value) {
      return [];
    }

    const [targetPart, ...commentParts] = value.split("#");
    return [{
      file,
      lineNumber: index + 1,
      target: targetPart.trim(),
      comment: commentParts.length ? commentParts.join("#").trim() : null
    }];
  });
}

function workflowText(relativePath) {
  return readFileSync(path.join(repositoryRoot, relativePath), "utf8");
}

function evaluateNuGetScanFixture(content) {
  const directory = mkdtempSync(path.join(tmpdir(), "fm-nuget-scan-test-"));
  try {
    const fixturePath = path.join(directory, "scan.json");
    writeFileSync(fixturePath, typeof content === "string" ? content : JSON.stringify(content), "utf8");

    const modulePath = path.join(repositoryRoot, ".github", "actions", "security-scan", "NuGetVulnerabilityScan.psm1");
    const command = [
      "$ErrorActionPreference = 'Stop'",
      "Import-Module -Name $env:NUGET_SCAN_MODULE_PATH -Force -ErrorAction Stop",
      "$report = ConvertFrom-Json -InputObject (Get-Content -LiteralPath $env:NUGET_FIXTURE_PATH -Raw) -Depth 100 -ErrorAction Stop",
      "$findings = @(Get-NuGetVulnerabilityFindings -ScanReport $report)",
      "[pscustomobject]@{ count = $findings.Count; findings = $findings } | ConvertTo-Json -Depth 8"
    ].join("; ");

    return spawnSync("pwsh", ["-NoLogo", "-NoProfile", "-Command", command], {
      encoding: "utf8",
      env: {
        ...process.env,
        NUGET_SCAN_MODULE_PATH: modulePath,
        NUGET_FIXTURE_PATH: fixturePath
      }
    });
  } finally {
    rmSync(directory, { recursive: true, force: true });
  }
}

test("external uses are pinned to full SHAs with exact version comments", () => {
  const entries = ciFiles().flatMap((file) => usesEntries(file, workflowText(file)));
  const externalEntries = entries.filter((entry) => !entry.target.startsWith("./.github/actions/"));
  const violations = entries.flatMap((entry) => validateUse(entry.target, entry.comment, entry.file, entry.lineNumber));

  assert.ok(externalEntries.length > 0);
  assert.deepEqual(violations, []);
});

test("local composite action uses remain allowed", () => {
  assert.deepEqual(validateUse("./.github/actions/security-scan", null, "fixture.yml", 1), []);

  const entries = ciFiles().flatMap((file) => usesEntries(file, workflowText(file)));
  assert.ok(entries.some((entry) => entry.target === "./.github/actions/security-scan"));
  assert.ok(entries.some((entry) => entry.target === "./.github/actions/build-and-package"));
});

test("workflows do not use an ad hoc playwright version", () => {
  const prWorkflow = workflowText(".github/workflows/pr-staging-ci.yml");
  const stagingWorkflow = workflowText(".github/workflows/staging-ci.yml");
  const allWorkflowText = ciFiles()
    .filter((file) => file.startsWith(".github/workflows/"))
    .map(workflowText)
    .join("\n");

  assert.doesNotMatch(allWorkflowText, /npx\s+playwright@/);
  assert.match(prWorkflow, /node node_modules\/playwright\/cli\.js install --with-deps/);
  assert.match(stagingWorkflow, /node node_modules\/playwright\/cli\.js install --with-deps/);
});

function projectFiles(directory) {
  const results = [];
  for (const entry of readdirSync(directory, { withFileTypes: true })) {
    if ([".git", "bin", "obj", "node_modules", "TestResults"].includes(entry.name)) {
      continue;
    }

    const fullPath = path.join(directory, entry.name);
    if (entry.isDirectory()) {
      results.push(...projectFiles(fullPath));
    } else if (entry.name.endsWith(".csproj")) {
      results.push(fullPath);
    }
  }

  return results;
}

test("node playwright version matches the Microsoft.Playwright package version", () => {
  // The CI installs browsers through the Node playwright CLI while the E2E lane drives them
  // through the .NET Microsoft.Playwright package. Browser revision numbers are pinned per
  // release (e.g. 1.66.0 ships headless-shell-1259, 1.66.1 ships headless-shell-1260), so any
  // version drift between the two ecosystems leaves the runners without the executables the
  // .NET side expects ("Executable doesn't exist at .../ms-playwright/..."). Dependabot cannot
  // group bumps across the nuget/npm ecosystems, so this guard is the only merge-time net.
  const packageJson = JSON.parse(readFileSync(path.join(repositoryRoot, "package.json"), "utf8"));
  const nodeVersion = packageJson.dependencies?.playwright ?? packageJson.devDependencies?.playwright;
  assert.ok(nodeVersion, "package.json must declare a pinned playwright dependency");
  assert.doesNotMatch(nodeVersion, /^[~^]/, "the playwright dependency must be pinned exactly, without range operators");

  const references = projectFiles(repositoryRoot).flatMap((projectFile) => {
    const text = readFileSync(projectFile, "utf8");
    return [...text.matchAll(/<PackageReference\s+Include="Microsoft\.Playwright"\s+Version="([^"]+)"/g)]
      .map((match) => ({ projectFile: path.relative(repositoryRoot, projectFile), version: match[1] }));
  });

  assert.ok(references.length > 0, "at least one Microsoft.Playwright package reference must exist");
  for (const reference of references) {
    assert.equal(
      reference.version,
      nodeVersion,
      `${reference.projectFile}: Microsoft.Playwright ${reference.version} does not match node playwright ${nodeVersion} - bump both ecosystems together`,
    );
  }
});

test("npm gate is enabled only in the weekly security scan", () => {
  const files = ciFiles().filter((file) => file.startsWith(".github/workflows/"));
  const filesEnablingNpmScan = files.filter((file) => /scan-npm:\s*['"]?true['"]?/.test(workflowText(file)));

  assert.deepEqual(filesEnablingNpmScan, [".github/workflows/security-scan.yml"]);
  assert.doesNotMatch(workflowText(".github/workflows/pr-staging-ci.yml"), /scan-npm:\s*['"]?true['"]?/);
  assert.doesNotMatch(workflowText(".github/workflows/staging-ci.yml"), /scan-npm:\s*['"]?true['"]?/);
});

test("NuGet scan uses machine-readable JSON and fails closed before parsing", () => {
  const actionText = workflowText(".github/actions/security-scan/action.yml").replaceAll("\r\n", "\n");
  const scanStep = actionText.match(/- name: Scan for vulnerable packages[\s\S]*?(?=\n    - name: Scan npm dependencies)/)?.[0];

  assert.ok(scanStep, "NuGet scan step not found");
  const dotnetCall = 'dotnet list "${{ inputs.solution-path }}" package --vulnerable --include-transitive --format json --output-version 1 > $nugetStdoutPath 2> $nugetStderrPath';
  const callIndex = scanStep.indexOf(dotnetCall);
  assert.ok(callIndex >= 0, "dotnet list must use --format json and --output-version 1");
  assert.match(
    scanStep.slice(callIndex + dotnetCall.length),
    /^\n\s+\$dotnetListExitCode = \$LASTEXITCODE/,
    "dotnet list exit code must be captured immediately after the scan command"
  );

  const exitCheckIndex = scanStep.indexOf("if ($dotnetListExitCode -ne 0)");
  const jsonParseIndex = scanStep.indexOf("ConvertFrom-Json -InputObject $scanJson");
  assert.ok(exitCheckIndex >= 0, "dotnet list exit-code check is missing");
  assert.ok(jsonParseIndex >= 0, "JSON parsing is missing");
  assert.ok(exitCheckIndex < jsonParseIndex, "exit-code check must run before JSON parsing");
  assert.match(scanStep, /The scan output was empty/);
  assert.match(scanStep, /The scan output is not valid JSON/);
  assert.match(scanStep, /NuGet vulnerability scan produced invalid JSON/);
  assert.match(scanStep, /Get-NuGetVulnerabilityFindings -ScanReport \$scanReport/);
  assert.match(scanStep, /\$vulnerabilityFindings\.Count -gt 0/);
  assert.match(scanStep, /Raw JSON output:/);
  assert.doesNotMatch(scanStep, /has the following vulnerable packages/);
  assert.doesNotMatch(scanStep, /\$scanOutput\s+-match/);
});

test("NuGet scan evaluator counts structured top-level and transitive vulnerability entries", () => {
  const result = evaluateNuGetScanFixture({
    version: 1,
    projects: [
      { path: "src/Clean.csproj" },
      {
        path: "src/Vulnerable.csproj",
        frameworks: [{
          framework: "net10.0",
          topLevelPackages: [{
            id: "Top.Package",
            requestedVersion: "1.0.0",
            resolvedVersion: "1.0.0",
            vulnerabilities: [{ severity: "High", advisoryurl: "https://github.com/advisories/GHSA-1111-2222-3333" }]
          }],
          transitivePackages: [{
            id: "Transitive.Package",
            resolvedVersion: "2.0.0",
            vulnerabilities: [
              { severity: "Critical", advisoryurl: "https://github.com/advisories/GHSA-4444-5555-6666" },
              { severity: "Moderate", advisoryurl: "https://github.com/advisories/GHSA-7777-8888-9999" }
            ]
          }]
        }]
      }
    ]
  });

  assert.equal(result.status, 0, result.stderr || result.stdout);
  const evaluation = JSON.parse(result.stdout);
  assert.equal(evaluation.count, 3);
  assert.equal(evaluation.findings.length, 3);
  assert.deepEqual(
    evaluation.findings.map((finding) => [finding.Id, finding.PackageType, finding.Severity]),
    [
      ["Top.Package", "top-level", "High"],
      ["Transitive.Package", "transitive", "Critical"],
      ["Transitive.Package", "transitive", "Moderate"]
    ]
  );
});

test("NuGet scan evaluator accepts missing empty result sections and rejects invalid scan data", () => {
  const cleanResult = evaluateNuGetScanFixture({
    version: 1,
    projects: [
      { path: "src/Clean.csproj" },
      { path: "src/AlsoClean.csproj", frameworks: [{ framework: "net10.0" }] }
    ]
  });

  assert.equal(cleanResult.status, 0, cleanResult.stderr || cleanResult.stdout);
  assert.deepEqual(JSON.parse(cleanResult.stdout), { count: 0, findings: [] });

  for (const invalid of [
    { version: 1 },
    { version: 1, projects: {} },
    { version: 1, projects: ["not-a-project-object"] },
    { version: 2, projects: [] }
  ]) {
    const invalidResult = evaluateNuGetScanFixture(invalid);
    assert.notEqual(invalidResult.status, 0, `schema-invalid fixture unexpectedly passed: ${JSON.stringify(invalid)}`);
    assert.match(`${invalidResult.stdout}\n${invalidResult.stderr}`, /NuGet scan JSON/);
  }

  const unparsableResult = evaluateNuGetScanFixture("not-json");
  assert.notEqual(unparsableResult.status, 0, "unparsable JSON unexpectedly passed");
});
