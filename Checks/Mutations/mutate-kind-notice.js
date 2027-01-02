// Breaks one line of the kind's notices on purpose (ASM-0078: «Строка правила — неприменимая к виду черта» and «Строка
// правила — вид, которому не обучиться ничему» Specs/kind-settings.md, «Условие, которого у вида не бывает»
// Specs/special-rules.md) — one yellow icon, two texts: of a rule the animals of the kind can never meet and of a rule
// every animal of the kind meets; the trait picker's table keeps its own text. A harness that stays green on a broken
// build is no check. The caller backs the files up and restores them. A mutation is a literal found once in its file.
//   node mutate-kind-notice.js <worktree> <N1..N23> | --list
const fs = require('fs');
const path = require('path');

const [root, id] = process.argv.slice(2);
const integration = 'Source/AnimalSlaughterManager.Integrations.AnimalTraitsSystem/';
const priorityTrait = integration + 'Settings/KindSettings/KindPrioritySettings/Rules/Trait/';
const specialTrait = integration + 'Settings/KindSettings/SpecialSettings/Conditions/Trait/';
const setRule = priorityTrait + 'TraitGeneralPriorityRule.cs';
const traitRule = priorityTrait + 'TraitPriorityRule.cs';
const setCondition = specialTrait + 'TraitGeneralCondition.cs';
const traitCondition = specialTrait + 'TraitCondition.cs';
const display = integration + 'AnimalsTab/SlaughterManager/KindSlaughterSettings/TraitPickers/TraitTable/TraitDisplay.cs';
const training = 'Source/AnimalSlaughterManager/Settings/KindSettings/KindPrioritySettings/Rules/Training/TrainingGeneralPriorityRule.cs';
const trainingCondition = 'Source/AnimalSlaughterManager/Settings/KindSettings/SpecialSettings/Conditions/Training/TrainingGeneralCondition.cs';

const namesSet = 'TraitApplicabilityMarks.NamesApplicableTrait(type, inheritability, animalDef)';
const setChoice = '(has ? ATSKeys.TraitSetNotApplicableTip : ATSKeys.TraitSetCoversAllTip)';
const setSwapped = '(has ? ATSKeys.TraitSetCoversAllTip : ATSKeys.TraitSetNotApplicableTip)';
const traitChoice = '(has ? NotApplicableTip : CoversAllTip)';
const withoutVariant = 'TraitDisplay.GetNotApplicableTip(trait, animalDef, has)';
const trainable = 'if (TrainingApplicabilityHelper.IsTrainableKind(animalDef))';
const levelChoice = 'type is TrainingGeneralType.None or TrainingGeneralType.Full ? ASMKeys.TrainingSetCoversAllTip : ASMKeys.TrainingSetNotApplicableTip';
const conditionChoice = 'type is TrainingGeneralType.None or TrainingGeneralType.Full ? ASMKeys.TrainingSetCoversAllTip : ASMKeys.TrainingSetNotApplicableTip';
const onlyNotTrained = 'type == TrainingGeneralType.None ? ASMKeys.TrainingSetCoversAllTip : ASMKeys.TrainingSetNotApplicableTip';

const mutations = {
  // The rule of the priority lists, a set of traits: «without» an empty set says the kind is never given such a trait —
  // the issue's text.
  N1: [setRule, setChoice, 'ATSKeys.TraitSetNotApplicableTip'],
  // The texts of «with» and «without» are swapped.
  N2: [setRule, setChoice, setSwapped],
  // Every set is taken for filled: no icon on an empty one.
  N3: [setRule, namesSet, 'true'],
  // The same three for the condition of the special lists.
  N4: [setCondition, setChoice, 'ATSKeys.TraitSetNotApplicableTip'],
  N5: [setCondition, setChoice, setSwapped],
  N6: [setCondition, namesSet, 'true'],
  // One trait: «without» it the rule says the kind is never given it; the texts are swapped; the two texts coincide —
  // and the table's notice is no longer its own.
  N7: [display, traitChoice, 'NotApplicableTip'],
  N8: [display, traitChoice, '(has ? CoversAllTip : NotApplicableTip)'],
  N9: [display, 'CoversAllTip => ATSKeys.TraitCoversAllTip', 'CoversAllTip => ATSKeys.TraitNotApplicableTip'],
  // The rule and the condition of one trait forget their variant: «without» gets the trait's notice.
  N10: [traitRule, withoutVariant, 'TraitDisplay.GetNotApplicableTip(trait, animalDef, true)'],
  N11: [traitCondition, withoutVariant, 'TraitDisplay.GetNotApplicableTip(trait, animalDef, true)'],
  // The rule of the training levels: no notice at all; the notice exactly where the kind can be trained; every level
  // says «the rule holds for every animal»; every level says the kind can't be trained; «fully trained» loses its own
  // notice; «not trained» loses its own.
  N12: [training, trainable, 'if (true)'],
  N13: [training, trainable, 'if (!TrainingApplicabilityHelper.IsTrainableKind(animalDef))'],
  N14: [training, levelChoice, 'ASMKeys.TrainingSetCoversAllTip'],
  N15: [training, levelChoice, 'ASMKeys.TrainingSetNotApplicableTip'],
  N16: [training, levelChoice, 'type is TrainingGeneralType.None ? ASMKeys.TrainingSetCoversAllTip : ASMKeys.TrainingSetNotApplicableTip'],
  N17: [training, levelChoice, 'type is TrainingGeneralType.Full ? ASMKeys.TrainingSetCoversAllTip : ASMKeys.TrainingSetNotApplicableTip'],
  // The condition of the training levels: no notice at all; the notice exactly where the kind can be trained; every
  // level says «the rule holds for every animal»; every level says the kind can't be trained; «fully trained» loses its
  // own notice — the text before the owner's answer of 20.12.2026 in #193; «not trained» loses its own.
  N18: [trainingCondition, trainable, 'if (true)'],
  N19: [trainingCondition, trainable, 'if (!TrainingApplicabilityHelper.IsTrainableKind(animalDef))'],
  N20: [trainingCondition, conditionChoice, 'ASMKeys.TrainingSetCoversAllTip'],
  N21: [trainingCondition, conditionChoice, 'ASMKeys.TrainingSetNotApplicableTip'],
  N22: [trainingCondition, conditionChoice, onlyNotTrained],
  N23: [trainingCondition, conditionChoice, 'type == TrainingGeneralType.Full ? ASMKeys.TrainingSetCoversAllTip : ASMKeys.TrainingSetNotApplicableTip']
};

if (root && id === '--list') {
  console.log(Object.keys(mutations).join(' '));
  process.exit(0);
}

if (!root || !mutations[id]) {
  console.error(`usage: node mutate-kind-notice.js <worktree> <${Object.keys(mutations)[0]}..${Object.keys(mutations).at(-1)}> | --list`);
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
