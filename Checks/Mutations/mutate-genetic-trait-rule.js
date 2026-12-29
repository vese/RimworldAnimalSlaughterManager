// Breaks one line of the genetic trait rule of Animal Genetics on purpose (ASM-0096: «Строка правила по генетической черте», «Генетическая черта без данных»,
// «Пункт «Генетическая черта...» меню добавления» Specs/kind-settings.md, «Избыточность по порогу», «Исчерпание генетической черты»,
// «Правила разных генетических черт» Specs/validation-rules.md, «Правило по генетической черте в пресете» Specs/presets.md; ASM-0109: the field
// of the threshold of the rule and «Поле правила в строке» Specs/integrations.md — the shared whole-number field of the mod; ASM-0110: the
// arrows and the keys of the field — the step, its bounds and the width of the field with the arrows): the comparison
// with the threshold, the field of the threshold, the direction switch, the duplicate, the kind the rule works for,
// the notice of a genetic trait without data, the label, the threshold of a file, the closure of the genetic trait group, the menu of
// the genetic traits and the question whether the mod counts a genetic trait. A harness that stays green on a broken build is no
// check. The caller backs the files up and restores them. A mutation is a literal found once in its file.
//   node mutate-genetic-trait-rule.js <worktree> <G1..G20 V1..V5 O1..O3 A1 A2> | --list
const fs = require('fs');
const path = require('path');

const [root, id] = process.argv.slice(2);
const integration = 'Source/AnimalSlaughterManager.Integrations.AnimalGenetics/';
const rules = integration + 'Settings/KindSettings/KindPrioritySettings/Rules/GeneticTrait/';
const rule = rules + 'GeneticTraitPriorityRule.cs';
const group = rules + 'Validation/GeneticTraitRuleGroup.cs';
const menu = rules + 'GeneticTraitRuleOptionsSource.cs';
const api = integration + 'AgApi/AgApi.cs';

const comparison = 'return above ? value > threshold : value < threshold;';
const field = 'Source/AnimalSlaughterManager/Ui/NumericFieldHelper.cs';
const tracked = 'if (AgApi.IsGeneticTraitTracked(geneticTrait))';
const fullGeneticTrait = 'byIndex[below].threshold > byIndex[above].threshold';

