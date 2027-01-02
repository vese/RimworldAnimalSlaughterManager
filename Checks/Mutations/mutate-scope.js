// Breaks one line of "a special rule's scope follows its condition" and of "a condition is a rule of the special
// lists' own" on purpose: a harness that stays green on a broken build is no check. The caller backs the files up and
// restores them.
//   node mutate-scope.js <worktree> <M1..M29>
const fs = require('fs');
const path = require('path');

const [root, id] = process.argv.slice(2);
const special = 'Source/AnimalSlaughterManager/Settings/KindSettings/SpecialSettings/';
const conditions = special + 'Conditions/';
const pregnancy = conditions + 'Pregnancy/PregnancyCondition.cs';
const conditionClass = conditions + 'SpecialListCondition.cs';
const conditionRule = special + 'Rules/ConditionSpecialRule.cs';
const set = special + 'SpecialRulesSet.cs';
const kind = 'Source/AnimalSlaughterManager/Settings/KindSettings/KindSettings.cs';
const registration = special + 'SpecialSettingsRegistration.cs';
const traitSet = 'Source/AnimalSlaughterManager.Integrations.AnimalTraitsSystem/Settings/KindSettings/SpecialSettings/Conditions/Trait/TraitGeneralCondition.cs';
const trait = 'Source/AnimalSlaughterManager.Integrations.AnimalTraitsSystem/Settings/KindSettings/SpecialSettings/Conditions/Trait/TraitCondition.cs';
const unconditional = conditions + 'Unconditional/UnconditionalCondition.cs';

