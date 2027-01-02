// Static checks of the repository: no build, no game.
//   node Checks/Tools/static.js [<repoRoot>]
//   keys        — the constants of the key classes and the <ASM.…> keys of a language file name the same keys
//   usages      — every XxxKeys.Y of the sources names a constant of its class, and every constant is used
//   languages   — English and Russian hold the same keys with the same format placeholders
//   file names  — a condition of the special lists is <kind>Condition and a priority rule is <kind> in the preset file:
//                 the XmlRoot of the preset model and the XmlType of the version-2 file model name the condition's class,
//                 or the kind of the priority rule (its class name without PriorityRule); comments are cut, a
//                 declaration starts at the start of its line
//   log lines   — every line the mod writes to the game's log goes through LogHelper: no direct Log.* call
//                 outside it, no [ASM] or ASM: written elsewhere, and a line without a map only
//                 in the files the rule "Карта в строке лога" lists (Specs/slaughter-list.md)
//   eol         — text files of the working tree end with CRLF and have no lone LF or CR; shell scripts have no CR
// The last line is "static: N checks, M failures"; the exit code is 1 when a check fails.
const fs = require('fs');
const path = require('path');
const { execSync } = require('child_process');

const root = path.resolve(process.argv[2] ?? '.');
const languages = ['English', 'Russian'];
let checks = 0;
let failures = 0;

function check(name, ok, fact) {
    checks += 1;
    if (!ok) failures += 1;
    console.log(`${ok ? 'ok  ' : 'FAIL'} ${name}: ${fact}`);
}

function walk(dir, out = []) {
    for (const entry of fs.readdirSync(dir, { withFileTypes: true })) {
        const full = path.join(dir, entry.name);
        if (entry.isDirectory()) {
            if (!['bin', 'obj', '.git'].includes(entry.name)) walk(full, out);
        } else {
            out.push(full);
        }
    }
    return out;
}

// --- keys: the constants and the language files
const keysDir = path.join(root, 'Source', 'AnimalSlaughterManager', 'Translations');
const constants = new Map();
const classes = new Set();
const duplicated = [];

for (const file of fs.readdirSync(keysDir).filter((name) => name.endsWith('Keys.cs'))) {
    const text = fs.readFileSync(path.join(keysDir, file), 'utf8');
    const owner = file.replace(/\.cs$/, '');
    classes.add(owner);

    for (const m of text.matchAll(/public const string (\w+) = "(ASM\.[\w.]+)";/g)) {
        if (constants.has(m[1])) duplicated.push(m[1]);
        constants.set(m[1], { value: m[2], owner });
    }
}

check('key constants are unique', duplicated.length === 0,
    duplicated.length ? `duplicated [${duplicated.join(', ')}]` : `${constants.size} constants in ${[...classes].join(', ')}`);

for (const language of languages) {
    const dir = path.join(root, 'Languages', language, 'Keyed');
    const xml = new Set();

    for (const file of fs.readdirSync(dir).filter((name) => name.endsWith('.xml'))) {
        for (const m of fs.readFileSync(path.join(dir, file), 'utf8').matchAll(/<(ASM\.[\w.]+)\s*\/?>/g)) xml.add(m[1]);
    }

    const own = new Set([...constants.values()].map((constant) => constant.value));
    const missingInFile = [...own].filter((key) => !xml.has(key));
    const missingInConstants = [...xml].filter((key) => !own.has(key));
    check(`keys ${language}`, missingInFile.length === 0 && missingInConstants.length === 0,
        missingInFile.length || missingInConstants.length
            ? `missing in the file [${missingInFile}], missing in the constants [${missingInConstants}]`
            : `${xml.size} keys`);
}

// --- usages of the constants outside the key classes
const used = new Map([...constants].map(([name]) => [name, 0]));
const problems = [];

for (const file of walk(path.join(root, 'Source'))) {
    if (!file.endsWith('.cs') || path.resolve(file).startsWith(path.resolve(keysDir) + path.sep)) continue;
    const where = path.relative(root, file);

    for (const m of fs.readFileSync(file, 'utf8').matchAll(/\b([A-Z][A-Za-z]*Keys)\.(\w+)/g)) {
        const [, owner, name] = m;

        if (!classes.has(owner)) problems.push(`unknown key class ${owner} (${where})`);
        else if (!constants.has(name)) problems.push(`unknown constant ${owner}.${name} (${where})`);
        else if (constants.get(name).owner !== owner) problems.push(`${owner}.${name} lives in ${constants.get(name).owner} (${where})`);
        else used.set(name, used.get(name) + 1);
    }
}

check('key usages', problems.length === 0, problems.length ? `${problems.length} problems, first: ${problems[0]}` : 'every XxxKeys.Y names a constant of its class');
const unused = [...used].filter(([, count]) => count === 0).map(([name]) => name);
check('key constants are used', unused.length === 0, unused.length ? `unused [${unused.join(', ')}]` : 'none unused');

