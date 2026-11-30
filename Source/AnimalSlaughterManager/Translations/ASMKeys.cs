namespace ASM;

// TODO: разбить на классы по фичам

/// <summary>
/// Ключи переводов Animal Slaughter Manager. Каждая константа 1:1 соответствует keyed-переводу
/// в Languages/{English,Russian}/Keyed/ASM.xml. Использовать ASMKeys.X.Translate() вместо
/// "ASM.X".Translate(), чтобы переименования ловились на этапе компиляции.
/// </summary>
public static class ASMKeys
{
    public const string ATSNotDetected = "ASM.ATSNotDetected";

    public const string AddCondition = "ASM.AddCondition";
    public const string AddSpecialRule = "ASM.AddSpecialRule";

    public const string AddSelected = "ASM.AddSelected";

    public const string AddTrait = "ASM.AddTrait";

    public const string AdultFemales = "ASM.AdultFemales";

    public const string AdultMales = "ASM.AdultMales";

    public const string AgeAdult = "ASM.AgeAdult";

    public const string AgeBoth = "ASM.AgeBoth";

    public const string AgeScope = "ASM.AgeScope";

    public const string AgeYoung = "ASM.AgeYoung";

    public const string AlertConditionDesc = "ASM.AlertConditionDesc";

    public const string AlertConditionLabel = "ASM.AlertConditionLabel";

    public const string Bad = "ASM.Bad";

    public const string Clear = "ASM.Clear";

    public const string ClearList = "ASM.ClearList";

    public const string CondAddDisease = "ASM.CondAddDisease";

    public const string CondAddTraining = "ASM.CondAddTraining";

    public const string CondAddTrait = "ASM.CondAddTrait";

    public const string CondBondHas = "ASM.CondBondHas";

    public const string CondBondMissing = "ASM.CondBondMissing";

    public const string CondDiseaseAnyHas = "ASM.CondDiseaseAnyHas";

    public const string CondDiseaseAnyMissing = "ASM.CondDiseaseAnyMissing";

    public const string CondHas = "ASM.CondHas";

    public const string CondHasSub = "ASM.CondHasSub";

    public const string CondHasTip = "ASM.CondHasTip";

    public const string CondInheritableNegativeHas = "ASM.CondInheritableNegativeHas";

    public const string CondInheritableNegativeMissing = "ASM.CondInheritableNegativeMissing";

    public const string CondInheritablePositiveHas = "ASM.CondInheritablePositiveHas";

    public const string CondInheritablePositiveMissing = "ASM.CondInheritablePositiveMissing";

    public const string CondInheritableTraitHas = "ASM.CondInheritableTraitHas";

    public const string CondInheritableTraitMissing = "ASM.CondInheritableTraitMissing";

    public const string CondMissing = "ASM.CondMissing";

    public const string CondMissingSub = "ASM.CondMissingSub";

    public const string CondMissingTip = "ASM.CondMissingTip";

    public const string CondNegativeHas = "ASM.CondNegativeHas";

    public const string CondNegativeMissing = "ASM.CondNegativeMissing";

    public const string CondNonInheritableNegativeHas = "ASM.CondNonInheritableNegativeHas";

    public const string CondNonInheritableNegativeMissing = "ASM.CondNonInheritableNegativeMissing";

    public const string CondNonInheritablePositiveHas = "ASM.CondNonInheritablePositiveHas";

    public const string CondNonInheritablePositiveMissing = "ASM.CondNonInheritablePositiveMissing";

    public const string CondNonInheritableTraitHas = "ASM.CondNonInheritableTraitHas";

    public const string CondNonInheritableTraitMissing = "ASM.CondNonInheritableTraitMissing";

    public const string CondPositiveHas = "ASM.CondPositiveHas";

    public const string CondPositiveMissing = "ASM.CondPositiveMissing";

    public const string CondPregnantHas = "ASM.CondPregnantHas";

    public const string CondPregnantMissing = "ASM.CondPregnantMissing";

    public const string CondPresetCrossBucket = "ASM.CondPresetCrossBucket";

    public const string CondPresetTitle = "ASM.CondPresetTitle";

    public const string CondPresets = "ASM.CondPresets";

    public const string ValidationDuplicate = "ASM.ValidationDuplicate";
    public const string ValidationRedundant = "ASM.ValidationRedundant";
    public const string ValidationExhausts = "ASM.ValidationExhausts";
    public const string CondProblemTip = "ASM.CondProblemTip";

    public const string CondToggleTip = "ASM.CondToggleTip";

    public const string CondTraitHas = "ASM.CondTraitHas";

    public const string CondTraitMissing = "ASM.CondTraitMissing";

    public const string CondTrainingFull = "ASM.CondTrainingFull";

    public const string CondTrainingLearned = "ASM.CondTrainingLearned";

    public const string CondTrainingLearnedSub = "ASM.CondTrainingLearnedSub";

    public const string CondTrainingNone = "ASM.CondTrainingNone";

    public const string CondTrainingNot = "ASM.CondTrainingNot";

    public const string CondTrainingNotSub = "ASM.CondTrainingNotSub";

    public const string CondTrainingPartial = "ASM.CondTrainingPartial";

    public const string CondTrainingPartialOrFull = "ASM.CondTrainingPartialOrFull";

    public const string ConfigureKind = "ASM.ConfigureKind";

    public const string ConfirmDelete = "ASM.ConfirmDelete";

    public const string ConfirmDeleteKind = "ASM.ConfirmDeleteKind";

    public const string ConfirmDeleteList = "ASM.ConfirmDeleteList";

