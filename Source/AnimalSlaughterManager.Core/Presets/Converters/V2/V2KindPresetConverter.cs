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
            FemaleYoungPref = model.Preferences.FemaleYoungPref
        },
        PriorityRulesAdultMale = ToFileRules(model.Priorities.PriorityRulesAdultMale),
        PriorityRulesYoungMale = ToFileRules(model.Priorities.PriorityRulesYoungMale),
        PriorityRulesAdultFemale = ToFileRules(model.Priorities.PriorityRulesAdultFemale),
        PriorityRulesYoungFemale = ToFileRules(model.Priorities.PriorityRulesYoungFemale),
        ProtectRules = ToFileSpecialRules(model.ProtectRules),
        ForceCullRules = ToFileSpecialRules(model.ForceCullRules)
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
                FemaleYoungPref = content.Preferences.FemaleYoungPref
            },
            Priorities = new PrioritySettingsPreset
            {
                PriorityRulesAdultMale = ToDtoRules(content.PriorityRulesAdultMale),
                PriorityRulesYoungMale = ToDtoRules(content.PriorityRulesYoungMale),
                PriorityRulesAdultFemale = ToDtoRules(content.PriorityRulesAdultFemale),
                PriorityRulesYoungFemale = ToDtoRules(content.PriorityRulesYoungFemale)
            },
            ProtectRules = ToDtoSpecialRules(content.ProtectRules),
            ForceCullRules = ToDtoSpecialRules(content.ForceCullRules)
        };

        return model;
    }

    private static List<V2RulePreset> ToFileRules(List<BasePriorityRulePreset> rules) =>
        [.. rules.Select(V2RuleConversion.ToFile).OfType<V2RulePreset>()];

    private static List<BasePriorityRulePreset> ToDtoRules(List<V2RulePreset> rules) =>
        [.. rules.Select(V2RuleConversion.ToModel).OfType<BasePriorityRulePreset>()];

    private static List<V2SpecialRulePreset> ToFileSpecialRules(List<BaseSpecialRulePreset> rules) =>
        [.. rules.Select(V2RuleConversion.ToFile).OfType<V2SpecialRulePreset>()];

    private static List<BaseSpecialRulePreset> ToDtoSpecialRules(List<V2SpecialRulePreset> rules) =>
        [.. rules.Select(V2RuleConversion.ToModel).OfType<BaseSpecialRulePreset>()];
}
