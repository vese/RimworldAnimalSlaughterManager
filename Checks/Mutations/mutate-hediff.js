// Breaks one condition of the hediff-groups code on purpose: a harness that stays green on a broken build is no
// check. The caller backs the files up and restores them.
//   node mutate-hediff.js <worktree> <M1..M140> [--ids|--file]  breaks the line
//   node mutate-hediff.js <worktree> <M1..M140> --file  prints the worktree-relative file it breaks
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
// M90-M103: whether the game lets an implant be given to the kind (ASM-0026) — the helper's answer and what it asks of a
// recipe, the order and the setting's filter of the two implant submenus, the notice of a rule and of a condition, the
// «Implant...» item's own condition; each of them the twin of the other family's.
const mutations = {
    M1: [rules + 'HediffKindExtensions.cs', ['typeof(Hediff_Injury).IsAssignableFrom(hediffClass) || typeof(Hediff_MissingPart).IsAssignableFrom(hediffClass)', 'typeof(Hediff_Injury).IsAssignableFrom(hediffClass)']],
    M2: [rules + 'HediffKindExtensions.cs', ['return hediff.countsAsAddedPartOrImplant ? HediffKind.Implant : HediffKind.Effect;', 'return HediffKind.Effect;']],
    M3: [rules + 'HediffPriorityRule.cs', ['?.HasHediff(hediff) ?? false) == has;', '?.HasHediff(hediff) ?? false) != has;']],
    M4: [rules + 'HediffAnyPriorityRule.cs', ['HediffAnyKind.Injury => hediff.def.GetKind() == HediffKind.Injury && !IsLasting(hediff),', 'HediffAnyKind.Injury => hediff.def.GetKind() == HediffKind.Injury,']],
    M38: [rules + 'HediffAnyPriorityRule.cs', ['HediffAnyKind.LastingInjury => hediff.def.GetKind() == HediffKind.Injury && IsLasting(hediff),', 'HediffAnyKind.LastingInjury => hediff.def.GetKind() == HediffKind.Injury,']],
    M39: [rules + 'HediffAnyPriorityRule.cs', ['_ => hediff.def.GetKind() == HediffKind.Implant,', '_ => true,']],
    M40: [rules + 'HediffAnyPriorityRule.cs', ['private static bool IsLasting(Hediff hediff) => hediff is Hediff_MissingPart || hediff.IsPermanent();', 'private static bool IsLasting(Hediff hediff) => hediff.IsPermanent();']],
    M41: [rules + 'HediffAnyPriorityRule.cs', ['private static bool IsLasting(Hediff hediff) => hediff is Hediff_MissingPart || hediff.IsPermanent();', 'private static bool IsLasting(Hediff hediff) => hediff is Hediff_MissingPart;']],
    M55: [rules + 'HediffAnyPriorityRule.cs', ['if (kind is not (HediffAnyKind.Injury or HediffAnyKind.LastingInjury or HediffAnyKind.Implant or HediffAnyKind.Infection or HediffAnyKind.MissingPart or HediffAnyKind.Addiction))', 'if (false)']],
    M68: [rules + 'HediffAnyPriorityRule.cs', ['HediffAnyKind.Injury or HediffAnyKind.LastingInjury or HediffAnyKind.MissingPart => [typeof(InjuryRuleGroup)],', 'HediffAnyKind.Injury => [typeof(InjuryRuleGroup)],']],
    M8: [rules + 'HediffMenuDefs.cs', ['hediff.GetKind() == kind && !claimed.Contains(hediff.defName)', 'hediff.GetKind() == kind']],
    M9: [rules + 'HediffMenuDefs.cs', ['hediff.GetKind() == kind && !claimed.Contains(hediff.defName)', '!claimed.Contains(hediff.defName)']],
    M10: [rules + 'HediffDisplay.cs', ['var key = (Kind: hediff.GetKind(), Label:', 'var key = (Kind: HediffKind.Effect, Label:']],
    M11: [rules + 'HediffDisplay.cs', ['if (owner != all)', 'if (owner == all)']],
    M12: [rules + 'HediffRuleOptionsSource.cs', ['OpenSubmenu(HediffKind.Implant, animalDef, hediff => addRule(new HediffPriorityRule', 'OpenSubmenu(HediffKind.Injury, animalDef, hediff => addRule(new HediffPriorityRule']],
    M66: [rules + 'HediffRuleOptionsSource.cs', ['kind = HediffAnyKind.LastingInjury }));', 'kind = HediffAnyKind.Injury }));']],
    M13: [core + 'Settings/KindSettings/KindPrioritySettings/KindPrioritySettingsRegistration.cs', ['        RuleConverters.Add<IV2PriorityRuleConverter>(new V2HediffAnyRuleConverter());\n', '']],
    M64: [core + 'Settings/KindSettings/KindPrioritySettings/KindPrioritySettingsRegistration.cs', ['        ServiceRegistry.Add<IRuleDefsSource>(new PregnancyRuleDefsSource());\n', '']],
    M53: [core + 'Settings/KindSettings/KindPrioritySettings/Rules/Pregnancy/PregnancyRuleDefsSource.cs', ['typeof(Hediff_Pregnant).IsAssignableFrom(hediff.hediffClass))];', 'false)];']],
    M54: [rules + 'HediffPriorityRule.cs', ['if (hediff != null && hediff.GetKind() == HediffKind.Disease)', 'if (false)']],
    M17: [rules + 'Presets/V2HediffRuleConverter.cs', ['Hediff = file.Hediff', 'Hediff = null']],
    M18: [ats + 'Settings/KindSettings/KindPrioritySettings/Rules/Trait/TraitRuleDefsSource.cs', ['Defs => AtsApi.KnownTraitDefs;', 'Defs => [];']],
    M20: [rules + 'HediffPriorityRule.cs', ['HediffKind.Injury => [typeof(InjuryRuleGroup)],', 'HediffKind.Injury => [typeof(ImplantRuleGroup)],']],
    M14: [group, ['if (has.Keys.Concat(notHas.Keys).Any(d => Carries(d) && Lacks(d)) || Parts().Any(part => IsIn(part) && IsOut(part)))', 'if (Parts().Any(part => IsIn(part) && IsOut(part)))']],
    M15: [group, ['if (has.Keys.Concat(notHas.Keys).Any(d => Carries(d) && Lacks(d)) || Parts().Any(part => IsIn(part) && IsOut(part)))', 'if (has.Keys.Concat(notHas.Keys).Any(d => Carries(d) && Lacks(d)))']],
    M16: [group, ['return own.Concat(leftByClaims).All(HasPartToLieIn);', 'return true;']],
    M42: [group, ['Parts().Where(part => CanLieIn(hediff, part)).Any(part => !IsOut(part))', 'Parts().Any(part => !IsOut(part))']],
    M43: [group, ['string[] own = byHediff is { Has: true } named ? [named.Hediff] : [];', 'string[] own = [];']],
    M73: [group, ['var leftByClaims = notHas.Where(pair => Active(pair.Value)).Select(pair => pair.Key);', 'var leftByClaims = Enumerable.Empty<string>();']],
    M44: [group, ['bool IsIn(int part) => byPart == (part, true) || Active(outClaim[part]) || Parts().Any(other => IsPartWithin(other, part) && IsIn(other));', 'bool IsIn(int part) => Active(outClaim[part]) || Parts().Any(other => IsPartWithin(other, part) && IsIn(other));']],
    M45: [group, ['bool IsOut(int part) => byPart == (part, false) || Active(inClaim[part]) || Parts().Any(other => IsPartWithin(part, other) && IsOut(other));', 'bool IsOut(int part) => Active(inClaim[part]) || Parts().Any(other => IsPartWithin(part, other) && IsOut(other));']],
    M46: [group, ['bool Lacks(string hediff) => byHediff == (hediff, false) || (has.TryGetValue(hediff, out var hasClaim) && Active(hasClaim));', 'bool Lacks(string hediff) => has.TryGetValue(hediff, out var hasClaim) && Active(hasClaim);']],
    M47: [group, ['bool Carries(string hediff) => byHediff == (hediff, true) || (notHas.TryGetValue(hediff, out var notClaim) && Active(notClaim));', 'bool Carries(string hediff) => notHas.TryGetValue(hediff, out var notClaim) && Active(notClaim);']],
    M48: [group, ['            if (!IsAnimalLeft(null))\n', '            if (false)\n']],
    M49: [group, ['if (!IsAnimalLeft(null, byHediff, byPart))', 'if (false)']],
    M50: [rules + 'Validation/InjuryRuleGroup.cs', ['HediffAnyKind.LastingInjury => Lasting, HediffAnyKind.MissingPart => Missing, _ => Healing', 'HediffAnyKind.LastingInjury => Healing, HediffAnyKind.MissingPart => Missing, _ => Healing']],
    M51: [rules + 'Validation/InjuryRuleGroup.cs', ['protected override int PartCount => 3;', 'protected override int PartCount => 2;']],
    // M69 moved with the third state of the injuries: a body part that is gone is no longer told a lasting injury.
    M69: [rules + 'Validation/InjuryRuleGroup.cs', ['protected override bool IsPartWithin(int part, int other) => part == Missing && other == Lasting;', 'protected override bool IsPartWithin(int part, int other) => false;']],
    M70: [rules + 'Validation/InjuryRuleGroup.cs', ['return isMissing ? part == Missing : part != Missing;', 'return true;']],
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
    M32: [conditions + 'Hediff/HediffAnyCondition.cs', ['if (kind is not (HediffAnyConditionKind.Injury or HediffAnyConditionKind.LastingInjury or HediffAnyConditionKind.Implant or HediffAnyConditionKind.Infection or HediffAnyConditionKind.MissingPart or HediffAnyConditionKind.Addiction))', 'if (false)']],
    M25: [conditions + 'Hediff/HediffConditionLabels.cs', ['var key = (Kind: HediffConditionKinds.GetKind(hediff), Label:', 'var key = (Kind: HediffConditionKind.Effect, Label:']],
    M26: [conditions + 'Hediff/HediffConditionLabels.cs', ['if (owner != all)', 'if (owner == all)']],
    M27: [conditions + 'Hediff/HediffConditionOptionsSource.cs', ['OpenSubmenu(HediffConditionKind.Implant, animalDef, hediff => addCondition(new HediffCondition', 'OpenSubmenu(HediffConditionKind.Injury, animalDef, hediff => addCondition(new HediffCondition']],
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
    // M37 moved with the round of the categories: the condition's click turned «has» once, then changed the category every time.
    M37: [conditions + 'Hediff/HediffAnyCondition.cs', ['if (!has || kind == HediffAnyConditionKind.Implant)', 'if (kind == HediffAnyConditionKind.Implant)']],
    // The categories by the definition of the hediff: the round of the rule (M80, M81), what each category counts
    // (M82-M84), the axes the rules name (M85-M87) and the third state of the injuries (M88, M89).
    M80: [rules + 'HediffAnyPriorityRule.cs', ['if (!has || kind == HediffAnyKind.Implant)', 'if (kind == HediffAnyKind.Implant)']],
    M81: [rules + 'HediffAnyPriorityRule.cs', ['HediffAnyKind.Addiction => HediffAnyKind.Injury,', 'HediffAnyKind.Addiction => HediffAnyKind.LastingInjury,']],
    M82: [rules + 'HediffAnyPriorityRule.cs', ['HediffAnyKind.Addiction => hediff.def.IsAddiction,', 'HediffAnyKind.Addiction => false,']],
    M83: [rules + 'HediffAnyPriorityRule.cs', ['HediffAnyKind.Infection => hediff.def.isInfection,', 'HediffAnyKind.Infection => hediff.def.makesSickThought,']],
    M84: [rules + 'HediffAnyPriorityRule.cs', ['HediffAnyKind.MissingPart => hediff is Hediff_MissingPart,', 'HediffAnyKind.MissingPart => IsLasting(hediff),']],
    M85: [rules + 'HediffAnyPriorityRule.cs', ['HediffAnyKind.Infection => [typeof(InfectionRuleGroup)],', 'HediffAnyKind.Infection => Type.EmptyTypes,']],
    M86: [rules + 'HediffPriorityRule.cs', ['if (hediff?.IsAddiction == true)', 'if (false)']],
    M87: [core + 'Settings/KindSettings/KindPrioritySettings/Rules/Disease/DiseasePriorityRule.cs', ['if (disease?.isInfection == true)', 'if (false)']],
    M88: [group, ['|| Parts().Any(other => IsPartWithin(part, other) && IsOut(other))', '']],
    // M89: the «in» consequence of the third state was an equivalent mutant — the pair check says the same through the «out»
    // one (verified twice, with a full build); now the infection axis losing a disease infection's flag.
    M89: [rules + 'Validation/InfectionRuleGroup.cs', ['DiseasePriorityRule { disease: not null, disease.isInfection: true } disease => (disease.disease.defName, disease.has),', '']],
    // ASM-0026: the answer of the game about an implant and the kind, the two implant submenus and the notice of a row.
    // M90: everything applicable — the submenus lose their gray, the rows their notice. M91, M93: the possible no longer
    // first. M92, M94: the box no longer hides the impossible. M95, M96: the rule's, the condition's notice never shown.
    // M97: the «Implant...» item never left out. M98-M100: one of the recipe's questions not asked — the users, the part,
    // the «humanlike only» mark. M101: the game's first question — whether the recipe targets a part — answered «yes» for
    // every recipe, the body never asked (a recipe targeting a part and naming none included). M102: the «humanlike only»
    // mark asked without its second half — the kind's being humanlike. M103: the mark of targeting a part ignored — a
    // recipe targeting no part is asked of the body.
    M90: [core + 'System/HediffApplicabilityHelper.cs', ['IsApplicableToKind(HediffDef? hediff, ThingDef? kind) => GetReport(hediff, kind).Accepted;', 'IsApplicableToKind(HediffDef? hediff, ThingDef? kind) => true;']],
    M91: [rules + 'HediffRuleOptionsSource.cs', ['.OrderByDescending(entry => entry.available)\n', '']],
    M92: [rules + 'HediffRuleOptionsSource.cs', ['Where(entry => ImpossibleItemsHelper.IsShown(entry.available))', 'Where(entry => true)']],
    M93: [conditions + 'Hediff/HediffConditionOptionsSource.cs', ['.OrderByDescending(entry => entry.available)\n', '']],
    M94: [conditions + 'Hediff/HediffConditionOptionsSource.cs', ['Where(entry => ImpossibleItemsHelper.IsShown(entry.available))', 'Where(entry => true)']],
    M95: [rules + 'HediffPriorityRule.cs', ['var report = HediffApplicabilityHelper.GetReport(hediff, animalDef);', 'var report = Verse.AcceptanceReport.WasAccepted;']],
    M96: [conditions + 'Hediff/HediffCondition.cs', ['var report = HediffApplicabilityHelper.GetReport(hediff, animalDef);', 'var report = Verse.AcceptanceReport.WasAccepted;']],
    M97: [core + 'System/ImpossibleItemsHelper.cs', ['IsSettingOn() || HediffApplicabilityHelper.IsImplantableKind(kind)', 'true']],
    M98: [core + 'System/HediffApplicabilityHelper.cs', ['(recipe.recipeUsers?.Contains(kind) == true || kind.recipes?.Contains(recipe) == true)', 'true']],
    M99: [core + 'System/HediffApplicabilityHelper.cs', ['if (recipe.appliedOnFixedBodyParts.Count == 0 && recipe.appliedOnFixedBodyPartGroups.Count == 0)', 'if (true)']],
    M100: [core + 'System/HediffApplicabilityHelper.cs', ['(!recipe.humanlikeOnly || kind.race?.Humanlike == true)', 'true']],
    M101: [core + 'System/HediffApplicabilityHelper.cs', ['if (!recipe.targetsBodyPart)', 'if (true)']],
    M102: [core + 'System/HediffApplicabilityHelper.cs', ['(!recipe.humanlikeOnly || kind.race?.Humanlike == true)', '(!recipe.humanlikeOnly)']],
    M103: [core + 'System/HediffApplicabilityHelper.cs', ['if (!recipe.targetsBodyPart)', 'if (false)']],
    // ASM-0026, round 3 (the owner's decisions of 30.12.2026): an implant without a recipe is given to nobody; a disease
    // is brought to the kind by the way of the game alone. M104: the implant without a recipe applicable again. M105-M111:
    // one of the disease's questions not asked — the worker of the incident, its «animals alone» (the worker dropped, the
    // humanlike half dropped), the givers of the kind, the infection of a wound, the parts the incident names, the flesh;
    // M112: the disease's question not asked at all. M113: the disease submenu of the rules offered as an injury's one —
    // no order, no gray. M114, M115: the rule's, the condition's notice never shown; M116, M117: shown with the implant's
    // text. M118, M119: the order and the setting's filter of the conditions' disease submenu. M120, M121 (re-issued in
    // round 4): the guard of the notice by one hediff — a disease named by it, the old form a save keeps, gets the
    // disease's own notice.
    M104: [core + 'System/HediffApplicabilityHelper.cs', ['// An implant no recipe adds is given to no kind: the game offers no way to it.', 'if (DefDatabase<RecipeDef>.AllDefsListForReading.Count > 0) return true;']],
    M105: [core + 'System/HediffApplicabilityHelper.cs', ['|| !typeof(IncidentWorker_DiseaseAnimal).IsAssignableFrom(worker) || race.Humanlike', '']],
    M106: [core + 'System/HediffApplicabilityHelper.cs', ['|| !typeof(IncidentWorker_DiseaseAnimal).IsAssignableFrom(worker) || race.Humanlike', '|| race.Humanlike']],
    M107: [core + 'System/HediffApplicabilityHelper.cs', ['|| !typeof(IncidentWorker_DiseaseAnimal).IsAssignableFrom(worker) || race.Humanlike', '|| !typeof(IncidentWorker_DiseaseAnimal).IsAssignableFrom(worker)']],
    M108: [core + 'System/HediffApplicabilityHelper.cs', ['set.hediffGivers != null && set.hediffGivers.Any(giver => giver.hediff == disease)', 'false']],
    M109: [core + 'System/HediffApplicabilityHelper.cs', ['disease == RimWorld.HediffDefOf.WoundInfection || disease == RimWorld.HediffDefOf.ScariaInfection', 'false']],
    M110: [core + 'System/HediffApplicabilityHelper.cs', ['if (affected == null || affected.Count == 0 || HasPartToAffect(affected, parts))', 'if (true)']],
    M111: [core + 'System/HediffApplicabilityHelper.cs', ['if (race == null || !race.IsFlesh)', 'if (race == null)']],
    M112: [core + 'System/HediffApplicabilityHelper.cs', ['return hediff.GetKind() == HediffKind.Disease ? GetDiseaseReport(hediff, kind) : true;', 'return true;']],
    M113: [rules + 'HediffRuleOptionsSource.cs', ['if (kind is HediffKind.Implant or HediffKind.Disease)', 'if (kind == HediffKind.Implant)']],
    M114: [core + 'Settings/KindSettings/KindPrioritySettings/Rules/Disease/DiseasePriorityRule.cs', ['HediffApplicabilityHelper.GetReport(disease, animalDef).Accepted ? null : ASMKeys.DiseaseNotApplicableTip.Translate().Resolve()', 'null']],
    M115: [conditions + 'Disease/DiseaseCondition.cs', ['HediffApplicabilityHelper.GetReport(disease, animalDef).Accepted ? null : ASMKeys.DiseaseNotApplicableTip.Translate().Resolve()', 'null']],
    M116: [core + 'Settings/KindSettings/KindPrioritySettings/Rules/Disease/DiseasePriorityRule.cs', ['ASMKeys.DiseaseNotApplicableTip.Translate().Resolve()', 'ASMKeys.ImplantNotApplicableTip.Translate().Resolve()']],
    M117: [conditions + 'Disease/DiseaseCondition.cs', ['ASMKeys.DiseaseNotApplicableTip.Translate().Resolve()', 'ASMKeys.ImplantNotApplicableTip.Translate().Resolve()']],
    M118: [conditions + 'Disease/DiseaseConditionOptionsSource.cs', ['.OrderByDescending(entry => entry.available)\n', '']],
    M119: [conditions + 'Disease/DiseaseConditionOptionsSource.cs', ['Where(entry => ImpossibleItemsHelper.IsShown(entry.available))', 'Where(entry => true)']],
    M120: [rules + 'HediffPriorityRule.cs', ['if (kind == HediffKind.Disease)', 'if (false)']],
    M121: [conditions + 'Hediff/HediffCondition.cs', ['if (kind == HediffKind.Disease)', 'if (false)']],
    // The second half of the round 3 (the coordinator's decisions of 31.12.2026): M122: the toxic buildup no longer a way
    // open to every flesh. M123-M125: the «Disease...» item never left out — the helper's own condition, and the two menus'.
    M122: [core + 'System/HediffApplicabilityHelper.cs', ['|| disease == RimWorld.HediffDefOf.ToxicBuildup', '']],
    M123: [core + 'System/ImpossibleItemsHelper.cs', ['IsSettingOn() || HediffApplicabilityHelper.IsReachableByDiseaseKind(kind)', 'true']],
    M124: [rules + 'HediffRuleOptionsSource.cs', ['if (ImpossibleItemsHelper.IsDiseaseSubmenuOffered(animalDef))', 'if (true)']],
    M125: [conditions + 'Disease/DiseaseConditionOptionsSource.cs', ['if (ImpossibleItemsHelper.IsDiseaseSubmenuOffered(animalDef))', 'if (true)']],
    // Round 4 (the review of 01.01.2027): M126: the rot of the lungs no longer a common way. M127: asked of no lung — open
    // to every flesh. M128: the dryad not asked — a victim of the disease incidents. M129: the second name of the wound's
    // infection dropped. M130: the rot stink's way without the question of an animal or a humanlike. M131, M132 (the fix of
    // round 4): the race's immunity to infections asked of no way — the wound's infection, the rot of the lungs and the
    // disease incidents open to a kind the race marks immune; the givers' way dropped.
    M126: [core + 'System/HediffApplicabilityHelper.cs', ['&& HasLungToRot(race));', '&& false);']],
    M127: [core + 'System/HediffApplicabilityHelper.cs', ['&& HasLungToRot(race));', '&& true);']],
    M128: [core + 'System/HediffApplicabilityHelper.cs', ['|| race.Humanlike || race.Dryad)', '|| race.Humanlike)']],
    M129: [core + 'System/HediffApplicabilityHelper.cs', ['disease == RimWorld.HediffDefOf.WoundInfection || disease == RimWorld.HediffDefOf.ScariaInfection', 'disease == RimWorld.HediffDefOf.WoundInfection']],
    M130: [core + 'System/HediffApplicabilityHelper.cs', ['(race.Animal || race.Humanlike)', 'true']],
    M131: [core + 'System/HediffApplicabilityHelper.cs', ['if (race.isImmuneToInfections)', 'if (false)']],
    M132: [core + 'System/HediffApplicabilityHelper.cs', ['IsGivenByKindGivers(disease, race) || ', '']],
    // The mod's way of a disease — Vanilla Genetics Expanded (ASM-0162): the name of the mod's comp class, the question
    // of the kind, the question of the disease beside the kind's, the list of the four def names, the asking nothing of
    // the immunity, and the reachability the «Disease...» item is offered by.
    M133: [core + 'System/HediffApplicabilityHelper.cs', ['"GeneticRim.CompApplyAgeDiseases"', '"GeneticRim.CompNone"']],
    M134: [core + 'System/HediffApplicabilityHelper.cs', ['comp.compClass?.FullName == ModAgeDiseasesCompClassName', 'comp.compClass?.FullName != ModAgeDiseasesCompClassName']],
    M135: [core + 'System/HediffApplicabilityHelper.cs', ['IsModAgeDisease(disease) && IsModAgeDiseasesKind(kind)', 'IsModAgeDiseasesKind(kind)']],
    M136: [core + 'System/HediffApplicabilityHelper.cs', ['["GR_MuscleNecrosis", "GR_AnimalTuberculosis", "GR_AnimalAbasia", "GR_SargSyndrome"]', '["GR_MuscleNecrosis", "GR_AnimalTuberculosis", "GR_AnimalAbasia"]']],
    M137: [core + 'System/HediffApplicabilityHelper.cs', ['|| IsModAgeDisease(disease) && IsModAgeDiseasesKind(kind)', '|| !race.isImmuneToInfections && IsModAgeDisease(disease) && IsModAgeDiseasesKind(kind)']],
    M138: [core + 'System/HediffApplicabilityHelper.cs', ['hediff.GetKind() == HediffKind.Disease && IsApplicableToKind(hediff, kind)', 'hediff.GetKind() == HediffKind.Disease && !IsApplicableToKind(hediff, kind)']],
    M139: [core + 'System/HediffApplicabilityDebugActions.cs', ['ControlDiseaseDefName = "Flu";', 'ControlDiseaseDefName = "HumanFlu";']],
    M140: [core + 'System/HediffApplicabilityDebugActions.cs', ['&& IsRefused(control, kind)))', '&& !IsRefused(control, kind)))']]
};
if (id === '--ids') {
    // The ids of the table, for the runner.
    console.log(Object.keys(mutations).sort((a, b) => Number(a.slice(1)) - Number(b.slice(1))).join(' '));
    process.exit(0);
}

if (!root || !mutations[id]) {
    console.error('usage: node mutate-hediff.js <worktree> <M1..M140> [--file] | --ids');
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
