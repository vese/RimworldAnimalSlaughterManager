// Breaks one line of the trait table's column layout (ASM.TraitTableColumnLayout) on purpose: a harness that stays
// green on a broken build is no check. The caller backs the file up and restores it.
//   node mutate-columns.js <worktree> <M1..M9> [--ids|--list]  breaks the line (--ids and --list only print the ids)
//   node mutate-columns.js <worktree> <M1..M9> --file  prints the worktree-relative file it breaks
// M1-M5 break the reset — the rule «Таблица выбора черт — сброс настроек колонок»: the order not put back, the hidden
// ones kept, the sort column kept, its direction kept, the order put back reversed. M6 is the sort that follows the
// column's place instead of the column («сортировка держится за колонку»), M7 a "Show all" that shows nothing,
// M8 and M9 the hide that never ends and the hide by a wrong key. A «from» ending in a newline takes the file's own
// line ending.
const fs = require('fs');
const path = require('path');

const [root, id, mode] = process.argv.slice(2);
const table = 'Source/AnimalSlaughterManager.Integrations.AnimalTraitsSystem/AnimalsTab/SlaughterManager/KindSlaughterSettings/TraitPickers/TraitTable/TraitTableColumnLayout.cs';

// Each mutation: the file and the one line to break (found once).
const mutations = {
    M1: [table, 'columns.AddRange(openedWith);', 'columns.AddRange(columns);'],
    M2: [table, '        hidden.Clear();\n', ''],
    M3: [table, '        SortColumn = openedWith[0];\n', ''],
    M4: [table, '\n        SortAscending = true;\n', ''],
    M5: [table, 'columns.AddRange(openedWith);', 'columns.AddRange(openedWith.Reverse());'],
    M6: [table, 'columns.Insert(target, column);', 'columns.Insert(target, column);\n        SortColumn = columns[index];'],
    M7: [table, 'public void ShowAll() => hidden.Clear();', 'public void ShowAll() { }'],
    M8: [table, 'if (!hidden.Remove(column.Key))', 'if (hidden.Remove(column.Key))'],
    M9: [table, 'hidden.Add(column.Key);', 'hidden.Add(column.Header);'],
};

if (root && (id === '--list' || id === '--ids')) {
  console.log(Object.keys(mutations).join(id === '--list' ? ' ' : '\n'));
  process.exit(0);
}

if (!root || !mutations[id]) {
  console.error(`usage: node mutate-columns.js <worktree> <M1..M9> [--file] | --ids | --list`);
  process.exit(2);
}

if (mode === '--file') {
  console.log(mutations[id][0]);
  process.exit(0);
}

const [file, from, to] = mutations[id];
const full = path.join(root, file);
const text = fs.readFileSync(full, 'utf8');
const eol = text.includes('\r\n') ? '\r\n' : '\n';
const needle = from.endsWith('\n') ? from.slice(0, -1) + eol : from;
const count = text.split(needle).length - 1;

if (count !== 1) {
  console.error(`${id}: the line to break is found ${count} times in ${file}, expected once`);
  process.exit(1);
}

fs.writeFileSync(full, text.replace(needle, () => to));
console.log(`${id}: ${path.basename(file)}: ${from.trim().slice(0, 90).replace(/\r?\n\s*/g, ' ')} -> ${to.trim() ? to.trim().slice(0, 70).replace(/\r?\n\s*/g, ' ') : '(removed)'}`);
