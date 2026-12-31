'use strict';
// Dry check of a mutation table: every «from» must be found exactly once in its file. Nothing is modified. Takes the
// tables of the three shapes the kit holds — [file, [from, to]], [file, from, to] and [[from, to]] — and a regular
// expression as «from».
//   node anchors.js <mutate-*.js> <worktree> [<file>]
// The third shape names no file: its script takes the file on its own command line, so the file is given to anchors.js
// as the third argument, relative to the worktree or absolute. The table is cut from the script
// before its usage check — the first line «if (!<argument> || !mutations[id]) {», whatever the argument is named;
// where there is no such line, the script is not run and the check stops with code 2 (until 19.12.2026, ASM-0054, the
// cut knew one spelling, with «root»: a script naming the argument otherwise was run whole and read the worktree
// itself — EISDIR).
const fs = require('fs');
const path = require('path');

const [script, root, own] = process.argv.slice(2);
if (!script || !root) {
    console.error('usage: node anchors.js <mutate-*.js> <worktree> [<file>]');
    process.exit(2);
}

const name = path.basename(script);
let mutations;
try {
    const source = fs.readFileSync(script, 'utf8');
    const cut = source.search(/^if \(!\w+ \|\| !mutations\[id\]\) \{/m);
    if (cut < 0) {
        throw new Error('the line "if (!<argument> || !mutations[id]) {" is not found, the table is not cut from the script');
    }
    const sandbox = { process: { argv: ['node', 'x', root, 'M1'], exit: () => {} }, console };
    // The script is run up to the cut only, and a missing file, a syntax error of its head or a table without «mutations»
    // is told by its own line with code 2, not by the Node banner (until 30.12.2026, ASM-0093, these fell with a stack
    // trace and code 1, without an «anchors: …» line).
    mutations = new Function('exports', 'require', 'process', 'console', source.slice(0, cut) + '\nreturn mutations;')({}, require, sandbox.process, sandbox.console);
    if (!mutations || typeof mutations !== 'object') {
        throw new Error('the script holds no «mutations» table before the check line');
    }
} catch (e) {
    console.error(`anchors.js: STOP ${name}: ${e.message}`);
    process.exit(2);
}
let bad = 0;
let below = 0;

for (const [id, entry] of Object.entries(mutations)) {
    // [file, [from, to]] or [file, from, to]; [[from, to]] — the file is the third argument
    const named = typeof entry[0] === 'string';
    const file = named ? entry[0] : own;
    const from = named ? (Array.isArray(entry[1]) ? entry[1][0] : entry[1]) : entry[0][0];

    if (!file) {
        bad++;
        console.log(`${id}: the table names no file — give it as the third argument`);
        continue;
    }
    const full = path.resolve(root, file);

    if (!fs.existsSync(full)) {
        bad++;
        console.log(`${id}: no file ${file}`);
        continue;
    }

    const text = fs.readFileSync(full, 'utf8');
    const eol = text.includes('\r\n') ? '\r\n' : '\n';

    // A mutation may name a line its level brings (the fourth place, looked up in the mutation's own file): where the
    // tree does not hold it, the mutation is not of this tree. The marker is brought to the line ends of the file, so
    // that a marker of several lines is found in a tree of either kind (a «from» of several lines gets the same at its
    // end only). The file is looked for first: a
    // missing one is a problem of the mutation whatever the fourth place holds (until 19.12.2026, ASM-0054, the marker
    // was read before that check, and a missing file stopped the whole check with ENOENT — no «no file» line, no final
    // line).
    const marker = entry[3];
    const level = typeof marker === 'string' ? marker.replace(/\r?\n/g, eol) : marker;
    if (marker && !text.includes(level)) {
        below++;
        continue;
    }

    let count;

    if (from instanceof RegExp) {
        count = (text.match(new RegExp(from.source, from.flags.includes('g') ? from.flags : from.flags + 'g')) || []).length;
    } else {
        const needle = from.endsWith('\n') ? from.slice(0, -1) + eol : from;
        count = text.split(needle).length - 1;
    }

    if (count !== 1) {
        bad++;
        console.log(`${id}: found ${count} times in ${file}`);
    }
}

console.log(`anchors: ${Object.keys(mutations).length} mutations, ${below} below the level, ${bad} with a problem`);
process.exit(bad ? 1 : 0);
