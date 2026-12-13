using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>The "Special rules" tab of the kind settings window: the protection and force-cull lists; the
/// integrations whose mod is missing add only their notices, drawn below.</summary>
public class SpecialSettingsTab(KindSettings settings, ThingDef animalDef) : BaseSettingsTab
{
    private const int ListsCount = 2;
    private const float ListsGapYSum = (ListsCount - 1) * 2 * UIConstants.GapY;

    private readonly SpecialRulesListSection<IProtectRule> protectList = new(settings.specialRules.protectRules, animalDef);
    private readonly SpecialRulesListSection<ISpecialRule> forceCullList = new(settings.specialRules.forceCullRules, animalDef);

    // One notice per source whose mod is missing.
    private readonly List<TaggedString> missingModNotices =
        [.. ServiceRegistry.GetServices<ISpecialRulesSource>()
            .Where(source => !source.Available)
            .Select(source => source.MissingModNotice)];

    public override TaggedString Name => ASMKeys.TabExceptions.Translate();

    protected override List<(string Text, Action<ISettingsProvider, ThingDef, KindSettings> Action)> HeaderButtons =>
    [
        (ASMKeys.KindPresets, OpenKindPresetsWindow),
        (ASMKeys.ResetSpecialRules, ResetTabSettings),
        (ASMKeys.ResetKind, ResetAllSettings),
    ];

    private static void OpenKindPresetsWindow(ISettingsProvider comp, ThingDef animalDef, KindSettings _)
    {
        Find.WindowStack.Add(new Dialog_KindSettingsPresetBrowser(animalDef, comp.GetKindSettings(animalDef)));
    }

    private static void ResetTabSettings(ISettingsProvider comp, ThingDef animalDef, KindSettings settings)
    {
        ResetConfirmationHelper.Ask(settings.specialRules.Customized, ASMKeys.ConfirmResetSpecialRules.Translate(animalDef.LabelCap), settings.specialRules.Reset);
    }

    private static void ResetAllSettings(ISettingsProvider comp, ThingDef animalDef, KindSettings settings)
    {
        ResetConfirmationHelper.Ask(settings.IsPrioritiesCustomized(animalDef, comp.GlobalSettings) || settings.specialRules.Customized, ASMKeys.ConfirmResetKind.Translate(animalDef.LabelCap), () => settings.Reset(comp.GlobalSettings));
    }

    protected override void DrawTabContent(float x, float y, float width, float contentHeight, KindSettings _settings, ISettingsProvider comp, ThingDef _animalDef)
    {
        var listHeight = MathF.Max(UIConstants.ListMinHeight, (contentHeight - ListsGapYSum) / ListsCount);
        var top = y;

        top += protectList.Draw(x, top, width, listHeight);
        top += UIConstants.GapY;
        DrawDivider(x, top, width);
        top += UIConstants.GapY;
        top += forceCullList.Draw(x, top, width, listHeight);

        foreach (var notice in missingModNotices)
        {
            top += UIConstants.GapY;
            top += DrawNotice(x, top, width, notice);
        }
    }

    private static float DrawNotice(float x, float y, float width, TaggedString text)
    {
        var color = GUI.color;
        var font = Text.Font;
        GUI.color = Color.yellow;
        Text.Font = GameFont.Tiny;

        var height = Text.CalcHeight(text, width);

        Widgets.Label(new Rect(x, y, width, height), text);

        GUI.color = color;
        Text.Font = font;

        return height;
    }
}
