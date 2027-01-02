// Breaks one condition of the special-rules code on purpose: a harness that stays green on a broken build is no
// check. The caller backs the files up and restores them.
//   node mutate-conditions.js <worktree> <M1..M34>
const fs = require('fs');
const path = require('path');

const [root, id] = process.argv.slice(2);
const core = 'Source/AnimalSlaughterManager/';
const ats = 'Source/AnimalSlaughterManager.Integrations.AnimalTraitsSystem/';
const set = core + 'Settings/KindSettings/SpecialSettings/SpecialRulesSet.cs';
const rule = core + 'Settings/KindSettings/SpecialSettings/Rules/ConditionSpecialRule.cs';
const legacy = ats + 'Legacy/TraitProtectRule.cs';
const kind = core + 'Settings/KindSettings/KindSettings.cs';
const builder = core + 'Slaughter/SlaughterListBuilder.cs';
const repository = core + 'Presets/PresetRepository.cs';
const tab = core + 'AnimalsTab/SlaughterManager/KindSlaughterSettings/Tabs/SpecialSettings/';
const pregnancy = core + 'Settings/KindSettings/SpecialSettings/Conditions/Pregnancy/PregnancyConditionOptionsSource.cs';
const unconditional = core + 'Settings/KindSettings/SpecialSettings/Conditions/Unconditional/UnconditionalCondition.cs';
const unconditionalSource = core + 'Settings/KindSettings/SpecialSettings/Conditions/Unconditional/UnconditionalConditionOptionsSource.cs';
const conditionClass = core + 'Settings/KindSettings/SpecialSettings/Conditions/SpecialListCondition.cs';
const registration = core + 'Settings/KindSettings/SpecialSettings/SpecialSettingsRegistration.cs';
const conditionSource = tab + 'ConditionSpecialRulesSource.cs';

