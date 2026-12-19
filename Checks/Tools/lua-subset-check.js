// The scenarios of Checks/lua stay inside the subset of Lua that the bridge runs (rimbridge/run_lua v1): by the text
// of a scenario it refuses the statements the bridge does not take. The bridge refuses the whole scenario before it runs
// one line of it, and a refusal is seen in the game only (18.12.2026: two scenarios were refused in the live run after
// an offline replay had passed them). No build, no game.
//   node Checks/Tools/lua-subset-check.js [<repoRoot>] [<scenario>...]
// Without scenarios: every Checks/lua/*.lua of the tree. Strings and comments are skipped; a field of a table constructor
// (`{ name = value }`) is not an assignment and stands.
// Refused (Checks/README.md, the section of the run in the game; the words of the bridge are where it named them itself):
//   function  a function definition, `function f() end` and `local function f() end`
//             (the bridge: Lua statement 'FunctionDefinitionStatement' is not supported)
//   field     an assignment to a field of a table, `t.a = x`, `t[k] = x` (the bridge: Table-field assignment is not supported)
//   #         the length operator
//   break
//   tostring
//   index     a dynamic index: anything in brackets but an integer literal, `t[i]`, `t["k"]`, `t[i + 1]`; `t[1]` stands
// What the subset holds besides that (local, if, while, for ... in ipairs, and/or, static fields, rb.*, params.*) is not
// checked here: the check refuses, it does not approve the rest.
// The last line is "lua-subset: N files, M problems"; the exit code is 1 when a scenario is refused.
const fs = require('fs');
const path = require('path');

const args = process.argv.slice(2);
const root = path.resolve(args[0] ?? '.');
const named = args.slice(1);
const dir = path.join(root, 'Checks', 'lua');
const files = named.length
    ? named.map((file) => path.resolve(file))
    : fs.readdirSync(dir).filter((name) => name.endsWith('.lua')).sort().map((name) => path.join(dir, name));

const is = (token, type, value) => !!token && token.type === type && (value === undefined || token.value === value);
const op = (token, value) => is(token, 'op', value);
const where = (token) => `${token.line}:${token.col}`;