// Each mutation: the file and the one line to break (a literal that must be found once).
const mutations = {
    M1: [pregnancy, ['    public override IReadOnlyList<AgeScope> AgeScopes => adultScopes;', '    public override IReadOnlyList<AgeScope> AgeScopes => ConditionConstants.AnyAgeScope;']],
    M2: [pregnancy, ['    public override IReadOnlyList<GenderScope> GenderScopes => femaleScopes;', '    public override IReadOnlyList<GenderScope> GenderScopes => ConditionConstants.AnyGenderScope;']],
    M3: [conditionRule, ['        rule.FitScope();\n', '']],
    M4: [conditionRule, ['            copy.FitScope(kind);\n', '']],
    M5: [conditionRule, ['            yield return copy;\n', '            yield return copy;\n            yield break;\n']],
    M6: [set, ['        FitScopes(kind);\n', '']],
    M7: [set, ['            FitScopes();\n', '']],
    M8: [set, ['foreach (var rule in rules.OfType<ConditionSpecialRule>())', 'foreach (var rule in Enumerable.Empty<ConditionSpecialRule>())']],
    M9: [kind, ['        specialRules.FitScopes(kind);\n', '']],
    // A condition is a rule of the special lists' own: a rule without a readable condition, or whose condition lost
    // its def, is dropped; the rule without a condition still has the widest scope; a condition takes every scope
    // unless it narrows it, and a condition that takes none is as one that takes every.
    M10: [conditionRule, ['    public bool HasNullDef => condition is null || condition.HasNullDef;', '    public bool HasNullDef => false;']],
    M11: [conditionRule, ['    public bool HasNullDef => condition is null || condition.HasNullDef;', '    public bool HasNullDef => condition is null;']],
    M12: [conditionClass, ['    public virtual IReadOnlyList<AgeScope> AgeScopes => ConditionConstants.AnyAgeScope;', '    public virtual IReadOnlyList<AgeScope> AgeScopes => [AgeScope.Adult];']],
    M13: [conditionRule, ['condition?.AgeScopes is { Count: > 0 } ages ? ages : ConditionConstants.AnyAgeScope;', 'condition?.AgeScopes is { } ages ? ages : ConditionConstants.AnyAgeScope;']],
    M14: [conditions + 'Bond/BondCondition.cs', ['    protected override void ChangeVariantInternal() => has = !has;', '    protected override void ChangeVariantInternal() => has = true;']],
    M15: [conditions + 'Disease/DiseaseCondition.cs', ['?? false) == has;', '?? false) != has;']],
    // A condition tests, names and switches by its own code: its add entries are registered, a rule narrows it to an
    // age group and a sex, the training level and the trait set each keep their own logic — a copy that went its own
    // way from the rule of the priority lists of its kind is seen here.
    M16: [conditions + 'Training/TrainingGeneralCondition.cs', ['        TrainingGeneralType.Partial => HasAnyTraining(pawn) && !AllTrained(pawn),', '        TrainingGeneralType.Partial => HasAnyTraining(pawn),']],
    M17: [traitSet, ['            TraitType.Positive => TraitType.Negative,', '            TraitType.Positive => TraitType.Both,']],
    M18: [traitSet, ['        TraitType.Positive => HasTrait(pawn, false) == has,', '        TraitType.Positive => HasTrait(pawn, true) == has,']],
    M19: [registration, ['        ServiceRegistry.Add<IConditionOptionsSource>(new BondConditionOptionsSource());\n', '']],
    M20: [pregnancy, ['    public override string? ScopeTip => ASMKeys.CondPregnantScopeTip.Translate();', '    public override string? ScopeTip => null;']],
    M21: [conditionRule, ['condition?.GenderScopes is { Count: > 0 } sexes ? sexes : ConditionConstants.AnyGenderScope;', 'condition?.GenderScopes is { } sexes ? sexes : ConditionConstants.AnyGenderScope;']],
    M22: [conditionRule, ['        && ageScope.Matches(pawn)\n', '']],
    // The color a condition hands its row for the label (ASM-0024): the trait's own for a trait condition, white for
    // every other, and the rule hands it on — the color lost again, tinted for all, or not passed to the row.
    M23: [trait, ['    public override Color LabelColor => TraitDisplay.GetColor(trait);', '    public override Color LabelColor => Color.white;']],
    M24: [conditionClass, ['    public virtual Color LabelColor => Color.white;', '    public virtual Color LabelColor => Color.gray;']],
    M25: [conditionRule, ['    public Color LabelColor => condition?.LabelColor ?? Color.white;', '    public Color LabelColor => Color.white;']],
    // The sexes of the condition without a trait are the base's line now that it takes Any: with the base's Any gone,
    // a new rule of it starts with the males and a rule that came with Any loses it (condition-scope-check, «scopes»;
    // special-conditions-check, «Условие без черты»).
    M26: [conditionClass, ['    public virtual IReadOnlyList<GenderScope> GenderScopes => ConditionConstants.AnyGenderScope;', '    public virtual IReadOnlyList<GenderScope> GenderScopes => [GenderScope.Male, GenderScope.Female];']],
    // The mark of a source (IProtectOnlyConditionSource) and the flag of the conditions it brings (SpecialListCondition.IsProtectOnly)
    // must agree (condition-scope-check, «menu | a marked source brings conditions», «menu | a source without the mark brings
    // conditions»): the condition without a trait carries no flag of its own now that it goes to both lists — M27 gives it the
    // flag of the protection list's alone while its source stays unmarked — and the condition of pregnancy, which takes the
    // flag false from the base class, must not take it. The same mutation as M27 is M33 of mutate-conditions.js, whose runner
    // asks special-conditions-check alone.
    M27: [unconditional, ['    public override bool Matches(Pawn? pawn) => pawn != null;\n', '    public override bool Matches(Pawn? pawn) => pawn != null;\n    public override bool IsProtectOnly => true;\n']],
    M28: [pregnancy, ['    public override bool Matches(Pawn? pawn) => PregnancyAndEggUtility.IsPregnantOrCarryingEgg(pawn) == has;\n', '    public override bool Matches(Pawn? pawn) => PregnancyAndEggUtility.IsPregnantOrCarryingEgg(pawn) == has;\n    public override bool IsProtectOnly => true;\n']],
    // M29 breaks the order of the sources: the entry of the condition without a trait leaves the first place of the
    // menus, staying in them (condition-scope-check, «menu | the add menu's conditions»).
    M29: [registration, ['        ServiceRegistry.Add<IConditionOptionsSource>(new UnconditionalConditionOptionsSource());\n        ServiceRegistry.Add<IConditionOptionsSource>(new PregnancyConditionOptionsSource());\n', '        ServiceRegistry.Add<IConditionOptionsSource>(new PregnancyConditionOptionsSource());\n        ServiceRegistry.Add<IConditionOptionsSource>(new UnconditionalConditionOptionsSource());\n']],
};

if (!root || !mutations[id]) {
  console.error('usage: node mutate-scope.js <worktree> <M1..M29>');
    process.exit(2);
}

const [file, [wanted, to]] = mutations[id];
const full = path.join(root, file);
const text = fs.readFileSync(full, 'utf8');
const eol = text.includes('\r\n') ? '\r\n' : '\n';
const from = wanted.replace(/\n/g, eol);
const count = text.split(from).length - 1;

if (count !== 1) {
  console.error(`${id}: the line to break is found ${count} times in ${file}, expected once`);
    process.exit(1);
}

fs.writeFileSync(full, text.replace(from, () => to.replace(/\n/g, eol)));
console.log(`${id}: ${file.split('/').pop()}: ${wanted.trim()} -> ${to.trim() || '(removed)'}`);