// --- languages: the same keys, the same placeholders
function keyed(language) {
    const dir = path.join(root, 'Languages', language, 'Keyed');
    const map = new Map();
    const duplicates = [];

    for (const file of fs.readdirSync(dir).filter((name) => name.endsWith('.xml'))) {
        // <ASM.Key>text</ASM.Key>, or an empty <ASM.Key/>
        for (const m of fs.readFileSync(path.join(dir, file), 'utf8').matchAll(/<((?:ASM|AnimalSlaughterManager)[\w.]*)>([\s\S]*?)<\/\1>|<((?:ASM|AnimalSlaughterManager)[\w.]*)\s*\/>/g)) {
            const key = m[1] ?? m[3];
            if (map.has(key)) duplicates.push(key);
            map.set(key, m[2] ?? '');
        }
    }
    return { map, duplicates };
}

const placeholders = (text) => (text.match(/\{\d+(?::[^}]*)?\}/g) ?? []).sort().join(',');
const [english, russian] = languages.map(keyed);
const onlyEnglish = [...english.map.keys()].filter((key) => !russian.map.has(key));
const onlyRussian = [...russian.map.keys()].filter((key) => !english.map.has(key));
check('languages hold the same keys', english.duplicates.length === 0 && russian.duplicates.length === 0 && onlyEnglish.length === 0 && onlyRussian.length === 0,
    onlyEnglish.length || onlyRussian.length || english.duplicates.length || russian.duplicates.length
        ? `only in English [${onlyEnglish}], only in Russian [${onlyRussian}], duplicated [${[...english.duplicates, ...russian.duplicates]}]`
        : `${english.map.size} keys`);
const mismatched = [...english.map].filter(([key, text]) => russian.map.has(key) && placeholders(text) !== placeholders(russian.map.get(key))).map(([key]) => key);
check('languages hold the same placeholders', mismatched.length === 0, mismatched.length ? `mismatched [${mismatched.join(', ')}]` : 'none mismatched');

// --- file names of the preset models: the type names of the preset file are format constants — they cannot change
// after a release. A condition of the special lists (a SpecialListCondition heir) is <kind>Condition, the name of its
// class: the XmlRoot of its preset model (…/Conditions/<kind>/Presets/) and the XmlType of its version-2 file model
// (Presets/Models/V2/) name it. A priority rule (a BasePriorityRule heir <kind>PriorityRule) is <kind>. Every model
// of the family carries the file name of somebody's. Both projects are read as one, the mod and the ATS integration:
// the file and its serializer (one list of the file models of every project) tell a model by its XML name only, so
// one name held by classes of two projects is a conflict of the format, not two independent families.
// The declarations are read from the text without its comments, and a declaration starts at the start of its line:
// `class <word>` in a doc comment above a class used to become a class of its own and to take the real declaration
// along — the class fell out of the check silently, and a wrong name of its model passed. A byte order mark before
// the declaration is passed too (a file with a BOM and a declaration in its first line — until 30.12.2026, ASM-0093,
// that declaration was lost the same silent way); a declaration not at the start of its line the rule does not see.

