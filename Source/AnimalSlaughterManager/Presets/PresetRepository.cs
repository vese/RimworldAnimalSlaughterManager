using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Verse;

namespace ASM;

/// <summary>
/// Export/import slaughter configuration so it can be reused across games.
///
/// Presets come in scopes, stored in subfolders of
/// <c>&lt;persistentDataPath&gt;/AnimalSlaughterManagerPresets/</c> named after the scope:
/// <list type="bullet">
/// <item><description><c>All/</c> — every configured kind (full settings). Also: legacy root
/// <c>*.xml</c> files are treated as All-scope for backward compatibility.</description></item>
/// <item><description><c>Kind/</c> — one kind's full settings (save for one kind, load into
/// another).</description></item>
/// <item><description><c>PriorityList/&lt;bucket&gt;/…</c> and <c>SpecialList/&lt;kind&gt;/…</c> —
/// a single rule list (save a list, load the corresponding list into another kind). The
/// version-1 shared <c>List/…</c> tree is still read.</description></item>
/// </list>
/// A higher-scope preset can be applied to a narrower target (All→kind, All→list, kind→list):
/// only the target's slice is taken. Higher-scope presets cannot be deleted from a narrower
/// context (see <see cref="PresetEntry.DeletableFrom"/>).
///
/// All file access goes through <see cref="Store"/> and paths are rooted at
/// <see cref="RootFolder"/> — both swappable, so the format logic is unit-testable.
/// </summary>
public static class PresetRepository
{
    // Preset tree layout under the game persistentDataPath.
    private const string RootFolderName = "AnimalSlaughterManagerPresets";

    /// <summary>File access of the preset subsystem; tests may substitute their own store.</summary>
    private static readonly IPresetStore Store = new FilePresetStore();

    private static string RootFolder => Path.Combine(Application.persistentDataPath, RootFolderName);

    // The scope folder is the enum value's own name.
    private static string ScopeFolder(PresetScope scope) => Path.Combine(RootFolder, scope.ToString());

    /// <summary>Presets of one scope (the list scopes — every bucket subfolder, each entry
    /// stamped with the folder name; both also read their version-1 folders), newest-first by
    /// file write time.</summary>
    public static List<PresetEntry> ListPresets(PresetScope scope)
    {
        var result = new List<PresetEntry>();

        void AddFolder(string dir, string? bucket = null)
        {
            foreach (var p in Store.GetFiles(dir))
            {
                result.Add(new PresetEntry
                {
                    name = Path.GetFileNameWithoutExtension(p),
                    path = p,
                    date = Store.GetLastWriteTime(p),
                    scope = scope,
                    bucket = bucket
                });
            }
        }

        if (scope is PresetScope.PriorityList or PresetScope.SpecialList)
        {
            // Every bucket folder (cross-bucket import) — the bucket comes from the path, and
            // rides in each file's metadata as well.
            foreach (var sub in Store.GetFolders(ScopeFolder(scope)))
            {
                AddFolder(sub, Path.GetFileName(sub));
            }

            // The version-1 shared List root.
#pragma warning disable CS0612
            if (scope is PresetScope.SpecialList)
            {
                LegacyListPresets.AddSpecialListPresets(result, RootFolder, scope);
            }
            else
            {
                LegacyListPresets.AddConditionPresets(result, RootFolder, scope);
            }
#pragma warning restore CS0612
        }
        else
        {
            AddFolder(ScopeFolder(scope));
        }

        if (scope is PresetScope.All)
        {
            // Presets saved before scopes existed live in the root folder.
#pragma warning disable CS0612
            LegacyPresets.AddRootPresets(result, RootFolder);
#pragma warning restore CS0612
        }

        return [.. result.OrderByDescending(e => e.date).ThenBy(e => e.name)];
    }

    /// <summary>Writes a Settings preset model as a preset of the current format into its
    /// scope folder; a list preset goes into its bucket subfolder, and the bucket rides in the
    /// file's metadata too.</summary>
    public static void Save<TModel>(string name, PresetScope scope, TModel model, string? bucket = null) where TModel : BasePreset
    {
        var file = PresetConverterFactory.GetConverter<TModel>(PresetFormat.CurrentVersion)?.ToFile(model, scope, bucket)
            ?? throw new InvalidOperationException($"No converter registered for {typeof(TModel).Name}.");

        var folder = GetScopeFolder(scope, bucket);
        Store.WriteText(Path.Combine(folder, name + ".xml"), PresetSerializer.Serialize(file));
    }

    /// <summary>The folder a preset of the scope is stored in: the list's own bucket folder for a list scope.</summary>
    public static string GetScopeFolder(PresetScope scope, string? bucket = null) =>
        bucket == null ? ScopeFolder(scope) : Path.Combine(ScopeFolder(scope), bucket);

