// Breaks one line of the training closure that knows the kind's skills on purpose (ASM-0070, «Умения вида»
// Specs/validation-rules.md) — the marks of the rules of a kind's list, the rule's condition over the learned
// skills, the kind on its way to the group, and the duplicate that carries the duplicate message alone: a harness
// that stays green on a broken build is no check. The caller backs the files up and restores them. A mutation is a
// literal found once in its file, or a regular expression (the tree is CRLF).
//   node mutate-kind-closure.js <worktree> <K1..K10 D1..D2> | --list
const fs = require('fs');
const path = require('path');

const [root, id] = process.argv.slice(2);
const priority = 'Source/AnimalSlaughterManager/Settings/KindSettings/KindPrioritySettings/';
const training = priority + 'Rules/Training/Validation/TrainingRuleGroup.cs';
const group = priority + 'Validation/Validators/ClosureValidator/RuleGroup.cs';
const context = priority + 'Validation/RuleValidationContext.cs';

const mutations = {
  // Nothing is redundant: a rule whose every animal is taken goes unmarked.
  K1: [training, 'if (mine.All(state => takerOf[state] >= 0))', 'if (false)'],
  // The message of a redundant rule names no rule.
  K2: [training, 'active => mine.All(state => above.Any(entry => active.Contains(entry.index) && IsMatchedBy(entry.rule, state, skills, full)))', 'active => true'],
  // A rule above covers an animal of the redundant one only by having taken it first: a rule above the first taker is not counted.
  K3: [training, 'active => mine.All(state => above.Any(entry => active.Contains(entry.index) && IsMatchedBy(entry.rule, state, skills, full)))', 'active => mine.All(state => active.Contains(takerOf[state]))'],
  // No rule is exhausting.
  K4: [training, 'if (takerOf.All(taker => taker >= 0))', 'if (false)'],
  // Every rule that takes an animal is exhausting.
  K5: [training, 'if (takerOf.All(taker => taker >= 0))', 'if (takerOf.Any(taker => taker >= 0))'],
  // A rule that takes no animal of the kind — «learned X» of a skill the kind is not given — is marked redundant.
  K6: [training, 'if (mine.Length == 0)', 'if (mine.Length < 0)'],
  // Every skill of the game is taken for one the kind is given.
  K7: [training, '.Where(trainable => TrainingApplicabilityHelper.IsApplicableToKind(trainable, kind))', '.Where(trainable => trainable.defaultTrainable)'],
  // «Fully trained» is anything trained.
  K8: [training, 'TrainingGeneralType.Full => state == full,', 'TrainingGeneralType.Full => state != 0,'],
  // «Trained partially» is anything short of the end, nothing learned included.
  K9: [training, 'TrainingGeneralType.Partial => state != 0 && state != full,', 'TrainingGeneralType.Partial => state != full,'],
  // «Not trained» is everything.
  K10: [training, 'TrainingGeneralType.None => state == 0,', 'TrainingGeneralType.None => true,'],
  // The kind never reaches the group: the kindless model answers for a kind's list.
  K11: [context, 'kindGroup.Kind = Kind;', 'kindGroup.Kind = null;'],
  // The duplicate message does not stand alone: a rule with a twin is marked redundant as well.
  D1: [group, 'if (HasTwin(index))', 'if (index < 0)'],
  // A rule is its own twin alone: a twin above or below is not seen.
  D2: [group, 'entry.Key != index && entry.Value.IsDuplicate(rulesByIndex[index])', 'entry.Key == index && entry.Value.IsDuplicate(rulesByIndex[index])']
};

if (root && id === '--list') {
  console.log(Object.keys(mutations).join(' '));
  process.exit(0);
}

if (!root || !mutations[id]) {
  console.error(`usage: node mutate-kind-closure.js <worktree> <${Object.keys(mutations)[0]}..${Object.keys(mutations).at(-1)}> | --list`);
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
