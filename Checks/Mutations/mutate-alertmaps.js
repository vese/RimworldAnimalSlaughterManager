// Breaks one line of the list behind the alert on rule problems on purpose (MapKindProblemsHelper; KindPrioritySettings.CountProblems):
// a harness that stays green on a broken build is no check. The caller backs the files up and restores them. A mutation is a literal
// found once in its file, or a regular expression (it may then span lines; the tree is CRLF).
//   node mutate-alertmaps.js <worktree> <M1..M11> | --list
const fs = require('fs');
const path = require('path');

const [root, id] = process.argv.slice(2);
const alerts = 'Source/AnimalSlaughterManager/Alerts/Settings/KindSettings/KindPrioritySettings';
const helper = `${alerts}/MapKindProblemsHelper.cs`;
const prioritySettings = 'Source/AnimalSlaughterManager/Settings/KindSettings/KindPrioritySettings/KindPrioritySettings.cs';

const mutations = {
  // The current map is not put first: the list is the game's order whatever map the player is on.
  M1: [helper, /        if \(currentMap != null\)\r?\n        \{\r?\n            AppendOfMap\(currentMap, buffer\);\r?\n        \}\r?\n/, ''],
  // The other maps are not asked: the list is the current map's alone — the alert as it was before the maps.
  M2: [helper, 'for (var i = 0; i < maps.Count; i++)', 'for (var i = 0; i < 0; i++)'],
  // The current map is asked twice: once first, once more in the game's order.
  M3: [helper, 'if (maps[i] != currentMap)', 'if (maps[i] == currentMap)'],
  // A kind without problems is a line of the list too.
  M4: [helper, 'if (count > 0)', 'if (count >= 0)'],
  // The buffer is not cleared: the lines of the previous ask stay in the list.
  M5: [helper, /        buffer\.Clear\(\);\r?\n/, ''],
  // The text names the current map too when the problems are its alone.
  M6: [helper, 'if (currentMap == null || problems.Count == 0)', 'if (true)'],
  // The text never names the current map, whatever other maps have problems.
  M7: [helper, 'if (problems[i].Map != currentMap)', 'if (false)'],
  // The other maps go backwards.
  M8: [helper, 'for (var i = 0; i < maps.Count; i++)', 'for (var i = maps.Count - 1; i >= 0; i--)'],
  // The world view is taken for a map: the alert is asked in it — its current map stays behind the planet, and a click
  // there would switch the map under the world.
  M9: [helper, 'currentMap != null && !worldSelected', 'currentMap != null'],
  // No current map is taken for a map: the alert is asked with no maps left in the game.
  M10: [helper, 'currentMap != null && !worldSelected', '!worldSelected'],
  // CountProblems sums through a lambda again: every ask of the list allocates (the closure, the delegate, the enumerator).
  M11: [prioritySettings, /        var buckets = GetBuckets\(kind\);\r?\n        var count = 0;\r?\n\r?\n        for \(var i = 0; i < buckets\.Count; i\+\+\)\r?\n        \{\r?\n            count \+= ruleSets\[buckets\[i\]\]\.ProblemCount;\r?\n        \}\r?\n\r?\n        return count;/, '        return GetBuckets(kind).Sum(bucket => ruleSets[bucket].ProblemCount);'],
};

if (root && id === '--list') {
  console.log(Object.keys(mutations).join(' '));
  process.exit(0);
}

if (!root || !mutations[id]) {
  console.error(`usage: node mutate-alertmaps.js <worktree> <${Object.keys(mutations)[0]}..${Object.keys(mutations).at(-1)}> | --list`);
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
