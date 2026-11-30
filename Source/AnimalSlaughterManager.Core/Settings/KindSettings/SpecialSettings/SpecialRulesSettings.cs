using Verse;

namespace ASM;

/// <summary>
/// The kind's special rules: the protection and force-cull lists. The elements are the integrations' rule types; a
/// protection rule selects its own stock (IProtectRule), a force-cull rule only needs to match. Exposed inline under
/// main's labels, so main's saves read as-is.
/// </summary>
public class SpecialRulesSettings : IExposable
{
    // The preset folders keep the names of the lists' first release.
    public SpecialRulesSet<IProtectRule> protectRules = new(SpecialListKind.Protect, "Keep");
    public SpecialRulesSet<ISpecialRule> forceCullRules = new(SpecialListKind.ForceCull, "ForceCull");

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
