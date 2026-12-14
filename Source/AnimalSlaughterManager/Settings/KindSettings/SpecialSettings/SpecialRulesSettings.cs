using Verse;

namespace ASM;

/// <summary>
/// The kind's special rules: the protection and force-cull lists. The elements are the integrations' rule types; a
/// protection rule selects its own stock (IProtectRule), a force-cull rule only needs to match. Exposed inline under
/// main's labels, so main's saves read as-is.
/// </summary>
public class SpecialRulesSettings : IExposable
{
    public SpecialRulesSet<IProtectRule> protectRules = new(SpecialListKind.Protect);
    public SpecialRulesSet<ISpecialRule> forceCullRules = new(SpecialListKind.ForceCull);

    /// <summary>
    /// The map these settings belong to, when they are a map's: handed down by the kind's settings (KindSettings.Map)
    /// to the lists, which name the map in a line of the log.
    /// </summary>
    public Map? Map
    {
        set
        {
            protectRules.map = value;
            forceCullRules.map = value;
        }
    }

    public bool Customized => protectRules.HasRules || forceCullRules.HasRules;

    /// <summary>Brings the condition rules of both lists to the scopes their conditions take (SpecialRulesSet<T>.FitScopes).</summary>
    public void FitScopes(ThingDef? kind = null)
    {
        protectRules.FitScopes(kind);
        forceCullRules.FitScopes(kind);
    }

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
