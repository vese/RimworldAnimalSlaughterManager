using System.Collections.Generic;
using System.Linq;
using Verse;

namespace ASM;

/// <summary>The version-2 conversion of one kind's Settings model (KindPreset).</summary>
public class V2KindPresetConverter : IV2PresetConverter<KindPreset>
{
    public PresetFile ToFile(KindPreset model, PresetScope scope, string? bucket = null) => new()
    {
        Version = PresetFormat.CurrentVersion,
        Scope = scope,
        Bucket = bucket,
        Type = V2KindPreset.FileTypeName,
        Content = PresetSerializer.SerializeContent(ToContent(model))
    };

    public KindPreset? ToModel(PresetFile file, ThingDef? targetDef = null) =>
        PresetSerializer.DeserializeContent<V2KindPreset>(file, V2KindPreset.FileTypeName) is { } content ? ToModel(content) : null;

    internal static V2KindPreset ToContent(KindPreset model) => new()
    {
        AnimalDefName = model.AnimalDefName,
        Preferences = new V2PreferenceSettings
        {
            MalePref = model.Preferences.MalePref,
            FemalePref = model.Preferences.FemalePref,
            MaleYoungPref = model.Preferences.MaleYoungPref,
            FemaleYoungPref = model.Preferences.FemaleYoungPref,
            SexlessPref = model.Preferences.SexlessPref,
            SexlessYoungPref = model.Preferences.SexlessYoungPref
        },
        PriorityRulesAdultMale = ToFileRules(model.Priorities.PriorityRulesAdultMale),
        PriorityRulesYoungMale = ToFileRules(model.Priorities.PriorityRulesYoungMale),
        PriorityRulesAdultFemale = ToFileRules(model.Priorities.PriorityRulesAdultFemale),
        PriorityRulesYoungFemale = ToFileRules(model.Priorities.PriorityRulesYoungFemale),
        PriorityRulesAdultSexless = ToFileRulesOrNull(model.Priorities.PriorityRulesAdultSexless),
        PriorityRulesYoungSexless = ToFileRulesOrNull(model.Priorities.PriorityRulesYoungSexless),
        ProtectRules = ToFileSpecialRules(model.ProtectRules),
        ForceCullRules = ToFileSpecialRules(model.ForceCullRules),
        GeneralCustomized = model.Priorities.GeneralCustomized ? true : null,
        GeneralPriority = ToFileGeneral(model.Priorities.GeneralPriority)
    };

    internal static KindPreset ToModel(V2KindPreset content)
    {
        var model = new KindPreset
        {
            AnimalDefName = content.AnimalDefName,
            Preferences = new PreferenceSettingsPreset
            {
                MalePref = content.Preferences.MalePref,
                FemalePref = content.Preferences.FemalePref,
                MaleYoungPref = content.Preferences.MaleYoungPref,
                FemaleYoungPref = content.Preferences.FemaleYoungPref,
                SexlessPref = content.Preferences.SexlessPref,
                SexlessYoungPref = content.Preferences.SexlessYoungPref
            },
            Priorities = new PrioritySettingsPreset
            {
                PriorityRulesAdultMale = ToDtoRules(content.PriorityRulesAdultMale),
                PriorityRulesYoungMale = ToDtoRules(content.PriorityRulesYoungMale),
                PriorityRulesAdultFemale = ToDtoRules(content.PriorityRulesAdultFemale),
                PriorityRulesYoungFemale = ToDtoRules(content.PriorityRulesYoungFemale),
                PriorityRulesAdultSexless = ToDtoRules(content.PriorityRulesAdultSexless ?? []),
                PriorityRulesYoungSexless = ToDtoRules(content.PriorityRulesYoungSexless ?? []),
                GeneralCustomized = content.GeneralCustomized ?? false,
                GeneralPriority = ToDtoGeneral(content.GeneralPriority)
            },
            ProtectRules = ToDtoSpecialRules(content.ProtectRules),
            ForceCullRules = ToDtoSpecialRules(content.ForceCullRules)
        };

        return model;
    }

    private static List<V2RulePreset> ToFileRules(List<BasePriorityRulePreset> rules) =>
        [.. rules.Select(V2RuleConversion.ToFile).OfType<V2RulePreset>()];

    // A kind with sexes has no rules without sexes: its file carries no such element.
    private static List<V2RulePreset>? ToFileRulesOrNull(List<BasePriorityRulePreset> rules) => rules.Count == 0 ? null : ToFileRules(rules);

    private static List<BasePriorityRulePreset> ToDtoRules(List<V2RulePreset> rules) =>
        [.. rules.Select(V2RuleConversion.ToModel).OfType<BasePriorityRulePreset>()];

    private static List<V2SpecialRulePreset> ToFileSpecialRules(List<BaseSpecialRulePreset> rules) =>
        [.. rules.Select(V2RuleConversion.ToFile).OfType<V2SpecialRulePreset>()];

    private static List<BaseSpecialRulePreset> ToDtoSpecialRules(List<V2SpecialRulePreset> rules) =>
        [.. rules.Select(V2RuleConversion.ToModel).OfType<BaseSpecialRulePreset>()];

    // The general priority list for the file: no element when the order was not set or a row's rule has no file model.
    private static List<V2GeneralPriorityEntry>? ToFileGeneral(List<GeneralPriorityEntryPreset> entries)
    {
        var file = new List<V2GeneralPriorityEntry>(entries.Count);

        foreach (var entry in entries)
        {
            if (V2RuleConversion.ToFile(entry.Rule) is { } rule)
            {
                file.Add(new V2GeneralPriorityEntry { Bucket = entry.Bucket, Rule = rule });
            }
        }

        return file.Count == 0 ? null : file;
    }

    private static List<GeneralPriorityEntryPreset> ToDtoGeneral(List<V2GeneralPriorityEntry>? entries)
    {
        var dto = new List<GeneralPriorityEntryPreset>(entries?.Count ?? 0);

        if (entries is null)
        {
            return dto;
        }

        foreach (var entry in entries)
        {
            if (V2RuleConversion.ToModel(entry.Rule) is { } rule)
            {
                dto.Add(new GeneralPriorityEntryPreset { Bucket = entry.Bucket, Rule = rule });
            }
        }

        return dto;
    }
}
