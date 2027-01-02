using System.Collections.Generic;
using System.Linq;
using Verse;

namespace ASM;

/// <summary>
/// Preset browser of the PriorityList scope (one bucket): the bucket presets of all buckets plus Kind/All presets
/// (their bucket slice is taken on apply); rows of other buckets and scopes carry a mark. A kind without sexes has
/// two buckets of its own, in folders of their own too, and names them by age alone (KindPrioritySettings.GetTitle).
/// </summary>
public class Dialog_KindPrioritiesListPresetBrowser : Dialog_PresetBrowser
{
    private readonly KindPrioritySettings prioritySettings;
    private readonly ThingDef kind;
    private readonly RuleBucket bucket;
    private readonly string folder;

    protected override IEnumerable<PresetScope> OfferedScopes => [PresetScope.PriorityList, PresetScope.Kind, PresetScope.All];

    protected override bool HasData => prioritySettings.Get(bucket).Count > 0;

    protected override string PresetsFolder => PresetRepository.GetScopeFolder(PresetScope.PriorityList, folder);

    // The bucket labels are marks here too: the column fits the longest of the six as this kind names them.
    protected override float MarkColumnWidth => LongestMark(
        [ASMKeys.PresetAllMark.Translate(), ASMKeys.PresetKindMark.Translate(),
            .. KindPrioritySettings.GetBuckets(null).Select(other => KindPrioritySettings.GetTitle(kind, other))]);

    public Dialog_KindPrioritiesListPresetBrowser(ThingDef kind, RuleBucket bucket, KindPrioritySettings prioritySettings)
    {
        this.kind = kind;
        this.bucket = bucket;
        this.prioritySettings = prioritySettings;
        folder = PriorityPresetBuckets.GetBucket(bucket);
        targetLabel = KindPrioritySettings.GetTitle(kind, bucket);
        optionalTitle = ASMKeys.CondPresetTitle.Translate(targetLabel);
    }

    protected override void Save(string name) => PresetRepository.Save(
        name,
        PresetScope.PriorityList,
        new PriorityListPreset { Rules = prioritySettings.ToPreset(bucket) },
        folder);

    // A Kind or All preset is read through the bucket chosen in the question, the current one by default — a preset
    // without a single non-empty list is asked all the same, its empty lists are offered. A preset of the window's own
    // scope is asked with its rules under the title of its list: the player sees what the preset holds (the rule
    // «Выбор источника загрузки»); the Load takes it whole.
    protected override PresetLoadChoice? GetLoadChoice(PresetEntry entry) =>
        entry.scope == PresetScope.Kind ? PresetLoadChoice.ForPriorityListOfKind(PresetRepository.ReadKindSettings(entry, kind), kind, bucket)
        : entry.scope == PresetScope.All ? PresetLoadChoice.ForPriorityList(PresetRepository.ReadAllKindsSettings(entry), kind, bucket)
        : entry.scope == PresetScope.PriorityList ? PresetLoadChoice.ForOwnList(PresetRepository.ReadPriorityList(entry, kind, bucket, null, true), kind, bucket, PriorityPresetBuckets.GetKey(entry.bucket), kind)
        : null;

    protected override bool Apply(PresetEntry entry) => ApplyFrom(entry, new PresetLoadSource());

    protected override bool ApplyFrom(PresetEntry entry, PresetLoadSource source)
    {
        // The bucket chosen in the question loads even where its list is empty: the load of an empty list clears the
        // target's list (the rule «Выбор источника загрузки»); a load without a question keeps the strict read.
        var dto = PresetRepository.ReadPriorityList(entry, kind, source.Bucket ?? bucket, source.KindDefName, source.Bucket != null);

        if (dto == null)
        {
            return false;
        }

        prioritySettings.FromPreset(dto.Rules, bucket, kind);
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

        if (entry.scope == PresetScope.PriorityList && PriorityPresetBuckets.GetKey(entry.bucket) is { } other)
        {
            return KindPrioritySettings.GetTitle(kind, other);
        }

        return null;
    }

    protected override string? GetRowTip(PresetEntry entry) => entry.scope switch
    {
        PresetScope.Kind => ASMKeys.TipKindToPriorities.Translate(targetLabel),
        PresetScope.All => ASMKeys.TipAllToPriorities.Translate(targetLabel, kind.LabelCap),
        _ => null
    };

    protected override bool CanOverwrite(PresetEntry entry) =>
        entry.scope == PresetScope.PriorityList && entry.bucket == folder && HasData;

    protected override bool CanDelete(PresetEntry entry) => entry.DeletableFrom(PresetScope.PriorityList);

    protected override string GetConfirmDeleteText(PresetEntry entry) => string.Format(ASMKeys.ConfirmDeleteList.Translate(), entry.name);

    // Only this bucket's list is replaced, whatever scope the preset is of.
    protected override TaggedString GetConfirmLoadText(PresetEntry entry) =>
        ASMKeys.ConfirmLoadPreset.Translate(entry.name, ASMKeys.LoadTargetPriorities.Translate(targetLabel));
}
