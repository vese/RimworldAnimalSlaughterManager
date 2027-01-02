// Breaks one line of the preset code on purpose — the rules of Specs/presets.md that preset-check covers since ASM-0044:
// «Единая форма файла», «Раскладка на диске», «PriorityList», «SpecialList», «Нет среза», «Чтение версий», «Файл main и
// вид без пола», «Старая раскладка», «Kind — файл вида без пола», «Kind», «All», «Отсутствующие def'ы»: a harness that
// stays green on a broken build is no check. The caller backs the file up and restores it. A mutation is a literal found
// once in its file, or a regular expression (it may then span lines; the tree is CRLF).
//   node mutate-presets.js <worktree> <M1..M29> | --list
const fs = require('fs');
const path = require('path');
const [root, id] = process.argv.slice(2);
const repository = 'Source/AnimalSlaughterManager/Presets/PresetRepository.cs';
const serializer = 'Source/AnimalSlaughterManager/Presets/PresetSerializer.cs';
const slices = 'Source/AnimalSlaughterManager/Presets/Converters/V1/V1KindSlicesHelper.cs';
const kindConverter = 'Source/AnimalSlaughterManager/Presets/Converters/V1/V1KindPresetConverter.cs';
const v2Kind = 'Source/AnimalSlaughterManager/Presets/Converters/V2/V2KindPresetConverter.cs';
const legacyLists = 'Source/AnimalSlaughterManager/Legacy/Presets/LegacyListPresets.cs';
const kindSettings = 'Source/AnimalSlaughterManager/Settings/KindSettings/KindSettings.cs';
const slaughterSettings = 'Source/AnimalSlaughterManager/Settings/SlaughterSettings.cs';
const specialSet = 'Source/AnimalSlaughterManager/Settings/KindSettings/SpecialSettings/SpecialRulesSet.cs';
const legacyDto = 'Source/AnimalSlaughterManager/Legacy/Presets/LegacyPresetDto.cs';
const traitRule = 'Source/AnimalSlaughterManager.Integrations.AnimalTraitsSystem/Settings/KindSettings/KindPrioritySettings/Rules/Trait/TraitPriorityRule.cs';
const diseaseRule = 'Source/AnimalSlaughterManager/Settings/KindSettings/KindPrioritySettings/Rules/Disease/DiseasePriorityRule.cs';
const hediffRule = 'Source/AnimalSlaughterManager/Settings/KindSettings/KindPrioritySettings/Rules/Hediff/HediffPriorityRule.cs';
const trainingRule = 'Source/AnimalSlaughterManager/Settings/KindSettings/KindPrioritySettings/Rules/Training/TrainingPriorityRule.cs';
const traitCondition = 'Source/AnimalSlaughterManager.Integrations.AnimalTraitsSystem/Settings/KindSettings/SpecialSettings/Conditions/Trait/TraitCondition.cs';
const diseaseCondition = 'Source/AnimalSlaughterManager/Settings/KindSettings/SpecialSettings/Conditions/Disease/DiseaseCondition.cs';
const trainingCondition = 'Source/AnimalSlaughterManager/Settings/KindSettings/SpecialSettings/Conditions/Training/TrainingCondition.cs';
const hediffCondition = 'Source/AnimalSlaughterManager/Settings/KindSettings/SpecialSettings/Conditions/Hediff/HediffCondition.cs';
const mutations = {
  // ---- Единая форма файла
  // The repository writes the file without the extension.
  M1: [repository, 'Store.WriteText(Path.Combine(folder, name + ".xml"), PresetSerializer.Serialize(file));', 'Store.WriteText(Path.Combine(folder, name), PresetSerializer.Serialize(file));'],
  // The root element is not told from another one's.
  M2: [serializer, 'if (RootElementOf(text) != PresetFile.RootName)', 'if (false)'],
  // ---- Раскладка на диске
  // The bucket is not joined to the scope folder.
  M3: [repository, 'bucket == null ? ScopeFolder(scope) : Path.Combine(ScopeFolder(scope), bucket);', 'bucket == null ? ScopeFolder(scope) : ScopeFolder(scope);'],
  // The folder name is not stamped as the entry's bucket.
  M4: [repository, 'AddFolder(sub, Path.GetFileName(sub));', 'AddFolder(sub);'],
  // The folder is not created before it is opened.
  M5: [repository, /        Directory\.CreateDirectory\(folder\);\r?\n        Application\.OpenURL\(folder\);\r?\n/, '        Application.OpenURL(folder);\r\n'],
  // ---- SpecialList: a preset of the other list is read.
  M6: [repository, 'return model is { List: var of } && of == list ? model : null;', 'return model;'],
  // ---- Нет среза: an empty slice is given as a list.
  M7: [repository, 'return rules.Count > 0 || allowEmpty ? new PriorityListPreset { Rules = rules } : null;', 'return new PriorityListPreset { Rules = rules };'],
  // ---- Чтение версий: a file of a newer version is read.
  M8: [serializer, 'if (file != null && file.Version > PresetFormat.CurrentVersion)', 'if (file != null && file.Version > int.MaxValue)'],
  // ---- Файл main и вид без пола, Чтение версий, Старая раскладка: the slices of a kind without a sex are not brought to its own
  // buckets. Red: the kind's own two buckets without the females' lists and age directions (M9, M11); the female and male buckets
  // not emptied (M9 — the females', M10 — the males', M11 — both) and main's file slice unlike the current-version preset of the
  // kind (M9–M11); the main file read by the version-1 converter of all settings (M9); the literal main file of an earlier
  // build — its slice (M9, M11), its reading by both version-1 converters (M9, M10) or by the kind's one alone (M11); the two
  // Kind/All buckets taken from the females' lists (M9); the same file put into the root of the old layout (M9).
  M9: [slices, /        foreach \(var \(own, females\) in RuleBuckets\.SexlessWithFemales\)\r?\n        \{\r?\n(?:            [^\n]*\r?\n){4}        \}\r?\n/, ''],
  M10: [slices, /        foreach \(var bucket in new\[\] \{ RuleBucket\.AdultMale, RuleBucket\.YoungMale \}\)\r?\n        \{\r?\n(?:            [^\n]*\r?\n){2}        \}\r?\n/, ''],
  M11: [kindConverter, 'return model is null ? null : V1KindSlicesHelper.ToOwnBuckets(model);', 'return model;'],
  // ---- Kind — файл вида без пола, Файл main и вид без пола: the lists and the age of the kind's own buckets do not travel — M12
  // does not read the adult sexless list, M13 writes and M14 reads the age of the adult bucket as the oldest first. Red: the
  // kind's file read back — the lists (M12), the age (M13, M14); the age written as an attribute in the file of a kind with
  // rules (M13); the current-version preset of the kind, written to a file and read back (M12).
  M12: [v2Kind, 'PriorityRulesAdultSexless = ToDtoRules(content.PriorityRulesAdultSexless ?? []),', 'PriorityRulesAdultSexless = [],'],
  M13: [v2Kind, 'SexlessPref = model.Preferences.SexlessPref,', 'SexlessPref = SlaughterPreference.OldestFirst,'],
  M14: [v2Kind, 'SexlessPref = content.Preferences.SexlessPref,', 'SexlessPref = SlaughterPreference.OldestFirst,'],
  // ---- Старая раскладка: the Cull list of main is listed again.
  M15: [legacyLists, 'private static readonly string[] SpecialLists = ["Keep", "ForceCull"];', 'private static readonly string[] SpecialLists = ["Keep", "ForceCull", "Cull"];'],
  // ---- Kind: the kind is not reset before the preset fills its buckets.
  M16: [kindSettings, /    public void FromPreset\(KindPreset preset, ThingDef\? kind = null\)\r?\n    \{\r?\n        Reset\(\);\r?\n/, '    public void FromPreset(KindPreset preset, ThingDef? kind = null)\r\n    {\r\n'],
  // ---- All: a kind that is not customized comes into the preset.
  M17: [slaughterSettings, 'if (kv.Value.Customized)', 'if (true)'],
  // ---- SpecialList: a preset of the other list is applied.
  M18: [specialSet, 'if (dto.List != List)', 'if (false)'],
  // ---- Файл main и вид без пола: the young list of the kind's own buckets is not taken from the young females.
  M19: [slices, 'slice.Priorities.SetBucket(own, slice.Priorities.GetBucket(females));', 'if (RuleBuckets.IsAdult(own)) slice.Priorities.SetBucket(own, slice.Priorities.GetBucket(females));'],
  // ---- Файл main и вид без пола, Старая раскладка: the young females' list of main's file is renamed — the writer of the DTOs and
  // their reader are broken alike, the files the harness builds stay green; the literal file of an earlier build stops reading that
  // list. Red: the checks of that file's slices (the kind's own two buckets, the YoungSexless bucket of a Kind/All preset) and of
  // the file put into the root of the old layout; the age and the special rules of the same file are still read.
  M20: [legacyDto, '[XmlArray("PrioYoungFemale")]', '[XmlArray("PrioYoungFemaleOld")]'],
  // ---- Чтение версий: the age of the young females in main's file is renamed — the writer and the reader of the DTOs are broken
  // alike; the literal file of an earlier build stops giving that age. Red: the two literal checks of the same file — by the
  // version-1 converter of a kind and by the converter of all settings; its lists are still read.
  M21: [legacyDto, 'public string? femaleYoungPref;', '[XmlElement("femaleYoungPrefOld")] public string? femaleYoungPref;'],
  // ---- Отсутствующие def'ы: a guard of a preset field is removed — the rule's or condition's ctor looks the empty name up
  // in the def base, as the game does by a null key, and the application throws ArgumentNullException. Red: the checks of the
  // kind of rule or condition its file builds — with an empty name, with an unresolved one and the version-1 file of a
  // conditions list with a trait the game does not have (M22, M26).
  M22: [traitRule, 'preset.Trait == null ? null : ', ''],
  M23: [diseaseRule, 'preset.Disease == null ? null : ', ''],
  M24: [hediffRule, 'preset.Hediff == null ? null : ', ''],
  M25: [trainingRule, 'preset.Trainable == null ? null : ', ''],
  M26: [traitCondition, 'preset.Trait == null ? null : ', ''],
  M27: [diseaseCondition, 'preset.Disease == null ? null : ', ''],
  M28: [trainingCondition, 'preset.Trainable == null ? null : ', ''],
  M29: [hediffCondition, 'preset.Hediff == null ? null : ', '']
};
if (root && id === '--list') {
  console.log(Object.keys(mutations).join(' '));
  process.exit(0);
}
if (!root || !mutations[id]) {
  console.error(`usage: node mutate-presets.js <worktree> <${Object.keys(mutations)[0]}..${Object.keys(mutations).at(-1)}> | --list`);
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
fs.writeFileSync(full, text.replace(from, () => to));
console.log(`${id}: ${path.basename(file)}: ${found.trim().slice(0, 90).replace(/\r?\n\s*/g, ' ')} -> ${to.trim().slice(0, 70).replace(/\r?\n\s*/g, ' ')}`);
