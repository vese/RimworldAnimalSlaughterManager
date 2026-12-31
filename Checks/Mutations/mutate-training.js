// Breaks one line of the training applicability marks on purpose: a harness that stays green on a broken build is no
// check. The caller backs the files up and restores them. A mutation is a literal found once in its file, or a regular
// expression (it may then span lines; the tree is CRLF).
//   node mutate-training.js <worktree> <M1..M50> | --list
const fs = require('fs');
const path = require('path');

const [root, id] = process.argv.slice(2);
const system = 'Source/AnimalSlaughterManager/System/';
const training = 'Source/AnimalSlaughterManager/Settings/KindSettings/KindPrioritySettings/Rules/Training/';
const helper = system + 'TrainingApplicabilityHelper.cs';
const skill = training + 'TrainingPriorityRule.cs';
const level = training + 'TrainingGeneralPriorityRule.cs';
const menu = training + 'TrainingRuleOptionsSource.cs';
const condition = 'Source/AnimalSlaughterManager/Settings/KindSettings/SpecialSettings/Conditions/Training/';
const skillCondition = condition + 'TrainingCondition.cs';
const levelCondition = condition + 'TrainingGeneralCondition.cs';
// The mutations of the setting of the impossible items (ASM-0037, Specs/impossible-items.md) name by their anchor
// the helper every changed file speaks of: where the tree is from before the setting — no helper's file, no line —
// --list leaves them out.
const settings = system + 'ASMSettings.cs';
const impossibleHelper = system + 'ImpossibleItemsHelper.cs';
const impossibleAnchor = 'ImpossibleItemsHelper';
const traitTable = 'Source/AnimalSlaughterManager.Integrations.AnimalTraitsSystem/AnimalsTab/SlaughterManager/KindSlaughterSettings/TraitPickers/TraitTable/Dialog_TraitTable.cs';
// The mutations of «fully trained» name a line its commit brings (the fourth place): where the tree does not hold the
// line, --list leaves the mutation out. Two lines are named — the notice of the levels since ASM-0078: «not trained»
// and «fully trained» of a kind the game can't train hold for every animal and carry their own notice — and the
// helper's answer for an animal itself, which the commit after PR #66 made the level ask for.
const levelNoticeLine = 'type is TrainingGeneralType.None or TrainingGeneralType.Full ? ASMKeys.TrainingSetCoversAllTip : ASMKeys.TrainingSetNotApplicableTip';
const asksTheAnimal = 'TrainingApplicabilityHelper.IsApplicableToPawn(td, p)';
const animalHelper = 'public static bool IsApplicableToPawn(';
// The mutations of the condition's «fully trained» — since the owner's answer of 20.12.2026 in #193 (ASM-0078) it asks
// the game about the animal itself, as the rule does, and matches every animal of a kind the game can't train — name the
// line the answer brings; where the tree does not hold it, --list leaves them out.
const conditionAsksTheAnimal = 'TrainingApplicabilityHelper.IsApplicableToPawn(td, pawn)';
const russianKeys = 'Languages/Russian/Keyed/ASM.xml';
const englishKeys = 'Languages/English/Keyed/ASM.xml';
const russianName = '<ASM.CondTrainingPartial>Обучено частично, но не полностью';
const englishName = '<ASM.CondTrainingPartial>Trained partially, but not fully';
const conditionMenu = condition + 'TrainingConditionOptionsSource.cs';

const asks = 'return Pawn_TrainingTracker.CanAssignToTrain(trainable, kind, out _);';
const reasonNotice = 'return string.IsNullOrEmpty(report.Reason) ? common : $"{common.TrimEnd(\'.\')}: {report.Reason}";';
const reasonInverted = 'return string.IsNullOrEmpty(report.Reason) ? $"{common.TrimEnd(\'.\')}: {report.Reason}" : common;';
// The game's plain refusal carries an empty string: a check for null alone would show a colon and nothing after it.
const reasonNullOnly = 'return report.Reason == null ? common : $"{common.TrimEnd(\'.\')}: {report.Reason}";';
const levelTrainable = 'if (TrainingApplicabilityHelper.IsTrainableKind(animalDef))';
const grayOption = 'new GrayFloatMenuOption(label, () => addRule(new TrainingPriorityRule { has = true, trainable = def })';
const order = '.OrderByDescending(entry => entry.available)';
const availability = 'available: TrainingApplicabilityHelper.IsApplicableToKind(trainable, animalDef)';

