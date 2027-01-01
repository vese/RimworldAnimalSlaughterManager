// Breaks one line of the names of the general options of the add menus — the spec rules «Названия пунктов общих
// правил» and «Названия пунктов общих условий» (ASM-0027) — on purpose: a harness that stays green on a broken build
// is no check. A general option is named by the common name of what the rule or the condition checks (the keys
// ASM.CondGeneral…), never by a variant and never by both. The caller backs the files up and restores them.
// A mutation is a literal found once in its file.
//   node mutate-menulabels.js <worktree> <M1..M14> | --list
const fs = require('fs');
const path = require('path');

const [root, id] = process.argv.slice(2);
const rules = 'Source/AnimalSlaughterManager/Settings/KindSettings/KindPrioritySettings/Rules/';
const conditions = 'Source/AnimalSlaughterManager/Settings/KindSettings/SpecialSettings/Conditions/';
const atsRules = 'Source/AnimalSlaughterManager.Integrations.AnimalTraitsSystem/Settings/KindSettings/KindPrioritySettings/Rules/';
const atsConditions = 'Source/AnimalSlaughterManager.Integrations.AnimalTraitsSystem/Settings/KindSettings/SpecialSettings/Conditions/';
const label = (key) => `ASMKeys.${key}.Translate()`;
// Both variants of a rule named by one option, joined the way a joined label is written in the sources.
const joined = (first, second, separator = '/') => `$"{${label(first)}} ${separator} {${label(second)}}"`;

const mutations = {
  // The bond rule's option is named by the variant it adds — «bonded» alone, «not bonded» unseen.
  M1: [rules + 'Bond/BondRuleOptionsSource.cs', label('CondGeneralBond'), label('CondBondHas')],
  // The bond condition's option is named by the variant it does not add.
  M2: [conditions + 'Bond/BondConditionOptionsSource.cs', label('CondGeneralBond'), label('CondBondMissing')],
  // The pregnancy rule's option enumerates both variants again, «has» first.
  M3: [rules + 'Pregnancy/PregnancyRuleOptionsSource.cs', label('CondGeneralPregnancy'), joined('CondPregnantHas', 'CondPregnantMissing')],
  // The pregnancy condition's option enumerates both variants, «has not» first.
  M4: [conditions + 'Pregnancy/PregnancyConditionOptionsSource.cs', label('CondGeneralPregnancy'), joined('CondPregnantMissing', 'CondPregnantHas')],
  // The issue's own case: «sick» alone again, «healthy» unseen.
  M5: [rules + 'Hediff/HediffRuleOptionsSource.cs', label('CondGeneralAnyDisease'), label('CondDiseaseAnyHas')],
  // The any-trait option names the variant of another axis, the positive one.
  M6: [atsRules + 'Trait/TraitRuleOptionsSource.cs', label('CondGeneralAnyTrait'), label('CondPositiveHas')],
  // The training-level option is named by the level it adds.
  M7: [rules + 'Training/TrainingRuleOptionsSource.cs', label('CondTrainingLevel'), label('CondTrainingNone')],
  M8: [conditions + 'Training/TrainingConditionOptionsSource.cs', label('CondTrainingLevel'), label('CondTrainingNone')],
  // A concrete option — the implant submenu — is named by the common name of its group.
  M9: [conditions + 'Hediff/HediffConditionOptionsSource.cs', 'new FloatMenuOption(ASMKeys.CondAddImplant.Translate(), () => OpenSubmenu(', 'new FloatMenuOption(ASMKeys.CondGeneralAnyImplant.Translate(), () => OpenSubmenu('],
  // The any-implant rule's option is named by the variant it does not add.
  M10: [rules + 'Hediff/HediffRuleOptionsSource.cs', label('CondGeneralAnyImplant'), label('CondImplantAnyMissing')],
  // The any-trait condition's option names the variant of another axis, the inheritable one.
  M11: [atsConditions + 'Trait/TraitConditionOptionsSource.cs', label('CondGeneralAnyTrait'), label('CondInheritableTraitHas')],
  // One option enumerates both variants by its own code, with another separator.
  M12: [rules + 'Hediff/HediffRuleOptionsSource.cs', label('CondGeneralAnyInjury'), joined('CondInjuryAnyHas', 'CondInjuryAnyMissing', '|')],
  // The age threshold's option is named by the variant it adds.
  M13: [rules + 'AgeThreshold/AgeThresholdRuleOptionsSource.cs', label('CondGeneralAgeThreshold'), label('CondAgeAtLeast')],
  // The age threshold condition's option — the same.
  M14: [conditions + 'AgeThreshold/AgeThresholdConditionOptionsSource.cs', label('CondGeneralAgeThreshold'), label('CondAgeAtLeast')]
};

if (root && id === '--list') {
  console.log(Object.keys(mutations).join(' '));
  process.exit(0);
}

if (!root || !mutations[id]) {
  console.error(`usage: node mutate-menulabels.js <worktree> <${Object.keys(mutations)[0]}..${Object.keys(mutations).at(-1)}> | --list`);
  process.exit(2);
}

const [file, from, to] = mutations[id];
const full = path.join(root, file);
const text = fs.readFileSync(full, 'utf8');
const found = text.split(from).length - 1 === 1 ? from : null;

if (!found) {
  console.error(`${id}: the line is not found exactly once in ${file}`);
  process.exit(1);
}

fs.writeFileSync(full, text.replace(from, () => to));
console.log(`${id}: ${path.basename(file)}: ${found.slice(0, 90)} -> ${to.slice(0, 90)}`);
