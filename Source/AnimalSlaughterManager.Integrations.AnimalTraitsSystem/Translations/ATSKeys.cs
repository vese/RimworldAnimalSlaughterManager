namespace ASM;

/// <summary>
/// Ключи переводов интеграции Animal Traits System. Каждая константа 1:1 соответствует keyed-переводу
/// в Languages/{English,Russian}/Keyed/ASM.AnimalTraitsSystem.xml. Использовать ATSKeys.X.Translate() вместо
/// "ASM.X".Translate(), чтобы переименования ловились на этапе компиляции.
/// </summary>
public static class ATSKeys
{
    public const string ATSNotDetected = "ASM.ATSNotDetected";
    public const string AddSelected = "ASM.AddSelected";
    public const string Bad = "ASM.Bad";
    public const string CondAddTrait = "ASM.CondAddTrait";
    public const string CondGeneralAnyTrait = "ASM.CondGeneralAnyTrait";
    public const string CondHasTrait = "ASM.CondHasTrait";
    public const string CondInheritableNegativeHas = "ASM.CondInheritableNegativeHas";
    public const string CondInheritableNegativeMissing = "ASM.CondInheritableNegativeMissing";
    public const string CondInheritablePositiveHas = "ASM.CondInheritablePositiveHas";
    public const string CondInheritablePositiveMissing = "ASM.CondInheritablePositiveMissing";
    public const string CondInheritableTraitHas = "ASM.CondInheritableTraitHas";
    public const string CondInheritableTraitMissing = "ASM.CondInheritableTraitMissing";
    public const string CondNegativeHas = "ASM.CondNegativeHas";
    public const string CondNegativeMissing = "ASM.CondNegativeMissing";
    public const string CondNoTrait = "ASM.CondNoTrait";
    public const string CondNonInheritableNegativeHas = "ASM.CondNonInheritableNegativeHas";
    public const string CondNonInheritableNegativeMissing = "ASM.CondNonInheritableNegativeMissing";
    public const string CondNonInheritablePositiveHas = "ASM.CondNonInheritablePositiveHas";
    public const string CondNonInheritablePositiveMissing = "ASM.CondNonInheritablePositiveMissing";
    public const string CondNonInheritableTraitHas = "ASM.CondNonInheritableTraitHas";
    public const string CondNonInheritableTraitMissing = "ASM.CondNonInheritableTraitMissing";
    public const string CondPositiveHas = "ASM.CondPositiveHas";
    public const string CondPositiveMissing = "ASM.CondPositiveMissing";
    public const string CondTraitHas = "ASM.CondTraitHas";
    public const string CondTraitMissing = "ASM.CondTraitMissing";
    public const string Good = "ASM.Good";
    public const string HideColumn = "ASM.HideColumn";
    public const string ResetColumns = "ASM.ResetColumns";
    public const string ShowAllColumns = "ASM.ShowAllColumns";
    public const string SortBy = "ASM.SortBy";
    public const string Trait = "ASM.Trait";
    public const string TypeCol = "ASM.TypeCol";
    public const string InheritabilityCol = "ASM.InheritabilityCol";
    public const string TraitInheritable = "ASM.TraitInheritable";
    public const string TraitNotInheritable = "ASM.TraitNotInheritable";
    public const string ApplicabilityCol = "ASM.ApplicabilityCol";
    public const string TraitApplicable = "ASM.TraitApplicable";
    public const string TraitNotApplicable = "ASM.TraitNotApplicable";
    public const string TraitNotApplicableTip = "ASM.TraitNotApplicableTip";
    public const string TraitSetNotApplicableTip = "ASM.TraitSetNotApplicableTip";
    // The same icon for the rule «without» what the kind is never given: such a rule holds for every animal of the kind.
    public const string TraitCoversAllTip = "ASM.TraitCoversAllTip";
    public const string TraitSetCoversAllTip = "ASM.TraitSetCoversAllTip";
}
