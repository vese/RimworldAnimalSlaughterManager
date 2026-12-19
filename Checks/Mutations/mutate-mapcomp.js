// Breaks one line of the map component on purpose: a harness that stays green on a broken build is no check.
// The caller backs the files up and restores them. A mutation is a literal found once in its file, or a regular
// expression (it may then span lines; the tree is CRLF).
//   node mutate-mapcomp.js <worktree> <M1..M7> | --list
const fs = require('fs');
const path = require('path');

const [root, id] = process.argv.slice(2);
const comp = 'Source/AnimalSlaughterManager/Slaughter/ASM_MapComp.cs';

const mutations = {
  // The handler is not subscribed: no change of the settings marks any map.
  M1: [comp, 'SettingsChangeTracker.Changed += MarkMapsDirty;', ''],
  // The handler asks the game for its maps and marks nothing.
  M2: [comp, 'map.GetComponent<ASM_MapComp>()?.MarkDirty();', ''],
  // The mark is dropped instead of set.
  M3: [comp, 'public void MarkDirty() => dirty = true;', 'public void MarkDirty() => dirty = false;'],
  // Only the first map of the game is marked.
  M4: [comp, 'Current.Game?.Maps ?? []', 'Current.Game?.Maps.GetRange(0, Current.Game.Maps.Count > 0 ? 1 : 0) ?? []'],
  // The game is not asked whether it is there: the main menu gets a failure instead of nothing.
  M5: [comp, 'Current.Game?.Maps ?? []', 'Current.Game.Maps'],
  // A component subscribes itself again — the leak as it was: the maps of the games that were left are held and marked.
  M6: [comp, /public ASM_MapComp\(Map map\) : base\(map\)\r?\n    \{\r?\n    \}/, 'public ASM_MapComp(Map map) : base(map)\r\n    {\r\n        SettingsChangeTracker.Changed += MarkDirty;\r\n    }'],
  // A component subscribes itself when its map is initialized and unsubscribes when the map is removed — the games
  // that were left are still held and marked: the game gives their maps neither step.
  M7: [comp, /        base\.FinalizeInit\(\);\r?\n/, '        base.FinalizeInit();\r\n        SettingsChangeTracker.Changed -= MarkDirty;\r\n        SettingsChangeTracker.Changed += MarkDirty;\r\n'],
};

if (root && id === '--list') {
  console.log(Object.keys(mutations).join(' '));
  process.exit(0);
}

if (!root || !mutations[id]) {
  console.error(`usage: node mutate-mapcomp.js <worktree> <${Object.keys(mutations)[0]}..${Object.keys(mutations).at(-1)}> | --list`);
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
console.log(`${id}: ${path.basename(file)}: ${found.trim().slice(0, 90).replace(/\r?\n\s*/g, ' ')} -> ${to.trim() ? to.trim().slice(0, 70).replace(/\r?\n\s*/g, ' ') : '(removed)'}`);
