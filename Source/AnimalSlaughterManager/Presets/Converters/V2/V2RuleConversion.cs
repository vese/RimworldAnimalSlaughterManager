using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>
/// The V2 rule conversions through the registered per-rule converters: by the DTO type when writing, by the file
/// model type when reading. The lookups are built on first use — after the startup registrations.
/// </summary>
internal static class V2RuleConversion
{
    private static int builtVersion = -1;
    private static readonly Dictionary<Type, IV2PriorityRuleConverter> priorityByDto = [];
    private static readonly Dictionary<Type, IV2PriorityRuleConverter> priorityByFile = [];
    private static readonly Dictionary<Type, IV2SpecialRuleConverter> specialByDto = [];
    private static readonly Dictionary<Type, IV2SpecialRuleConverter> specialByFile = [];

    public static V2RulePreset? ToFile(BasePriorityRulePreset dto)
    {
        Build();
        return priorityByDto.TryGetValue(dto.GetType(), out var converter) ? converter.ToFile(dto) : Missing<V2RulePreset>(dto.GetType());
    }

    /// <summary>
    /// The file model of a special rule's condition. The file formats keep a condition as the priority rule it
    /// holds, written by that rule's own converter.
    /// </summary>
    public static V2RulePreset? ToFile(RuleConditionPreset dto)
    {
        return ToFile(dto.Rule);
    }

    public static RuleConditionPreset? ToCondition(V2RulePreset file)
    {
        return ToModel(file) is { } rule ? new RuleConditionPreset(rule) : null;
    }

    public static BasePriorityRulePreset? ToModel(V2RulePreset file)
    {
        Build();
        return priorityByFile.TryGetValue(file.GetType(), out var converter) ? converter.ToModel(file) : Missing<BasePriorityRulePreset>(file.GetType());
    }

    public static V2SpecialRulePreset? ToFile(BaseSpecialRulePreset dto)
    {
        Build();
        return specialByDto.TryGetValue(dto.GetType(), out var converter) ? converter.ToFile(dto) : Missing<V2SpecialRulePreset>(dto.GetType());
    }

    public static BaseSpecialRulePreset? ToModel(V2SpecialRulePreset file)
    {
        Build();
        return specialByFile.TryGetValue(file.GetType(), out var converter) ? converter.ToModel(file) : Missing<BaseSpecialRulePreset>(file.GetType());
    }

    // Built for the registrations present at the time; a later registration (a new RuleConverters.Version) rebuilds.
    private static void Build()
    {
        if (builtVersion == RuleConverters.Version)
        {
            return;
        }

        priorityByDto.Clear();
        priorityByFile.Clear();
        specialByDto.Clear();
        specialByFile.Clear();

        foreach (var converter in ServiceRegistry.GetServices<IV2PriorityRuleConverter>())
        {
            priorityByDto[converter.DtoType] = converter;
            priorityByFile[converter.FileType] = converter;
        }

        foreach (var converter in ServiceRegistry.GetServices<IV2SpecialRuleConverter>())
        {
            specialByDto[converter.DtoType] = converter;
            specialByFile[converter.FileType] = converter;
        }

        builtVersion = RuleConverters.Version;
    }

    private static T? Missing<T>(Type type) where T : class
    {
        Log.ErrorOnce($"ASM: no V2 rule converter is registered for {type.Name}; the rule is skipped.", type.FullName!.GetHashCode());
        return null;
    }
}
