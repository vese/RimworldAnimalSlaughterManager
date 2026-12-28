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

    protected override bool Apply(PresetEntry entry)
    {
        if (PresetRepository.ReadAllKindsSettings(entry) is not { } dto)
        {
            return false;
        }

        comp.settings.FromPreset(dto);

        return true;
    }

    // A preset here replaces every kind's settings of the map.
    protected override TaggedString GetConfirmLoadText(PresetEntry entry) =>
        ASMKeys.ConfirmLoadPreset.Translate(entry.name, ASMKeys.LoadTargetAll.Translate());
}
