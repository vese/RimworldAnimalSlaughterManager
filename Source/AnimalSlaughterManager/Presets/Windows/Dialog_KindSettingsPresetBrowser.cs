using System.Collections.Generic;
using System.Linq;
using Verse;

namespace ASM;

/// <summary>
/// Preset browser of the Kind scope: the kind's presets plus the All presets (an All row carries its scope mark;
/// applying takes this kind's slice).
/// </summary>
public class Dialog_KindSettingsPresetBrowser : Dialog_PresetBrowser
{
    private readonly ThingDef kind;
    private readonly KindSettings settings;

    protected override IEnumerable<PresetScope> OfferedScopes => [PresetScope.Kind, PresetScope.All];

    protected override bool HasData => settings.Customized;

    public Dialog_KindSettingsPresetBrowser(ThingDef kind, KindSettings settings)
    {
        this.kind = kind;
        this.settings = settings;
        targetLabel = kind.LabelCap;
        optionalTitle = ASMKeys.PresetTitleKind.Translate(targetLabel);
    }

    protected override void Save(string name) =>
        PresetRepository.Save(name, PresetScope.Kind, settings.ToPreset(kind));

    // A Kind preset stands as its kind with the lists under it, an All preset as every kind with the lists of the chosen
    // one under it: the Load takes the kind chosen in the question by the radio, the target's own by default, and the
    // lists switched on under it — all of them by default.
    protected override PresetLoadChoice? GetLoadChoice(PresetEntry entry) =>
        entry.scope == PresetScope.All ? PresetLoadChoice.ForKind(PresetRepository.ReadAllKindsSettings(entry), kind)
        : entry.scope == PresetScope.Kind ? PresetLoadChoice.ForKind(PresetRepository.ReadKindSettings(entry, kind), kind)
        : null;

    protected override bool Apply(PresetEntry entry) => ApplyFrom(entry, new PresetLoadSource());

    protected override bool ApplyFrom(PresetEntry entry, PresetLoadSource source)
    {
        var kd = PresetRepository.ReadKindSettings(entry, kind, source.KindDefName);

        if (kd == null)
        {
            return false;
        }

        // A list switched off in the question is left as it is: the slice comes to the settings with the target's own
        // rules in place of that list, and the whole slice applies as ever — its other lists, preferences and special
        // lists with it.
        settings.FromPreset(WithListsKept(kd, source.Buckets), kind);

        return true;
    }

    // The preset's slice with every list switched off replaced by the target's own rules of that list; the slice as it is
    // where the lists are not chosen (null).
    private KindPreset WithListsKept(KindPreset kd, IReadOnlyCollection<RuleBucket>? buckets)
    {
        if (buckets is null)
        {
            return kd;
        }

        var priorities = new PrioritySettingsPreset();
        var own = settings.prioritySettings;

        foreach (var bucket in KindPrioritySettings.GetBuckets(kind))
        {
            priorities.SetBucket(bucket, buckets.Contains(bucket) ? kd.Priorities.GetBucket(bucket) : own.ToPreset(bucket));
        }

        return new KindPreset { AnimalDefName = kd.AnimalDefName, Preferences = kd.Preferences, Priorities = priorities, ProtectRules = kd.ProtectRules, ForceCullRules = kd.ForceCullRules };
    }

    protected override string? GetRowMark(PresetEntry entry) =>
        entry.scope == PresetScope.All ? ASMKeys.PresetAllMark.Translate() : null;

    protected override string? GetRowTip(PresetEntry entry) =>
        entry.scope == PresetScope.All ? ASMKeys.TipAllToKind.Translate(targetLabel) : null;

    protected override bool CanOverwrite(PresetEntry entry) => entry.scope == PresetScope.Kind && HasData;

    protected override bool CanDelete(PresetEntry entry) => entry.DeletableFrom(PresetScope.Kind);

    protected override string GetConfirmDeleteText(PresetEntry entry) => string.Format(ASMKeys.ConfirmDeleteKind.Translate(), entry.name);
}
