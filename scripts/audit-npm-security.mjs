import { spawnSync } from "node:child_process";
import { existsSync, mkdirSync, readFileSync, writeFileSync } from "node:fs";
import path from "node:path";
import { pathToFileURL } from "node:url";

const gateSeverities = new Set(["high", "critical"]);
const ghsaPattern = /^GHSA-[a-z0-9]{4}-[a-z0-9]{4}-[a-z0-9]{4}$/;
const millisecondsPerDay = 24 * 60 * 60 * 1000;

export function extractAdvisoryId(value) {
  const candidate = typeof value === "object" && value !== null ? value.url : value;
  if (typeof candidate !== "string") {
    return null;
  }

  const match = candidate.match(/^https:\/\/github\.com\/advisories\/(GHSA-[a-z0-9]{4}-[a-z0-9]{4}-[a-z0-9]{4})(?:[/?#].*)?$/i);
  if (!match) {
    return null;
  }

  const parts = match[1].split("-");
  return `GHSA-${parts[1].toLowerCase()}-${parts[2].toLowerCase()}-${parts[3].toLowerCase()}`;
}

function parseExceptionDate(value, fieldName, index) {
  if (typeof value !== "string") {
    throw new Error(`Exception ${index}: ${fieldName} must be an ISO date or UTC datetime`);
  }

  let parsed;
  if (/^\d{4}-\d{2}-\d{2}$/.test(value)) {
    parsed = new Date(`${value}T00:00:00Z`);
    if (Number.isNaN(parsed.getTime()) || parsed.toISOString().slice(0, 10) !== value) {
      throw new Error(`Exception ${index}: ${fieldName} must be a valid ISO date`);
    }
  } else if (/^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}(?:\.\d+)?Z$/.test(value)) {
    const match = value.match(/^(\d{4})-(\d{2})-(\d{2})T(\d{2}):(\d{2}):(\d{2})(?:\.(\d+))?Z$/);
    const [, year, month, day, hour, minute, second] = match;
    parsed = new Date(value);
    const dateTimeComponentsRoundTrip =
      parsed.getUTCFullYear() === Number(year) &&
      parsed.getUTCMonth() + 1 === Number(month) &&
      parsed.getUTCDate() === Number(day) &&
      parsed.getUTCHours() === Number(hour) &&
      parsed.getUTCMinutes() === Number(minute) &&
      parsed.getUTCSeconds() === Number(second);

    if (!dateTimeComponentsRoundTrip) {
      throw new Error(`Exception ${index}: ${fieldName} must be a valid ISO date`);
    }
  } else {
    throw new Error(`Exception ${index}: ${fieldName} must be an ISO date or UTC datetime`);
  }

  if (Number.isNaN(parsed.getTime())) {
    throw new Error(`Exception ${index}: ${fieldName} must be a valid ISO date`);
  }

  return parsed;
}

function normalizeException(entry, index, now) {
  if (typeof entry !== "object" || entry === null || Array.isArray(entry)) {
    throw new Error(`Exception ${index}: entry must be an object`);
  }

  if (typeof entry.package !== "string" || entry.package.trim() === "") {
    throw new Error(`Exception ${index}: package must not be empty`);
  }

  if (!Array.isArray(entry.advisories) || entry.advisories.length === 0) {
    throw new Error(`Exception ${index}: advisories must contain at least one GHSA ID`);
  }

  for (const advisory of entry.advisories) {
    if (typeof advisory !== "string" || !ghsaPattern.test(advisory)) {
      throw new Error(`Exception ${index}: invalid GHSA ID '${advisory}'`);
    }
  }

  if (typeof entry.reason !== "string" || entry.reason.trim() === "") {
    throw new Error(`Exception ${index}: reason must not be empty`);
  }

  if (typeof entry.dependencyPath !== "string" || entry.dependencyPath.trim() === "") {
    throw new Error(`Exception ${index}: dependencyPath must not be empty`);
  }

  const createdAt = parseExceptionDate(entry.createdAt, "createdAt", index);
  const expiresAt = parseExceptionDate(entry.expiresAt, "expiresAt", index);

  if (createdAt > now) {
    throw new Error(`Exception ${index}: createdAt must not be in the future`);
  }

  if (expiresAt <= createdAt) {
    throw new Error(`Exception ${index}: expiresAt must be after createdAt`);
  }

  if (expiresAt <= now) {
    throw new Error(`Exception ${index}: exception for ${entry.package} expired at ${entry.expiresAt}`);
  }

  if (expiresAt.getTime() - createdAt.getTime() > 90 * millisecondsPerDay) {
    throw new Error(`Exception ${index}: expiresAt must be at most 90 days after createdAt`);
  }

  return {
    package: entry.package,
    advisories: [...entry.advisories],
    advisoryIds: new Set(entry.advisories),
    reason: entry.reason,
    dependencyPath: entry.dependencyPath,
    createdAt: entry.createdAt,
    expiresAt: entry.expiresAt
  };
}

export function loadExceptions(filePath, now = new Date()) {
  if (!existsSync(filePath)) {
    throw new Error(`npm audit exceptions file not found: ${filePath}`);
  }

  let data;
  try {
    data = JSON.parse(readFileSync(filePath, "utf8"));
  } catch (error) {
    throw new Error(`npm audit exceptions file is not valid JSON: ${error.message}`);
  }

  if (data?.version !== 1 || !Array.isArray(data.exceptions)) {
    throw new Error("npm audit exceptions file must contain version 1 and an exceptions array");
  }

  return data.exceptions.map((entry, index) => normalizeException(entry, index, now));
}

function publicException(exception) {
  return {
    package: exception.package,
    advisories: [...exception.advisories],
    reason: exception.reason,
    dependencyPath: exception.dependencyPath,
    createdAt: exception.createdAt,
    expiresAt: exception.expiresAt
  };
}

function normalizeAuditReport(auditReport) {
  if (typeof auditReport !== "object" || auditReport === null || Array.isArray(auditReport)) {
    throw new Error("npm audit output does not contain an audit object");
  }

  if (typeof auditReport.vulnerabilities !== "object" || auditReport.vulnerabilities === null || Array.isArray(auditReport.vulnerabilities)) {
    throw new Error("npm audit output does not contain vulnerability data");
  }

  return auditReport;
}

function buildComponentGraph(packageInfos) {
  const componentOf = new Map();
  const components = [];
  const indices = new Map();
  const lowLinks = new Map();
  const stack = [];
  const onStack = new Set();
  let nextIndex = 0;

  function strongConnect(name) {
    indices.set(name, nextIndex);
    lowLinks.set(name, nextIndex);
    nextIndex += 1;
    stack.push(name);
    onStack.add(name);

    for (const dependency of packageInfos.get(name).dependencies) {
      if (!indices.has(dependency)) {
        strongConnect(dependency);
        lowLinks.set(name, Math.min(lowLinks.get(name), lowLinks.get(dependency)));
      } else if (onStack.has(dependency)) {
        lowLinks.set(name, Math.min(lowLinks.get(name), indices.get(dependency)));
      }
    }

    if (lowLinks.get(name) === indices.get(name)) {
      const component = [];
      let current;
      do {
        current = stack.pop();
        onStack.delete(current);
        component.push(current);
        componentOf.set(current, components.length);
      } while (current !== name);
      components.push(component);
    }
  }

  for (const name of packageInfos.keys()) {
    if (!indices.has(name)) {
      strongConnect(name);
    }
  }

  return { componentOf, components };
}

export function evaluateAuditReport(auditReport, exceptions = []) {
  const report = normalizeAuditReport(auditReport);
  const exceptionsByPackage = new Map();
  for (const exception of exceptions) {
    if (!exceptionsByPackage.has(exception.package)) {
      exceptionsByPackage.set(exception.package, []);
    }
    exceptionsByPackage.get(exception.package).push(exception);
  }

  const packageInfos = new Map();
  for (const [name, vulnerability] of Object.entries(report.vulnerabilities)) {
    if (typeof vulnerability !== "object" || vulnerability === null || !Array.isArray(vulnerability.via)) {
      throw new Error(`npm audit vulnerability '${name}' does not contain a via array`);
    }

    const directAdvisories = [];
    const dependencies = [];
    for (const via of vulnerability.via) {
      if (typeof via === "string") {
        dependencies.push(via);
        continue;
      }

      if (typeof via !== "object" || via === null || Array.isArray(via)) {
        throw new Error(`npm audit vulnerability '${name}' contains an unsupported via entry`);
      }

      const severity = String(via.severity || vulnerability.severity || "").toLowerCase();
      const advisoryId = extractAdvisoryId(via);
      const gateRelevant = gateSeverities.has(severity);
      const matchingException = gateRelevant && advisoryId
        ? (exceptionsByPackage.get(name) || []).find((exception) => exception.advisoryIds.has(advisoryId))
        : undefined;

      directAdvisories.push({
        id: advisoryId,
        source: via.source,
        title: via.title || "untitled advisory",
        url: via.url || null,
        severity,
        range: via.range || null,
        gateRelevant,
        excepted: Boolean(matchingException),
        exception: matchingException ? publicException(matchingException) : null
      });
    }

    packageInfos.set(name, {
      package: name,
      severity: String(vulnerability.severity || "").toLowerCase(),
      range: vulnerability.range || null,
      nodes: vulnerability.nodes || [],
      effects: vulnerability.effects || [],
      fixAvailable: vulnerability.fixAvailable ?? false,
      directAdvisories,
      dependencies
    });
  }

  for (const info of packageInfos.values()) {
    for (const dependency of info.dependencies) {
      if (!packageInfos.has(dependency)) {
        throw new Error(`npm audit vulnerability '${info.package}' references missing dependency finding '${dependency}'`);
      }
    }
  }

  const { componentOf, components } = buildComponentGraph(packageInfos);
  const componentResults = [];

  function evaluateComponent(componentIndex) {
    if (componentResults[componentIndex]) {
      return componentResults[componentIndex];
    }

    const packages = components[componentIndex];
    const directGateAdvisories = packages.flatMap((name) =>
      packageInfos.get(name).directAdvisories.filter((advisory) => advisory.gateRelevant));
    const unmitigatedDirect = directGateAdvisories.filter((advisory) => !advisory.excepted);
    const cyclic = packages.length > 1 || packages.some((name) => packageInfos.get(name).dependencies.includes(name));
    const externalRelevantDependencies = [];

    for (const name of packages) {
      for (const dependency of packageInfos.get(name).dependencies) {
        const dependencyComponent = componentOf.get(dependency);
        if (dependencyComponent === componentIndex) {
          continue;
        }

        const dependencyResult = evaluateComponent(dependencyComponent);
        if (dependencyResult.relevant) {
          externalRelevantDependencies.push({
            from: name,
            dependency
          });
        }
      }
    }

    const result = {
      relevant: unmitigatedDirect.length > 0 || externalRelevantDependencies.length > 0,
      externalRelevantDependencies,
      cyclic
    };
    componentResults[componentIndex] = result;
    return result;
  }

  for (let index = 0; index < components.length; index += 1) {
    evaluateComponent(index);
  }

  const packageResults = {};
  const reportOnlyFindings = [];
  const activeExceptionMap = new Map();

  for (const [name, info] of packageInfos) {
    const componentIndex = componentOf.get(name);
    const componentResult = componentResults[componentIndex];
    const directGateAdvisories = info.directAdvisories.filter((advisory) => advisory.gateRelevant);
    const directUnmitigatedAdvisories = directGateAdvisories.filter((advisory) => !advisory.excepted);
    const directExceptedAdvisories = directGateAdvisories.filter((advisory) => advisory.excepted);
    const reportOnlyAdvisories = info.directAdvisories.filter((advisory) => !advisory.gateRelevant);
    const relevantDependencies = info.dependencies.filter((dependency) => {
      const dependencyComponent = componentOf.get(dependency);
      return dependencyComponent !== componentIndex && componentResults[dependencyComponent].relevant;
    });

    for (const advisory of directExceptedAdvisories) {
      const key = `${name}\0${advisory.id}`;
      if (!activeExceptionMap.has(key) && advisory.exception) {
        activeExceptionMap.set(key, advisory.exception);
      }
    }

    for (const advisory of reportOnlyAdvisories) {
      reportOnlyFindings.push({
        package: name,
        id: advisory.id,
        title: advisory.title,
        url: advisory.url,
        severity: advisory.severity,
        range: advisory.range
      });
    }

    packageResults[name] = {
      package: name,
      severity: info.severity,
      range: info.range,
      nodes: info.nodes,
      effects: info.effects,
      fixAvailable: info.fixAvailable,
      gateRelevant: componentResult.relevant,
      directAdvisories: info.directAdvisories,
      directUnmitigatedAdvisories,
      directExceptedAdvisories,
      dependencies: info.dependencies,
      relevantDependencies,
      cyclicDependency: componentResult.cyclic
    };
  }

  const remainingFindings = Object.values(packageResults).filter((finding) => finding.gateRelevant);
  const activeExceptions = [...new Map([...activeExceptionMap.values()].map((exception) => [
    `${exception.package}\0${exception.advisories.join("\0")}`,
    exception
  ])).values()].map(publicException);

  return {
    threshold: "high",
    status: remainingFindings.length > 0 ? "fail" : "pass",
    counts: {
      packages: packageInfos.size,
      gateRelevantPackages: remainingFindings.length,
      unmitigatedHighCriticalAdvisories: Object.values(packageResults)
        .reduce((sum, finding) => sum + finding.directUnmitigatedAdvisories.length, 0),
      exceptedHighCriticalAdvisories: Object.values(packageResults)
        .reduce((sum, finding) => sum + finding.directExceptedAdvisories.length, 0),
      reportOnlyAdvisories: reportOnlyFindings.length,
      raw: report.metadata?.vulnerabilities || null
    },
    activeExceptions,
    remainingFindings,
    reportOnlyFindings,
    packages: packageResults
  };
}

function formatAdvisory(advisory) {
  return `${advisory.id || `source-${advisory.source}`} (${advisory.severity})${advisory.excepted ? " [excepted]" : ""}: ${advisory.title}`;
}

export function renderReport(evaluation) {
  const lines = [
    "npm audit security scan",
    `Threshold: ${evaluation.threshold}`,
    `Status: ${evaluation.status.toUpperCase()}`
  ];

  if (evaluation.error) {
    lines.push("", `Error: ${evaluation.error}`);
  }

  if (evaluation.counts) {
    lines.push(
      "",
      `Gate-relevant packages: ${evaluation.counts.gateRelevantPackages}`,
      `Unmitigated high/critical advisories: ${evaluation.counts.unmitigatedHighCriticalAdvisories}`,
      `Excepted high/critical advisories: ${evaluation.counts.exceptedHighCriticalAdvisories}`,
      `Report-only advisories: ${evaluation.counts.reportOnlyAdvisories}`
    );
  }

  lines.push("", "Active exceptions:");
  if (evaluation.activeExceptions?.length) {
    for (const exception of evaluation.activeExceptions) {
      lines.push(`- ${exception.package}: ${exception.advisories.join(", ")}`);
      lines.push(`  expiresAt: ${exception.expiresAt}; dependencyPath: ${exception.dependencyPath}`);
      lines.push(`  reason: ${exception.reason}`);
    }
  } else {
    lines.push("- none");
  }

  lines.push("", "Remaining high/critical gate findings:");
  if (evaluation.remainingFindings?.length) {
    for (const finding of evaluation.remainingFindings) {
      lines.push(`- ${finding.package} (${finding.severity})`);
      for (const advisory of finding.directUnmitigatedAdvisories) {
        lines.push(`  direct: ${formatAdvisory(advisory)}`);
      }
      for (const dependency of finding.relevantDependencies) {
        lines.push(`  dependency: ${dependency}`);
      }
    }
  } else {
    lines.push("- none");
  }

  lines.push("", "Moderate/low report-only findings:");
  if (evaluation.reportOnlyFindings?.length) {
    for (const finding of evaluation.reportOnlyFindings) {
      lines.push(`- ${finding.package}: ${finding.id || "unknown"} (${finding.severity}): ${finding.title}`);
    }
  } else {
    lines.push("- none");
  }

  return `${lines.join("\n")}\n`;
}

function runNpmAudit(cwd, spawn = spawnSync) {
  const result = process.platform === "win32"
    ? spawn("npm.cmd audit --audit-level=high --json", {
      cwd,
      encoding: "utf8",
      shell: true
    })
    : spawn("npm", ["audit", "--audit-level=high", "--json"], {
      cwd,
      encoding: "utf8",
      shell: false
    });

  if (result.error) {
    throw new Error(`npm audit could not be started: ${result.error.message}`);
  }

  if (result.status !== 0 && result.status !== 1) {
    const stderr = String(result.stderr || "").trim().slice(0, 1000);
    throw new Error(`npm audit failed with exit code ${result.status}${stderr ? `: ${stderr}` : ""}`);
  }

  const stdout = String(result.stdout || "").trim();
  if (!stdout) {
    throw new Error("npm audit produced no JSON output");
  }

  try {
    return JSON.parse(stdout);
  } catch (error) {
    throw new Error(`npm audit output is not valid JSON: ${error.message}`);
  }
}

function writeOutputFiles(reportPath, logPath, reportObject, logText) {
  mkdirSync(path.dirname(reportPath), { recursive: true });
  mkdirSync(path.dirname(logPath), { recursive: true });
  writeFileSync(reportPath, `${JSON.stringify(reportObject, null, 2)}\n`, "utf8");
  writeFileSync(logPath, logText, "utf8");
}

function parseArguments(args) {
  const options = {};
  for (let index = 0; index < args.length; index += 1) {
    const arg = args[index];
    const [flag, inlineValue] = arg.split("=", 2);
    const readValue = () => inlineValue ?? args[++index];

    if (flag === "--exceptions-path") {
      options.exceptionsPath = readValue();
    } else if (flag === "--report-path") {
      options.reportPath = readValue();
    } else if (flag === "--log-path") {
      options.logPath = readValue();
    } else {
      throw new Error(`Unknown argument: ${arg}`);
    }
  }
  return options;
}

export function main(options = {}) {
  const cwd = options.cwd || process.cwd();
  const now = options.now || new Date();
  const exceptionsPath = path.resolve(cwd, options.exceptionsPath || ".github/security/npm-audit-exceptions.json");
  const reportPath = path.resolve(cwd, options.reportPath || "npm-audit-report.json");
  const logPath = path.resolve(cwd, options.logPath || "npm-audit-scan.log");
  const lockfilePath = path.resolve(cwd, "package-lock.json");

  let evaluation;
  let auditReport = null;
  try {
    if (!existsSync(lockfilePath)) {
      throw new Error(`package-lock.json not found: ${lockfilePath}`);
    }

    const exceptions = loadExceptions(exceptionsPath, now);
    auditReport = runNpmAudit(cwd, options.spawn);
    evaluation = evaluateAuditReport(auditReport, exceptions);
  } catch (error) {
    evaluation = {
      threshold: "high",
      status: "fail",
      error: error.message,
      counts: {
        packages: 0,
        gateRelevantPackages: 0,
        unmitigatedHighCriticalAdvisories: 0,
        exceptedHighCriticalAdvisories: 0,
        reportOnlyAdvisories: 0,
        raw: null
      },
      activeExceptions: [],
      remainingFindings: [],
      reportOnlyFindings: [],
      packages: {}
    };
  }

  const reportObject = {
    generatedAt: now.toISOString(),
    ...evaluation,
    audit: auditReport
  };
  const logText = renderReport(reportObject);
  writeOutputFiles(reportPath, logPath, reportObject, logText);
  process.stdout.write(logText);

  return reportObject.status === "pass" ? 0 : 1;
}

const invokedAsScript = process.argv[1] && import.meta.url === pathToFileURL(path.resolve(process.argv[1])).href;
if (invokedAsScript) {
  try {
    process.exitCode = main(parseArguments(process.argv.slice(2)));
  } catch (error) {
    console.error(`npm audit security scan failed: ${error.message}`);
    process.exitCode = 1;
  }
}
