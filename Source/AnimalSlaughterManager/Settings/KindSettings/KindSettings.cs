using System.Linq;
using Verse;

namespace ASM;

/// <summary>
/// Per-animal-kind slaughter settings, layered on top of vanilla AutoSlaughterConfig: the age preferences, the priority
/// rules of the kind's sex×age buckets (four, or two for a kind without sexes) and the special rules.
/// </summary>
public class KindSettings : IExposable
{
    public KindPreferenceSettings preferenceSettings;
    public KindPrioritySettings prioritySettings = new();

    /// <summary>
    /// The special rules: the protection and force-cull lists; the elements are the integrations' own rule types
    /// (see ISpecialRule).
    /// </summary>
    public SpecialRulesSettings specialRules = new();

    /// <summary>
    /// What becomes of the kind's animals over its limits: slaughtered, or released to the wild by the game's own
    /// designation (surplus-release.md).
    /// </summary>
    public SurplusAction surplusAction = SurplusAction.Slaughter;

    /// <summary>
    /// Hands the map these settings belong to, when they are a map's, down to every part that names it in a line of the
    /// log: the kind's lists, its directions and its special rules (SpecialRulesSettings.HandDownMap). The root gives it
    /// (SlaughterSettings.HandDownMap, GetKindSettings).
    /// </summary>
    public void HandDownMap(Map? map)
    {
        prioritySettings.map = map;
        preferenceSettings.map = map;
        specialRules.HandDownMap(map);
    }

    public KindSettings()
    {
        preferenceSettings = new();
    }

    public KindSettings(GlobalSettings globals)
    {
        preferenceSettings = new(globals.preferenceSettings);
    }

    /// <summary>True when this kind deviates from vanilla behaviour and must be recomputed.</summary>
    public bool Customized => preferenceSettings.Customized || prioritySettings.HasRules || specialRules.Customized
        || surplusAction != SurplusAction.Slaughter;

    /// <summary>
    /// Whether the reset of the priorities has something to undo: a direction of the kind's buckets that is not the
    /// global one — what makes the kind no follower of the globals — or a rule in a list. The priorities' reset
    /// button asks only when it is true.
    /// </summary>
    public bool IsPrioritiesCustomized(ThingDef kind, GlobalSettings globals) =>
        !preferenceSettings.Matches(globals.preferenceSettings, kind) || prioritySettings.HasRules;

    /// <summary>
    /// Whether the reset of the whole kind has something to undo: the priorities' (IsPrioritiesCustomized), a special
    /// rule or the release mode of the surplus. The kind's reset button asks only when it is true.
    /// </summary>
    public bool HasSomethingToReset(ThingDef kind, GlobalSettings globals) =>
        IsPrioritiesCustomized(kind, globals) || specialRules.Customized || surplusAction != SurplusAction.Slaughter;

    public void Reset()
    {
        preferenceSettings.Reset();
        prioritySettings.Reset();
        specialRules.Reset();
        surplusAction = SurplusAction.Slaughter;
    }

    public void Reset(GlobalSettings globals)
    {
        preferenceSettings.Reset(globals.preferenceSettings);
        prioritySettings.Reset();
        specialRules.Reset();
        surplusAction = SurplusAction.Slaughter;
    }

    public void ExposeData()
    {
        preferenceSettings.ExposeData();
        prioritySettings.ExposeData();

        // Scribed inline under the version-1 labels, so main's saves read as-is.
        specialRules.ExposeData();

        // A save before the release mode has no such node: the slaughter, as it was.
        Scribe_Values.Look(ref surplusAction, "surplusAction", SurplusAction.Slaughter);
    }

    /// <summary>The kind's slice of a preset: the kind's buckets alone — a kind without sexes carries its two.</summary>
    public KindPreset ToPreset(ThingDef def) => new()
    {
        AnimalDefName = def.defName,
        Preferences = preferenceSettings.ToPreset(def),
        Priorities = prioritySettings.ToPreset(def),
        SurplusAction = surplusAction,
        ProtectRules = [.. specialRules.protectRules.rules.Select(r => r.ToPreset())],
        ForceCullRules = [.. specialRules.forceCullRules.rules.Select(r => r.ToPreset())]
    };

    public void FromPreset(KindPreset preset, ThingDef? kind = null)
    {
        Reset();

        // The kind's buckets alone come from the preset — of a kind without sexes its two; no male or female list of
        // it is filled. Without a kind, every bucket does.

        preferenceSettings.FromPreset(preset.Preferences, kind);
        prioritySettings.FromPreset(preset.Priorities, kind);
        surplusAction = preset.SurplusAction;
        // A preset comes from a file: only the protection rules' own models can fill the list. A rule that cannot
        // work for the kind's animals — a pregnancy the kind cannot have — is left out, as in a list preset.
        specialRules.protectRules.rules = [.. preset.ProtectRules.OfType<BaseProtectRulePreset>().Select(p => p.ToProtectRule()).Where(r => !r.HasNullDef && r.WorksForKind(kind))];
        specialRules.forceCullRules.rules = [.. preset.ForceCullRules.Select(p => p.ToRule()).Where(r => !r.HasNullDef && r.WorksForKind(kind))];
        specialRules.FitScopes(kind);

        SettingsChangeTracker.Raise();
    }

    /// <summary>
    /// Brings the kind's lists and directions to its buckets once the save is read, and the scopes of its special rules
    /// to its animals. It waits for no post-load pass of the settings' own — they come in no order — so the root
    /// settings call it for every kind (SlaughterSettings.ExposeData).
    /// </summary>
    public void AfterLoad(ThingDef kind)
    {
        prioritySettings.FitBuckets(kind);
        preferenceSettings.FitBuckets(kind);
        FitScopes(kind);
    }

    /// <summary>Brings the condition rules of both lists to the scopes their conditions take for animals of the kind.</summary>
    public void FitScopes(ThingDef? kind) => specialRules.FitScopes(kind);
}
