using System.Collections.Generic;
using System.Linq;
using Verse;

namespace ASM;

/// <summary>
/// Preset browser of the All scope (opened from the slaughter manager window): lists only the all-animals presets;
/// saving writes the map's full settings, applying replaces them wholesale.
/// </summary>
public class Dialog_SettingsPresetBrowser : Dialog_PresetBrowser
{
    private readonly ASM_MapComp comp;

    protected override IEnumerable<PresetScope> OfferedScopes => [PresetScope.All];

    protected override bool HasData => comp.settings.AllKindSettings.Any(k => k.Value.Customized);

    public Dialog_SettingsPresetBrowser(ASM_MapComp comp)
    {
        this.comp = comp;
        optionalTitle = ASMKeys.PresetTitleAll.Translate();
        targetLabel = optionalTitle;
    }

    protected override void Save(string name) => PresetRepository.Save(name, PresetScope.All, comp.settings.ToPreset());

    // The question of a Load chooses by checkboxes: every kind of the preset, switched on, with every list of it under
    // it, switched on (the rule «Выбор источника загрузки»).
    protected override PresetLoadChoice? GetLoadChoice(PresetEntry entry) => PresetLoadChoice.ForAll(PresetRepository.ReadAllKindsSettings(entry));

    protected override bool Apply(PresetEntry entry) => ApplyFrom(entry, new PresetLoadSource());

    protected override bool ApplyFrom(PresetEntry entry, PresetLoadSource source)
    {
        if (PresetRepository.ReadAllKindsSettings(entry) is not { } dto)
        {
            return false;
        }

        foreach (var slice in TakeChosen(dto, source.ListsOfKinds).Kinds)
        {
            // A kind the game does not know is skipped, as the applying of the whole preset skips it.
            if (GenDefDatabase.GetDef(typeof(ThingDef), slice.AnimalDefName, false) is ThingDef def)
            {
                comp.settings.GetKindSettings(def).FromPreset(slice, def);
            }
        }

        SettingsChangeTracker.Raise();

        return true;
    }

    // The preset as the question chose it: the kinds switched on alone, each with its lists switched on; a list switched
    // off under a kind comes to the settings with the map's own rules of that list in its place, so it stays as it is
    // while the kind's other lists, preferences and special lists load. The preset as it is where the kinds are not
    // chosen (null).
    private AllKindsPreset TakeChosen(AllKindsPreset dto, IReadOnlyDictionary<string, IReadOnlyCollection<RuleBucket>>? listsOfKinds)
    {
        if (listsOfKinds is null)
        {
            return dto;
        }

        var taken = new AllKindsPreset();

        foreach (var kd in dto.Kinds)
        {
            if (!listsOfKinds.TryGetValue(kd.AnimalDefName ?? string.Empty, out var lists))
            {
                continue;
            }

            var priorities = new PrioritySettingsPreset();
            // A kind the game does not know is skipped, as the applying of the whole preset skips it.
            var def = GenDefDatabase.GetDef(typeof(ThingDef), kd.AnimalDefName, false) as ThingDef;

            if (def == null)
            {
                continue;
            }

            var own = comp.settings.GetKindSettings(def).prioritySettings;

            foreach (var bucket in KindPrioritySettings.GetBuckets(null))
            {
                priorities.SetBucket(bucket, lists.Contains(bucket) ? kd.Priorities.GetBucket(bucket) : own.ToPreset(bucket));
            }

            taken.Kinds.Add(new KindPreset { AnimalDefName = kd.AnimalDefName ?? string.Empty, Preferences = kd.Preferences, Priorities = priorities, ProtectRules = kd.ProtectRules, ForceCullRules = kd.ForceCullRules });
        }

        return taken;
    }

    // A preset here replaces every kind's settings of the map.
    protected override TaggedString GetConfirmLoadText(PresetEntry entry) =>
        ASMKeys.ConfirmLoadPreset.Translate(entry.name, ASMKeys.LoadTargetAll.Translate());
}
