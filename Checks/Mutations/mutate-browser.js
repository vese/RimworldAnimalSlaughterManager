// Breaks one line of the shared preset browser on purpose — the rule «Чтение папок пресетов» of Specs/presets.md:
// a harness that stays green on a broken build is no check. The caller backs the file up and restores it. A mutation
// is a literal found once in its file, or a regular expression (it may then span lines; the tree is CRLF).
//   node mutate-browser.js <worktree> <M1..M11> | --list
const fs = require('fs');
const path = require('path');

const [root, id] = process.argv.slice(2);
const browser = 'Source/AnimalSlaughterManager/Presets/Windows/Base/Dialog_PresetBrowser.cs';
const frame = 'rows.AddRange(entries[scope].Where(CanApply));';
const read = 'entries[scope] = ListPresets(scope);';

const mutations = {
  // A frame reads the folders itself — the window as it was before the rule.
  M1: [browser, frame, 'rows.AddRange(ListPresets(scope).Where(CanApply));'],
  // The read step reads nothing.
  M2: [browser, read, 'entries[scope] = [];'],
  // The read step stops at the first scope.
  M3: [browser, /entries\[scope\] = ListPresets\(scope\);\r?\n/, 'entries[scope] = ListPresets(scope);\r\n        break;\r\n'],
  // A save does not read the folders again.
  M4: [browser, /        Save\(name\);\r?\n        ReloadEntries\(\);\r?\n/, '        Save(name);\r\n'],
  // An overwrite saves without reading the folders again.
  M5: [browser, 'SaveAndReload(e.name);', 'Save(e.name);'],
  // A delete does not read the folders again.
  M6: [browser, /        PresetRepository\.Delete\(entry\);\r?\n        ReloadEntries\(\);\r?\n/, '        PresetRepository.Delete(entry);\r\n'],
  // An apply does not read the folders again.
  M7: [browser, /var applied = Apply\(entry\);\r?\n\r?\n        ReloadEntries\(\);\r?\n/, 'var applied = Apply(entry);\r\n'],
  // The oldest preset leads.
  M8: [browser, 'rows = [.. rows.OrderByDescending(e => e.date).ThenBy(e => e.name)];', 'rows = [.. rows.OrderBy(e => e.date).ThenBy(e => e.name)];'],
  // The name filters nothing.
  M9: [browser, 'if (!f.NullOrEmpty())', 'if (f.Length < 0)'],
  // A scope switched off is listed all the same.
  M10: [browser, 'if (scopes.Count == 1 || !scopesState.TryGetValue(scope, out var shown) || shown)', 'if (scopes.Count == 1 || scopesState.TryGetValue(scope, out var shown) || shown)'],
  // A preset that does not apply to the target is listed.
  M11: [browser, frame, 'rows.AddRange(entries[scope]);']
};

if (root && id === '--list') {
  console.log(Object.keys(mutations).join(' '));
  process.exit(0);
}

if (!root || !mutations[id]) {
  console.error(`usage: node mutate-browser.js <worktree> <${Object.keys(mutations)[0]}..${Object.keys(mutations).at(-1)}> | --list`);
  process.exit(2);
}

const [file, from, to] = mutations[id];
const full = path.join(root, file);
const text = fs.readFileSync(full, 'utf8');
const found = from instanceof RegExp ? text.match(from)?.[0] : text.split(from).length - 1 === 1 ? from : null;

if (!found) {
  console.error(`${id}: ${from instanceof RegExp ? 'the pattern' : 'the line'} is not found exactly once in ${file}`);
  process.exit(1);
}

fs.writeFileSync(full, text.replace(from, () => to));
console.log(`${id}: ${path.basename(file)}: ${found.trim().slice(0, 90).replace(/\r?\n\s*/g, ' ')} -> ${to.trim().slice(0, 70).replace(/\r?\n\s*/g, ' ')}`);