const mutations = {
  M1: [helper, /        \/\/ A kind without a trainability can't be trained; the game's rule would fail on it\. The game reports such a\r?\n        \/\/ kind as a configuration error itself\.\r?\n        if \(kind\.race\?\.trainability == null\)\r?\n        \{\r?\n            return false;\r?\n        \}\r?\n\r?\n/, ''],
  M2: [helper, /(        if \(kind\.race\?\.trainability == null\)\r?\n        \{\r?\n            return )false;/, '$1true;'],
  M3: [helper, /        if \(trainable == null \|\| kind == null\)\r?\n        \{\r?\n            return true;/, '        if (trainable == null || kind == null)\n        {\n            return false;'],
  M4: [helper, asks, 'return !Pawn_TrainingTracker.CanAssignToTrain(trainable, kind, out _);'],
  M5: [helper, asks, 'return true;'],
  M6: [helper, 'foreach (var trainable in TrainableUtility.TrainableDefsInListOrder)', 'foreach (var trainable in TrainableUtility.TrainableDefsInListOrder.GetRange(0, 1))'],
  M7: [helper, /        if \(kind == null\)\r?\n        \{\r?\n            return true;/, '        if (kind == null)\n        {\n            return false;'],
  M8: [skill, reasonNotice, 'return common;'],
  M9: [skill, reasonNotice, reasonInverted],
  M10: [skill, 'ASMKeys.TrainingNotApplicableTip.Translate().Resolve()', 'ASMKeys.TrainingSetNotApplicableTip.Translate().Resolve()'],
  M11: [level, levelTrainable, 'if (true)'],
  M12: [level, levelTrainable, 'if (!TrainingApplicabilityHelper.IsTrainableKind(animalDef))'],
  M13: [level, 'ASMKeys.TrainingSetNotApplicableTip).Translate().Resolve()', 'ASMKeys.TrainingNotApplicableTip).Translate().Resolve()'],
  M14: [menu, order, order.replace('OrderByDescending', 'OrderBy')],
  M15: [menu, availability, 'available: true'],
  M16: [menu, grayOption, grayOption.replace('has = true', 'has = false')],
  M17: [skillCondition, reasonNotice, 'return common;'],
  M18: [skillCondition, reasonNotice, reasonInverted],
  M19: [levelCondition, levelTrainable, 'if (!TrainingApplicabilityHelper.IsTrainableKind(animalDef))'],
  M20: [conditionMenu, order, order.replace('OrderByDescending', 'OrderBy')],
  M21: [conditionMenu, availability, 'available: true'],
  M22: [skill, reasonNotice, reasonNullOnly],
  M23: [skillCondition, reasonNotice, reasonNullOnly],
  // «Fully trained» of a kind the game can't train carries the kind's notice, not its own — that the rule holds for
  // every animal (ASM-0078); a skill the game does not offer the animal is not counted, nor one the game never
  // reports learned.
  M24: [level, levelNoticeLine, 'type is TrainingGeneralType.None ? ASMKeys.TrainingSetCoversAllTip : ASMKeys.TrainingSetNotApplicableTip', levelNoticeLine],
  M25: [level, 'if (TrainingApplicabilityHelper.IsApplicableToPawn(td, p) && !tracker.HasLearned(td))', 'if (!tracker.HasLearned(td))', asksTheAnimal],
  // A kind the game trains in no skill is fully trained with nothing learned.
  M26: [level, /            }\r?\n        }\r?\n\r?\n        return true;\r?\n    \}/, '            }\n        }\n\n        return p.def.race?.trainability != null;\n    }', levelNoticeLine],
  // The game is asked about the animal itself, not about its kind: its trainability, with a sentience catalyst, and its size.
  M27: [level, asksTheAnimal, 'TrainingApplicabilityHelper.IsApplicableToKind(td, p.def)', asksTheAnimal],
  M28: [level, 'if (TrainingApplicabilityHelper.IsApplicableToPawn(td, p) && !tracker.HasLearned(td))', 'if (TrainingApplicabilityHelper.IsApplicableToPawn(td, p))', asksTheAnimal],
  M29: [helper, 'var trainability = TrainableUtility.GetTrainability(pawn);', 'var trainability = pawn.def.race.trainability;', animalHelper],
  // A skill above the animal's trainability is never learned by the game's own rule, a tag notwithstanding: it is not counted.
  M30: [helper, 'if (trainable.requiredTrainability != null && trainability != null', 'if (false && trainable.requiredTrainability != null && trainability != null', animalHelper],
  M31: [helper, 'return Pawn_TrainingTracker.CanAssignToTrain(trainable, pawn.def, out _, pawn).Accepted;', 'return Pawn_TrainingTracker.CanAssignToTrain(trainable, pawn.def, out _).Accepted;', animalHelper],
  M32: [helper, 'return Pawn_TrainingTracker.CanAssignToTrain(trainable, pawn.def, out _, pawn).Accepted;', 'return true;', animalHelper],
  // A kind without a trainability: the game's rule would fail on it.
  M33: [helper, 'if (trainable == null || pawn == null || pawn.def?.race?.trainability == null)', 'if (trainable == null || pawn == null)', animalHelper],
  M34: [helper, 'if (trainable == null || pawn == null || pawn.def?.race?.trainability == null)', 'if (trainable == null || pawn == null || true)', animalHelper],
  // The name of the level «trained partly, not fully», in both languages.
  M35: [russianKeys, russianName + '</ASM.CondTrainingPartial>', '<ASM.CondTrainingPartial>Обучено</ASM.CondTrainingPartial>', russianName],
  M36: [englishKeys, englishName + '</ASM.CondTrainingPartial>', '<ASM.CondTrainingPartial>Trained</ASM.CondTrainingPartial>', englishName],
  // The setting of the impossible items: the helper's answer for an item and for the skills submenu of a kind, the
  // default of the setting in the file, what both submenus and both menus do with it, the rows of the trait table.
  M37: [impossibleHelper, 'public static bool IsShown(bool applicable) => applicable || IsSettingOn();', 'public static bool IsShown(bool applicable) => applicable && IsSettingOn();', impossibleAnchor],
  M38: [impossibleHelper, 'public static bool IsShown(bool applicable) => applicable || IsSettingOn();', 'public static bool IsShown(bool applicable) => applicable;', impossibleAnchor],
  M39: [impossibleHelper, 'public static bool IsShown(bool applicable) => applicable || IsSettingOn();', 'public static bool IsShown(bool applicable) => true;', impossibleAnchor],
  M40: [impossibleHelper, 'private static bool IsSettingOn() => ASMMod.Settings?.showImpossibleItems ?? true;', 'private static bool IsSettingOn() => ASMMod.Settings?.showImpossibleItems ?? false;', impossibleAnchor],
  M41: [impossibleHelper, 'public static bool IsSkillSubmenuOffered(ThingDef? kind) => IsSettingOn() || TrainingApplicabilityHelper.IsTrainableKind(kind);', 'public static bool IsSkillSubmenuOffered(ThingDef? kind) => true;', impossibleAnchor],
  M42: [settings, 'Scribe_Values.Look(ref showImpossibleItems, "showImpossibleItems", true);', 'Scribe_Values.Look(ref showImpossibleItems, "showImpossibleItems", false);', impossibleAnchor],
  M43: [menu, '.Where(entry => ImpossibleItemsHelper.IsShown(entry.available))', '.Where(entry => true)', impossibleAnchor],
  M44: [conditionMenu, '.Where(entry => ImpossibleItemsHelper.IsShown(entry.available))', '.Where(entry => true)', impossibleAnchor],
  M45: [menu, 'if (ImpossibleItemsHelper.IsSkillSubmenuOffered(animalDef))', 'if (true)', impossibleAnchor],
  M46: [conditionMenu, 'if (ImpossibleItemsHelper.IsSkillSubmenuOffered(animalDef))', 'if (true)', impossibleAnchor],
  M47: [traitTable, 'SortedRows().Where(row => ImpossibleItemsHelper.IsShown(row.Applicable))', 'SortedRows()', impossibleAnchor],
  // The condition of the special lists: a skill the game does not offer the animal is counted; a kind without a
  // trainability is never fully trained — the branch the level had before the owner's answer is back.
  M48: [levelCondition, 'if (TrainingApplicabilityHelper.IsApplicableToPawn(td, pawn) && !tracker.HasLearned(td))', 'if (!tracker.HasLearned(td))', conditionAsksTheAnimal],
  M49: [levelCondition, /            }\r?\n        }\r?\n\r?\n        return true;\r?\n    \}/, '            }\n        }\n\n        return pawn.def.race?.trainability != null;\n    }', conditionAsksTheAnimal],
  M50: [levelCondition, /        foreach \(var td in TrainableUtility\.TrainableDefsInListOrder\)\r?\n        \{\r?\n            if \(TrainingApplicabilityHelper\.IsApplicableToPawn\(td, pawn\) && !tracker\.HasLearned\(td\)\)/, '        if (pawn.def.race?.trainability == null)\n        {\n            return false;\n        }\n\n        foreach (var td in TrainableUtility.TrainableDefsInListOrder)\n        {\n            if (TrainingApplicabilityHelper.IsApplicableToPawn(td, pawn) && !tracker.HasLearned(td))', conditionAsksTheAnimal]
};

if (root && id === '--list') {
  // A mutation may name a line its level brings: where the tree does not hold it — or holds no file of it at all —
  // the mutation is left out of the list.
  const held = key => { const file = path.join(root, mutations[key][0]); return fs.existsSync(file) && fs.readFileSync(file, 'utf8').includes(mutations[key][3]); };
  console.log(Object.keys(mutations).filter(key => !mutations[key][3] || held(key)).join(' '));
  process.exit(0);
}

if (!root || !mutations[id]) {
  console.error(`usage: node mutate-training.js <worktree> <${Object.keys(mutations)[0]}..${Object.keys(mutations).at(-1)}> | --list`);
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
