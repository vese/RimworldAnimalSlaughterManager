// Breaks one line of the tooltips of a rule row of the priorities tab — the static methods of
// KindSlaughterPrioritiesTab — on purpose: a harness that stays green on a broken build is no check. The caller backs
// the file up and restores it. A mutation is a literal found once in its file.
//   node mutate-rowtips.js <worktree> <M1..M8> | --list
const fs = require('fs');
const path = require('path');

const [root, id] = process.argv.slice(2);
const tab = 'Source/AnimalSlaughterManager/AnimalsTab/SlaughterManager/KindSlaughterSettings/Tabs/KindSlaughterPriorities/KindSlaughterPrioritiesTab.cs';
const rowJoin = 'problems is { Count: > 0 } ? string.Join("\\n", problems) : null';
const noticeOnly = 'return tip;';
const withNotice = 'return tip == null ? kindNotice : tip + "\\n\\n" + kindNotice;';
const beforeIcon = 'new Rect(row.x, row.y, icon.x - row.x, row.height)';
const afterIcon = 'new Rect(icon.xMax, row.y, row.xMax - icon.xMax, row.height)';

const mutations = {
  // The icon says the notice and forgets the problems.
  M1: [tab, withNotice, 'return kindNotice;'],
  // The icon without a notice says nothing.
  M2: [tab, noticeOnly, 'return null;'],
  // The notice comes before the problems.
  M3: [tab, withNotice, 'return tip == null ? kindNotice : kindNotice + "\\n\\n" + tip;'],
  // No blank line between the problems and the notice.
  M4: [tab, withNotice, 'return tip == null ? kindNotice : tip + "\\n" + kindNotice;'],
  // The problems on one line.
  M5: [tab, rowJoin, 'problems is { Count: > 0 } ? string.Join(" ", problems) : null'],
  // Without problems the row gets an empty tip.
  M6: [tab, rowJoin, 'problems is { Count: >= 0 } ? string.Join("\\n", problems) : null'],
  // The row's tip runs under the icon again: two messages there.
  M7: [tab, beforeIcon, 'new Rect(row.x, row.y, row.width, row.height)'],
  // The part after the icon begins at the icon.
  M8: [tab, afterIcon, 'new Rect(icon.x, row.y, row.xMax - icon.x, row.height)']
};

if (root && id === '--list') {
  console.log(Object.keys(mutations).join(' '));
  process.exit(0);
}

if (!root || !mutations[id]) {
  console.error(`usage: node mutate-rowtips.js <worktree> <${Object.keys(mutations)[0]}..${Object.keys(mutations).at(-1)}> | --list`);
  process.exit(2);
}

const [file, from, to] = mutations[id];
const full = path.join(root, file);
const text = fs.readFileSync(full, 'utf8');
const found = text.split(from).length - 1 === 1 ? from : null;

if (!found) {
  console.error(`${id}: the line is not found exactly once in ${file}`);
  process.exit(1);
}

fs.writeFileSync(full, text.replace(from, () => to));
console.log(`${id}: ${path.basename(file)}: ${found.slice(0, 90)} -> ${to.slice(0, 90)}`);
