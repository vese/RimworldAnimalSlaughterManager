// Breaks one line of the life-stage rule and condition of the kind on purpose (ASM-0134: «Ступени вида, которые
// выбираются», «Пункт «Ступень жизни...» меню добавления», «Строка правила по ступени жизни», «Ступень жизни — вид без
// ступени» Specs/kind-settings.md, «Пункт «Ступень жизни...» меню условий», «Условие по ступени жизни»
// Specs/special-rules.md, «Спека 12» Specs/validation-rules.md, «Правило по ступени жизни», «Условие по ступени жизни»
// Specs/presets.md): the selectable stages of the kind, the matching, the bucket lists, the menu sources, the
// duplicate, the notice of a stage the kind has never, the age group of the condition, the closure of the stage group
// and the file conversion. A harness that stays green on a broken build is no check. The caller backs the files up and
// restores them. A mutation is a literal found once in its file.
//   node mutate-life-stage.js <worktree> <L1..L11 L3a V1..V5 C1..C4 P1 P2> | --list
const fs = require('fs');
const path = require('path');

const [root, id] = process.argv.slice(2);
const src = 'Source/AnimalSlaughterManager/';
const helper = src + 'System/KindLifeStageHelper.cs';
const ruleDir = src + 'Settings/KindSettings/KindPrioritySettings/Rules/LifeStage/';
const rule = ruleDir + 'LifeStagePriorityRule.cs';
const menu = ruleDir + 'LifeStageRuleOptionsSource.cs';
const group = ruleDir + 'Validation/LifeStageRuleGroup.cs';
const condDir = src + 'Settings/KindSettings/SpecialSettings/Conditions/LifeStage/';
const condition = condDir + 'LifeStageCondition.cs';
const condMenu = condDir + 'LifeStageConditionOptionsSource.cs';
const ruleConverter = ruleDir + 'Presets/V2LifeStageRuleConverter.cs';

