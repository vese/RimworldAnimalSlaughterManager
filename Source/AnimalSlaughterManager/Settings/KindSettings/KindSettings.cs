using System.Linq;
using Verse;

namespace ASM;

/// <summary>
/// Per-animal-kind slaughter settings, layered on top of vanilla AutoSlaughterConfig: the age preferences, the priority
/// rules of four sex×age buckets and the special rules.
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

    public KindSettings()
    {
        preferenceSettings = new();
    }

    public KindSettings(GlobalSettings globals)
    {
        preferenceSettings = new(globals.preferenceSettings);
    }

    /// <summary>True when this kind deviates from vanilla behaviour and must be recomputed.</summary>
    public bool Customized => preferenceSettings.Customized || prioritySettings.HasRules || specialRules.Customized;

    public void Reset()
    {
        preferenceSettings.Reset();
        prioritySettings.Reset();
        specialRules.Reset();
    }

    public void Reset(GlobalSettings globals)
    {
        preferenceSettings.Reset(globals.preferenceSettings);
        prioritySettings.Reset();
        specialRules.Reset();
    }

    public void ExposeData()
    {
        preferenceSettings.ExposeData();
        prioritySettings.ExposeData();

        // Scribed inline under the version-1 labels, so main's saves read as-is.
        specialRules.ExposeData();
    }

    /// <summary>The kind's slice of a preset.</summary>
    public KindPreset ToPreset(ThingDef def) => new()
    {
        AnimalDefName = def.defName,
        Preferences = preferenceSettings.ToPreset(),
        Priorities = prioritySettings.ToPreset(),
        ProtectRules = [.. specialRules.protectRules.rules.Select(r => r.ToPreset())],
        ForceCullRules = [.. specialRules.forceCullRules.rules.Select(r => r.ToPreset())]
    };

    public void FromPreset(KindPreset preset, ThingDef? kind = null)
    {
        Reset();

        preferenceSettings.FromPreset(preset.Preferences);
        prioritySettings.FromPreset(preset.Priorities);
        // A preset comes from a file: only the protection rules' own models can fill the list.
        specialRules.protectRules.rules = [.. preset.ProtectRules.OfType<BaseProtectRulePreset>().Select(p => p.ToProtectRule()).Where(r => !r.HasNullDef)];
        specialRules.forceCullRules.rules = [.. preset.ForceCullRules.Select(p => p.ToRule()).Where(r => !r.HasNullDef)];
        specialRules.FitScopes(kind);

        SettingsChangeTracker.Raise();
    }

    /// <summary>Brings the condition rules of both lists to the scopes their conditions take for animals of the kind.</summary>
    public void FitScopes(ThingDef? kind) => specialRules.FitScopes(kind);
}
