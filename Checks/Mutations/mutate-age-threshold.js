// Breaks one line of the age threshold — the rule of the priority lists and the condition of the special lists (ASM-0145: «Строка правила по
// порогу возраста», «Пункт «Порог возраста» меню добавления» Specs/kind-settings.md, «Условие по порогу возраста» Specs/special-rules.md,
// «Дубликат по порогу возраста», «Избыточность по порогу возраста», «Исчерпание порога возраста» Specs/validation-rules.md, «Правило по
// порогу возраста в пресете» Specs/presets.md) — on purpose: the comparison with the threshold, the direction switch, the threshold of a
// file, the duplicate, the item of the menu, the closure of the age threshold group. A harness that stays green on a broken build is no
// check. The caller backs the files up and restores them. A mutation is a literal found once in its file.
//   node mutate-age-threshold.js <worktree> <M1..M12> | --list
const fs = require('fs');
const path = require('path');

const [root, id] = process.argv.slice(2);
const core = 'Source/AnimalSlaughterManager/';
const rules = core + 'Settings/KindSettings/KindPrioritySettings/Rules/AgeThreshold/';
const conditions = core + 'Settings/KindSettings/SpecialSettings/Conditions/AgeThreshold/';
const rule = rules + 'AgeThresholdPriorityRule.cs';
const group = rules + 'Validation/AgeThresholdRuleGroup.cs';
const ruleSource = rules + 'AgeThresholdRuleOptionsSource.cs';
const condition = conditions + 'AgeThresholdCondition.cs';
const conditionSource = conditions + 'AgeThresholdConditionOptionsSource.cs';

const comparison = 'return atLeast ? age >= limit : age < limit;';
const normalizer = 'public static int NormalizeThreshold(int years) => Math.Max(MinThresholdYears, Math.Min(MaxThresholdYears, years));';
const direction = 'protected override void ChangeVariantInternal() => atLeast = !atLeast;';

const mutations = {
  // The rule: the age exactly at the threshold is not «not less than» it; the direction switch sticks; a threshold of a file is
  // taken as it is; a duplicate ignores the direction; the menu's item adds «under».
  M1: [rule, comparison, 'return atLeast ? age > limit : age < limit;'],
  M2: [rule, direction, 'protected override void ChangeVariantInternal() => atLeast = true;'],
  M3: [rule, normalizer, 'public static int NormalizeThreshold(int years) => years;'],
  M4: [rule, 'other is AgeThresholdPriorityRule rule && atLeast == rule.atLeast && years == rule.years', 'other is AgeThresholdPriorityRule rule && years == rule.years'],
  M5: [ruleSource, '() => addRule(new AgeThresholdPriorityRule())', '() => addRule(new AgeThresholdPriorityRule { atLeast = false })'],
  // The condition: the same comparison, the threshold of a file and the switch; the menu's entry adds «under».
  M6: [condition, comparison, 'return atLeast ? age > limit : age < limit;'],
  M7: [condition, normalizer, 'public static int NormalizeThreshold(int years) => years;'],
  M8: [condition, direction, 'protected override void ChangeVariantInternal() => atLeast = true;'],
  M9: [conditionSource, '() => addCondition(new AgeThresholdCondition())', '() => addCondition(new AgeThresholdCondition { atLeast = false })'],
  // The closure of the group: «under A» and «not less than B» close the axis only when B is under A; the holder's half-line is asked
  // the other way round; nothing is marked exhausting.
  M10: [group, 'atLeast.Min(claim => claim.years) <= under.Max(claim => claim.years)', 'atLeast.Min(claim => claim.years) < under.Max(claim => claim.years)'],
  M11: [group, 'current.atLeast ? holderYears <= current.years : holderYears >= current.years', 'current.atLeast ? holderYears >= current.years : holderYears <= current.years'],
  M12: [group, 'MarkExhausts(addProblem, index, GetClosers());', 'if (index < 0) MarkExhausts(addProblem, index, GetClosers());']
};

if (root && id === '--list') {
  console.log(Object.keys(mutations).join(' '));
  process.exit(0);
}

if (!root || !mutations[id]) {
  console.error(`usage: node mutate-age-threshold.js <worktree> <${Object.keys(mutations)[0]}..${Object.keys(mutations).at(-1)}> | --list`);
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
