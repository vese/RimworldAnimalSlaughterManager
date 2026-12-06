using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>
/// Preset browser of the PriorityList scope (one age×sex bucket): the bucket presets of all four buckets plus Kind/All
/// presets (their bucket slice is taken on apply); rows of other buckets and scopes carry a mark. A kind without a
/// sex names its two buckets by age alone (KindPrioritySettings.GetTitle); the folders stay the four.
/// </summary>
public class Dialog_KindPrioritiesListPresetBrowser : Dialog_PresetBrowser
{
    private readonly KindPrioritySettings prioritySettings;
    private readonly ThingDef kind;
    private readonly bool male;
    private readonly bool adult;
    private readonly string bucket;

    protected override IEnumerable<PresetScope> OfferedScopes => [PresetScope.PriorityList, PresetScope.Kind, PresetScope.All];

    protected override bool HasData => prioritySettings.Get(male, adult).Count > 0;

    protected override string PresetsFolder => PresetRepository.GetScopeFolder(PresetScope.PriorityList, bucket);

    // The bucket labels are marks here too: the column fits the longest of the four as this kind names them.
    protected override float MarkColumnWidth => LongestMark(
        ASMKeys.PresetAllMark.Translate(), ASMKeys.PresetKindMark.Translate(),
        KindPrioritySettings.GetTitle(kind, (true, true)), KindPrioritySettings.GetTitle(kind, (true, false)),
        KindPrioritySettings.GetTitle(kind, (false, true)), KindPrioritySettings.GetTitle(kind, (false, false)));

    public Dialog_KindPrioritiesListPresetBrowser(ThingDef kind, bool male, bool adult, KindPrioritySettings prioritySettings)
    {
        this.kind = kind;
        this.male = male;
        this.adult = adult;
        this.prioritySettings = prioritySettings;
        bucket = PriorityPresetBuckets.GetBucket((male, adult));
        targetLabel = KindPrioritySettings.GetTitle(kind, (male, adult));
        optionalTitle = ASMKeys.CondPresetTitle.Translate(targetLabel);
    }

    protected override void Save(string name) => PresetRepository.Save(
        name,
        PresetScope.PriorityList,
        new PriorityListPreset { Rules = prioritySettings.ToPreset((male, adult)) },
        bucket);

    protected override bool Apply(PresetEntry entry)
    {
        var dto = PresetRepository.ReadPriorityList(entry, kind, (male, adult));

        if (dto == null)
        {
            return false;
        }

        prioritySettings.FromPreset(dto.Rules, (male, adult));
        return true;
    }

    // Kind/All rows carry their scope mark; a list preset — its bucket's label, the current one included.
    protected override string? GetRowMark(PresetEntry entry)
    {
        if (entry.scope == PresetScope.All)
        {
            return ASMKeys.PresetAllMark.Translate();
        }

        if (entry.scope == PresetScope.Kind)
        {
            return ASMKeys.PresetKindMark.Translate();
        }

        if (entry.scope == PresetScope.PriorityList && PriorityPresetBuckets.GetKey(entry.bucket) is { } b)
        {
            return KindPrioritySettings.GetTitle(kind, b);
        }

        return null;
    }

    protected override string? GetRowTip(PresetEntry entry) =>
        entry.scope == PresetScope.Kind || entry.scope == PresetScope.All
            ? ASMKeys.CondPresetCrossBucket.Translate(entry.scope.ToString())
            : null;

    protected override bool CanOverwrite(PresetEntry entry) =>
        entry.scope == PresetScope.PriorityList && entry.bucket == bucket && HasData;

    protected override bool CanDelete(PresetEntry entry) => entry.DeletableFrom(PresetScope.PriorityList);

    protected override string GetConfirmDeleteText(PresetEntry entry) => string.Format(ASMKeys.ConfirmDeleteList.Translate(), entry.name);
}