const mutations = {
  // The comparison with the threshold: the value at it is taken (not strict); the directions are swapped.
  G1: [rule, comparison, 'return above ? value >= threshold : value <= threshold;'],
  G2: [rule, comparison, 'return above ? value < threshold : value > threshold;'],
  // The field of the threshold: no upper bound; the current value is taken for a change; percent is not a share.
  G3: [field, 'Math.Min(max, number)', 'number'],
  G4: [rule, 'percent == GetThresholdPercent()', 'false'],
  G5: [rule, 'threshold = percent / 100f;', 'threshold = percent;'],
  // The shared whole-number field of the mod (ASM-0109): an emptied field gives the top bound, a sign, a letter and a
  // space pass, a common number gives the top bound and the bottom bound is gone.
  G14: [field, 'value = min;', 'value = max;'],
  G15: [field, 'DigitsOnlyTextHelper.GetDigitsOnly(text) != text', 'false'],
  G16: [field, '!int.TryParse(digits, NumberStyles.None', 'int.TryParse(digits, NumberStyles.None'],
  G17: [field, 'Math.Max(min, Math.Min(max, number))', 'Math.Min(max, number)'],
  // The arrows and the keys of the field (ASM-0110): the bounds of a step are gone; the direction of a step is swapped;
  // the width of the field is without the arrows.
  G18: [field, 'stepped < min ? min : (stepped > max ? max : stepped)', 'stepped'],
  G19: [rule, 'GetThresholdPercent(), delta * ThresholdStep,', 'GetThresholdPercent(), -delta * ThresholdStep,'],
  G20: [rule, '40f + NumericFieldHelper.ArrowGap + NumericFieldHelper.ArrowSize + NumericFieldHelper.ArrowGap + NumericFieldHelper.ArrowSize', '40f'],
  // The direction switch sticks.
  G6: [rule, 'protected override void ChangeVariantInternal() => above = !above;', 'protected override void ChangeVariantInternal() => above = true;'],
  // The label names the other direction.
  G7: [rule, '(above ? ASMKeys.CondGeneticTraitAbove : ASMKeys.CondGeneticTraitBelow)', '(above ? ASMKeys.CondGeneticTraitBelow : ASMKeys.CondGeneticTraitAbove)'],
  // A duplicate is not asked about the threshold.
  G8: [rule, 'threshold == rule.threshold;', 'true;'],
  // The rule works for every kind; a genetic trait without data gives no notice.
  G9: [rule, 'animalDef == null || !AgApi.IsYieldGeneticTrait(geneticTrait) || AgApi.IsGatherable(animalDef)', 'animalDef == null || animalDef != null'],
  G10: [rule, tracked, 'if (true)'],
  // The threshold of a file is taken as it is: by the rule and by the rule's normalizer.
  G11: [rule, 'float.IsNaN(share) ? DefaultThreshold : Math.Max(0f, Math.Min(MaxThresholdPercent / 100f, share))', 'share'],
  G12: [rule, 'threshold = NormalizeThreshold(preset.Threshold);', 'threshold = preset.Threshold;'],
  // The rule by a stat nothing answers is not marked for pruning.
  G13: [rule, 'public override bool HasNullDef => geneticTrait == null;', 'public override bool HasNullDef => false;'],
  // The closure of the genetic trait group: the holder's half-line is asked the other way round; the genetic trait is full with the
  // thresholds equal; every genetic trait shares one claim; nothing is marked redundant or exhausting.
  V1: [group, '(current.above ? holder.threshold <= current.threshold : holder.threshold >= current.threshold)', '(current.above ? holder.threshold >= current.threshold : holder.threshold <= current.threshold)'],
  V2: [group, fullGeneticTrait, 'byIndex[below].threshold >= byIndex[above].threshold'],
  V3: [group, 'var claim = claims[current.geneticTrait.defName];', 'var claim = claims.Values.First();'],
  V4: [group, 'MarkExhausts(addProblem, index, GetClosers(claim));', 'if (current.geneticTrait.defName.Length < 0) MarkExhausts(addProblem, index, GetClosers(claim));'],
  V5: [group, 'MarkRedundant(addProblem, index, closers, GetClosers(claim));', 'if (current.geneticTrait.defName.Length < 0) MarkRedundant(addProblem, index, closers, GetClosers(claim));'],
  // The menu of the genetic traits: a kind with nothing to gather gets the yield genetic trait; the chosen genetic trait adds «above».
  O1: [menu, '.Where(geneticTrait => new GeneticTraitPriorityRule { geneticTrait = geneticTrait }.WorksForKind(animalDef))', '.Where(geneticTrait => true)'],
  O2: [menu, '() => addRule(new GeneticTraitPriorityRule { geneticTrait = geneticTrait })))', '() => addRule(new GeneticTraitPriorityRule { geneticTrait = geneticTrait, above = true })))'],
  // The item of the submenu is named by the rule it adds again, not by the genetic trait.
  O3: [menu, 'AgApi.GetGeneticTraitLabel(geneticTrait),', 'new GeneticTraitPriorityRule { geneticTrait = geneticTrait }.Label,'],
  // The mod's question: a genetic trait it does not count is read all the same; every genetic trait counts.
  A1: [api, 'if (geneticTrait == null || !IsGeneticTraitTracked(geneticTrait))', 'if (geneticTrait == null)'],
  A2: [api, 'public static bool IsGeneticTraitTracked(StatDef? geneticTrait) => geneticTrait != null && GetGeneticTraits().Contains(geneticTrait);', 'public static bool IsGeneticTraitTracked(StatDef? geneticTrait) => geneticTrait != null;']
};

if (root && id === '--list') {
  console.log(Object.keys(mutations).join(' '));
  process.exit(0);
}

if (!root || !mutations[id]) {
  console.error(`usage: node mutate-genetic-trait-rule.js <worktree> <${Object.keys(mutations)[0]}..${Object.keys(mutations).at(-1)}> | --list`);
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