// --- the words of a scenario: names, numbers, strings and signs, each with its line and column
function lex(text) {
    const tokens = [];
    let i = 0;
    let line = 1;
    let col = 1;
    const advance = () => {
        if (text[i] === '\n') {
            line += 1;
            col = 1;
        } else {
            col += 1;
        }
        i += 1;
    };
    const skipTo = (end) => {
        while (i < end) advance();
    };

    while (i < text.length) {
        const ch = text[i];
        if (ch === ' ' || ch === '\t' || ch === '\r' || ch === '\n') {
            advance();
            continue;
        }
        const at = { line, col };
        const long = (from) => /^\[(=*)\[/.exec(text.slice(from)); // the opening of a long bracket: [ [ or =[ [
        if (ch === '-' && text[i + 1] === '-') {
            // a comment: --[=[ ... ]=] or -- ... to the end of the line
            const open = long(i + 2);
            if (open) {
                const close = `]${open[1]}]`;
                const end = text.indexOf(close, i + 2 + open[0].length);
                skipTo(end < 0 ? text.length : end + close.length);
            } else {
                while (i < text.length && text[i] !== '\n') advance();
            }
            continue;
        }
        if (ch === '"' || ch === "'") {
            const from = i;
            advance();
            while (i < text.length && text[i] !== ch && text[i] !== '\n') advance();
            if (i < text.length && text[i] === ch) advance();
            tokens.push({ type: 'string', value: text.slice(from, i), ...at });
            continue;
        }
        const opened = long(i);
        if (opened) {
            // a long string: [[ ... ]]
            const close = `]${opened[1]}]`;
            const end = text.indexOf(close, i + opened[0].length);
            skipTo(end < 0 ? text.length : end + close.length);
            tokens.push({ type: 'string', value: '', ...at });
            continue;
        }
        const number = /[0-9]/.test(ch) || (ch === '.' && /[0-9]/.test(text[i + 1] ?? ''))
            ? /^(0[xX][0-9a-fA-F]+|\d+\.?\d*(?:[eE][+-]?\d+)?|\.\d+(?:[eE][+-]?\d+)?)/.exec(text.slice(i))
            : null;
        if (number) {
            skipTo(i + number[0].length);
            tokens.push({ type: 'number', value: number[0], ...at });
            continue;
        }
        const name = /^[A-Za-z_][A-Za-z0-9_]*/.exec(text.slice(i));
        if (name) {
            skipTo(i + name[0].length);
            tokens.push({ type: 'name', value: name[0], ...at });
            continue;
        }
        const sign = ['...', '..', '==', '~=', '<=', '>=', '::', '//', '<<', '>>'].find((two) => text.startsWith(two, i)) ?? ch;
        skipTo(i + sign.length);
        tokens.push({ type: 'op', value: sign, ...at });
    }
    return tokens;
}

const shown = (tokens) => tokens.map((token) => token.value).join(' ');

// The index in brackets: the tokens between `[` and its `]`.
function indexEnd(tokens, at) {
    let depth = 0;
    for (let i = at; i < tokens.length; i += 1) {
        if (op(tokens[i], '[')) depth += 1;
        if (op(tokens[i], ']')) {
            depth -= 1;
            if (depth === 0) return i;
        }
    }
    return tokens.length - 1;
}

// The left side of an assignment, read back from its `=`: prefixexp { `,` prefixexp }. Returns the first token of the
// side and the last field of it (`a.b`, `a[k]`) when there is one, else null.
function leftSide(tokens, at) {
    let field = null;
    let i = at - 1;
    for (;;) {
        let last = null;
        for (;;) {
            const token = tokens[i];
            if (op(token, ']')) {
                // [ ... ]: back to its opening bracket
                let depth = 0;
                for (; i >= 0; i -= 1) {
                    if (op(tokens[i], ']')) depth += 1;
                    if (op(tokens[i], '[')) {
                        depth -= 1;
                        if (depth === 0) break;
                    }
                }
                last = tokens[i];
                i -= 1;
                continue;
            }
            if (is(token, 'name') && op(tokens[i - 1], '.')) {
                last = token;
                i -= 2;
                continue;
            }
            break;
        }
        if (!is(tokens[i], 'name')) return null; // not a list of names and fields: not an assignment this check reads
        i -= 1;
        if (last) field = last;
        if (op(tokens[i], ',')) {
            i -= 1;
            continue;
        }
        return { first: tokens[i + 1], field };
    }
}

function inspect(tokens) {
    const problems = [];
    let depth = 0; // the table constructors the token is in: { name = value } is not an assignment

    for (let i = 0; i < tokens.length; i += 1) {
        const token = tokens[i];
        if (op(token, '{')) depth += 1;
        else if (op(token, '}')) depth = Math.max(0, depth - 1);
        else if (is(token, 'name', 'function')) problems.push([token, 'function', 'a function definition']);
        else if (is(token, 'name', 'break')) problems.push([token, 'break', 'break']);
        else if (is(token, 'name', 'tostring')) problems.push([token, 'tostring', 'tostring']);
        else if (op(token, '#')) problems.push([token, '#', 'the length operator #']);
        else if (op(token, '[')) {
            const end = indexEnd(tokens, i);
            const inner = tokens.slice(i + 1, end);
            const literal = inner.length === 1 && is(inner[0], 'number') && /^\d+$/.test(inner[0].value);
            if (!literal) problems.push([token, 'index', `a dynamic index: [${shown(inner) || '...'}]`]);
            i = end;
        } else if (op(token, '=') && depth === 0) {
            const side = leftSide(tokens, i);
            if (side?.field) {
                const what = shown(tokens.slice(tokens.indexOf(side.first), i + 1));
                problems.push([token, 'field', `an assignment to a field of a table: ${what} ...`]);
            }
        }
    }
    return problems;
}

let count = 0;
let total = 0;
for (const file of files) {
    const text = fs.readFileSync(file, 'utf8');
    const lines = text.split('\n').length - (text.endsWith('\n') ? 1 : 0);
    const problems = inspect(lex(text));
    const name = path.relative(root, file).split(path.sep).join('/');
    count += 1;
    total += problems.length;
    for (const [token, kind, what] of problems) {
        console.log(`FAIL ${name}:${where(token)}: ${kind} - ${what}`);
    }
    if (problems.length === 0) console.log(`ok   ${name}: ${lines} lines, nothing refused`);
}

console.log(`lua-subset: ${count} files, ${total} problems`);
process.exitCode = total ? 1 : 0;
