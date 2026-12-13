// Applies every mutation of one table of Checks/Mutations to a scratch copy of the tree's Source and Languages, one
// by one, and reports the mutations whose line is not found exactly once there: the table against the tree's code,
// with no build and nothing written to the tree. A mutation that does not apply is a line that a refactor took away:
// it moves to the new line or leaves the table, in the same change.
//   node Checks/Tools/mut-apply-check.js [<repoRoot>] <set> [<id>...]
// <set> is the name in mutate-<set>.js; without ids every mutation of the table is applied (its --list or --ids, else
// its lines). The last line is "mutate-<set>: N of M mutations apply to the tree"; the exit code is 1 when one does not.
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
const table = path.join(root, 'Checks', 'Mutations', `mutate-${name}.js`);
const scratch = fs.mkdtempSync(path.join(os.tmpdir(), `mut-apply-${name}-`));
const run = (args) => spawnSync('node', [table, scratch, ...args], { encoding: 'utf8' });

if (ids.length === 0) {
    const listed = run(['--list']);
    const numbered = run(['--ids']);
    const source = fs.readFileSync(table, 'utf8');
    ids.push(...(listed.status === 0 ? listed.stdout.trim().split(/\s+/) : numbered.status === 0 ? numbered.stdout.trim().split(/\s+/) : [...source.matchAll(/^\s+(M\d+): \[/gm)].map(match => match[1])));
}

const stale = [];
// The tables touch .cs and .xml files only: what a build left under Source (bin, obj) is not copied
const noBuildOutput = (src) => !/[\\/](?:bin|obj)(?:[\\/]|$)/.test(path.relative(root, src));

for (const id of ids) {
    for (const folder of ['Source', 'Languages']) {
        fs.rmSync(path.join(scratch, folder), { recursive: true, force: true });
        fs.cpSync(path.join(root, folder), path.join(scratch, folder), { recursive: true, filter: noBuildOutput });
    }

    const applied = run([id]);

    if (applied.status !== 0) {
        stale.push(id);
        const said = (applied.stderr.trim() || applied.stdout.trim()).split('\n').slice(-1)[0].replace(scratch.replace(/\\/g, '/'), '<tree>');
        console.log(`FAIL ${id}: ${said.slice(0, 200)}`);
    }
}

fs.rmSync(scratch, { recursive: true, force: true });
console.log(`mutate-${name}: ${ids.length - stale.length} of ${ids.length} mutations apply to the tree${stale.length ? `; not applied: ${stale.join(' ')}` : ''}`);
process.exitCode = stale.length ? 1 : 0;
