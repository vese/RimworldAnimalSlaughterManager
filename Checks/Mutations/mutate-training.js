// Breaks one line of the training applicability marks on purpose: a harness that stays green on a broken build is no
// check. The caller backs the files up and restores them. A mutation is a literal found once in its file, or a regular
// expression (it may then span lines; the tree is CRLF).
//   node mutate-training.js <worktree> <M1..M20> | --list
const fs = require('fs');
const path = require('path');

const [root, id] = process.argv.slice(2);
const training = 'Source/AnimalSlaughterManager/Settings/KindSettings/KindPrioritySettings/Rules/Training/';
const helper = training + 'TrainingApplicability.cs';
const skill = training + 'TrainingPriorityRule.cs';
const level = training + 'TrainingGeneralPriorityRule.cs';
const menu = training + 'TrainingRuleOptionsSource.cs';

const asks = 'return Pawn_TrainingTracker.CanAssignToTrain(trainable, kind, out _).Accepted;';
const skillNotice = 'IsApplicableToKind(trainable, animalDef) ? null : ASMKeys.TrainingNotApplicableTip.Translate().Resolve()';
const levelNotice = 'TrainingApplicability.IsTrainableKind(animalDef) ? null : ASMKeys.TrainingSetNotApplicableTip.Translate().Resolve()';
const grayOption = 'new GrayFloatMenuOption(label, () => addRule(new TrainingPriorityRule { has = true, trainable = def })';

const mutations = {
  M1: [helper, /        \/\/ A kind without a trainability can't be trained; the game's rule would fail on it\. The game reports such a\r?\n        \/\/ kind as a configuration error itself\.\r?\n        if \(kind\.race\?\.trainability == null\)\r?\n        \{\r?\n            return false;\r?\n        \}\r?\n\r?\n/, ''],
  M2: [helper, /            return false;\r?\n        \}\r?\n\r?\n        return Pawn_TrainingTracker/, '            return true;\n        }\n\n        return Pawn_TrainingTracker'],
  M3: [helper, /        if \(trainable == null \|\| kind == null\)\r?\n        \{\r?\n            return true;/, '        if (trainable == null || kind == null)\n        {\n            return false;'],
  M4: [helper, asks, asks.replace('.Accepted;', '!.Accepted;').replace('return Pawn', 'return !Pawn')],
  M5: [helper, asks, 'return true;'],
  M6: [helper, 'foreach (var trainable in TrainableUtility.TrainableDefsInListOrder)', 'foreach (var trainable in TrainableUtility.TrainableDefsInListOrder.GetRange(0, 1))'],
  M7: [helper, /        if \(kind == null\)\r?\n        \{\r?\n            return true;/, '        if (kind == null)\n        {\n            return false;'],
  M8: [skill, skillNotice, 'IsApplicableToKind(trainable, animalDef) ? null : null'],
  M9: [skill, skillNotice, 'IsApplicableToKind(trainable, animalDef) ? ASMKeys.TrainingNotApplicableTip.Translate().Resolve() : null'],
  M10: [skill, 'ASMKeys.TrainingNotApplicableTip.Translate().Resolve()', 'ASMKeys.TrainingSetNotApplicableTip.Translate().Resolve()'],
  M11: [level, levelNotice, 'TrainingApplicability.IsTrainableKind(animalDef) ? null : null'],
  M12: [level, levelNotice, 'TrainingApplicability.IsTrainableKind(animalDef) ? ASMKeys.TrainingSetNotApplicableTip.Translate().Resolve() : null'],
  M13: [level, 'ASMKeys.TrainingSetNotApplicableTip.Translate().Resolve()', 'ASMKeys.TrainingNotApplicableTip.Translate().Resolve()'],
  M14: [menu, 'var avail = TrainingApplicability.IsApplicableToKind(def, animalDef);', 'var avail = animalDef.race?.trainability != null && def.requiredTrainability != null && def.requiredTrainability.intelligenceOrder <= animalDef.race.trainability.intelligenceOrder;'],
  M15: [menu, '.OrderByDescending(trainable => TrainingApplicability.IsApplicableToKind(trainable, animalDef))', '.OrderBy(trainable => TrainingApplicability.IsApplicableToKind(trainable, animalDef))'],
  M16: [menu, grayOption, grayOption.replace('has = true', 'has = false')],
  M17: [level, 'type == TrainingGeneralType.Full || TrainingApplicability.IsTrainableKind(animalDef) ? null', 'TrainingApplicability.IsTrainableKind(animalDef) ? null'],
  M18: [level, 'if (canBeLearned && TrainingApplicability.IsApplicableToKind(td, kind) && !tracker.HasLearned(td))', 'if (canBeLearned && !tracker.HasLearned(td))'],
  M19: [level, /            }\r?\n        }\r?\n\r?\n        return true;\r?\n    \}/, '            }\n        }\n\n        return kind.race?.trainability != null;\n    }'],
  M20: [level, 'if (canBeLearned && TrainingApplicability.IsApplicableToKind(td, kind) && !tracker.HasLearned(td))', 'if (TrainingApplicability.IsApplicableToKind(td, kind) && !tracker.HasLearned(td))']
};

if (root && id === '--list') {
  console.log(Object.keys(mutations).join(' '));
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
