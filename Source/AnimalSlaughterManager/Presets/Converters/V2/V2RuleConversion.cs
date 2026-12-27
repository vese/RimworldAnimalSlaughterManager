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
    private static readonly Dictionary<Type, IV2ConditionConverter> conditionByDto = [];
    private static readonly Dictionary<Type, IV2ConditionConverter> conditionByFile = [];

    public static V2RulePreset? ToFile(BasePriorityRulePreset dto)
    {
        Build();
        return priorityByDto.TryGetValue(dto.GetType(), out var converter) ? converter.ToFile(dto) : Missing<V2RulePreset>(dto.GetType());
    }

    /// <summary>The file model of a condition of the special lists, through the condition's own converter.</summary>
    public static V2ConditionPreset? ToFile(SpecialListConditionPreset dto)
    {
        Build();
        return conditionByDto.TryGetValue(dto.GetType(), out var converter) ? converter.ToFile(dto) : Missing<V2ConditionPreset>(dto.GetType());
    }

    public static SpecialListConditionPreset? ToCondition(V2ConditionPreset file)
    {
        Build();
        return conditionByFile.TryGetValue(file.GetType(), out var converter) ? converter.ToModel(file) : Missing<SpecialListConditionPreset>(file.GetType());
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
        conditionByDto.Clear();
        conditionByFile.Clear();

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

        foreach (var converter in ServiceRegistry.GetServices<IV2ConditionConverter>())
        {
            conditionByDto[converter.DtoType] = converter;
            conditionByFile[converter.FileType] = converter;
        }

        builtVersion = RuleConverters.Version;
    }

    private static T? Missing<T>(Type type) where T : class
    {
        LogHelper.ErrorOnce(null, $"no V2 rule converter is registered for {type.Name}; the rule is skipped.", type.FullName!.GetHashCode());
        return null;
    }
}
