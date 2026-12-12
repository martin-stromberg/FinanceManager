// Merges a routes-only capture directory (produced by csp-visual-baseline.js
// with --routes) into an existing baseline directory so a full re-capture of
// the unchanged routes is not needed.
//
// What is merged per engine:
//   - screenshot PNG files for every route key of the added capture are copied
//     into <target>/<engine>/
//   - measurements.json: added route entries are merged into (and overwrite
//     same-named entries of) the target's routes map
//   - baseline-manifest.json: engines[engine].routes becomes the union of both
//     key sets; consoleMessages of the added run are appended
//
// IMPORTANT: only merge captures of the SAME application build/commit. The
// measurements carry their own commit field; the merge warns loudly when the
// commits differ, because mixing builds invalidates the baseline semantics.
//
// Usage:
//   node merge-baselines.js --target <existing-baseline-dir> --add <routes-only-dir> [--force]

const fs = require('fs');
const path = require('path');

function parseArgs(argv) {
  const args = { target: null, add: null, force: false };
  for (let i = 0; i < argv.length; i++) {
    if (argv[i] === '--target') args.target = argv[++i];
    else if (argv[i].startsWith('--target=')) args.target = argv[i].slice('--target='.length);
    else if (argv[i] === '--add') args.add = argv[++i];
    else if (argv[i].startsWith('--add=')) args.add = argv[i].slice('--add='.length);
    else if (argv[i] === '--force') args.force = true;
  }
  if (!args.target || !args.add) {
    throw new Error('Usage: node merge-baselines.js --target <dir> --add <dir> [--force]');
  }
  return args;
}

function readJson(file) {
  return JSON.parse(fs.readFileSync(file, 'utf8'));
}

function writeJson(file, data) {
  fs.writeFileSync(file, JSON.stringify(data, null, 2) + '\n', 'utf8');
}

function main() {
  const args = parseArgs(process.argv.slice(2));
  const targetDir = path.resolve(process.cwd(), args.target);
  const addDir = path.resolve(process.cwd(), args.add);

  const targetManifestPath = path.join(targetDir, 'baseline-manifest.json');
  const addManifestPath = path.join(addDir, 'baseline-manifest.json');
  if (!fs.existsSync(targetManifestPath)) {
    throw new Error(`target manifest not found: ${targetManifestPath}`);
  }
  if (!fs.existsSync(addManifestPath)) {
    throw new Error(`add manifest not found: ${addManifestPath}`);
  }

  const targetManifest = readJson(targetManifestPath);
  const addManifest = readJson(addManifestPath);

  if (targetManifest.commit && addManifest.commit && targetManifest.commit !== addManifest.commit) {
    const message = `commit mismatch: target=${targetManifest.commit} add=${addManifest.commit} — merging different builds invalidates the baseline`;
    if (!args.force) {
      throw new Error(`${message} (use --force to merge anyway)`);
    }
    console.warn(`WARNING: ${message} — continuing because of --force`);
  }

  let mergedRoutes = 0;
  let copiedFiles = 0;
  const engines = Object.keys(addManifest.engines || {});
  for (const engine of engines) {
    const addEngine = addManifest.engines[engine];
    if (!addEngine || !addEngine.available) {
      console.log(`[${engine}] not available in added capture, skipping`);
      continue;
    }
    const addMeasPath = path.join(addDir, engine, 'measurements.json');
    if (!fs.existsSync(addMeasPath)) {
      console.log(`[${engine}] measurements.json missing in added capture, skipping`);
      continue;
    }
    const addMeas = readJson(addMeasPath);
    const targetEngineDir = path.join(targetDir, engine);
    fs.mkdirSync(targetEngineDir, { recursive: true });
    const targetMeasPath = path.join(targetEngineDir, 'measurements.json');

    let targetMeas;
    if (fs.existsSync(targetMeasPath)) {
      targetMeas = readJson(targetMeasPath);
    } else {
      // Engine missing in the target entirely: adopt the added measurements
      // structure and strip route entries (they are merged below).
      targetMeas = { ...addMeas, routes: {} };
      console.log(`[${engine}] no target measurements — creating from added capture`);
    }
    targetMeas.routes = targetMeas.routes || {};

    for (const [key, entry] of Object.entries(addMeas.routes || {})) {
      if (entry.screenshot) {
        const src = path.join(addDir, engine, entry.screenshot);
        const dst = path.join(targetEngineDir, entry.screenshot);
        if (fs.existsSync(src)) {
          fs.copyFileSync(src, dst);
          copiedFiles++;
        } else {
          console.warn(`[${engine}] screenshot missing for ${key}: ${entry.screenshot}`);
        }
      }
      const replaced = Object.prototype.hasOwnProperty.call(targetMeas.routes, key);
      targetMeas.routes[key] = entry;
      mergedRoutes++;
      console.log(`[${engine}] ${replaced ? 'updated' : 'added'} route ${key}`);
    }
    targetMeas.mergedAt = new Date().toISOString();
    targetMeas.mergedFrom = path.basename(addDir);
    writeJson(targetMeasPath, targetMeas);

    // Manifest engine entry: union of route keys.
    const targetEngineEntry = (targetManifest.engines || {})[engine] || {};
    const unionRoutes = [...new Set([...(targetEngineEntry.routes || []), ...Object.keys(addMeas.routes || {})])].sort();
    targetManifest.engines = targetManifest.engines || {};
    targetManifest.engines[engine] = {
      ...targetEngineEntry,
      available: true,
      measurementsFile: `${engine}/measurements.json`,
      routes: unionRoutes,
    };
  }

  targetManifest.consoleMessages = (targetManifest.consoleMessages || []).concat(addManifest.consoleMessages || []);
  targetManifest.mergedAt = new Date().toISOString();
  targetManifest.mergedFrom = [...new Set([...(targetManifest.mergedFrom ? [].concat(targetManifest.mergedFrom) : []), path.basename(addDir)])];
  writeJson(targetManifestPath, targetManifest);

  console.log(`Merge complete: ${mergedRoutes} route entries merged, ${copiedFiles} screenshot files copied into ${targetDir}`);
}

main();
