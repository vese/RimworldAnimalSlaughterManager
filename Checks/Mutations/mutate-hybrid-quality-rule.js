// Breaks one line of the hybrid quality rule of Vanilla Genetics Expanded on purpose (ASM-0149: «Строка правила по качеству гибрида»,
// «Строка правила — вид без качества гибрида», «Пункт «Качество гибрида» меню добавления» Specs/kind-settings.md, «Избыточность по
// уровню», «Исчерпание качества гибрида» Specs/validation-rules.md, «Правило по качеству гибрида в пресете» Specs/presets.md): the
// comparison with the level, the direction switch, the label, the level of a file or a save, the kind the rule works for and its
// notice, the closure of the group, the reader of the mod's comp and the add-rule menu. A harness that stays green on a broken
// build is no check. The caller backs the files up and restores them. A mutation is a literal found once in its file.
//   node mutate-hybrid-quality-rule.js <worktree> <H1..H11> | --list
const fs = require('fs');
const path = require('path');

const [root, id] = process.argv.slice(2);
const core = 'Source/AnimalSlaughterManager/';
const rules = core + 'Settings/KindSettings/KindPrioritySettings/Rules/HybridQuality/';
const helper = core + 'System/HybridQualityHelper.cs';
const rule = rules + 'HybridQualityPriorityRule.cs';
const group = rules + 'Validation/HybridQualityRuleGroup.cs';
const menu = rules + 'HybridQualityRuleOptionsSource.cs';

const comparison = '(above ? value >= quality : value < quality)';

const mutations = {
  // The comparison with the level: the grade at it is not taken by «not below», and taken by «below»; the directions are swapped.
  H1: [rule, comparison, '(above ? value > quality : value <= quality)'],
  H2: [rule, comparison, '(above ? value < quality : value >= quality)'],
  // The direction switch sticks.
  H3: [rule, 'protected override void ChangeVariantInternal() => above = !above;', 'protected override void ChangeVariantInternal() => above = true;'],
  // The label names the other direction.
  H4: [rule, '(above ? ASMKeys.CondHybridQualityAbove : ASMKeys.CondHybridQualityBelow)', '(above ? ASMKeys.CondHybridQualityBelow : ASMKeys.CondHybridQualityAbove)'],
  // A level outside the list stays as it is.
  H5: [rule, 'Levels.Contains(level) ? level : LowestLevel', 'level'],
  // The rule works for every kind: offered to the animals of the game, brought to them by a preset.
  H6: [rule, 'animalDef == null || HybridQualityHelper.IsHybridQualityKind(animalDef)', 'true'],
  // No notice for a kind without the quality.
  H7: [rule, 'animalDef != null && !HybridQualityHelper.IsHybridQualityKind(animalDef) ? ASMKeys.HybridQualityImpossibleTip.Translate().Resolve() : null', 'null'],
  // The exhaustion of the axis is strict: the grade both rules meet is lost between them.
  H8: [group, 'byIndex[low].quality >= byIndex[high].quality', 'byIndex[low].quality > byIndex[high].quality'],
  // The reader tells the mod's comp by its short name: a class of another namespace with the same name passes.
  H9: [helper, 'comp?.compClass?.FullName == CompTypeName', 'comp?.compClass?.Name == "CompHybrid"'],
  // The menu offers the rule to every kind.
  H10: [menu, 'offered.IsSuitableFor(bucket) && offered.WorksForKind(animalDef)', 'true'],
  // The list of levels loses the normal quality: a new rule names a level the row does not offer.
  H11: [rule, '        QualityCategory.Normal,\n', ''],
};

if (root && id === '--list') {
  console.log(Object.keys(mutations).join(' '));
  process.exit(0);
}

if (!root || !mutations[id]) {
  console.error(`usage: node mutate-hybrid-quality-rule.js <worktree> <${Object.keys(mutations)[0]}..${Object.keys(mutations).at(-1)}> | --list`);
  process.exit(2);
}

const [file, from, to] = mutations[id];
const full = path.join(root, file);
const text = fs.readFileSync(full, 'utf8').replace(/\r\n/g, '\n');
const found = from instanceof RegExp ? text.match(from)?.[0] : text.split(from).length - 1 === 1 ? from : null;

if (!found) {
  console.error(`${id}: ${from instanceof RegExp ? 'the pattern' : 'the line'} is not found exactly once in ${file}`);
  process.exit(1);
}

fs.writeFileSync(full, text.replace(from, to).replace(/\n/g, '\r\n'));
console.log(`${id}: ${path.basename(file)}: ${found.trim().slice(0, 90).replace(/\r?\n\s*/g, ' ')} -> ${to.trim() ? to.trim().slice(0, 70).replace(/\r?\n\s*/g, ' ') : '(removed)'}`);
