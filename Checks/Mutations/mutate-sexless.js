// Breaks one line of the kinds without a sex on purpose: a harness that stays green on a broken build is no check.
// The caller backs the files up and restores them. A mutation is a literal found once in its file, or a regular
// expression (it may then span lines; the tree is CRLF).
//   node mutate-sexless.js <worktree> <M1..M148> | --list
const fs = require('fs');
const path = require('path');

const [root, id] = process.argv.slice(2);
const core = 'Source/AnimalSlaughterManager/';
const helper = core + 'System/KindSexHelper.cs';
const engine = core + 'Slaughter/SlaughterListBuilder.cs';
const patch = core + 'Slaughter/Patches/Patch_AutoSlaughter.cs';
const bucket = core + 'Slaughter/CullBucket.cs';
const table = core + 'AnimalsTab/SlaughterManager/Elements/SlaughterTable.cs';
const settings = core + 'Settings/KindSettings/KindPrioritySettings/KindPrioritySettings.cs';
const pregnancy = core + 'Settings/KindSettings/KindPrioritySettings/Rules/Pregnancy/PregnancyPriorityRule.cs';
const menu = core + 'Settings/KindSettings/KindPrioritySettings/Rules/Pregnancy/PregnancyRuleOptionsSource.cs';
const condition = core + 'Settings/KindSettings/SpecialSettings/Rules/ConditionSpecialRule.cs';
const pregnancyCondition = core + 'Settings/KindSettings/SpecialSettings/Conditions/Pregnancy/PregnancyCondition.cs';
const conditionMenu = core + 'Settings/KindSettings/SpecialSettings/Conditions/Pregnancy/PregnancyConditionOptionsSource.cs';
const ruleSet = core + 'Settings/KindSettings/SpecialSettings/SpecialRulesSet.cs';
const kind = core + 'Settings/KindSettings/KindSettings.cs';
const rootSettings = core + 'Settings/SlaughterSettings.cs';
const bucketType = core + 'Settings/KindSettings/KindPrioritySettings/RuleBuckets.cs';
const priorityList = core + 'Settings/KindSettings/KindPrioritySettings/PriorityRuleSet.cs';
const preferences = core + 'Settings/Shared/PreferenceSettings/BasePreferenceSettings.cs';
const kindPreferences = core + 'Settings/KindSettings/KindPreferenceSettings/KindPreferenceSettings.cs';
const globalPreferences = core + 'Settings/GlobalSettings/GlobalPreferenceSettings.cs';
const priorityPreset = core + 'Settings/KindSettings/KindPrioritySettings/Presets/PrioritySettingsPreset.cs';
const preferencePreset = core + 'Settings/Shared/PreferenceSettings/Presets/PreferenceSettingsPreset.cs';
const kindPresetFile = core + 'Presets/Models/V2/V2KindPreset.cs';
const kindPresetConverter = core + 'Presets/Converters/V2/V2KindPresetConverter.cs';
const presetFolders = core + 'Presets/Windows/KindPriorities/Helpers/PriorityPresetBuckets.cs';
const v1Slices = core + 'Presets/Converters/V1/V1KindSlicesHelper.cs';
const v1Kind = core + 'Presets/Converters/V1/V1KindPresetConverter.cs';
const v1All = core + 'Presets/Converters/V1/V1AllKindsPresetConverter.cs';
const repository = core + 'Presets/PresetRepository.cs';
const source = core + 'AnimalsTab/SlaughterManager/KindSlaughterSettings/Tabs/SpecialSettings/ConditionSpecialRulesSource.cs';
const tableRow = core + 'AnimalsTab/SlaughterManager/Elements/SlaughterTableRow.cs';
const browser = core + 'Presets/Windows/KindPriorities/Dialog_KindPrioritiesListPresetBrowser.cs';
const baseRule = core + 'Settings/KindSettings/KindPrioritySettings/Rules/BasePriorityRule.cs';
const specialRule = core + 'Settings/KindSettings/SpecialSettings/Rules/ConditionSpecialRule.cs';
const listCondition = core + 'Settings/KindSettings/SpecialSettings/Conditions/SpecialListCondition.cs';
const eggCarrier = core + 'Settings/KindSettings/KindPrioritySettings/Rules/Pregnancy/Helpers/FrameworkEggCarrier.cs';
const eggHelper = core + 'Settings/KindSettings/KindPrioritySettings/Rules/Pregnancy/Helpers/PregnancyAndEggUtility.cs';

const sterile = 'race.lifeStageAges?.Any(age => age.def.reproductive) == true';
const pregnancyNotice = 'WorksForKind(animalDef) ? null : ASMKeys.PregnancyImpossibleTip.Translate().Resolve()';
const offered = 'if (offered.IsSuitableFor(bucket) && offered.WorksForKind(animalDef))';

