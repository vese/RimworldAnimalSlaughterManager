// Breaks one line on purpose: the sets a closure message tells of (Specs/validation-rules.md, «Множества в сообщении о
// закрытии») — the lines after the headline of a message about a redundant or an exhausting rule. A harness that stays
// green on a broken build is no check. The caller backs the files up and restores them. A mutation is a literal found
// once in its file, or a regular expression (the tree is CRLF).
//   node mutate-sets.js <worktree> <M1..M16> | --list
const fs = require('fs');
const path = require('path');

const [root, id] = process.argv.slice(2);
const core = 'Source/AnimalSlaughterManager/';
const ats = 'Source/AnimalSlaughterManager.Integrations.AnimalTraitsSystem/';
const priority = core + 'Settings/KindSettings/KindPrioritySettings/';
const group = priority + 'Validation/Validators/ClosureValidator/RuleGroup.cs';
const hediffSet = priority + 'Validation/Validators/ClosureValidator/HediffSetRuleGroup.cs';
const training = priority + 'Rules/Training/Validation/TrainingRuleGroup.cs';
const pregnancy = priority + 'Rules/Pregnancy/Validation/PregnancyRuleGroup.cs';
const bond = priority + 'Rules/Bond/Validation/BondRuleGroup.cs';
const traits = ats + 'Settings/KindSettings/KindPrioritySettings/Rules/Trait/Validation/AnimalTraitSet.cs';

// Each mutation: the file and the one line to break (found once). M1-M10 break the lines after the headline in the base
// group; M11-M16 the closers a concrete group hands to them (GetClosers, or GetAllClaimers where every claim is a
// rule that has closed a state). The names are those of the fix round after the review of 18.12.2026: the set name is
// built by RuleNamingHelper.GetSetName, the lines of the base group are GetSetsInfo and GetSetsLine, the argument is
// `closersByNow` — an anchor on the names before it (SetsInfo, Sets, claimers) is not found by anchors.js.
const mutations = {
  // No set is closed above.
  M1: [group, 'GetSetsLine(closersByNow.Where(i => i != index))', 'GetSetsLine([])'],
  // The rule itself is among the sets closed above.
  M2: [group, 'GetSetsLine(closersByNow.Where(i => i != index))', 'GetSetsLine(closersByNow)'],
  // A redundant rule is told to close its own set.
  M3: [group, 'headline + GetSetsInfo(index, closersByNow, closes: false)', 'headline + GetSetsInfo(index, closersByNow, closes: true)'],
  // The message about exhausting tells of no set.
  M4: [group, 'headline + GetSetsInfo(index, closersByNow, closes: true)', 'headline'],
  // A set is named the way a message names a rule: by caption and number — past its helper.
  M5: [group, 'RuleNamingHelper.GetSetName(rulesByIndex[i])', 'RuleNamingHelper.GetNameWithNumber(rulesByIndex[i], i)'],
  // The sets go by descending number.
  M6: [group, 'rules.Distinct().OrderBy(i => i)', 'rules.Distinct().OrderByDescending(i => i)'],
  // A rule that closed two blocks is listed twice.
  M7: [group, 'rules.Distinct().OrderBy(i => i)', 'rules.OrderBy(i => i)'],
  // The message about a redundant rule tells of no set.
  M8: [group, 'headline + GetSetsInfo(index, closersByNow, closes: false)', 'headline'],
  // The sets stand on the headline's own line.
  M9: [group, 'return "\\n" + above + "\\n" + own;', 'return " " + above + " " + own;'],
  // Nothing tells that a redundant rule closes no set.
  M10: [group, 'return "\\n" + above + "\\n" + own;', 'return "\\n" + above;'],
  // Training: a rule by a skill closed no set.
  M11: [training, 'has.Values.Concat(notHas.Values).Concat(statuses.Values.Select(takers => takers[0]))', 'statuses.Values.Select(takers => takers[0])'],
  // Hediffs: a message about a redundant rule leaves out the rules by any hediff of the kind.
  M12: [hediffSet, 'active => !IsAnimalLeft(active, byHediff, byPart)), GetAllClaimers())', 'active => !IsAnimalLeft(active, byHediff, byPart)), has.Values.Concat(notHas.Values))'],
  // Hediffs: a message about an exhausting rule leaves them out.
  M13: [hediffSet, 'MarkExhausts(addProblem, index, GetAllClaimers())', 'MarkExhausts(addProblem, index, has.Values.Concat(notHas.Values))'],
  // Pregnancy: only «pregnant» counts as a closed set.
  M14: [pregnancy, 'new[] { closedPregnant, closedNotPregnant }', 'new[] { closedPregnant }'],
  // Bond: only «not bonded» does.
  M15: [bond, 'new[] { closedBonded, closedNotBonded }', 'new[] { closedNotBonded }'],
  // Traits: a message about a general rule made redundant by the rules above leaves out the rules by one trait. The
  // line of a rule that repeats an axis is not taken: it runs for a rule with a twin only, and MarkRedundant tells of a
  // twin by the duplicate message alone — that line changes no message.
  M16: [traits, 'MarkRedundant(addProblem, index, GetNeededClaimers(GetAllClaimers(), active => !HasUncoveredState(null, null, InMatch, active)), GetAllClaimers())', 'MarkRedundant(addProblem, index, GetNeededClaimers(GetAllClaimers(), active => !HasUncoveredState(null, null, InMatch, active)), axes.Values)']
};

if (root && id === '--list') {
  console.log(Object.keys(mutations).join(' '));
  process.exit(0);
}

if (!root || !mutations[id]) {
  console.error(`usage: node mutate-sets.js <worktree> <${Object.keys(mutations)[0]}..${Object.keys(mutations).at(-1)}> | --list`);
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
