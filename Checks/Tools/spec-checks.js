// The section «Проверка» of every spec against the tree. Two things are checked.
// 1. Every name of a check in `…` anywhere in the section (a list line, prose, a table) is in the tree: a harness of
//    Checks/Harnesses, a scenario of Checks/lua or a mutation runner of Checks/Mutations. The names are of the forms
//    *-check, *-oracle, *-test and mutate-<set> (a runner of Checks/Mutations, named with or without .sh).
// 2. A line of the list names its harness first; every rule that line names in «…» is a rule of that spec (a line
//    `Rule: …`).
// A name the tree does not hold, or a rule the spec does not have, is a document left behind by a branch or by a
// refactor, or a check that was not carried into the tree.
//   node Checks/Tools/spec-checks.js [<repoRoot>]
// The last line is "spec-checks: N lines, K names in M specs, P problems"; the exit code is 1 when there is a problem.
const fs = require('fs');
const path = require('path');

const root = path.resolve(process.argv[2] ?? '.');
const specs = fs.readdirSync(path.join(root, 'Specs')).filter(name => name.endsWith('.md') && name !== 'README.md');
const harnesses = fs.readdirSync(path.join(root, 'Checks', 'Harnesses'));
let lines = 0;
let names = 0;
let problems = 0;

// A name of a check in backticks: *-check, *-oracle, *-test, mutate-<set>[.sh]
const CHECK_NAME = /`([a-z0-9]+(?:-[a-z0-9]+)*-(?:check|oracle|test)|mutate-[a-z0-9]+(?:-[a-z0-9]+)*(?:\.sh)?)`/g;
const inTree = (name) => harnesses.includes(name)
    || fs.existsSync(path.join(root, 'Checks', 'lua', name))
    || fs.existsSync(path.join(root, 'Checks', 'Mutations', name))
    || fs.existsSync(path.join(root, 'Checks', 'Mutations', `${name}.sh`));

// The names in «…» of a text, the outer ones: a rule may be named with quotes of its own.
function quoted(text) {
    const out = [];
    let depth = 0;
    let start = 0;

    for (let i = 0; i < text.length; i++) {
        if (text[i] === '«') {
            if (depth === 0) start = i + 1;
            depth += 1;
        } else if (text[i] === '»' && depth > 0) {
            depth -= 1;
            if (depth === 0) out.push(text.slice(start, i));
        }
    }

    return out;
}

for (const spec of specs) {
    const text = fs.readFileSync(path.join(root, 'Specs', spec), 'utf8').replace(/\r\n/g, '\n');
    const rules = new Set([...text.matchAll(/^Rule: (.+)$/gm)].map(match => match[1].trim()));
    const section = text.split('\n## Проверка\n')[1]?.split('\n## ')[0];
    const found = [];
    const missing = new Set();
    let count = 0;

    if (section === undefined) {
        found.push('no section «Проверка»');
    } else {
        for (const line of section.split('\n')) {
            // every check the line names, wherever it stands
            for (const [, name] of line.matchAll(CHECK_NAME)) {
                if (!inTree(name)) missing.add(name);
            }

            // a line of the list names its harness first; the rest of the line may hold code names of its own
            const harness = /^- `([^`]+)`/.exec(line)?.[1];

            if (!harness) continue;
            count += 1;
            if (!inTree(harness)) missing.add(harness);

            const notRules = quoted(line).filter(name => !rules.has(name));

            if (notRules.length) {
                found.push(`not a rule of this spec: ${notRules.map(name => `«${name}»`).join(' ')}`);
            }
        }
    }

    if (missing.size) found.unshift(`not in Checks/: ${[...missing].map(name => `"${name}"`).join(' ')}`);
    lines += count;
    names += new Set(section === undefined ? [] : section.match(CHECK_NAME)).size;
    problems += found.length;
    console.log(`${found.length ? 'FAIL' : 'ok  '} ${spec}: ${found.join('; ') || `${count} ${count === 1 ? 'line' : 'lines'}`}`);
}

console.log(`spec-checks: ${lines} lines, ${names} names in ${specs.length} specs, ${problems} problems`);
process.exitCode = problems ? 1 : 0;
