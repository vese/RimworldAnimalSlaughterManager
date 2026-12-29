// Breaks one line of the weights of the measurements of the slaughter signal on purpose (ASM-0106; Specs/slaughter-list.md:
// «Веса измерений в настройках мода», «Значение болезней»): the file of the settings (a weight is written and read, the file
// without the fields, the default), the weighted mean of the helper (the ratio of the weights, a third-party dimension, all the
// weights 0, the step of the slider), the diseases as a measurement of the core (their value, their place among the
// measurements), the window of the mod's settings (the change of a weight told to the change tracker, the row of a
// measurement shown only while it is measured), the reset of a weight. A harness that stays green on a broken build is no
// check. The caller backs the files up and restores them. A mutation is a literal found once in its file.
//   node mutate-signal-weights.js <worktree> <W1..W12> | --list
const fs = require('fs');
const path = require('path');

const [root, id] = process.argv.slice(2);
const core = 'Source/AnimalSlaughterManager/';
const settings = core + 'System/ASMSettings.cs';
const modEntry = core + 'System/ASMMod.cs';
const helper = core + 'Slaughter/SlaughterSignalWeightsHelper.cs';
const builder = core + 'Slaughter/SlaughterListBuilder.cs';

const mean = 'return weights == 0 ? 0f : sum / weights;';

const mutations = {
  // The file of the settings: the weight of the diseases is neither written nor read; the default of the traits' weight is 0 —
  // a default is not written, and this one is not the default; the field of the genetic traits is made at 0.
  W1: [settings, 'Scribe_Values.Look(ref signalWeightDiseases, "signalWeightDiseases", 100);', ''],
  W2: [settings, 'Scribe_Values.Look(ref signalWeightTraits, "signalWeightTraits", 100);', 'Scribe_Values.Look(ref signalWeightTraits, "signalWeightTraits", 0);'],
  W3: [settings, 'public int signalWeightGeneticTraits = 100;', 'public int signalWeightGeneticTraits = 0;'],
  // The weighted mean: the sum of the values; a third-party dimension weighs nothing; the sum of the weights 0 divides as it is.
  W4: [helper, mean, 'return sum;'],
  W5: [helper, '_ => Default,', '_ => 0,'],
  W6: [helper, mean, 'return sum / weights;'],
  // The diseases as a measurement of the core: read backwards; left out of the measurements.
  W7: [builder, 'float diseases = sick ? -1f : 0f;', 'float diseases = sick ? 0f : -1f;'],
  W8: [builder, 'parts.Add((SlaughterSignalDimension.Diseases, diseases));', ''],
  // The window of the mod's settings: a change of a weight is not told to the change tracker; the row of the traits is drawn
  // without a source of them.
  W9: [modEntry, / {8}if \(traitsWeight != Settings\.signalWeightTraits \|\| geneticTraitsWeight != Settings\.signalWeightGeneticTraits \|\| diseasesWeight != Settings\.signalWeightDiseases\)\r?\n {8}\{\r?\n {12}SettingsChangeTracker\.Raise\(\);\r?\n {8}\}\r?\n/, ''],
  W10: [modEntry, 'if (SlaughterSignalWeightsHelper.IsMeasured(SlaughterSignalDimension.Traits))', 'if (true)'],
  // The reset of a weight; the step of the slider.
  W11: [settings, / {8}signalWeightDiseases = 100;\r?\n/, ''],
  W12: [helper, 'int snapped = (int)Math.Round(percent / Step, MidpointRounding.AwayFromZero) * Step;', 'int snapped = (int)percent;'],
};

if (root && id === '--list') {
  console.log(Object.keys(mutations).join(' '));
  process.exit(0);
}

if (!root || !mutations[id]) {
  console.error(`usage: node mutate-signal-weights.js <worktree> <${Object.keys(mutations)[0]}..${Object.keys(mutations).at(-1)}> | --list`);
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
