// Breaks one line of the genetic disease rule and its condition of the special lists on purpose (ASM-0150: «Пункт «Генетическое заболевание» меню добавления»,
// «Строка правила по генетическому заболеванию» Specs/kind-settings.md, «Пункт «Генетическое заболевание» меню условий», «Условие по генетическому
// заболеванию» Specs/special-rules.md, «Дубликат», «Закрытие «есть» + «нет»» Specs/validation-rules.md, «Атрибут has генетического заболевания»
// Specs/save-compatibility.md — outside the table, the attribute's default is the game's): the reader without a link to the mod (the component class by its full name, the four diseases by defName, the kind asked at every
// request, the mod off), the matching of both variants, the variant switch, the duplicate, the kind the rule and the condition work for and their notice,
// the menus of both families and the closure of the group. A harness that stays green on a broken build is no check. The caller backs
// the files up and restores them. A mutation is a literal found once in its file.
//   node mutate-genetic-disease-rule.js <worktree> <G1..G21> | --list
const fs = require('fs');
const path = require('path');

const [root, id] = process.argv.slice(2);
const core = 'Source/AnimalSlaughterManager/';
const rules = core + 'Settings/KindSettings/KindPrioritySettings/Rules/GeneticDisease/';
const conditions = core + 'Settings/KindSettings/SpecialSettings/Conditions/GeneticDisease/';
const helper = core + 'System/GeneticDiseaseHelper.cs';
const rule = rules + 'GeneticDiseasePriorityRule.cs';
const group = rules + 'Validation/GeneticDiseaseRuleGroup.cs';
const menu = rules + 'GeneticDiseaseRuleOptionsSource.cs';
const condition = conditions + 'GeneticDiseaseCondition.cs';
const conditionMenu = conditions + 'GeneticDiseaseConditionOptionsSource.cs';

const mutations = {
  // The reader: the component class is known by another name; the mod off is not told by the database of defs; a kind is not asked at all.
  G1: [helper, '"GeneticRim.CompApplyAgeDiseases"', '"GeneticRim.CompOther"'],
  G2: [helper, '== true && GetDiseases().Count > 0;', '== true;'],
  G3: [helper, /if \(kind is null\)\s*\{\s*return true;/, 'if (kind is null) { return false;'],
  // The four diseases by defName: one renamed; the question asked the other way round.
  G4: [helper, '"GR_SargSyndrome",', '"GR_SargSyndromeOld",'],
  G5: [helper, 'GetDiseases().Contains(hediff.def)', '!GetDiseases().Contains(hediff.def)'],
  // The rule: the default variant, the matching, the kind it works for, the notice, the click, the duplicate.
  G6: [rule, 'public bool has = true;', 'public bool has = false;'],
  G7: [rule, 'GeneticDiseaseHelper.HasGeneticDisease(p) == has', 'GeneticDiseaseHelper.HasGeneticDisease(p) != has'],
  G8: [rule, '=> GeneticDiseaseHelper.CanGetGeneticDiseases(animalDef);', '=> true;'],
  G9: [rule, 'WorksForKind(animalDef) ? null : ASMKeys.GeneticDiseaseImpossibleTip.Translate().Resolve();', 'null;'],
  G10: [rule, 'ChangeVariantInternal() => has = !has;', 'ChangeVariantInternal() => has = has;'],
  G11: [rule, 'other is GeneticDiseasePriorityRule rule && has == rule.has', 'false'],
  // The condition: the same lines of its own (the save attribute's default is the game's — a save without it is not asked by the stand-in).
  G12: [condition, 'public bool has = true;', 'public bool has = false;'],
  G13: [condition, 'GeneticDiseaseHelper.HasGeneticDisease(pawn) == has', 'GeneticDiseaseHelper.HasGeneticDisease(pawn) != has'],
  G14: [condition, '=> GeneticDiseaseHelper.CanGetGeneticDiseases(animalDef);', '=> true;'],
  G15: [condition, 'WorksForKind(animalDef) ? null : ASMKeys.GeneticDiseaseImpossibleTip.Translate().Resolve();', 'null;'],
  G16: [condition, 'ChangeVariantInternal() => has = !has;', 'ChangeVariantInternal() => has = has;'],
  // The menus: the kind is not asked; the item adds «has not».
  G17: [menu, 'if (offered.IsSuitableFor(bucket) && offered.WorksForKind(animalDef))', 'if (offered.IsSuitableFor(bucket))'],
  G18: [menu, 'var offered = new GeneticDiseasePriorityRule { has = true };', 'var offered = new GeneticDiseasePriorityRule { has = false };'],
  G19: [conditionMenu, 'if (GeneticDiseaseHelper.CanGetGeneticDiseases(animalDef))', 'if (true)'],
  G20: [conditionMenu, 'addCondition(new GeneticDiseaseCondition { has = true })', 'addCondition(new GeneticDiseaseCondition { has = false })'],
  // The closure of the group: nothing is marked exhausting. (MarkRedundant of the group is not observable: a rule after the closed axis is
  // always a twin of one of the two closers, and a twin is told as a duplicate alone.)
  G21: [group, 'MarkExhausts(addProblem, index, GetClosers());', 'GetClosers();'],
};

if (root && id === '--list') {
  console.log(Object.keys(mutations).join(' '));
  process.exit(0);
}

if (!root || !mutations[id]) {
  console.error(`usage: node mutate-genetic-disease-rule.js <worktree> <${Object.keys(mutations)[0]}..${Object.keys(mutations).at(-1)}> | --list`);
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
