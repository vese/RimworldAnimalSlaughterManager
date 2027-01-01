namespace ASM;

/// <summary>
/// Ключи переводов интеграции Animal Genetics. Каждая константа 1:1 соответствует keyed-переводу
/// в Languages/{English,Russian}/Keyed/ASM.AnimalGenetics.xml. Использовать AGKeys.X.Translate() вместо
/// "ASM.X".Translate(), чтобы переименования ловились на этапе компиляции.
/// </summary>
public static class AGKeys
{
    public const string CondAddGeneticTrait = "ASM.CondAddGeneticTrait";
    public const string CondGeneticTraitBelow = "ASM.CondGeneticTraitBelow";
    public const string CondGeneticTraitAbove = "ASM.CondGeneticTraitAbove";
    public const string GeneticTraitThresholdTip = "ASM.GeneticTraitThresholdTip";
    public const string GeneticTraitRuleNeedsAg = "ASM.GeneticTraitRuleNeedsAg";
    public const string GeneticTraitRuleUntracked = "ASM.GeneticTraitRuleUntracked";
    public const string GeneticTraitRuleNotGatherable = "ASM.GeneticTraitRuleNotGatherable";
    public const string GeneticTraitConditionNeedsAg = "ASM.GeneticTraitConditionNeedsAg";
    public const string AGNotDetected = "ASM.AGNotDetected";
}