    public const string ConfirmOverwrite = "ASM.ConfirmOverwrite";
    public const string ConfirmGlobalChange = "ASM.ConfirmGlobalChange";
    public const string ChangeGlobalSetting = "ASM.ChangeGlobalSetting";

    public const string Copy = "ASM.Copy";

    public const string CopyConditions = "ASM.CopyConditions";

    public const string DeletePreset = "ASM.DeletePreset";

    public const string EggLayInfo = "ASM.EggLayInfo";

    public const string ForceCullTraits = "ASM.ForceCullTraits";

    public const string ForceCullTraitsHelp = "ASM.ForceCullTraitsHelp";

    public const string GenderAny = "ASM.GenderAny";

    public const string GenderFemale = "ASM.GenderFemale";

    public const string GenderMale = "ASM.GenderMale";

    public const string GenderScope = "ASM.GenderScope";

    public const string GeneralTabHelp = "ASM.GeneralTabHelp";

    public const string Good = "ASM.Good";

    public const string HideColumn = "ASM.HideColumn";

    public const string IndicatorForceCull = "ASM.IndicatorForceCull";

    public const string IndicatorPriority = "ASM.IndicatorPriority";

    public const string IndicatorProtection = "ASM.IndicatorProtection";

    public const string Keep = "ASM.Keep";

    public const string KeepTraits = "ASM.KeepTraits";

    public const string KeepTraitsHelp = "ASM.KeepTraitsHelp";

    public const string KindPresets = "ASM.KindPresets";

    public const string LoadPreset = "ASM.LoadPreset";

    public const string Manage = "ASM.Manage";

    public const string ManageDesc = "ASM.ManageDesc";

    public const string ManagePresets = "ASM.ManagePresets";

    public const string NoPresets = "ASM.NoPresets";

    public const string NoPresetsFiltered = "ASM.NoPresetsFiltered";

    public const string OldestFirst = "ASM.OldestFirst";

    public const string OverwritePreset = "ASM.OverwritePreset";

    public const string PasteConditions = "ASM.PasteConditions";

    public const string PregAlways = "ASM.PregAlways";

    public const string PregDefer = "ASM.PregDefer";

    public const string PregNever = "ASM.PregNever";

    public const string PresetAllMark = "ASM.PresetAllMark";

    public const string PresetKindMark = "ASM.PresetKindMark";

    public const string PresetPriorityListMark = "ASM.PresetPriorityListMark";

    public const string PresetSpecialListMark = "ASM.PresetSpecialListMark";

    public const string PresetLoaded = "ASM.PresetLoaded";

    public const string PresetNoSlice = "ASM.PresetNoSlice";
    public const string OpenPresetsFolder = "ASM.OpenPresetsFolder";
    public const string OpenPresetsFolderTip = "ASM.OpenPresetsFolderTip";

    public const string PresetOverwritten = "ASM.PresetOverwritten";

    public const string PresetSaved = "ASM.PresetSaved";

    public const string PresetTitleAll = "ASM.PresetTitleAll";

    public const string PresetTitleForceCull = "ASM.PresetTitleForceCull";

    public const string PresetTitleKeep = "ASM.PresetTitleKeep";

    public const string PresetTitleKind = "ASM.PresetTitleKind";

    public const string PriorityHelp = "ASM.PriorityHelp";

    public const string ProtIndivSub = "ASM.ProtIndivSub";

    public const string ProtTraits = "ASM.ProtTraits";

    public const string Protect = "ASM.Protect";

    public const string ProtectHeaderTip = "ASM.ProtectHeaderTip";

    public const string ProtectedDesc = "ASM.ProtectedDesc";

    public const string Protection = "ASM.Protection";

    public const string RemoveTrait = "ASM.RemoveTrait";

    public const string ResetKind = "ASM.ResetKind";

    public const string ResetPriorities = "ASM.ResetPriorities";

    public const string ResetSpecialRules = "ASM.ResetSpecialRules";

    public const string SavePreset = "ASM.SavePreset";

    public const string SettingLogging = "ASM.SettingLogging";

    public const string SettingLoggingDesc = "ASM.SettingLoggingDesc";

    public const string Settings = "ASM.Settings";

    public const string SettingsDesc = "ASM.SettingsDesc";

    public const string ShowAllColumns = "ASM.ShowAllColumns";

    public const string SortBy = "ASM.SortBy";

    public const string TabExceptions = "ASM.TabExceptions";

    public const string TabGeneral = "ASM.TabGeneral";

    public const string TabPriorities = "ASM.TabPriorities";

    public const string TipAllToKind = "ASM.TipAllToKind";

    public const string TipAllToList = "ASM.TipAllToList";

    public const string TipIndiv = "ASM.TipIndiv";

    public const string TipKindToList = "ASM.TipKindToList";

    public const string TipTraits = "ASM.TipTraits";

    public const string Trait = "ASM.Trait";

    public const string TraitListPresets = "ASM.TraitListPresets";

    public const string TypeCol = "ASM.TypeCol";
    public const string InheritabilityCol = "ASM.InheritabilityCol";
    public const string TraitInheritable = "ASM.TraitInheritable";
    public const string TraitNotInheritable = "ASM.TraitNotInheritable";

    public const string Unprotect = "ASM.Unprotect";

    public const string ValidationProblems = "ASM.ValidationProblems";

    public const string YoungFemales = "ASM.YoungFemales";

    public const string YoungMales = "ASM.YoungMales";

    public const string YoungestFirst = "ASM.YoungestFirst";
}
