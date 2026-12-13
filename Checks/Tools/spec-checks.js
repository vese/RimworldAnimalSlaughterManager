// The section «Проверка» of every spec against the tree: a line of the section names a harness of Checks/Harnesses or
// a scenario of Checks/lua, and every rule it names in «…» is a rule of that spec (a line `Rule: …`). A line that
// names a harness the tree does not hold, or a rule the spec does not have, is a document left behind by a branch or
// by a refactor.
//   node Checks/Tools/spec-checks.js [<repoRoot>]
// The last line is "spec-checks: N lines in M specs, K problems"; the exit code is 1 when there is a problem.
const fs = require('fs');
const path = require('path');

const root = path.resolve(process.argv[2] ?? '.');
const specs = fs.readdirSync(path.join(root, 'Specs')).filter(name => name.endsWith('.md') && name !== 'README.md');
const harnesses = fs.readdirSync(path.join(root, 'Checks', 'Harnesses'));
let lines = 0;
let problems = 0;

// The names in «…» of a text, the outer ones: a rule may be named with quotes of its own.
function quoted(text) {
    const names = [];
    let depth = 0;
    let start = 0;

    for (let i = 0; i < text.length; i++) {
        if (text[i] === '«') {
            if (depth === 0) start = i + 1;
            depth += 1;
        } else if (text[i] === '»' && depth > 0) {
            depth -= 1;
            if (depth === 0) names.push(text.slice(start, i));
        }
    }

    return names;
}

for (const spec of specs) {
    const text = fs.readFileSync(path.join(root, 'Specs', spec), 'utf8').replace(/\r\n/g, '\n');
    const rules = new Set([...text.matchAll(/^Rule: (.+)$/gm)].map(match => match[1].trim()));
    const section = text.split('\n## Проверка\n')[1]?.split('\n## ')[0];
    const found = [];
    let count = 0;

    if (section === undefined) {
        found.push('no section «Проверка»');
    } else {
        for (const line of section.split('\n')) {
            // A line of the list names its harness first; the rest of the line may hold code names of its own.
            const harness = /^- `([^`]+)`/.exec(line)?.[1];

            if (!harness) continue;
            count += 1;

            if (!harnesses.includes(harness) && !fs.existsSync(path.join(root, 'Checks', 'lua', harness))) {
                found.push(`no harness or scenario "${harness}"`);
            }

            const missing = quoted(line).filter(name => !rules.has(name));

            if (missing.length) {
                found.push(`not a rule of this spec: ${missing.map(name => `«${name}»`).join(' ')}`);
            }
        }
    }

    lines += count;
    problems += found.length;
    console.log(`${found.length ? 'FAIL' : 'ok  '} ${spec}: ${found.join('; ') || `${count} ${count === 1 ? 'line' : 'lines'}`}`);
}

console.log(`spec-checks: ${lines} lines in ${specs.length} specs, ${problems} problems`);
process.exitCode = problems ? 1 : 0;