// The text without its comments: // … to the end of the line and /* … */. A comment keeps its length — every character
// but a line end becomes a space — so a declaration stays at its line. A comment mark inside a string or a character
// literal is text: "…", @"…", '…' and a raw string of three or more quotes are taken whole, so `//` inside them is not
// a comment. The text of a string stays as it is — the attributes are read from it.
function withoutComments(text) {
    return text.replace(/("{3,})[\s\S]*?\1|@"(?:[^"]|"")*"|"(?:[^"\\\r\n]|\\.)*"|'(?:[^'\\\r\n]|\\.)*'|\/\/[^\r\n]*|\/\*[\s\S]*?\*\//g,
        (found) => found.startsWith('/') ? found.replace(/[^\r\n]/g, ' ') : found);
}

const types = [];

for (const file of walk(path.join(root, 'Source'))) {
    if (!file.endsWith('.cs')) continue;
    const where = path.relative(root, file).split(path.sep).join('/');

    // the attributes stand right before the modifiers; the base list ends at a where or at the body
    for (const m of withoutComments(fs.readFileSync(file, 'utf8')).matchAll(/^[\t \uFEFF]*((?:\[(?:[^\[\]{}]|\[[^\[\]{}]*\])*\]\s*)*)((?:(?:public|internal|private|protected|abstract|sealed|partial|static|new)\s+)*)class\s+(\w+)[^{]*?(?::\s*([^{]+?))?\s*(?:where\b|\{)/gm)) {
        const [, attributes, modifiers, name, bases] = m;
        types.push({
            name,
            abstract: /\babstract\b/.test(modifiers),
            bases: (bases ?? '').split(',').map((base) => base.trim().replace(/<.*/, '')),
            xmlRoot: /\bXmlRoot\(\s*"([^"]+)"\s*\)/.exec(attributes)?.[1],
            xmlType: /\bXmlType\(\s*"([^"]+)"\s*\)/.exec(attributes)?.[1],
            where,
        });
    }
}

const byName = new Map();
for (const type of types) byName.set(type.name, [...(byName.get(type.name) ?? []), type]);

// Whether the chain of the bases of a class leads to the root of its family, through intermediate classes. A base
// is looked up by its name among all the declarations; a name declared twice (both projects as one) is an heir when
// any of its declarations is.
function leadsTo(type, base, visited = new Set()) {
    return type.bases.some((name) => {
        if (name === base) return true;
        if (visited.has(name) || !byName.has(name)) return false;
        visited.add(name);
        return byName.get(name).some((declared) => leadsTo(declared, base, visited));
    });
}

// The heirs of a family root: the non-abstract classes whose bases lead to it. An intermediate abstract class has no
// model of its own — it is not an heir, but its heirs are checked like the root's own.
const heirs = (base) => types.filter((type) => !type.abstract && leadsTo(type, base));
const firstProblems = (problems) => (problems.length
    ? `${problems.length} problems: ${problems.slice(0, 3).join('; ')}${problems.length > 3 ? '; …' : ''}` : null);

// The problems of one family: every owner names a file name, one preset model (XmlRoot) and one file model (XmlType)
// carry it, and every model's name is an owner's. fileNameOf gives null for an owner whose class name breaks the
// family's pattern. A problem names the files of the classes it is about — which project each is from.
function nameProblems(owner, pattern, owners, models, files, fileNameOf) {
    const problems = [];
    const wanted = new Map();

    for (const type of owners) {
        const name = fileNameOf(type);
        const first = wanted.get(name);
        if (name === null) problems.push(`${type.name} (${type.where}) is not ${pattern}`);
        else if (first) problems.push(`${name} is the name of two ${owner}s: ${first.name} (${first.where}) and ${type.name} (${type.where})`);
        else wanted.set(name, type);
    }

    const carried = (kind, attribute, what) => {
        const seen = new Map();

        for (const model of kind) {
            const name = model[attribute];
            const first = seen.get(name);
            if (name === undefined) problems.push(`${model.name} (${model.where}) has no ${what}`);
            else if (!wanted.has(name)) problems.push(`${what} ${name} of ${model.name} (${model.where}) names no ${owner}`);
            else if (first) problems.push(`${what} ${name} is declared twice: ${first.name} (${first.where}) and ${model.name} (${model.where})`);
            else seen.set(name, model);
        }

        for (const [name, type] of wanted) {
            if (!seen.has(name)) problems.push(`${type.name} (${type.where}) has no model with ${what} ${name}`);
        }
    };

    carried(models, 'xmlRoot', 'XmlRoot');
    carried(files, 'xmlType', 'XmlType');
    return problems;
}

const conditions = heirs('SpecialListCondition');
const conditionNames = nameProblems('condition', '<kind>Condition', conditions,
    heirs('SpecialListConditionPreset'), heirs('V2ConditionPreset'),
    (condition) => condition.name.endsWith('Condition') ? condition.name : null);
check('condition file names', conditionNames.length === 0, firstProblems(conditionNames)
    ?? `${conditions.length} conditions, each <kind>Condition in the XmlRoot of its preset model and the XmlType of its file model`);

const rules = heirs('BasePriorityRule');
const ruleNames = nameProblems('priority rule', '<kind>PriorityRule', rules,
    heirs('BasePriorityRulePreset'), heirs('V2RulePreset'),
    (rule) => rule.name.endsWith('PriorityRule') ? rule.name.slice(0, -'PriorityRule'.length) : null);
check('priority rule file names', ruleNames.length === 0, firstProblems(ruleNames)
    ?? `${rules.length} priority rules, each <kind> in the XmlRoot of its preset model and the XmlType of its file model`);

// --- log lines: every line the mod writes to the game's log goes through LogHelper (Specs/slaughter-list.md, "Карта в
// строке лога") — the tag is written there alone, and a line is written without a map only where the rule lists it. Both
// projects are read as one, the mod and the integrations; comments are cut, a line of a comment is not a call.
const helperWhere = 'Source/AnimalSlaughterManager/System/LogHelper.cs';
const outsideHelper = walk(path.join(root, 'Source')).filter((file) => file.endsWith('.cs'))
    .map((file) => ({ where: path.relative(root, file).split(path.sep).join('/'), text: withoutComments(fs.readFileSync(file, 'utf8')) }))
    .filter((file) => file.where !== helperWhere);
const directCalls = outsideHelper.filter((file) => /\bLog\.\w+\(/.test(file.text)).map((file) => file.where);
check('log lines go through LogHelper', directCalls.length === 0,
    directCalls.length ? `a direct Log.* in [${directCalls}]` : `${outsideHelper.length} files of Source, none writing to the log outside LogHelper.cs`);
const ownTags = outsideHelper.filter((file) => /\[ASM\]|\bASM:/.test(file.text)).map((file) => file.where);
check("the tag is the helper's alone", ownTags.length === 0,
    ownTags.length ? `the tag written in [${ownTags}]` : 'no [ASM] or ASM: outside LogHelper.cs');
// The files the rule names as writing without a map: preset files, the rule and the condition by one hediff, the
// integrations, the debug action (the whole map at once, and without the game), the debug actions of the alert
// (the maps of the ring, the map named in the text of the state), the debug actions of the genetic
// trait check (the protocol of a run scenario: whole lines compared, the map not named), the debug action of the
// disease paths of another mod (the probe of a run scenario with the mod).
const withoutMap = [
    'Presets/PresetSerializer.cs', 'Presets/PresetRepository.cs', 'Presets/Converters/V2/V2RuleConversion.cs',
    'Legacy/Presets/LegacyPresets.cs', 'Legacy/Presets/LegacyRulePresets.cs',
    'Settings/KindSettings/KindPrioritySettings/Rules/Hediff/HediffPriorityRule.cs',
    'Settings/KindSettings/SpecialSettings/Conditions/Hediff/HediffCondition.cs',
    'Settings/IndividualProtection/IndividualProtectionDebugActions.cs',
    'Alerts/Settings/KindSettings/KindPrioritySettings/PriorityRuleProblemsDebugActions.cs',
].map((file) => 'Source/AnimalSlaughterManager/' + file).concat([
    'Source/AnimalSlaughterManager/System/HediffApplicabilityDebugActions.cs',
    'Source/AnimalSlaughterManager.Integrations.AnimalGenetics/AgApi/AgApi.cs',
    'Source/AnimalSlaughterManager.Integrations.AnimalGenetics/Slaughter/GeneticTraitSlaughterCheckActions.cs',
    'Source/AnimalSlaughterManager.Integrations.AnimalTraitsSystem/AtsApi/AtsApi.cs',
]).sort();
const writtenWithoutMap = outsideHelper.filter((file) => /LogHelper\.(Message|Warning|Error|ErrorOnce)\(\s*null\s*,/.test(file.text)).map((file) => file.where).sort();
const notListed = writtenWithoutMap.filter((where) => !withoutMap.includes(where));
const notWritten = withoutMap.filter((where) => !writtenWithoutMap.includes(where));
check('lines without a map are where the spec lists them', notListed.length === 0 && notWritten.length === 0,
    notListed.length || notWritten.length ? `not listed [${notListed}], listed but writing none [${notWritten}]` : `${withoutMap.length} files, those of the rule "Карта в строке лога"`);

// --- line endings: tracked files and new files of the folders the repository already holds
// -z: a name with a non-ASCII character or a quote comes as it is, not quoted
const listed = (args) => execSync(`git ls-files -z ${args}`, { cwd: root, maxBuffer: 64 * 1024 * 1024 }).toString().split('\0').filter(Boolean);
const tracked = listed('');
const fresh = listed('--others --exclude-standard');
const topFolders = new Set(tracked.map((file) => file.split('/')[0]));
const textFile = /\.(cs|csproj|md|xml|js|mjs|lua|csv|sln|bat|ps1|sh|svg|txt)$/i;
const namedFile = /(^|\/)(\.editorconfig|\.gitignore|\.gitattributes|\.env\.example)$/;
const files = [...new Set([...tracked, ...fresh.filter((file) => topFolders.has(file.split('/')[0]))])]
    .filter((file) => textFile.test(file) || namedFile.test(file))
    .map((file) => path.join(root, file))
    .filter((file) => fs.existsSync(file));

const loneLf = [];
const loneCr = [];
const crInShell = [];

for (const file of files) {
    const text = fs.readFileSync(file, 'utf8');
    const where = path.relative(root, file);

    if (/\r(?!\n)/.test(text)) loneCr.push(where);
    if (file.endsWith('.sh')) {
        if (text.includes('\r')) crInShell.push(where);
    } else if (/(?<!\r)\n/.test(text)) {
        loneLf.push(where);
    }
}

check('text files are CRLF', loneLf.length === 0 && loneCr.length === 0,
    loneLf.length || loneCr.length ? `lone LF [${loneLf}], lone CR [${loneCr}]` : `${files.length - crInShell.length} files`);
check('shell scripts are LF', crInShell.length === 0, crInShell.length ? `CR in [${crInShell}]` : 'no CR');

console.log(`static: ${checks} checks, ${failures} failures`);
process.exitCode = failures ? 1 : 0;
