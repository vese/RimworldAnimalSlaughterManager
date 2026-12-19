// Applies every mutation of one table of Checks/Mutations to a scratch copy of the tree's Source and Languages, one
// by one, and reports the mutations whose line is not found exactly once there: the table against the tree's code,
// with no build and nothing written to the tree. A mutation that does not apply is a line that a refactor took away:
// it moves to the new line or leaves the table, in the same change.
//   node Checks/Tools/mut-apply-check.js [<repoRoot>] <set> [<id>...]
// <set> is the name in mutate-<set>.js; without ids every mutation of the table is applied (its --list or --ids, else
// its lines). The table is called the way the runner of the set calls it (Checks/Mutations/mutate-<set>.sh): with the
// tree first, or with the one file of the set (mutate-layout.js: <file> <id>) — that file is taken from the runner's
// own paths, as checks/review/mut-files.mjs does. A mutation that does not apply is reported with the table's own
// words, not with the banner of Node. An unknown set — `unknown set <name>`, exit code 2, before the scratch folder
// is made.
// The last line is "mutate-<set>: N of M mutations apply to the tree"; the exit code is 1 when one does not.
const fs = require('fs');
const os = require('os');
const path = require('path');
const { spawnSync } = require('child_process');

const [repo, name, ...ids] = process.argv.slice(2);

if (!name) {
    console.error('usage: node Checks/Tools/mut-apply-check.js [<repoRoot>] <set> [<id>...]');
    process.exit(2);
}

const root = path.resolve(repo ?? '.');
const mutDir = path.join(root, 'Checks', 'Mutations');
const table = path.join(mutDir, `mutate-${name}.js`);
// An unknown set is a stop before the scratch folder: until 18.12.2026 a name without a table fell with the banner of
// Node (ENOENT) at the first call and left «mut-apply-<set>-…» in %TEMP%.
if (!fs.existsSync(table)) {
    console.log(`unknown set ${name}: no table ${path.basename(table)} in ${path.relative(root, mutDir).replace(/\\/g, '/')}`);
    process.exit(2);
}
const scratch = fs.mkdtempSync(path.join(os.tmpdir(), `mut-apply-${name}-`));

// How the runner calls its table: `… .js" "$W" "$id"` — with the tree first; `… .js" "$F" "$id"` — with one file.
// The file is the runner's variable: X="$W/<path>", or X="$Y/<path>" of those.
function firstArgument(runner) {
    const apply = runner.split('\n').find((line) => line.includes(`Mutations/mutate-${name}.js"`) && line.includes('"$id"') && !/--ids|--file|--list/.test(line)) ?? '';
    const given = new RegExp(`mutate-${name}\\.js" "\\$([A-Z]+)"`).exec(apply)?.[1];
    if (!given || given === 'W') return '';
    const values = new Map();
    for (const [, v, rest] of runner.matchAll(/\b([A-Z])="\$W\/([^"]*)"/g)) values.set(v, rest);
    for (let round = 0; round < 3; round++) {
        for (const [, v, other, rest] of runner.matchAll(/\b([A-Z])="\$([A-Z])\/([^"]*)"/g)) {
            if (!values.has(v) && values.has(other)) values.set(v, `${values.get(other)}/${rest}`);
        }
    }
    if (!values.has(given)) throw new Error(`mutate-${name}.sh passes "$${given}" to the table: not a path of the worktree`);
    return values.get(given);
}
let single = '';
try {
    if (fs.existsSync(path.join(mutDir, `mutate-${name}.sh`))) single = firstArgument(fs.readFileSync(path.join(mutDir, `mutate-${name}.sh`), 'utf8').replace(/\r\n/g, '\n'));
} catch (e) {
    console.log(String(e.message));
    process.exit(2);
}
const call = (args) => spawnSync('node', single ? [table, path.join(scratch, single), ...args] : [table, scratch, ...args], { encoding: 'utf8' });

// The ids of the table: what its --list or --ids prints. A table's --list may print columns after the id (mutate-mapwindow.js:
// the id, the file and the line) — only the ids are ids.
const idsOf = (out) => out.trim().split(/\s+/).filter((id) => /^M\d+$/.test(id));
if (ids.length === 0) {
    const listed = call(['--list']);
    const numbered = call(['--ids']);
    const source = fs.readFileSync(table, 'utf8');
    ids.push(...new Set(listed.status === 0 ? idsOf(listed.stdout) : numbered.status === 0 ? idsOf(numbered.stdout) : [...source.matchAll(/^\s+(M\d+): \[/gm)].map((match) => match[1])));
}

// The words of the table about a mutation that did not apply: the last of its lines, without the banner of Node (a
// crash of the table is reported by its error line and the file it died on, not by «Node.js v…»).
function saidOf(out) {
    const lines = (out.stderr.trim() || out.stdout.trim()).split('\n').map((l) => l.trim()).filter((l) => l && !/^Node\.js v\d/.test(l) && !/^\(Use `node --trace-/.test(l));
    const end = lines.findIndex((l) => /^at /.test(l));
    return (end < 0 ? lines.slice(-1) : lines.slice(0, end + 1)).join(' | ');
}

const stale = [];
// The tables touch .cs and .xml files only: what a build left under Source (bin, obj) is not copied
const noBuildOutput = (src) => !/[\\/](?:bin|obj)(?:[\\/]|$)/.test(path.relative(root, src));

for (const id of ids) {
    for (const folder of ['Source', 'Languages']) {
        fs.rmSync(path.join(scratch, folder), { recursive: true, force: true });
        fs.cpSync(path.join(root, folder), path.join(scratch, folder), { recursive: true, filter: noBuildOutput });
    }

    const applied = call([id]);

    if (applied.status !== 0) {
        stale.push(id);
        console.log(`FAIL ${id}: ${saidOf(applied).replace(scratch.replace(/\\/g, '/'), '<tree>').slice(0, 240)}`);
    }
}

fs.rmSync(scratch, { recursive: true, force: true });
console.log(`mutate-${name}: ${ids.length - stale.length} of ${ids.length} mutations apply to the tree${stale.length ? `; not applied: ${stale.join(' ')}` : ''}`);
process.exitCode = stale.length ? 1 : 0;