const mutations = {
  M1: [helper, 'public static bool IsSexless(ThingDef? kind) => kind?.race is { hasGenders: false };', 'public static bool IsSexless(ThingDef? kind) => kind?.race is { hasGenders: true };'],
  M2: [helper, /            && race\.forceGender != Gender\.Male\r?\n/, ''],
  M3: [helper, /Gender\.Male\r?\n            && race\.lifeStageAges\?\.Any\(age => age\.def\.reproductive\) == true;/, 'Gender.Male;'],
  M4: [helper, /        if \(race == null\)\r?\n        \{\r?\n            return true;/, '        if (race == null)\n        {\n            return false;'],
  M5: [helper, sterile, sterile.replace('== true', '== false')],
  M6: [engine, 'new CullBucket(sexless ? Gender.None : Gender.Female, true, config.maxFemales)', 'new CullBucket(Gender.Female, true, config.maxFemales)'],
  M7: [engine, 'new CullBucket(sexless ? Gender.None : Gender.Female, false, config.maxFemalesYoung)', 'new CullBucket(Gender.Female, false, config.maxFemalesYoung)'],
  M8: [engine, 'int protectedTotal = protectedPawns.Count(pawn => pawn.def == config.animal);', 'int protectedTotal = buckets.Sum(b => b.ProtectedCount);'],
  M9: [engine, 'string sex = bucket.Sexless ? "sexless" : bucket.Male ? "males" : "females";', 'string sex = bucket.Male ? "males" : "females";'],
  M10: [engine, '$"sexless {GetLimit(females.Limit)} / young {GetLimit(femalesYoung.Limit)}"', '$"sexless {GetLimit(femalesYoung.Limit)} / young {GetLimit(females.Limit)}"'],
  M11: [engine, 'var sexless = KindSexHelper.IsSexless(config.animal);', 'var sexless = false;'],
  M12: [bucket, 'public bool Sexless => gender == Gender.None;', 'public bool Sexless => gender == Gender.Male;'],
  M13: [table, 'bool femaleSide = !sexless ? pa.gender == Gender.Female : pa.gender == Gender.None;', 'bool femaleSide = pa.gender == Gender.Female;'],
  M14: [settings, 'KindSexHelper.IsSexless(kind) ? sexlessKeys : keys', 'keys'],
  M15: [settings, 'RuleBuckets.IsAdult(bucket) ? ASMKeys.Adults.Translate() : ASMKeys.Young.Translate()', 'RuleBuckets.IsAdult(bucket) ? ASMKeys.Young.Translate() : ASMKeys.Adults.Translate()'],
  M16: [settings, '$"{GetTitle(animalDef, x.Bucket)} ({x.ProblemsCount})"', '$"{ruleSetsNames[x.Bucket].Translate()} ({x.ProblemsCount})"'],
  M17: [pregnancy, pregnancyNotice, 'WorksForKind(animalDef) ? null : null'],
  // The rule is offered in every list but the adult females'.
  M18: [menu, offered, 'if (!offered.IsSuitableFor(bucket) && offered.WorksForKind(animalDef))'],
  M19: [condition, 'KindSexHelper.IsSexless(kind) && GenderScopes.Contains(GenderScope.Any) ? [GenderScope.Any] : GenderScopes;', 'GenderScopes;'],
  M20: [condition, 'var sexes = GenderScopesFor(kind);', 'var sexes = GenderScopes;'],
  // The controls of a kind without a sex are as wide as a sexed kind's.
  M21: [source, '(HasSexControl(kind) ? ScopeWidth : AgeWidth)', 'ScopeWidth'],
  M22: [condition, 'copy.FitScope(kind);', 'copy.FitScope();'],
  M23: [pregnancyCondition, 'WorksForKind(animalDef) ? null : ASMKeys.PregnancyImpossibleTip.Translate().Resolve();', 'null;'],
  // The condition is offered to a kind whose animals never get pregnant.
  M24: [conditionMenu, 'if (KindSexHelper.CanGetPregnant(animalDef))', 'if (KindSexHelper.CanGetPregnant(animalDef) || animalDef != null)'],
  M25: [ruleSet, 'if (rule.FitScope(kind))', 'if (rule.FitScope())'],
  M26: [kind, 'public void FitScopes(ThingDef? kind) => specialRules.FitScopes(kind);', 'public void FitScopes(ThingDef? kind) => specialRules.FitScopes();'],
  // The scope fitting after a load lost the kind (KindSettings.AfterLoad).
  M27: [kind, '        FitScopes(kind);', '        FitScopes(null);'],
  M28: [engine, '!sexless || pawn.gender == Gender.None ? buckets.FirstOrDefault(bucket => bucket.Matches(pawn)) : null', 'buckets.FirstOrDefault(bucket => bucket.Matches(pawn))'],
  M29: [table, 'bool inColumns = femaleSide || !sexless && pa.gender == Gender.Male;', 'bool inColumns = femaleSide || pa.gender == Gender.Male;'],
  M30: [bucketType, 'public static bool IsSexless(RuleBucket bucket) => bucket is RuleBucket.AdultSexless or RuleBucket.YoungSexless;', 'public static bool IsSexless(RuleBucket bucket) => false;'],
  M31: [bucketType, 'bucket is RuleBucket.AdultMale or RuleBucket.AdultFemale or RuleBucket.AdultSexless', 'bucket is RuleBucket.AdultMale or RuleBucket.AdultFemale'],
  M32: [bucketType, 'return GetBucket(pawn.gender == Gender.Male, adult);', 'return GetBucket(false, adult);'],
  M33: [bucketType, 'return pawn.gender == Gender.None ? (adult ? RuleBucket.AdultSexless : RuleBucket.YoungSexless) : null;', 'return pawn.gender == Gender.None ? GetBucket(false, adult) : null;'],
  M34: [bucket, '(adult ? RuleBucket.AdultSexless : RuleBucket.YoungSexless)', 'RuleBuckets.GetBucket(Male, adult)'],
  M35: [engine, 'kindSettings?.prioritySettings.Get(bucket.Rules);', 'kindSettings?.prioritySettings.Get(bucket.Male ? RuleBucket.AdultMale : bucket.Adult ? RuleBucket.AdultFemale : RuleBucket.YoungFemale);'],
  // M36 moved to the new line by ASM-0079 (the order by the next matched rules): SortBucket takes the signals switch after the preference.
  M36: [engine, 'GetPreference(settings, kindSettings, bucket.Rules), useSignals);', 'GetPreference(settings, kindSettings, bucket.Male ? RuleBucket.AdultMale : bucket.Adult ? RuleBucket.AdultFemale : RuleBucket.YoungFemale), useSignals);'],
  M37: [engine, 'RuleBuckets.GetBucket(pawn.def, pawn) ?? RuleBuckets.GetBucket(pawn.gender == Gender.Male, pawn.ageTracker.CurLifeStage.reproductive)', 'RuleBuckets.GetBucket(pawn.gender == Gender.Male, pawn.ageTracker.CurLifeStage.reproductive)'],
  M38: [settings, 'KindSexHelper.IsSexless(kind) && RuleBuckets.IsSexless(bucket)', 'KindSexHelper.IsSexless(kind)'],
// Moved with ASM-0065 (round 2 made the Sum a loop): the kind's problem count is taken over every bucket, not the kind's own.
// Moved with ASM-0070 (the problem count is asked with the kind): the same, over every bucket.
  M39: [settings, 'count += ruleSets[buckets[i]].GetProblemCount(kind);', 'count += ruleSets.Values.Sum(set => set.GetProblemCount(kind));'],
  M40: [settings, 'var messages = GetBuckets(animalDef)', 'var messages = everyKeys'],
  M41: [settings, 'kind == null ? everyKeys : ', 'kind == null ? keys : '],
  M42: [settings, 'everyKeys.Except(GetBuckets(kind))', 'everyKeys.Except(keys)'],
  // The drop loop of FitBuckets: one rule in a list the kind has no bucket for stays.
  M43: [settings, '            if (count > 0)\r\n            {\r\n                ruleSets[bucket].Clear();', '            if (count > 1)\r\n            {\r\n                ruleSets[bucket].Clear();'],
  M44: [settings, 'foreach (var bucket in GetBuckets(kind))\r\n        {\r\n            FromPreset(preset.GetBucket(bucket), bucket, kind);', 'foreach (var bucket in everyKeys)\r\n        {\r\n            FromPreset(preset.GetBucket(bucket), bucket);'],
  M45: [settings, 'foreach (var bucket in GetBuckets(kind))\r\n        {\r\n            preset.SetBucket(bucket, ToPreset(bucket));', 'foreach (var bucket in everyKeys)\r\n        {\r\n            preset.SetBucket(bucket, ToPreset(bucket));'],
  M46: [settings, '"priorityAdultSexless"', '"priorityAdultSexless2"'],
  M47: [settings, 'ref ruleSets[RuleBucket.AdultSexless].rules, "priorityAdultSexless"', 'ref ruleSets[RuleBucket.AdultSexless].rules, "priorityYoungSexless"'],
  M48: [settings, 'source.AddRuleOptions(options, bucket, animalDef,', 'source.AddRuleOptions(options, RuleBuckets.IsAdult(bucket) ? RuleBucket.AdultMale : RuleBucket.YoungMale, animalDef,'],
  M49: [preferences, 'case RuleBucket.AdultSexless:\r\n                return sexlessPref;', 'case RuleBucket.AdultSexless:\r\n                return sexlessYoungPref;'],
  M50: [preferences, 'KindPrioritySettings.GetBuckets(kind).All(bucket => Get(bucket) == other.Get(bucket));', 'KindPrioritySettings.GetBuckets(null).All(bucket => Get(bucket) == other.Get(bucket));'],
  M51: [preferences, 'GetBuckets(kind).All(', 'GetBuckets(kind).Any('],
  M52: [preferences, 'foreach (var bucket in KindPrioritySettings.GetBuckets(kind))\r\n        {\r\n            preset.SetBucket(bucket, Get(bucket));', 'foreach (var bucket in KindPrioritySettings.GetBuckets(null))\r\n        {\r\n            preset.SetBucket(bucket, Get(bucket));'],
  M53: [preferences, 'foreach (var bucket in KindPrioritySettings.GetBuckets(kind))\r\n        {\r\n            SetDirection(bucket, preset.GetBucket(bucket));', 'foreach (var bucket in KindPrioritySettings.GetBuckets(null))\r\n        {\r\n            SetDirection(bucket, preset.GetBucket(bucket));'],
  M54: [preferences, 'Scribe_Values.Look(ref sexlessPref, SexlessPrefKey, SlaughterPreference.OldestFirst, forceSave: true);', 'Scribe_Values.Look(ref sexlessYoungPref, SexlessPrefKey, SlaughterPreference.OldestFirst, forceSave: true);'],
  M55: [preferences, /        sexlessPref is SlaughterPreference\.YoungestFirst \|\|\r?\n/, ''],
  M56: [preferences, 'sexlessYoungPref is SlaughterPreference.YoungestFirst;', 'false;'],
  M57: [kindPreferences, 'SexlessPrefKey => "sexlessPref";', 'SexlessPrefKey => "femaleYoungPref";'],
  M58: [kindPreferences, 'SexlessYoungPrefKey => "sexlessYoungPref";', 'SexlessYoungPrefKey => "sexlessPref";'],
  M59: [globalPreferences, '"globalSexlessPref"', '"globalSexlessYoungPref"'],
  M60: [globalPreferences, '"globalSexlessYoungPref"', '"globalSexlessPref"'],
  M61: [priorityPreset, 'RuleBucket.AdultSexless => PriorityRulesAdultSexless,', 'RuleBucket.AdultSexless => PriorityRulesYoungSexless,'],
  M62: [priorityPreset, 'case RuleBucket.AdultSexless:\r\n                PriorityRulesAdultSexless = presets;', 'case RuleBucket.AdultSexless:\r\n                PriorityRulesYoungSexless = presets;'],
  M63: [preferencePreset, 'RuleBucket.AdultSexless => SexlessPref,', 'RuleBucket.AdultSexless => SexlessYoungPref,'],
  M64: [preferencePreset, 'case RuleBucket.AdultSexless:\r\n                SexlessPref = preference;', 'case RuleBucket.AdultSexless:\r\n                SexlessYoungPref = preference;'],
  M65: [kindPresetConverter, 'rules.Count == 0 ? null : ToFileRules(rules)', 'ToFileRules(rules)'],
  M66: [kindPresetConverter, 'PriorityRulesAdultSexless = ToDtoRules(content.PriorityRulesAdultSexless ?? []),', 'PriorityRulesAdultSexless = ToDtoRules(content.PriorityRulesYoungSexless ?? []),'],
  M67: [kindPresetConverter, /            SexlessPref = model\.Preferences\.SexlessPref,\r?\n            SexlessYoungPref = model\.Preferences\.SexlessYoungPref\r?\n/, ''],
  M68: [kindPresetConverter, 'SexlessPref = content.Preferences.SexlessPref,\r\n                SexlessYoungPref = content.Preferences.SexlessYoungPref', 'SexlessPref = content.Preferences.SexlessYoungPref,\r\n                SexlessYoungPref = content.Preferences.SexlessPref'],
  // The file model's field stays (the converter sets it) but leaves the file: the two lists are not written.
  M69: [kindPresetFile, 'public List<V2RulePreset>? PriorityRulesAdultSexless;', '[XmlIgnore] public List<V2RulePreset>? PriorityRulesAdultSexless;'],
  M70: [presetFolders, '[RuleBucket.AdultSexless] = "AdultSexless",', '[RuleBucket.AdultSexless] = "AdultSexlessX",'],
  M71: [presetFolders, '[RuleBucket.YoungSexless] = "YoungSexless"', '[RuleBucket.YoungSexless] = "AdultSexless"'],
  M72: [kind, 'Priorities = prioritySettings.ToPreset(def),', 'Priorities = prioritySettings.ToPreset(),'],
  M73: [kind, 'prioritySettings.FromPreset(preset.Priorities, kind);', 'prioritySettings.FromPreset(preset.Priorities);'],
  M74: [kind, 'Preferences = preferenceSettings.ToPreset(def),', 'Preferences = preferenceSettings.ToPreset(),'],
  M75: [kind, 'preferenceSettings.FromPreset(preset.Preferences, kind);', 'preferenceSettings.FromPreset(preset.Preferences);'],
  M76: [rootSettings, 'Matches(globalSettings.preferenceSettings, def)', 'Matches(globalSettings.preferenceSettings)'],
  // The pass after loading left out altogether: the lists of a save of main stay null, are not carried, are not dropped.
  M77: [rootSettings, 'pair.Value.AfterLoad(pair.Key);', ''],

  // What the fix of the review added: the carry-over of a save of main and of its preset files.
  // A young list of one rule is not moved.
  M78: [settings, '                if (count > 0)', '                if (count > 1)'],
  // No save is taken for one of main: its lists are dropped, its directions not carried.
  M79: [settings, 'loadedBeforeSexlessBuckets = dataVersion == 0 || ruleSets[RuleBucket.AdultSexless].rules is null || ruleSets[RuleBucket.YoungSexless].rules is null;', 'loadedBeforeSexlessBuckets = false;'],
  // The oldest format of main is not: it has no version node at all.
  M80: [settings, 'loadedBeforeSexlessBuckets = dataVersion == 0 || ruleSets[RuleBucket.AdultSexless].rules is null', 'loadedBeforeSexlessBuckets = ruleSets[RuleBucket.AdultSexless].rules is null'],
  // The females' list stays where it was — and, being the same list, is emptied with the kind's.
  M81: [settings, 'ruleSets[females].rules = [];', ''],
  // The lists' own post-load step is not done first: a dead rule is carried and counted.
  M82: [settings, /        foreach \(var ruleSet in ruleSets\.Values\)\r?\n        \{\r?\n            ruleSet\.AfterLoad\(\);\r?\n        \}\r?\n\r?\n        if \(loadedBeforeSexlessBuckets && KindSexHelper\.IsSexless\(kind\)\)/, '        if (loadedBeforeSexlessBuckets && KindSexHelper.IsSexless(kind))'],
  // A list the kind has no bucket for is logged and kept.
  M83: [settings, '                ruleSets[bucket].Clear();', ''],
  // The two directions without a sex are written only when not the default: a save of this build passes for main's.
  M84: [preferences, 'Scribe_Values.Look(ref sexlessPref, SexlessPrefKey, SlaughterPreference.OldestFirst, forceSave: true);', 'Scribe_Values.Look(ref sexlessPref, SexlessPrefKey, SlaughterPreference.OldestFirst);'],
  M85: [preferences, 'Scribe_Values.Look(ref sexlessYoungPref, SexlessYoungPrefKey, SlaughterPreference.OldestFirst, forceSave: true);', 'Scribe_Values.Look(ref sexlessYoungPref, SexlessYoungPrefKey, SlaughterPreference.OldestFirst);'],
  // No save is taken for one of main: the directions stay where they were.
  M86: [preferences, 'loadedBeforeSexlessBuckets = Scribe.loader.curXmlParent?[SexlessPrefKey] is null && Scribe.loader.curXmlParent?[SexlessYoungPrefKey] is null;', 'loadedBeforeSexlessBuckets = false;'],
  // A kind with sexes is carried too: its females' directions go to buckets it has not.
  M87: [preferences, 'if (!loadedBeforeSexlessBuckets || (kind != null && !KindSexHelper.IsSexless(kind)))', 'if (!loadedBeforeSexlessBuckets)'],
  // The pass does not say it is done: the next one takes the kind's directions from the females', back at the default.
  M88: [preferences, '        loadedBeforeSexlessBuckets = false;', ''],
  // The females' directions stay as they were in the kind's settings.
  M89: [preferences, /            if \(kind != null\)\r?\n            \{\r?\n                SetDirection\(females, SlaughterPreference\.OldestFirst\);\r?\n            \}\r?\n/, ''],
  // The direction is not taken from the females': it is the default.
  M90: [preferences, 'SetDirection(own, Get(females));', 'SetDirection(own, SlaughterPreference.OldestFirst);'],
  // The animal the slice names is not looked up: no slice of a file of main is brought to its own buckets.
  M91: [v1Slices, 'GenDefDatabase.GetDef(typeof(ThingDef), slice.AnimalDefName, false)', 'GenDefDatabase.GetDef(typeof(ThingDef), null, false)'],
  // The kind's directions are not brought to its buckets after a load.
  M92: [kind, /        preferenceSettings\.FitBuckets\(kind\);\r?\n/, ''],
  // Nor its lists.
  M93: [kind, /        prioritySettings\.FitBuckets\(kind\);\r?\n/, ''],
  // The pass knows no kind: nothing is carried, a kind with sexes is asked for none.
  M94: [rootSettings, 'pair.Value.AfterLoad(pair.Key);', 'pair.Value.AfterLoad(null!);'],
  // The map's directions are not carried.
  M95: [rootSettings, /        globalSettings\.preferenceSettings\.FitBuckets\(null\);\r?\n/, ''],
  // Every slice of a file of main is brought to buckets without a sex, a kind with sexes too.
  M96: [v1Slices, 'if (!KindSexHelper.IsSexless(animal))', 'if (false)'],
  // The females' lists are not put in the kind's place.
  M97: [v1Slices, 'slice.Priorities.SetBucket(own, slice.Priorities.GetBucket(females));', ''],
  // Nor the females' directions.
  M98: [v1Slices, 'slice.Preferences.SetBucket(own, slice.Preferences.GetBucket(females));', ''],
  // The kind's slice is brought to its buckets as it was read: the females' directions stay where they stood.
  M99: [v1Kind, 'V1KindSlicesHelper.ToOwnBuckets(model)', 'model'],
  // Nor by a file of all kinds.
  M100: [v1All, 'V1KindSlicesHelper.ToOwnBuckets(kind);', ''],
  // A list read out of a file of a wider scope is the adult females' for every bucket.
  M101: [repository, 'var rules = kindSettings.Priorities.GetBucket(bucket);', 'var rules = kindSettings.Priorities.GetBucket(RuleBucket.AdultFemale);'],
  // A special-rules list a save left null is not made a list before its rules are fitted.
  M102: [ruleSet, /        rules \?\?= \[\];\r?\n\r?\n        foreach \(var rule in rules\.OfType<ConditionSpecialRule>\(\)\)/, '        foreach (var rule in rules.OfType<ConditionSpecialRule>())'],
  // A save with one of the two direction nodes is taken for main's: the kind's direction is overwritten.
  M103: [preferences, 'Scribe.loader.curXmlParent?[SexlessPrefKey] is null && Scribe.loader.curXmlParent?[SexlessYoungPrefKey] is null', 'Scribe.loader.curXmlParent?[SexlessPrefKey] is null || Scribe.loader.curXmlParent?[SexlessYoungPrefKey] is null'],
  // The menu does not ask the rule about the bucket — the young lists and the males' offer it too / does not ask
  // the kind. Since ASM-0029 the menu asks the rule itself (IsSuitableFor), the same answer a preset is given.
  M104: [menu, offered, 'if (offered.WorksForKind(animalDef))'],
  M105: [menu, offered, 'if (offered.IsSuitableFor(bucket))'],
  // The list's step after its data is read: a list left null stays null / a dead entry stays.
  M106: [priorityList, 'if (rules is null)', 'if (false)'],
  M107: [priorityList, '            rules.RemoveAll(c => c is null || c.HasNullDef);', ''],
  // The females' directions stay in the slice of a file of main next to the kind's.
  M108: [v1Slices, 'slice.Preferences.SetBucket(females, SlaughterPreference.OldestFirst);', ''],
  // Nor the females' lists.
  M109: [v1Slices, 'slice.Priorities.SetBucket(females, []);', ''],
  // The males' lists of the slice stay — they never applied to the kind.
  M110: [v1Slices, '            slice.Priorities.SetBucket(bucket, []);', ''],
  // Nor its males' directions.
  M111: [v1Slices, '            slice.Preferences.SetBucket(bucket, SlaughterPreference.OldestFirst);', ''],

  // A dash's tip is handed over as its key — the males' columns' one / the pregnant one's.
  M112: [tableRow, 'SlaughterColumns.WCol - SlaughterColumns.XAMC, ASMKeys.SexlessColumnsTip.Translate())', 'SlaughterColumns.WCol - SlaughterColumns.XAMC, ASMKeys.SexlessColumnsTip)'],
  M113: [tableRow, 'ASMKeys.PregnancyImpossibleTip.Translate()', 'ASMKeys.PregnancyImpossibleTip'],
  // The condition is offered whatever the kind.
  M114: [conditionMenu, 'if (KindSexHelper.CanGetPregnant(animalDef))', 'if (true)'],
  // The pregnancy rule / condition says it can work for any kind.
  M115: [pregnancy, 'public override bool WorksForKind(ThingDef? animalDef) => KindSexHelper.CanGetPregnant(animalDef);', 'public override bool WorksForKind(ThingDef? animalDef) => true;'],
  M116: [pregnancyCondition, 'public override bool WorksForKind(ThingDef? animalDef) => KindSexHelper.CanGetPregnant(animalDef);', 'public override bool WorksForKind(ThingDef? animalDef) => true;'],
  // Every priority rule / every condition is left out of a preset for every kind.
  M117: [baseRule, 'public virtual bool WorksForKind(ThingDef? animalDef) => true;', 'public virtual bool WorksForKind(ThingDef? animalDef) => false;'],
  M118: [listCondition, 'public virtual bool WorksForKind(ThingDef? animalDef) => true;', 'public virtual bool WorksForKind(ThingDef? animalDef) => false;'],
  // A list preset's rule that does not belong in the bucket / that cannot work for the kind is applied anyway.
  M119: [settings, '.Where(r => !r.HasNullDef && r.IsSuitableFor(bucket) && r.WorksForKind(kind))', '.Where(r => !r.HasNullDef && r.WorksForKind(kind))'],
  M136: [settings, '.Where(r => !r.HasNullDef && r.IsSuitableFor(bucket) && r.WorksForKind(kind))', '.Where(r => !r.HasNullDef && r.IsSuitableFor(bucket))'],
  // The pregnancy rule says it belongs in every list / in every list but the adult females' (ASM-0029): the menu
  // and a preset then bring it there.
  M137: [pregnancy, 'public override bool IsSuitableFor(RuleBucket bucket) => bucket == RuleBucket.AdultFemale;', 'public override bool IsSuitableFor(RuleBucket bucket) => true;'],
  M138: [pregnancy, 'public override bool IsSuitableFor(RuleBucket bucket) => bucket == RuleBucket.AdultFemale;', 'public override bool IsSuitableFor(RuleBucket bucket) => bucket != RuleBucket.AdultFemale;'],
  // No rule belongs in any list.
  M139: [baseRule, 'public virtual bool IsSuitableFor(RuleBucket bucket) => true;', 'public virtual bool IsSuitableFor(RuleBucket bucket) => false;'],
  // The kind's own preset fills the lists without the kind.
  M120: [settings, 'FromPreset(preset.GetBucket(bucket), bucket, kind);', 'FromPreset(preset.GetBucket(bucket), bucket);'],
  // A pasted copy brings a rule that cannot work for the kind / one that does not belong in the list (ASM-0060: the
  // defect itself — the paste asked the kind alone).
  M121: [settings, '.Where(r => r.IsSuitableFor(bucket) && r.WorksForKind(kind))', '.Where(r => r.IsSuitableFor(bucket))'],
  M140: [settings, '.Where(r => r.IsSuitableFor(bucket) && r.WorksForKind(kind))', '.Where(r => r.WorksForKind(kind))'],
  // The list window applies a preset without the kind.
  M122: [browser, 'prioritySettings.FromPreset(dto.Rules, bucket, kind);', 'prioritySettings.FromPreset(dto.Rules, bucket);'],
  // A special list's preset brings a rule that cannot work for the kind / such a rule says it can work.
  M123: [ruleSet, '.Where(r => !r.HasNullDef && r.WorksForKind(kind))', '.Where(r => !r.HasNullDef)'],
  M124: [specialRule, 'public bool WorksForKind(ThingDef? animalDef) => condition?.WorksForKind(animalDef) ?? true;', 'public bool WorksForKind(ThingDef? animalDef) => true;'],
  // The kind's settings from their preset keep the pregnancy rule of a kind that cannot have one — the protection
  // list / the force-cull one.
  M125: [kind, 'Select(p => p.ToProtectRule()).Where(r => !r.HasNullDef && r.WorksForKind(kind))', 'Select(p => p.ToProtectRule()).Where(r => !r.HasNullDef)'],
  M126: [kind, 'Select(p => p.ToRule()).Where(r => !r.HasNullDef && r.WorksForKind(kind))', 'Select(p => p.ToRule()).Where(r => !r.HasNullDef)'],
  // A kind without a sex has the sex control after all.
  M127: [source, 'internal static bool HasSexControl(ThingDef? kind) => !KindSexHelper.IsSexless(kind);', 'internal static bool HasSexControl(ThingDef? kind) => true;'],
  // The writer of a direction puts the adults' one where the young one is kept.
  M128: [preferences, '            case RuleBucket.AdultSexless:\r\n                sexlessPref = p;', '            case RuleBucket.AdultSexless:\r\n                sexlessYoungPref = p;'],
  // The mod's list stands in only by a setting of the mod's or a protected animal of the map: a limit of a kind without
  // sexes is left to the game's list. (ASM-0067 moved the line here: an animal protected on the map stands in the middle.)
  M129: [engine, 'settings.AnyCustomization || IndividualProtectionHelper.HasProtectedOnMap(mgr.map) || mgr.configs.Any(HasSexlessLimits)', 'settings.AnyCustomization || IndividualProtectionHelper.HasProtectedOnMap(mgr.map)'],
  // The young limit of such a kind does not count, nor the adults' one.
  M130: [engine, '(config.maxFemales != -1 || config.maxFemalesYoung != -1)', '(config.maxFemales != -1)'],
  M131: [engine, '(config.maxFemales != -1 || config.maxFemalesYoung != -1)', '(config.maxFemalesYoung != -1)'],
  // A limit of a sexed kind turns the mod's list on too.
  M132: [engine, 'config?.animal != null && KindSexHelper.IsSexless(config.animal) && (config.maxFemales', 'config?.animal != null && (config.maxFemales'],
  // The guard of a config that is null itself.
  M133: [engine, 'config?.animal != null && KindSexHelper.IsSexless(config.animal)', 'config.animal != null && KindSexHelper.IsSexless(config.animal)'],
  // The guard of a config without a kind.
  M134: [engine, 'config?.animal != null && KindSexHelper.IsSexless(config.animal)', 'KindSexHelper.IsSexless(config.animal)'],
  // The patch asks of the mod's settings alone again — the gate is not asked.
  M135: [patch, '!SlaughterListBuilder.ReplacesGameList(comp.settings, __instance)', '!comp.settings.AnyCustomization'],
  // The patch of the list is ordered after Zoology's patches by their owner (ASM-0122): the attribute is taken off, names
  // another owner of that mod (the one its lactation patches under — it has no patch on this getter), or orders the
  // patch before. In the order where the mod's patch is applied first, and after the other mod's patches are put back,
  // its postfix then runs last and its list stays.
  M141: [patch, /\[HarmonyAfter\("com\.abobashark\.zoology\.bionic"\)\]\r?\n/, ''],
  M142: [patch, 'HarmonyAfter("com.abobashark.zoology.bionic")', 'HarmonyAfter("com.abobashark.zoology.lactation")'],
  M143: [patch, 'HarmonyAfter("com.abobashark.zoology.bionic")', 'HarmonyBefore("com.abobashark.zoology.bionic")'],
  // The gestation period is read as a sign: a kind whose period is zero is taken for one that cannot get pregnant.
  M144: [helper, 'return race.hasGenders', 'return race.hasGenders && race.gestationPeriodDays != 0f'],
  // The condition without a trait is offered to every kind: a kind without a sex gets its entry too — the mutant
  // offers it to a kind without a sex alone (sexless-animals-check, the add menu).
  M145: [core + 'Settings/KindSettings/SpecialSettings/Conditions/Unconditional/UnconditionalConditionOptionsSource.cs', '        options.Add(new FloatMenuOption(', '        if (KindSexHelper.IsSexless(animalDef)) options.Add(new FloatMenuOption('],
  // The unfertilized egg of the framework's component counts as a fertilized one: the monitor of Alpha Animals
  // is spared by the Never and Defer modes with no young coming.
  M146: [eggCarrier, ' > 0', ' >= 0'],
  // The second carrier is gone: an animal of the framework's component is never pregnant and its progress is
  // never read — the framework's egg layer is as invisible to the mod as before the carriers.
  M147: [eggHelper, ' ?? FrameworkEggCarrier.GetCarrier(p)', ''],
  // The game's carrier takes an unfertilized egg for a fertilized one: the old rule «Оплодотворённое яйцо» and the
  // condition «Беременна» by Matches on the game's egg layer — the lines M146 and M147 do not touch.
  M148: [core + 'Settings/KindSettings/KindPrioritySettings/Rules/Pregnancy/Helpers/GameEggCarrier.cs', '== egg.Props.eggFertilizedDef', '!= egg.Props.eggFertilizedDef'],
};

if (root && id === '--list') {
  console.log(Object.keys(mutations).join(' '));
  process.exit(0);
}

if (!root || !mutations[id]) {
  console.error(`usage: node mutate-sexless.js <worktree> <${Object.keys(mutations)[0]}..${Object.keys(mutations).at(-1)}> | --list`);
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
console.log(`${id}: ${path.basename(file)}: ${found.trim().slice(0, 90).replace(/\r?\n\s*/g, ' ')} -> ${to.trim() ? to.trim().slice(0, 70).replace(/\r?\n\s*/g, ' ') : '(removed)'}`);
