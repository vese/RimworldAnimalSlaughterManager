// Breaks one condition of the hediff-groups code on purpose: a harness that stays green on a broken build is no
// check. The caller backs the files up and restores them.
//   node mutate-hediff.js <worktree> <M1..M79> [--ids|--file]  breaks the line
//   node mutate-hediff.js <worktree> <M1..M79> --file  prints the worktree-relative file it breaks
const fs = require('fs');
const path = require('path');

const [root, id, mode] = process.argv.slice(2);
const core = 'Source/AnimalSlaughterManager/';
const ats = 'Source/AnimalSlaughterManager.Integrations.AnimalTraitsSystem/';
const rules = core + 'Settings/KindSettings/KindPrioritySettings/Rules/Hediff/';
const conditions = core + 'Settings/KindSettings/SpecialSettings/Conditions/';
const group = core + 'Settings/KindSettings/KindPrioritySettings/Validation/Validators/ClosureValidator/HediffSetRuleGroup.cs';
const ruleGroup = core + 'Settings/KindSettings/KindPrioritySettings/Validation/Validators/ClosureValidator/RuleGroup.cs';
const naming = core + 'Settings/KindSettings/KindPrioritySettings/Validation/RuleNamingHelper.cs';

// Each mutation: the file and the one line to break (found once). The caller backs the files up and restores them.
// M1-M4, M8-M13, M17, M18, M20 break the rules by hediffs; M14-M16 and M42-M49, M72, M73 the closure of a hediff kind;
// M50-M52, M69-M71 the rule groups; M53-M55, M64, M66, M68 the pregnancy's claim, the disease a preset names, and the «any»
// rule's kind. M74-M79 the names of rules in the validation messages — the caption of the rule's row and its number
// (ASM-0019). M21-M37, M56-M63, M65, M67 break the hediff conditions of the special lists, which hold code of their own:
// each of them is the twin of a rule's mutation. A «from» ending in a newline takes the file's own line ending.
const mutations = {
    M1: [rules + 'HediffKindExtensions.cs', ['typeof(Hediff_Injury).IsAssignableFrom(hediffClass) || typeof(Hediff_MissingPart).IsAssignableFrom(hediffClass)', 'typeof(Hediff_Injury).IsAssignableFrom(hediffClass)']],
    M2: [rules + 'HediffKindExtensions.cs', ['return hediff.countsAsAddedPartOrImplant ? HediffKind.Implant : HediffKind.Effect;', 'return HediffKind.Effect;']],
    M3: [rules + 'HediffPriorityRule.cs', ['?.HasHediff(hediff) ?? false) == has;', '?.HasHediff(hediff) ?? false) != has;']],
    M4: [rules + 'HediffAnyPriorityRule.cs', ['HediffAnyKind.Injury => hediff.def.GetKind() == HediffKind.Injury && !IsLasting(hediff),', 'HediffAnyKind.Injury => hediff.def.GetKind() == HediffKind.Injury,']],
    M38: [rules + 'HediffAnyPriorityRule.cs', ['HediffAnyKind.LastingInjury => hediff.def.GetKind() == HediffKind.Injury && IsLasting(hediff),', 'HediffAnyKind.LastingInjury => hediff.def.GetKind() == HediffKind.Injury,']],
    M39: [rules + 'HediffAnyPriorityRule.cs', ['_ => hediff.def.GetKind() == HediffKind.Implant,', '_ => true,']],
    M40: [rules + 'HediffAnyPriorityRule.cs', ['private static bool IsLasting(Hediff hediff) => hediff is Hediff_MissingPart || hediff.IsPermanent();', 'private static bool IsLasting(Hediff hediff) => hediff.IsPermanent();']],
    M41: [rules + 'HediffAnyPriorityRule.cs', ['private static bool IsLasting(Hediff hediff) => hediff is Hediff_MissingPart || hediff.IsPermanent();', 'private static bool IsLasting(Hediff hediff) => hediff is Hediff_MissingPart;']],
    M55: [rules + 'HediffAnyPriorityRule.cs', ['if (kind is not (HediffAnyKind.Injury or HediffAnyKind.LastingInjury or HediffAnyKind.Implant))', 'if (false)']],
    M68: [rules + 'HediffAnyPriorityRule.cs', ['HediffAnyKind.Injury or HediffAnyKind.LastingInjury => [typeof(InjuryRuleGroup)],', 'HediffAnyKind.Injury => [typeof(InjuryRuleGroup)],']],
    M8: [rules + 'HediffMenuDefs.cs', ['hediff.GetKind() == kind && !claimed.Contains(hediff.defName)', 'hediff.GetKind() == kind']],
    M9: [rules + 'HediffMenuDefs.cs', ['hediff.GetKind() == kind && !claimed.Contains(hediff.defName)', '!claimed.Contains(hediff.defName)']],
    M10: [rules + 'HediffDisplay.cs', ['var key = (Kind: hediff.GetKind(), Label:', 'var key = (Kind: HediffKind.Effect, Label:']],
    M11: [rules + 'HediffDisplay.cs', ['if (owner != all)', 'if (owner == all)']],
    M12: [rules + 'HediffRuleOptionsSource.cs', ['OpenSubmenu(HediffKind.Implant, hediff => addRule(new HediffPriorityRule', 'OpenSubmenu(HediffKind.Injury, hediff => addRule(new HediffPriorityRule']],
    M66: [rules + 'HediffRuleOptionsSource.cs', ['kind = HediffAnyKind.LastingInjury }));', 'kind = HediffAnyKind.Injury }));']],
    M13: [core + 'Settings/KindSettings/KindPrioritySettings/KindPrioritySettingsRegistration.cs', ['        RuleConverters.Add<IV2PriorityRuleConverter>(new V2HediffAnyRuleConverter());\n', '']],
    M64: [core + 'Settings/KindSettings/KindPrioritySettings/KindPrioritySettingsRegistration.cs', ['        ServiceRegistry.Add<IRuleDefsSource>(new PregnancyRuleDefsSource());\n', '']],
    M53: [core + 'Settings/KindSettings/KindPrioritySettings/Rules/Pregnancy/PregnancyRuleDefsSource.cs', ['typeof(Hediff_Pregnant).IsAssignableFrom(hediff.hediffClass))];', 'false)];']],
    M54: [rules + 'HediffPriorityRule.cs', ['if (hediff != null && hediff.GetKind() == HediffKind.Disease)', 'if (false)']],
    M17: [rules + 'Presets/V2HediffRuleConverter.cs', ['Hediff = file.Hediff', 'Hediff = null']],
    M18: [ats + 'Settings/KindSettings/KindPrioritySettings/Rules/Trait/TraitRuleDefsSource.cs', ['Defs => AtsApi.KnownTraitDefs;', 'Defs => [];']],
    M20: [rules + 'HediffPriorityRule.cs', ['HediffKind.Injury => [typeof(InjuryRuleGroup)],', 'HediffKind.Injury => [typeof(ImplantRuleGroup)],']],
    M14: [group, ['if (has.Keys.Concat(notHas.Keys).Any(d => Carries(d) && Lacks(d)) || Parts().Any(part => In(part) && Out(part)))', 'if (Parts().Any(part => In(part) && Out(part)))']],
    M15: [group, ['if (has.Keys.Concat(notHas.Keys).Any(d => Carries(d) && Lacks(d)) || Parts().Any(part => In(part) && Out(part)))', 'if (has.Keys.Concat(notHas.Keys).Any(d => Carries(d) && Lacks(d)))']],
    M16: [group, ['return own.Concat(leftByClaims).All(HasPartToLieIn);', 'return true;']],
    M42: [group, ['Parts().Where(part => CanLieIn(hediff, part)).Any(part => !Out(part))', 'Parts().Any(part => !Out(part))']],
    M43: [group, ['string[] own = byHediff is { Has: true } named ? [named.Hediff] : [];', 'string[] own = [];']],
    M73: [group, ['var leftByClaims = notHas.Where(pair => Active(pair.Value)).Select(pair => pair.Key);', 'var leftByClaims = Enumerable.Empty<string>();']],
    M44: [group, ['bool In(int part) => byPart == (part, true) || Active(outClaim[part]);', 'bool In(int part) => Active(outClaim[part]);']],
    M45: [group, ['bool Out(int part) => byPart == (part, false) || Active(inClaim[part]);', 'bool Out(int part) => Active(inClaim[part]);']],
    M46: [group, ['bool Lacks(string hediff) => byHediff == (hediff, false) || (has.TryGetValue(hediff, out var hasClaim) && Active(hasClaim));', 'bool Lacks(string hediff) => has.TryGetValue(hediff, out var hasClaim) && Active(hasClaim);']],
    M47: [group, ['bool Carries(string hediff) => byHediff == (hediff, true) || (notHas.TryGetValue(hediff, out var notClaim) && Active(notClaim));', 'bool Carries(string hediff) => notHas.TryGetValue(hediff, out var notClaim) && Active(notClaim);']],
    M48: [group, ['            if (!IsAnimalLeft(null))\n', '            if (false)\n']],
    M49: [group, ['if (!IsAnimalLeft(null, byHediff, byPart))', 'if (false)']],
    M50: [rules + 'Validation/InjuryRuleGroup.cs', ['any.kind == HediffAnyKind.LastingInjury ? Lasting : Healing', 'any.kind == HediffAnyKind.LastingInjury ? Healing : Healing']],
    M51: [rules + 'Validation/InjuryRuleGroup.cs', ['protected override int PartCount => 2;', 'protected override int PartCount => 1;']],
    M69: [rules + 'Validation/InjuryRuleGroup.cs', ['if (part == Lasting)', 'if (part == Healing)']],
    M70: [rules + 'Validation/InjuryRuleGroup.cs', ['return !isMissing;', 'return true;']],
    M71: [rules + 'Validation/InjuryRuleGroup.cs', ['typeof(Hediff_MissingPart).IsAssignableFrom(hediffClass)', 'typeof(Hediff_Injury).IsAssignableFrom(hediffClass)']],
    M72: [group, ['(byAny.In ? inClaim : outClaim)[byAny.Part] = index;', '(byAny.In ? outClaim : inClaim)[byAny.Part] = index;']],
    M74: [naming, ['ASMKeys.ValidationRuleRef.Translate(rule.Label, index + 1);', 'ASMKeys.ValidationRuleRef.Translate("", index + 1);']],
    M75: [naming, ['Translate(rule.Label, index + 1)', 'Translate(rule.Label, index)']],
    M76: [naming, ['Translate(rule.Label, index + 1)', 'Translate((index + 1).ToString(), rule.Label)']],
    M77: [ruleGroup, ['closers.Distinct().OrderBy(n => n)', 'closers.Distinct()']],
    M78: [ruleGroup, ['RuleNamingHelper.GetNameWithNumber(rulesByIndex[n], n)', 'RuleNamingHelper.GetNameWithNumber(rulesByIndex[index], index)']],
    M79: [core + 'Settings/KindSettings/KindPrioritySettings/Validation/Validators/DuplicateValidator.cs', ['RuleNamingHelper.GetNameWithNumber(second, secondIndex)', 'RuleNamingHelper.GetNameWithNumber(first, firstIndex)']],
    M52: [rules + 'Validation/ImplantRuleGroup.cs', ['(Part: 0, In: any.has)', '(Part: 0, In: !any.has)']],
    M21: [conditions + 'Hediff/HediffConditionKinds.cs', ['typeof(Hediff_Injury).IsAssignableFrom(hediffClass) || typeof(Hediff_MissingPart).IsAssignableFrom(hediffClass)', 'typeof(Hediff_Injury).IsAssignableFrom(hediffClass)']],
    M22: [conditions + 'Hediff/HediffConditionKinds.cs', ['return hediff.countsAsAddedPartOrImplant ? HediffConditionKind.Implant : HediffConditionKind.Effect;', 'return HediffConditionKind.Effect;']],
    M56: [conditions + 'Hediff/HediffConditionKinds.cs', ['if (hediff.makesSickThought)', 'if (false)']],
    M23: [conditions + 'Hediff/HediffCondition.cs', ['?.HasHediff(hediff) ?? false) == has;', '?.HasHediff(hediff) ?? false) != has;']],
    M62: [conditions + 'Hediff/HediffCondition.cs', ['if (hediff != null && HediffConditionKinds.GetKind(hediff) == HediffConditionKind.Disease)', 'if (false)']],
    M24: [conditions + 'Hediff/HediffAnyCondition.cs', ['HediffAnyConditionKind.Injury => HediffConditionKinds.GetKind(hediff.def) == HediffConditionKind.Injury && !IsLasting(hediff),', 'HediffAnyConditionKind.Injury => HediffConditionKinds.GetKind(hediff.def) == HediffConditionKind.Injury,']],
    M57: [conditions + 'Hediff/HediffAnyCondition.cs', ['HediffAnyConditionKind.LastingInjury => HediffConditionKinds.GetKind(hediff.def) == HediffConditionKind.Injury && IsLasting(hediff),', 'HediffAnyConditionKind.LastingInjury => HediffConditionKinds.GetKind(hediff.def) == HediffConditionKind.Injury,']],
    M58: [conditions + 'Hediff/HediffAnyCondition.cs', ['_ => HediffConditionKinds.GetKind(hediff.def) == HediffConditionKind.Implant,', '_ => true,']],
    M59: [conditions + 'Hediff/HediffAnyCondition.cs', ['private static bool IsLasting(Hediff hediff) => hediff is Hediff_MissingPart || hediff.IsPermanent();', 'private static bool IsLasting(Hediff hediff) => hediff.IsPermanent();']],
    M60: [conditions + 'Hediff/HediffAnyCondition.cs', ['private static bool IsLasting(Hediff hediff) => hediff is Hediff_MissingPart || hediff.IsPermanent();', 'private static bool IsLasting(Hediff hediff) => hediff is Hediff_MissingPart;']],
    M32: [conditions + 'Hediff/HediffAnyCondition.cs', ['if (kind is not (HediffAnyConditionKind.Injury or HediffAnyConditionKind.LastingInjury or HediffAnyConditionKind.Implant))', 'if (false)']],
    M25: [conditions + 'Hediff/HediffConditionLabels.cs', ['var key = (Kind: HediffConditionKinds.GetKind(hediff), Label:', 'var key = (Kind: HediffConditionKind.Effect, Label:']],
    M26: [conditions + 'Hediff/HediffConditionLabels.cs', ['if (owner != all)', 'if (owner == all)']],
    M27: [conditions + 'Hediff/HediffConditionOptionsSource.cs', ['OpenSubmenu(HediffConditionKind.Implant, hediff => addCondition(new HediffCondition', 'OpenSubmenu(HediffConditionKind.Injury, hediff => addCondition(new HediffCondition']],
    M67: [conditions + 'Hediff/HediffConditionOptionsSource.cs', ['kind = HediffAnyConditionKind.LastingInjury })));', 'kind = HediffAnyConditionKind.Injury })));']],
    M28: [core + 'Settings/KindSettings/SpecialSettings/SpecialSettingsRegistration.cs', ['        ServiceRegistry.Add<IConditionOptionsSource>(new HediffConditionOptionsSource());\n', '']],
    M29: [core + 'Settings/KindSettings/SpecialSettings/SpecialSettingsRegistration.cs', ['        RuleConverters.Add<IV2ConditionConverter>(new V2HediffAnyConditionConverter());\n', '']],
    M65: [core + 'Settings/KindSettings/SpecialSettings/SpecialSettingsRegistration.cs', ['        ServiceRegistry.Add<IConditionDefsSource>(new PregnancyConditionDefsSource());\n', '']],
    M63: [conditions + 'Pregnancy/PregnancyConditionDefsSource.cs', ['typeof(Hediff_Pregnant).IsAssignableFrom(hediff.hediffClass))];', 'false)];']],
    M30: [conditions + 'Hediff/HediffConditionDefs.cs', ['.OrderBy(hediff => hediff.LabelCap.ToString())', '']],
    M31: [conditions + 'Hediff/HediffConditionDefs.cs', ['HediffConditionKinds.GetKind(hediff) == kind && !claimed.Contains(hediff.defName)', 'HediffConditionKinds.GetKind(hediff) == kind']],
    M61: [conditions + 'Hediff/HediffConditionDefs.cs', ['HediffConditionKinds.GetKind(hediff) == kind && !claimed.Contains(hediff.defName)', '!claimed.Contains(hediff.defName)']],
    M33: [ats + 'Settings/KindSettings/SpecialSettings/Conditions/Trait/TraitConditionDefsSource.cs', ['Defs => AtsApi.KnownTraitDefs;', 'Defs => [];']],
    M34: [ats + 'AnimalTraitsSystemRegistration.cs', ['        ServiceRegistry.Add<IConditionDefsSource>(new TraitConditionDefsSource());\n', '']],
    M35: [conditions + 'Hediff/HediffCondition.cs', ['public override bool HasNullDef => hediff == null;', 'public override bool HasNullDef => false;']],
    M36: [conditions + 'Hediff/HediffCondition.cs', ['protected override void ChangeVariantInternal() => has = !has;', 'protected override void ChangeVariantInternal() { }']],
    M37: [conditions + 'Hediff/HediffAnyCondition.cs', ['protected override void ChangeVariantInternal() => has = !has;', 'protected override void ChangeVariantInternal() { }']],
};
if (id === '--ids') {
    // The ids of the table, for the runner.
    console.log(Object.keys(mutations).sort((a, b) => Number(a.slice(1)) - Number(b.slice(1))).join(' '));
    process.exit(0);
}

if (!root || !mutations[id]) {
    console.error('usage: node mutate-hediff.js <worktree> <M1..M79> [--file] | --ids');
    process.exit(2);
}

const [file, [from, to]] = mutations[id];

if (mode === '--file') {
    console.log(file);
    process.exit(0);
}

const full = path.join(root, file);
const source = fs.readFileSync(full, 'utf8');
const eol = source.includes('\r\n') ? '\r\n' : '\n';
const needle = from.endsWith('\n') ? from.slice(0, -1) + eol : from;
const count = source.split(needle).length - 1;

if (count !== 1) {
    console.error(`${id}: the line to break is found ${count} times in ${file}, expected once`);
    process.exit(1);
}

fs.writeFileSync(full, source.replace(needle, to));
console.log(`${id}: ${file.split('/').pop()}: ${from.trim().slice(0, 90)} -> ${to.trim().slice(0, 60) || '(removed)'}`);