const mutations = {
  // The selectable stages: every stage from the first of the list, and the kind whose reproductive stage is its last one included.
  L1: [helper, 'var at = defs.FindIndex(def => def.reproductive);', 'var at = 0;'],
  // Only the first reproductive stage, without the stages after it.
  L2: [helper, 'for (var i = at; i < defs.Count; i++)', 'for (var i = at; i == at; i++)'],
  // Equal defs are not merged into one stage.
  L3: [helper, 'if (!stages.Contains(defs[i]))', 'if (true)'],
  // The warning about a stage the kind has never is asked of the selectable ones: the kind's own adult stage gets it.
  L3a: [helper, 'stage != null && kind?.race?.lifeStageAges?.Any(age => age.def == stage) == true;', 'stage != null && GetSelectableStages(kind).Contains(stage);'],
  // The matching is flipped.
  L4: [rule, '(p?.ageTracker?.CurLifeStage == stage) == has;', '(p?.ageTracker?.CurLifeStage == stage) != has;'],
  // The rule belongs in every bucket's list.
  L5: [rule, 'public override bool IsSuitableFor(RuleBucket bucket) => RuleBuckets.IsAdult(bucket) == (stage?.reproductive ?? true);', 'public override bool IsSuitableFor(RuleBucket bucket) => true;'],
  // The rule works for every kind.
  L6: [rule, 'public override bool WorksForKind(ThingDef? animalDef) => animalDef == null || KindLifeStageHelper.IsSelectableStage(animalDef, stage);', 'public override bool WorksForKind(ThingDef? animalDef) => true;'],
  // Only the «has» variant carries the notice of a stage the kind has never.
  L7: [rule, 'animalDef != null && !KindLifeStageHelper.IsStageOfKind(animalDef, stage) ? ASMKeys.LifeStageAbsentTip.Translate(NameOf(stage)).Resolve() : null;', 'animalDef != null && has && !KindLifeStageHelper.IsStageOfKind(animalDef, stage) ? ASMKeys.LifeStageAbsentTip.Translate(NameOf(stage)).Resolve() : null;'],
  // A duplicate is not asked about its variant.
  L8: [rule, 'other is LifeStagePriorityRule rule && has == rule.has && stage?.defName == rule.stage?.defName;', 'other is LifeStagePriorityRule rule && stage?.defName == rule.stage?.defName;'],
  // The variant switch sticks.
  L9: [rule, 'protected override void ChangeVariantInternal() => has = !has;', 'protected override void ChangeVariantInternal() => has = true;'],
  // The add-rule menu offers the stages of both age groups in every list.
  L10: [menu, 'if (stage.reproductive == adult)', 'if (true)'],
  // The add-rule menu offers the entry even where its submenu would be empty.
  L11: [menu, 'if (submenu.Count == 0)', 'if (false)'],
  // The closure with a kind walks every stage of the kind, of both groups.
  V1: [group, 'var adult = rules.Length > 0 && rules.Select(rule => rule.stage!.reproductive).Distinct().Count() == 1 ? rules[0].stage!.reproductive : (bool?)null;', 'var adult = (bool?)null;'],
  // The kindless universe has no open stage: the stages the rules name are all of it.
  V2: [group, 'named.Add(new LifeStageDef());', 'if (named.Count < 0) named.Add(new LifeStageDef());'],
  // The redundant rule is named by every rule above that claimed one of its stages, not by the needed ones.
  V3: [group, 'MarkRedundant(addProblem, index, GetNeededClaimers(claimers, active => mine.All(stage => claimedBy.TryGetValue(stage, out var takers) && takers.Any(active.Contains))), taken);', 'MarkRedundant(addProblem, index, claimers, taken);'],
  // Nothing is marked exhausting.
  V4: [group, 'MarkExhausts(addProblem, index, GetClaimed());', 'if (stages.Count < 0) MarkExhausts(addProblem, index, GetClaimed());'],
  // Nothing is marked redundant.
  V5: [group, 'MarkRedundant(addProblem, index, GetNeededClaimers(claimers, active => mine.All(stage => claimedBy.TryGetValue(stage, out var takers) && takers.Any(active.Contains))), taken);', 'if (stages.Count < 0) MarkRedundant(addProblem, index, GetNeededClaimers(claimers, active => mine.All(stage => claimedBy.TryGetValue(stage, out var takers) && takers.Any(active.Contains))), taken);'],
  // The condition is about the adults whatever its stage's group.
  C1: [condition, 'public override IReadOnlyList<AgeScope> AgeScopes => stage?.reproductive == true ? adultScopes : youngScopes;', 'public override IReadOnlyList<AgeScope> AgeScopes => adultScopes;'],
  // The condition's matching is flipped.
  C2: [condition, '(pawn?.ageTracker?.CurLifeStage == stage) == has;', '(pawn?.ageTracker?.CurLifeStage == stage) != has;'],
  // The add-condition menu offers the entry without selectable stages too.
  C3: [condMenu, 'if (stages.Count == 0)', 'if (false)'],
  // The disabled age button says nothing of why.
  C4: [condition, 'public override string? ScopeTip => (stage?.reproductive == true ? ASMKeys.CondLifeStageAdultScopeTip : ASMKeys.CondLifeStageYoungScopeTip).Translate(NameOf(stage));', 'public override string? ScopeTip => null;'],
  // The file conversion of the rule loses the stage.
  P1: [ruleConverter, 'protected override LifeStageRulePreset ToDto(V2LifeStageRulePreset file) => new() { Has = file.Has, LifeStage = file.LifeStage };', 'protected override LifeStageRulePreset ToDto(V2LifeStageRulePreset file) => new() { Has = file.Has };'],
  // The rule from a preset ignores the stage's name.
  P2: [rule, 'stage = preset.LifeStage == null ? null : (LifeStageDef?)GenDefDatabase.GetDef(typeof(LifeStageDef), preset.LifeStage, false);', 'stage = null;'],
};

if (root && id === '--list') {
  console.log(Object.keys(mutations).join(' '));
  process.exit(0);
}

if (!root || !mutations[id]) {
  console.error(`usage: node mutate-life-stage.js <worktree> <${Object.keys(mutations)[0]}..${Object.keys(mutations).at(-1)}> | --list`);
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

fs.writeFileSync(full, text.replace(from, to));
console.log(`${id}: ${path.basename(file)}: ${found.trim().slice(0, 90).replace(/\r?\n\s*/g, ' ')} -> ${to.trim() ? to.trim().slice(0, 70).replace(/\r?\n\s*/g, ' ') : '(removed)'}`);
