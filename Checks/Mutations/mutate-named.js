// Breaks one line on purpose: which rules a redundancy message names, and the marks of the training group that live
// in the same file — a harness that stays green on a broken build is no check. The caller backs the files up and
// restores them. A mutation is a literal found once in its file, or a regular expression (the tree is CRLF).
//   node mutate-named.js <worktree> <M1..M7> | --list
const fs = require('fs');
const path = require('path');

const [root, id] = process.argv.slice(2);
const priority = 'Source/AnimalSlaughterManager/Settings/KindSettings/KindPrioritySettings/';
const training = priority + 'Rules/Training/Validation/TrainingRuleGroup.cs';
const group = priority + 'Validation/Validators/ClosureValidator/RuleGroup.cs';

const mutations = {
  // The book of a block keeps its first taker alone: the bug of ASM-0068 (#171).
  M1: [training, 'takers.Add(index);', 'if (takers.Count == 0) takers.Add(index);'],
  // A block is covered by its first taker alone, whatever took it later.
  M2: [training, 'statuses.TryGetValue(status, out var takers) && takers.Any(i => HasActiveClaim(i, active));', 'statuses.TryGetValue(status, out var takers) && HasActiveClaim(takers[0], active);'],
  // Every claimer of the group is named, the needed and the spare alike.
  M3: [group, 'if (!covered(needed))', 'if (!covered(needed) || needed.Count >= 0)'],
  // No claimer is named.
  M4: [group, 'if (!covered(needed))', 'if (needed.Count < 0 && !covered(needed))'],
  // The named rules go by descending number. The fragment is the same in the line ASM-0019 (PR #158) makes of it.
  M5: [group, '.OrderBy(n => n)', '.OrderByDescending(n => n)'],
  // «Learned» and «not learned» of one skill close nothing.
  M6: [training, '_ => IsStatusCovered(status, active) || IsPairCovered(active),', '_ => IsStatusCovered(status, active),'],
  // A «not learned» closes no «not trained».
  M7: [training, '|| notHas.Values.Any(i => HasActiveClaim(i, active));', '|| false;']
};

if (root && id === '--list') {
  console.log(Object.keys(mutations).join(' '));
  process.exit(0);
}

if (!root || !mutations[id]) {
  console.error(`usage: node mutate-named.js <worktree> <${Object.keys(mutations)[0]}..${Object.keys(mutations).at(-1)}> | --list`);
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

fs.writeFileSync(full, text.replace(from, to));
console.log(`${id}: ${path.basename(file)}: ${found.trim().slice(0, 90).replace(/\r?\n\s*/g, ' ')} -> ${to.trim() ? to.trim().slice(0, 70).replace(/\r?\n\s*/g, ' ') : '(removed)'}`);
