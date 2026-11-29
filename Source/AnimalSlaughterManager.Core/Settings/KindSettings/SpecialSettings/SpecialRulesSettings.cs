using Verse;

namespace ASM;

/// <summary>The kind's special rules: the protection (breeding stock) and force-cull lists.
/// The elements are the integrations' own rule types (see ISpecialRule); the lists themselves
/// are the core's. Exposed inline by KindSettings under the version-1 labels, so main's saves
/// read without migration.</summary>
public class SpecialRulesSettings : IExposable
{
    public SpecialRulesSet<ISpecialRule> protectRules = new();
    public SpecialRulesSet<ISpecialRule> forceCullRules = new();

    public bool Customized => protectRules.HasRules || forceCullRules.HasRules;

    public void Reset()
    {
        protectRules.Clear();
        forceCullRules.Clear();
    }

    public void ExposeData()
    {
        protectRules.ExposeData("keepTraits");
        forceCullRules.ExposeData("forceCullTraits");
    }
}
