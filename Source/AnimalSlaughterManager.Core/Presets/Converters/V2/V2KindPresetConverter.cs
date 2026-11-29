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
        Type = nameof(V2KindPreset),
        Content = PresetSerializer.SerializeContent(ToContent(model))
    };

    public KindPreset? ToModel(PresetFile file, ThingDef? targetDef = null) =>
        PresetSerializer.DeserializeContent<V2KindPreset>(file) is { } content ? ToModel(content) : null;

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
        PriorityRulesAdultMale = ToV2Rules(model.Priorities.PriorityRulesAdultMale),
        PriorityRulesYoungMale = ToV2Rules(model.Priorities.PriorityRulesYoungMale),
        PriorityRulesAdultFemale = ToV2Rules(model.Priorities.PriorityRulesAdultFemale),
        PriorityRulesYoungFemale = ToV2Rules(model.Priorities.PriorityRulesYoungFemale),
        ProtectRules = ToV2SpecialRules(model.ProtectRules),
        ForceCullRules = ToV2SpecialRules(model.ForceCullRules)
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
                PriorityRulesAdultMale = ToSettingsRules(content.PriorityRulesAdultMale),
                PriorityRulesYoungMale = ToSettingsRules(content.PriorityRulesYoungMale),
                PriorityRulesAdultFemale = ToSettingsRules(content.PriorityRulesAdultFemale),
                PriorityRulesYoungFemale = ToSettingsRules(content.PriorityRulesYoungFemale)
            },
            ProtectRules = ToSettingsSpecialRules(content.ProtectRules),
            ForceCullRules = ToSettingsSpecialRules(content.ForceCullRules)
        };

        return model;
    }

    private static List<V2RulePreset> ToV2Rules(List<BasePriorityRulePreset> rules) =>
        [.. rules.Select(r => V2Conversion.ToV2(r)).OfType<V2RulePreset>()];

    private static List<BasePriorityRulePreset> ToSettingsRules(List<V2RulePreset> rules) =>
        [.. rules.Select(r => V2Conversion.ToSettings(r)).OfType<BasePriorityRulePreset>()];

    private static List<V2SpecialRulePreset> ToV2SpecialRules(List<BaseSpecialRulePreset> rules) =>
        [.. rules.Select(r => V2Conversion.ToV2(r)).OfType<V2SpecialRulePreset>()];

    private static List<BaseSpecialRulePreset> ToSettingsSpecialRules(List<V2SpecialRulePreset> rules) =>
        [.. rules.Select(r => V2Conversion.ToSettings(r)).OfType<BaseSpecialRulePreset>()];
}