// Each mutation: the file and the one line to break (a literal that must be found once, or a regular expression).
// M4 and M6 break WithConditions, the rules that take a replaced condition's place: they broke ConditionReplacements.cs
// until that file went with its refactor (5edbb8a).
const mutations = {
    M1: [set, ['            rules = [.. rules.Select(LegacySavedSpecialRules.ToCurrent)];', '            _ = rules.Select(LegacySavedSpecialRules.ToCurrent).ToList();']],
    M2: [rule, ['Scribe_Deep.Look(ref condition, "condition");', 'Scribe_Deep.Look(ref condition, "cond");']],
    M3: [legacy, ['condition = new TraitCondition { has = true, trait = trait },', 'condition = new TraitCondition { has = false, trait = trait },']],
    M4: [rule, ['var copy = (ConditionSpecialRule)Copy();', 'var copy = this;']],
    M5: [rule, [/^        && genderScope\.Matches\(pawn\)\r?\n/m, '']],
    M6: [rule, [/^            copy\.condition = condition;\r?\n/m, '']],
    // M7 and M8 drop the filter that leaves out a rule whose condition named a def this game lacks — the list's preset
    // and the kind's (special-conditions-check, «Неразрешившиеся def'ы в пресете»).
    M7: [set, ['OfType<T>().Where(r => !r.HasNullDef && r.WorksForKind(kind))];', 'OfType<T>().Where(r => r.WorksForKind(kind))];']],
    M8: [kind, ['ToProtectRule()).Where(r => !r.HasNullDef && r.WorksForKind(kind))];', 'ToProtectRule()).Where(r => r.WorksForKind(kind))];']],
    // M9-M12 break the slaughter list's keeping of the protected animals, M13 the pregnancy entry of the add menus,
    // M14 and M15 the kind's slice of a preset, M16 and M17 the tab's notices and the add menus of its lists, M18 and
    // M19 the pregnancy entry itself and the rule it adds, M20 the asking of the sources for the entries of the tab's
    // add menus, M21 the protection of an animal under two rules, M22 the force-cull rules' filling of the slaughter
    // list (special-conditions-check, «Несколько правил», «Защищённых не бьют», «Защита сильнее»,
    // «Пункт «Беременность» меню условий», «Срез из пресета вида», «Общая вкладка»).
    M9: [builder, [/^        && !IndividualProtectionHelper\.IsProtected\(pawn\)\r?\n        && !protectedPawns\.Contains\(pawn\);/m, '        && !IndividualProtectionHelper.IsProtected(pawn);']],
    M10: [builder, ['bucket.ProtectedCount++;', 'bucket.ProtectedCount += 2;']],
    M11: [builder, ['CanAutoSlaughterNow(pawn, protectedPawns) && rules.Any(r => r.Matches(pawn))', 'AutoSlaughterManager.CanAutoSlaughterNow(pawn) && rules.Any(r => r.Matches(pawn))']],
    M12: [builder, ['int protectedTotal = protectedPawns.Count(pawn => pawn.def == config.animal);', 'int protectedTotal = 0;']],
    M13: [pregnancy, ['if (KindSexHelper.CanGetPregnant(animalDef))', 'if (true)']],
    M14: [repository, ['var rules = list == SpecialListKind.Protect ? kind?.ProtectRules : kind?.ForceCullRules;', 'var rules = list == SpecialListKind.Protect ? kind?.ForceCullRules : kind?.ProtectRules;']],
    M15: [repository, ['ReadAllKindsSettings(file)?.Kinds.FirstOrDefault(k => k.AnimalDefName == targetDef.defName);', 'ReadAllKindsSettings(file)?.Kinds.FirstOrDefault();']],
    M16: [tab + 'SpecialSettingsTab.cs', ['.Where(source => !source.Available)', '']],
    M17: [tab + 'SpecialRulesListSection.cs', ['.Where(source => source.Available)', '']],
    M18: [pregnancy, [/^ {12}options\.Add\(new FloatMenuOption\(ASMKeys\.CondGeneralPregnancy\.Translate\(\), \(\) => addCondition\(new PregnancyCondition \{ has = true \}\)\)\);\r?\n/m, '']],
    M19: [pregnancy, ['addCondition(new PregnancyCondition { has = true })', 'addCondition(new PregnancyCondition { has = false })']],
    M20: [tab + 'SpecialRulesListSection.cs', [/^ {12}source\.AddRuleOptions\(options, rules\.List, animalDef, added => rules\.Add\(added\.OfType<T>\(\)\)\);\r?\n/m, '']],
    M21: [builder, ['result.AddRange(rule.SelectProtected(kindPawns));', 'result.AddRange(rule.SelectProtected(kindPawns.Where(p => !result.Contains(p)).ToList()));']],
    M22: [builder, [/^ {20}slaughterList\.Add\(pawn\);\r?\n/m, '']],
    // M23-M28 break the condition without a trait: its test, its sexes — the base's line of the sexes a condition
    // takes, now that the condition without a trait takes Any too (the same break as M26 of mutate-scope), its entry
    // for a kind without a sex, its going to both lists (M26: the marked sources are left out of the force-cull menus —
    // asked of MarkedSource, the stand-in of the harness), the tip without the line about the click, its registration
    // (special-conditions-check, «whom a rule matches», «Защищённых не бьют», «Защита сильнее», «Правило обязательного
    // забоя», «Условие без черты», «Условие — отдельное правило особых списков», «Общая вкладка»; condition-scope-check —
    // the order of the sources).
    M23: [unconditional, ['public override bool Matches(Pawn? pawn) => pawn != null;', 'public override bool Matches(Pawn? pawn) => false;']],
    M24: [conditionClass, ['    public virtual IReadOnlyList<GenderScope> GenderScopes => ConditionConstants.AnyGenderScope;', '    public virtual IReadOnlyList<GenderScope> GenderScopes => [GenderScope.Male, GenderScope.Female];']],
    M25: [unconditionalSource, ['        options.Add(new FloatMenuOption(ASMKeys.CondGeneralUnconditional.Translate(), () => addCondition(new UnconditionalCondition())));', '        if (!KindSexHelper.IsSexless(animalDef)) options.Add(new FloatMenuOption(ASMKeys.CondGeneralUnconditional.Translate(), () => addCondition(new UnconditionalCondition())));']],
    M26: [conditionSource, [/^ {16}continue;\r?\n/m, '']],
    M27: [conditionSource, ['if (rule.condition is { HasVariant: false })', 'if (rule.condition is { HasVariant: true })']],
    M28: [registration, [/^ {8}ServiceRegistry\.Add<IConditionOptionsSource>\(new UnconditionalConditionOptionsSource\(\)\);\r?\n/m, '']],
    // M29 and M30 break the leaving out of a force-cull rule of a marked condition when a list is read — from a file or
    // a preset and from a save. No condition of the mod is marked now (the condition without a trait goes to both lists),
    // so the rule is MarkedCondition's, the stand-in of the harness (special-conditions-check, «Условие — отдельное
    // правило особых списков»: a file made by hand).
    M29: [set, ['        rules.RemoveAll(r => r is ConditionSpecialRule { condition: { IsProtectOnly: true } });', '']],
    M30: [kind, [/^ {8}specialRules\.forceCullRules\.RemoveProtectOnlyRules\(kind\);\r?\n/m, '']],
    // M31 and M32 break the condition's having no variant and the line in the log about a force-cull rule of a marked
    // condition left out when a list is read (special-conditions-check, «Условие без черты» and «Условие — отдельное правило
    // особых списков»; M31 also reddens condition-scope-check, «it has no variant»).
    M31: [unconditional, ['public override bool HasVariant => false;', 'public override bool HasVariant => true;']],
    M32: [set, [/^ {12}LogHelper\.Message\(map, .*is left out .*\);\r?\n/m, '']],
    // M33 gives the condition without a trait back the flag of the protection list's alone while its source stays unmarked:
    // the line of the flag itself went with its going to both lists (the mutation used to turn that line false). This
    // runner asks special-conditions-check alone, and it catches the mutant there: the rule of the force-cull list is
    // left out at reading again. The same flag against the mark of its source is checked by condition-scope-check
    // («a marked source brings conditions, all IsProtectOnly»), whose runner is mutate-scope: there the same mutation is M27.
    M33: [unconditional, [/^ {4}public override bool Matches\(Pawn\? pawn\) => pawn != null;\r?\n/m, '    public override bool Matches(Pawn? pawn) => pawn != null;\n    public override bool IsProtectOnly => true;\n']],
    // M34 breaks the order of the sources: the entry leaves the first place of the add and replace menus, staying in
    // them (special-conditions-check, the first entries of the add menu of the protection list and of the replace menu).
    M34: [registration, [/^ {8}ServiceRegistry\.Add<IConditionOptionsSource>\(new UnconditionalConditionOptionsSource\(\)\);\r?\n {8}ServiceRegistry\.Add<IConditionOptionsSource>\(new PregnancyConditionOptionsSource\(\)\);\r?\n/m, '        ServiceRegistry.Add<IConditionOptionsSource>(new PregnancyConditionOptionsSource());\n        ServiceRegistry.Add<IConditionOptionsSource>(new UnconditionalConditionOptionsSource());\n']],
};

if (!root || !mutations[id]) {
    console.error('usage: node mutate-conditions.js <worktree> <M1..M34>');
    process.exit(2);
}

const [file, [from, to]] = mutations[id];
const full = path.join(root, file);
const source = fs.readFileSync(full, 'utf8');
const count = from instanceof RegExp ? (source.match(new RegExp(from.source, `g${from.flags.replace('g', '')}`)) ?? []).length : source.split(from).length - 1;

if (count !== 1) {
    console.error(`${id}: the line to break is found ${count} times in ${file}, expected once`);
    process.exit(1);
}

fs.writeFileSync(full, source.replace(from, to));
console.log(`${id}: ${file.split('/').pop()}: ${(from.source ?? from).trim()} -> ${to.trim() || '(removed)'}`);