    /// <summary>Opens the folder in the system's file browser, the way vanilla's own folder buttons do. A folder
    /// that does not exist yet is created first: an empty one beats an error.</summary>
    public static void OpenFolder(string folder)
    {
        Directory.CreateDirectory(folder);
        Application.OpenURL(folder);
    }

    public static void Delete(PresetEntry entry)
    {
        if (entry == null || string.IsNullOrEmpty(entry.path))
        {
            return;
        }

        Store.Delete(entry.path);
    }

    /// <summary>The full preset model; the version-1 formats migrate into it.</summary>
    public static AllKindsPreset? ReadAllKindsSettings(PresetEntry entry) => ReadAllKindsSettings(GetFile(entry));

    /// <summary>The preset's kind slice: Kind-scope presets carry the single kind, All-scope presets the slice of the
    /// given source def (the kind chosen for the load; the target's own by default). The caller applies it itself.</summary>
    public static KindPreset? ReadKindSettings(PresetEntry entry, ThingDef targetDef, string? sourceDefName = null) =>
        ReadKindSettings(GetFile(entry), targetDef, sourceDefName);

    /// <summary>A priority rule list of a PriorityList preset, or the given bucket's slice (the one
    /// chosen for the load; by default the target's) of a Kind/All preset's source kind (cross-scope import);
    /// the version-1 formats migrate into the model. Null when nothing readable.</summary>
    public static PriorityListPreset? ReadPriorityList(PresetEntry entry, ThingDef targetDef, RuleBucket bucket, string? sourceDefName = null, bool allowEmpty = false)
    {
        var file = GetFile(entry);

        if (file.Scope is PresetScope.PriorityList)
        {
            return PresetConverterFactory.GetConverter<PriorityListPreset>(file.Version)?.ToModel(file);
        }

        if (file.Scope is PresetScope.All or PresetScope.Kind)
        {
            var kindSettings = ReadKindSettings(file, targetDef, sourceDefName);

            if (kindSettings is null)
            {
                return null;
            }

            var rules = kindSettings.Priorities.GetBucket(bucket);

            return rules.Count > 0 || allowEmpty ? new PriorityListPreset { Rules = rules } : null;
        }

        return null;
    }

    /// <summary>A special-rules list of a SpecialList preset of this list kind, or the matching slice
    /// of a Kind/All preset's source kind (cross-scope import; by default the target's own kind);
    /// the version-1 format migrates into the model. Null when nothing readable.</summary>
    public static SpecialListPreset? ReadSpecialList(PresetEntry entry, ThingDef targetDef, SpecialListKind list, string? sourceDefName = null, bool allowEmpty = false)
    {
        var file = GetFile(entry);

        if (file.Scope is PresetScope.SpecialList)
        {
            var model = PresetConverterFactory.GetConverter<SpecialListPreset>(file.Version)?.ToModel(file);

            return model is { List: var of } && of == list ? model : null;
        }

        if (file.Scope is PresetScope.All or PresetScope.Kind)
        {
            var kind = ReadKindSettings(file, targetDef, sourceDefName);
            var rules = list == SpecialListKind.Protect ? kind?.ProtectRules : kind?.ForceCullRules;

            return rules is { Count: > 0 } || (rules is { Count: 0 } && allowEmpty) ? new SpecialListPreset { List = list, Rules = rules } : null;
        }

        return null;
    }

    private static PresetFile GetFile(PresetEntry entry)
    {
        var text = Store.ReadText(entry.path);

        if (text == null)
        {
            LogHelper.Error(null, $"The preset file \"{entry.name}\" is not found: {entry.path}");
        }

        var file = PresetSerializer.Deserialize(text) ?? new PresetFile { Version = 1, Scope = entry.scope, Content = text ?? string.Empty };
        file.Source = entry.name;

        return file;
    }

    private static AllKindsPreset? ReadAllKindsSettings(PresetFile file) =>
        PresetConverterFactory.GetConverter<AllKindsPreset>(file.Version)?.ToModel(file);

    private static KindPreset? ReadKindSettings(PresetFile file, ThingDef targetDef, string? sourceDefName)
    {
        if (file.Scope is PresetScope.Kind)
        {
            return PresetConverterFactory.GetConverter<KindPreset>(file.Version)?.ToModel(file, targetDef);
        }

        if (file.Scope is PresetScope.All)
        {
            return ReadAllKindsSettings(file)?.Kinds.FirstOrDefault(k => k.AnimalDefName == (sourceDefName ?? targetDef.defName));
        }

        return null;
    }
}
