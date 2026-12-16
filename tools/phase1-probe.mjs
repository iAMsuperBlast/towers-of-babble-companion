import { readFileSync, statSync } from 'node:fs';
import { join } from 'node:path';
import { performance } from 'node:perf_hooks';
import { setTimeout } from 'node:timers/promises';

const saveFiles = ['save.json', 'save.json.bak', 'session.txt', 'known_words.txt', 'class_unlocks.txt'];
const baseScoreGroups = ['AEIOULNSTR', 'DG', 'BCMP', 'FHVWY', 'K', 'JX', 'QZ'];
const points = [1, 2, 3, 4, 5, 8, 10];
const letterScores = new Map(baseScoreGroups.flatMap((group, index) =>
  [...group].map(letter => [letter, points[index]])));

function readText(directory, filename) {
  return readFileSync(join(directory, filename), 'utf8').replace(/^\uFEFF/, '');
}

function inspectSaves(directory) {
  for (const filename of saveFiles.slice(0, 2)) {
    try {
      const save = JSON.parse(readText(directory, filename));
      if (!Array.isArray(save.keys) || !Array.isArray(save.values) ||
          save.keys.length !== save.values.length || !save.keys.every(key => typeof key === 'string')) {
        console.log({ filename, status: 'unrecognized key/value schema' });
        continue;
      }
      console.log({
        filename,
        keyCount: save.keys.length,
        visibleStateKeyHeuristic: save.keys.some(key => /rack|tile|board|quest|wildcard|held|letters/i.test(key)),
        progressionKeyHeuristic: save.keys.some(key => /progress|rank|level|mastery/i.test(key)),
        nestedValues: save.values.some(value => value !== null && typeof value === 'object'),
        jsonLikeStrings: save.values.some(value => typeof value === 'string' && /^\s*[\[{]/.test(value)),
      });
    } catch (error) {
      console.log({ filename, status: error.code ?? 'invalid JSON' });
    }
  }
}

function inspectDictionary(directory) {
  const assets = join(directory, 'TowersOfBabble_Data', 'StreamingAssets');
  const { units, defaults } = JSON.parse(readText(assets, 'units.json'));
  if (!Array.isArray(units) || !Array.isArray(defaults)) {
    throw new Error('unrecognized units/defaults schema');
  }
  const blacklist = new Set(readText(assets, 'blacklist.txt').split(/\r?\n/)
    .map(word => word.trim().toUpperCase()).filter(Boolean));
  const kinds = new Map();
  const words = new Set();
  const counts = { duplicates: 0, nonAscii: 0, blacklisted: 0, short: 0, candidates: 0, baseScoreMismatches: 0 };
  for (const row of units) {
    if (typeof row.word !== 'string' || typeof row.kind !== 'string' || typeof row.scrabble !== 'number') {
      throw new Error('unrecognized word record schema');
    }
    const word = row.word.toUpperCase();
    kinds.set(row.kind, (kinds.get(row.kind) ?? 0) + 1);
    if (words.has(word)) counts.duplicates++;
    words.add(word);
    if (!/^[A-Z]+$/.test(word)) {
      counts.nonAscii++;
      continue;
    }
    if (blacklist.has(word)) {
      counts.blacklisted++;
      continue;
    }
    if (word.length < 3) {
      counts.short++;
      continue;
    }
    counts.candidates++;
    let baseScore = 0;
    for (const letter of word) baseScore += letterScores.get(letter);
    if (baseScore !== row.scrabble) counts.baseScoreMismatches++;
  }
  console.log({ rows: units.length, defaults: defaults.length, kinds: Object.fromEntries(kinds), ...counts });
}

function fileState(directory, filename) {
  try {
    const stat = statSync(join(directory, filename));
    return { state: 'present', size: stat.size, modifiedMs: stat.mtimeMs, fileId: stat.ino };
  } catch (error) {
    return { state: error.code ?? 'unavailable' };
  }
}

async function watchSaves(directory, seconds) {
  const started = performance.now();
  const previous = new Map();
  do {
    for (const filename of saveFiles) {
      const state = fileState(directory, filename);
      const signature = JSON.stringify(state);
      if (previous.get(filename) !== signature) {
        console.log({ atUtc: new Date().toISOString(), filename, ...state });
        previous.set(filename, signature);
      }
    }
    await setTimeout(250);
  } while (performance.now() - started < seconds * 1000);
}

const [gameDirectory, saveDirectory, watchSeconds] = process.argv.slice(2);
const seconds = watchSeconds === undefined ? 0 : Number(watchSeconds);
if (!gameDirectory || !saveDirectory || !Number.isFinite(seconds) || seconds < 0) {
  console.error('Usage: node tools/phase1-probe.mjs <game-directory> <save-directory> [watch-seconds]');
  process.exitCode = 2;
} else {
  inspectSaves(saveDirectory);
  try {
    inspectDictionary(gameDirectory);
  } catch (error) {
    const reason = error instanceof SyntaxError ? 'invalid JSON' : (error.code ?? error.message);
    console.error('Dictionary inspection failed:', reason);
    process.exitCode = 1;
  }
  if (seconds > 0) await watchSaves(saveDirectory, seconds);
}
