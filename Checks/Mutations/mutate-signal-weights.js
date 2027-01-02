// Breaks one line of the weights of the measurements of the slaughter signal on purpose (ASM-0106; Specs/slaughter-list.md:
// «Веса измерений в настройках мода», «Значение болезней»): the file of the settings (a weight is written and read, the file
// without the fields, the default), the weighted mean of the helper (the ratio of the weights, a third-party measurement, all the
// weights 0, the step of the slider), the diseases as a measurement of the core (their value, their place among the
// measurements), the window of the mod's settings (the change of a weight told to the change tracker, the row of a
// measurement shown only while it is measured), the checkbox of the enabling in the row of a weight (the click sets the
// weight to 0 or back to the default, the slider at 0 unticks the box), the reset of a weight. A harness that stays green on
// a broken build is no check. The caller backs the files up and restores them. A mutation is a literal found once in its file.
//   node mutate-signal-weights.js <worktree> <W1..W19> | --list
const fs = require('fs');
const path = require('path');

const [root, id] = process.argv.slice(2);
const core = 'Source/AnimalSlaughterManager/';
const settings = core + 'System/ASMSettings.cs';
const modEntry = core + 'System/ASMMod.cs';
const helper = core + 'Slaughter/SlaughterSignalWeightsHelper.cs';
const builder = core + 'Slaughter/SlaughterListBuilder.cs';
const measurement = core + 'Slaughter/SlaughterMeasurement.cs';

const mean = 'return weights == 0 ? 0f : sum / weights;';

const mutations = {
  // The file of the settings: the line of the weights is neither written nor read; the default weight in the window is 0;
  // a weight equal to the default is kept as a setting.
  W1: [settings, 'Scribe_Values.Look(ref signalWeights, "signalWeights", "");', ''],
  W2: [modEntry, 'measurement) ?? SlaughterSignalWeightsHelper.Default;', 'measurement) ?? 0;'],
  W3: [settings, 'if (weight == SlaughterSignalWeightsHelper.Default)', 'if (false)'],
  // The weighted mean: the sum of the values; a source without a measurement weighs nothing; the sum of the weights 0 divides as it is.
  W4: [helper, mean, 'return sum;'],
  W5: [helper, 'return Default;', 'return 0;'],
  W6: [helper, mean, 'return sum / weights;'],
  // The diseases as a measurement of the core: read backwards; left out of the measurements.
  W7: [builder, 'float diseases = sick ? -1f : 0f;', 'float diseases = sick ? 0f : -1f;'],
  W8: [builder, 'parts.Add((SlaughterMeasurement.Diseases, diseases));', ''],
  // The window of the mod's settings: a change of a weight is not told to the change tracker; the measurements go by the
  // order of the registration of their sources, not by the place they name.
  W9: [modEntry, / {8}if \(weightChanged\)\r?\n {8}\{\r?\n {12}SettingsChangeTracker\.Raise\(\);\r?\n {8}\}\r?\n/, ''],
  W10: [helper, 'return measured.OrderBy(measurement => measurement.Order).ToList();', 'return measured;'],
  // The reset of a weight; the step of the slider.
  W11: [settings, / {8}weightsById\.Clear\(\);\r?\n(?= {8}gravshipSettingsMode)/, ''],
  W12: [helper, 'int snapped = (int)Math.Round(percent / Step, MidpointRounding.AwayFromZero) * Step;', 'int snapped = (int)percent;'],
  // ASM-0106, round 3: the core tells a measurement of another mod by a name of its own — every measurement is read as the
  // diseases; the slider of a measurement is drawn under the label of the diseases, not under its own.
  W13: [settings, 'GetWeights().TryGetValue(measurement.Id, out int weight)', 'weightsById.TryGetValue(SlaughterMeasurement.Diseases.Id, out int weight)'],
  W14: [modEntry, 'string label = $"{measurement.LabelKey.Translate()}: ', 'string label = $"{ASMKeys.SettingSignalWeightDiseases.Translate()}: '],
  // ASM-0106, round 3, fix 5: the guard of the identifier is gone from SetSignalWeight — the weight of a measurement without
  // an identifier goes under it: an entry «=250» in the line of the field, which the next read drops.
  W15: [settings, / {8}if \(!SlaughterMeasurement\.IsValidId\(measurement\.Id\)\)\r?\n {8}\{\r?\n {12}return;\r?\n {8}\}\r?\n/, ''],
  // ASM-0106, round 4: the check of the identifier by the contract is gone from the guards — «a;b» passes: the file keeps
  // «a;b=250», which the next read ties to the weight of the measurement «b».
  W16: [measurement, "bool byContract = c == '.' || (c >= '0' && c <= '9') || (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z');", 'bool byContract = true;'],
  // ASM-0146, «Включение сигналов»: the checkbox of the enabling in the row of a weight — an unticked box keeps the weight
  // instead of setting it to 0; a ticked one brings the weight before the click back instead of the default; the slider at 0
  // leaves the box ticked.
  W17: [modEntry, 'set = on ? SlaughterSignalWeightsHelper.Default : SlaughterSignalWeightsHelper.Min;', 'set = on ? SlaughterSignalWeightsHelper.Default : weight;'],
  W18: [modEntry, 'set = on ? SlaughterSignalWeightsHelper.Default : SlaughterSignalWeightsHelper.Min;', 'set = on ? weight : SlaughterSignalWeightsHelper.Min;'],
  W19: [modEntry, 'bool on = set > SlaughterSignalWeightsHelper.Min;', 'bool on = set >= SlaughterSignalWeightsHelper.Min;'],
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
