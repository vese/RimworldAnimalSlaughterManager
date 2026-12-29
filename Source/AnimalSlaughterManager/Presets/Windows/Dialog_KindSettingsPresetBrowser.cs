using System.Collections.Generic;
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

    // An All preset carries every kind: the Load takes the slice of the kind chosen in the question, the target's own by default.
    protected override PresetLoadChoice? GetLoadChoice(PresetEntry entry) =>
        entry.scope == PresetScope.All ? PresetLoadChoice.ForKind(PresetRepository.ReadAllKindsSettings(entry), kind) : null;

    protected override bool Apply(PresetEntry entry) => ApplyFrom(entry, new PresetLoadSource());

    protected override bool ApplyFrom(PresetEntry entry, PresetLoadSource source)
    {
        var kd = PresetRepository.ReadKindSettings(entry, kind, source.KindDefName);

        if (kd == null)
        {
            return false;
        }

        settings.FromPreset(kd, kind);

        return true;
    }

    protected override string? GetRowMark(PresetEntry entry) =>
        entry.scope == PresetScope.All ? ASMKeys.PresetAllMark.Translate() : null;

    protected override string? GetRowTip(PresetEntry entry) =>
        entry.scope == PresetScope.All ? ASMKeys.TipAllToKind.Translate(targetLabel) : null;

    protected override bool CanOverwrite(PresetEntry entry) => entry.scope == PresetScope.Kind && HasData;

    protected override bool CanDelete(PresetEntry entry) => entry.DeletableFrom(PresetScope.Kind);

    protected override string GetConfirmDeleteText(PresetEntry entry) => string.Format(ASMKeys.ConfirmDeleteKind.Translate(), entry.name);
}
