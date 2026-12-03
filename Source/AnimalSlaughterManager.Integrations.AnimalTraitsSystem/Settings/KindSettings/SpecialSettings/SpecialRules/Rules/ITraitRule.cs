using Verse;

namespace ASM;

/// <summary>An ATS trait element of a special-rules list.</summary>
public interface ITraitRule : ISpecialRule
{
    void SetTrait(HediffDef t);
}
