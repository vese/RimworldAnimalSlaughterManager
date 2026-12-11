namespace ASM;

/// <summary>The preset model of a condition of the special lists; ToCondition creates the condition filled from it.</summary>
public abstract class SpecialListConditionPreset
{
    public abstract SpecialListCondition ToCondition();
}
