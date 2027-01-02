using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>
/// Preset browser of the SpecialList scope (a section's preset button): the presets of this very list plus Kind/All
/// presets (marked; applying takes this list's slice). The other list's presets are not offered: they never apply.
/// The list's export, apply and has-data checks come from the opening section. Every Load is asked with the list of the
/// choice of its source (PresetLoadChoice): an All preset by the kind's radio, a Kind preset and a preset of this very
/// list as the list's title with the preset's rules under it.
/// </summary>
public class Dialog_SpecialSettingsListPresetBrowser : Dialog_PresetBrowser
{
    private readonly ThingDef kind;
    private readonly SpecialListKind list;
    private readonly string listTitle;
    private readonly Action<string> exportList;
    // The apply of the opening section: the preset's entry, the defName of the kind chosen for the load (null — none)
    // and whether the empty list of the chosen kind loads (the question's choice — the load of an empty list clears the target).
    private readonly Func<PresetEntry, string?, bool, bool> applyList;
    private readonly Func<bool>? hasListData;

    protected override IEnumerable<PresetScope> OfferedScopes => [PresetScope.SpecialList, PresetScope.Kind, PresetScope.All];

    protected override bool HasData => hasListData?.Invoke() ?? false;

    protected override string PresetsFolder => PresetRepository.GetScopeFolder(PresetScope.SpecialList, SpecialListPresetBuckets.GetBucket(list));

    public Dialog_SpecialSettingsListPresetBrowser(ThingDef kind, string titleKey, SpecialListKind list,
        Action<string> exportList, Func<PresetEntry, string?, bool, bool> applyList, Func<bool>? hasListData = null)
    {
        this.kind = kind;
        this.list = list;
        this.exportList = exportList;
        this.applyList = applyList;
        this.hasListData = hasListData;
        targetLabel = kind.LabelCap;
        listTitle = titleKey.Translate(targetLabel);
        optionalTitle = listTitle;
    }

    protected override void Save(string name) => exportList(name);

    // An All preset carries every kind: the Load takes the list of this type from the kind chosen in the question, the
    // target's own by default; a preset without a single non-empty list of this type is asked all the same — its empty
    // lists are offered, and the load of one clears the target's list (the rule «Выбор источника загрузки»). A Kind preset
    // — its file carries no name of its kind, the window reads it as the kind of the window — and a preset of this very
    // list are asked as a list's window asks a preset of its own scope: the list's title with the preset's rules under it,
    // muted where a rule would not load, an empty list by its empty title; nothing to choose — «Load» takes them whole,
    // an empty one clearing the target's list.
    protected override PresetLoadChoice? GetLoadChoice(PresetEntry entry) =>
        entry.scope == PresetScope.All ? PresetLoadChoice.ForSpecialList(PresetRepository.ReadAllKindsSettings(entry), kind, list)
        : entry.scope is PresetScope.Kind or PresetScope.SpecialList ? PresetLoadChoice.ForOwnSpecialList(PresetRepository.ReadSpecialList(entry, kind, list, null, true), kind)
        : null;

    // Every preset is loaded through the choice of its source (GetLoadChoice); with nothing to show — a Kind preset the
    // window cannot read a list of — there is nothing to load, and the Load reports the no-slice at once (AskLoad).
    protected override bool IsOwnLoad(PresetEntry entry) => false;

    protected override bool Apply(PresetEntry entry) => applyList(entry, null, false);

    // The kind chosen in the question loads even where its list is empty: the load of an empty list clears the
    // target's list (the rule «Выбор источника загрузки»).
    protected override bool ApplyFrom(PresetEntry entry, PresetLoadSource source) => applyList(entry, source.KindDefName, true);

    protected override bool CanApply(PresetEntry entry) => entry.scope != PresetScope.SpecialList || entry.bucket == SpecialListPresetBuckets.GetBucket(list);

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

        return null;
    }

    protected override string? GetRowTip(PresetEntry entry)
    {
        string kindLabel = kind.LabelCap.ToString();

        if (entry.scope == PresetScope.All)
        {
            return ASMKeys.TipAllToList.Translate(listTitle, kindLabel);
        }

        if (entry.scope == PresetScope.Kind)
        {
            return ASMKeys.TipKindToList.Translate(listTitle, kindLabel);
        }

        return null;
    }

    protected override bool CanOverwrite(PresetEntry entry) => entry.scope == PresetScope.SpecialList && HasData;

    protected override bool CanDelete(PresetEntry entry) => entry.DeletableFrom(PresetScope.SpecialList);

    protected override string GetConfirmDeleteText(PresetEntry entry) => string.Format(ASMKeys.ConfirmDeleteList.Translate(), entry.name);

    // Only this list's rules are replaced, whatever scope the preset is of.
    protected override TaggedString GetConfirmLoadText(PresetEntry entry) => ASMKeys.ConfirmLoadPreset.Translate(entry.name,
        ASMKeys.LoadTargetSpecialList.Translate(targetLabel, (list == SpecialListKind.Protect ? ASMKeys.KeepTraits : ASMKeys.ForceCullTraits).Translate()));
}
