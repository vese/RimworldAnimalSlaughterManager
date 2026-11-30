#pragma warning disable CS0612, CS0618

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Serialization;
using Verse;

namespace ASM;

/// <summary>
/// Everything the current preset code needs from the old formats, behind one seam: root-folder
/// presets (saved before scopes existed), condition-list presets (before the priority-rule
/// refactor) and old preset formats. Delete this class together with the rest of the Legacy folder
/// when the save-compatibility horizon allows — the callers are PresetSerializer and
/// PresetRepository only.
/// </summary>
[Obsolete]
public static class LegacyPresets
{
    private static readonly IPresetStore Store = new FilePresetStore();

    /// <summary>Cached serializer of a legacy DTO type (no subtypes — the legacy forms are
    /// monomorphic).</summary>
    private static readonly Dictionary<Type, XmlSerializer> serializers = [];

    private static XmlSerializer Serializer<T>() where T : class
    {
        if (!serializers.TryGetValue(typeof(T), out var ser))
        {
            ser = new XmlSerializer(typeof(T));
            serializers[typeof(T)] = ser;
        }

        return ser;
    }

    /// <summary>Deserialized text as T: null when the text is null or has another format's root — not an error.
    /// Whatever else goes wrong is logged.</summary>
    private static T? Deserialize<T>(string? text, string what) where T : class
    {
        if (text == null || PresetSerializer.RootElementOf(text) != RootOf<T>())
        {
            return null;
        }

        try
        {
            using var r = new StringReader(text);
            return (T)Serializer<T>().Deserialize(r);
        }
        catch (Exception ex)
        {
            Log.Error($"[ASM] Could not read {what}: {ex}");
            return null;
        }
    }

    // The element a T is written under: its XmlRoot's name, else the type's own name as XmlSerializer has it.
    private static string RootOf<T>() =>
        (Attribute.GetCustomAttribute(typeof(T), typeof(XmlRootAttribute)) as XmlRootAttribute)?.ElementName is { Length: > 0 } name
            ? name
            : typeof(T).Name;

    // What a reader was reading, for the log: the preset's name when it is known.
    private static string Reading(string? source, string what) => source is null ? what : $"{what} (the preset \"{source}\")";

    /// <summary>Adds root-folder presets to an All-scope listing (they have no scope folder).</summary>
    public static void AddRootPresets(List<PresetEntry> result, string rootFolder)
    {
        foreach (var p in Store.GetFiles(rootFolder))
        {
            result.Add(new PresetEntry
            {
                name = Path.GetFileNameWithoutExtension(p),
                path = p,
                date = Store.GetLastWriteTime(p),
                scope = PresetScope.All
            });
        }
    }

    /// <summary>Condition rules of a legacy condition-preset file; null when the file is not
    /// one (the current-format reader falls back here).</summary>
    public static List<BasePriorityRule>? TryReadConditions(string? text, string? source = null)
    {
        var conditions = ReadConditionPreset(text, source);

        if (conditions == null)
        {
            return null;
        }

        var rules = new List<BasePriorityRule>();

        foreach (var c in conditions)
        {
            var rule = KindPrioritySettingsLegacy.Convert(c.ToCondition());

            if (rule != null)
            {
                rules.Add(rule);
            }
        }

        return rules;
    }

    /// <summary>The rules of the pre-unification RulePresetDto format (attribute-form rules).</summary>
    public static List<BasePriorityRule>? V1Rules(List<PriorityRuleDto>? dtos) =>
        dtos?.Select(r => r.ToRule()).Where(r => r != null).ToList();

    // The version-1 root elements the repository's dispatch matches.
    public const string PresetRoot = "SlaughterPreset";
    public const string RuleRoot = "RulePresetDto";

    /// <summary>The rules of a RulePresetDto-rooted file; null when the text is not one.</summary>
    public static List<PriorityRuleDto>? ReadRulePreset(string? text, string? source = null) =>
        Deserialize<RulePresetDto>(text, Reading(source, "a rule-list file of the refactoring branch"))?.rules?.ToList();

    /// <summary>The kind slices of an old preset — main's, or the rule-list carrier's; null when the text is
    /// neither.</summary>
    private static List<KindPreset>? ReadV1Kinds(string? text, string? source)
    {
        var main = Deserialize<LegacyPresetDto>(text, Reading(source, "a preset of main"));

        if (main == null)
        {
            return null;
        }

        // The rule-list carrier of the refactoring branch wears main's root too; its rule buckets are what tells it
        // apart. It is parsed only then: on a file of main that parse fails, and is not an error.
        if (main.Kinds.Any(k => k.IntegrationSections.Any(e => e.LocalName.StartsWith(KindPresetDto.RuleBucketPrefix, StringComparison.Ordinal))))
        {
            var carrier = Deserialize<PresetDto>(text, Reading(source, "a preset of the rule-list carrier"));

            return carrier == null ? null : [.. carrier.Kinds.Select(V1ToCurrent).Where(k => k != null)];
        }

        try
        {
            return main.ToCurrent();
        }
        catch (Exception ex)
        {
            Log.Error($"[ASM] Could not convert {Reading(source, "a preset of main")}: {ex}");
            return null;
        }
    }

    private static KindPreset? V1ToCurrent(KindPresetDto v1) => KindPresetDtoConversion.FromV1(v1);

    /// <summary>The version-1 preset as the current All model; null when the text is not a
    /// preset.</summary>
    public static AllKindsPreset? TryReadAll(string? text, string? source = null) =>
        ReadV1Kinds(text, source) is { } kinds ? new AllKindsPreset { Kinds = kinds } : null;

    /// <summary>The version-1 preset's kind slice: from an All-scope file the kind matching
    /// the target, otherwise the single kind; null when nothing applies.</summary>
    public static KindPreset? TryReadKind(PresetScope scope, string? text, ThingDef targetDef, string? source = null)
    {
        var kinds = ReadV1Kinds(text, source);

        if (kinds == null || kinds.Count == 0)
        {
            return null;
        }

        if (scope == PresetScope.All)
        {
            // Find the slice for the target kind; if absent, nothing applies.
            var match = kinds.FirstOrDefault(k => k.AnimalDefName == targetDef.defName);

            return match == null ? null : match;
        }

        // Kind- and List-scope presets store a single kind whose defName is the SOURCE kind —
        // on apply we ignore it and use the list/settings for the TARGET kind.
        return kinds[0];
    }

    /// <summary>A special-rules list of a legacy file: the single populated list of the v1
    /// unified carrier's first kind; null when nothing readable.</summary>
    public static SpecialListPreset? TryReadSpecialList(string? text, string? source = null)
    {
        var kind = ReadV1Kinds(text, source)?.FirstOrDefault();

        if (kind == null)
        {
            return null;
        }

        if (kind.ProtectRules.Count > 0)
        {
            return new SpecialListPreset { List = SpecialListKind.Protect, Rules = kind.ProtectRules };
        }

        return kind.ForceCullRules.Count > 0
            ? new SpecialListPreset { List = SpecialListKind.ForceCull, Rules = kind.ForceCullRules }
            : null;
    }

    /// <summary>Root element name of the file — identifies which of the historical formats it is.</summary>
    public static string? RootElementOf(string? text) => PresetSerializer.RootElementOf(text);

    private static List<ConditionDto>? ReadConditionPreset(string? text, string? source) =>
        Deserialize<ConditionPresetDto>(text, Reading(source, "a condition-list file"))?.conditions?.ToList();
}
