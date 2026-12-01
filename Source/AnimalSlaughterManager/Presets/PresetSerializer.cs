using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Xml;
using System.Xml.Serialization;
using Verse;

namespace ASM;

/// <summary>
/// The preset format layer. Every current-format preset is one file form (PresetFile); versions above the current one
/// are refused. The content models' polymorphic members need every rule file model passed to the XmlSerializer
/// constructor: the subtypes are the file model types of the registered rule converters, of every version. A
/// registration after the first use rebuilds the serializers; the serializers are cached per root type otherwise.
/// </summary>
public static class PresetSerializer
{
    // XmlSerializer generates a serialization assembly on first use — cache the instances.
    private static readonly Dictionary<Type, XmlSerializer> serializers = [];

    private static int subtypesVersion = -1;
    private static Type[] subtypes = [];

    private static Type[] Subtypes
    {
        get
        {
            if (subtypesVersion != RuleConverters.Version)
            {
                subtypes = RuleConverters.FileTypes();
                subtypesVersion = RuleConverters.Version;
                serializers.Clear();
            }

            return subtypes;
        }
    }

    /// <summary>The file form's text.</summary>
    public static string Serialize(PresetFile file)
    {
        var sb = new StringBuilder();

        using (var w = new StringWriter(sb))
        {
            GetSerializer(typeof(PresetFile)).Serialize(w, file);
        }

        return sb.ToString();
    }

    /// <summary>The content model serialized to XML text.</summary>
    public static string SerializeContent(object content)
    {
        var sb = new StringBuilder();

        using (var w = new StringWriter(sb))
        {
            GetSerializer(content.GetType()).Serialize(w, content);
        }

        return sb.ToString();
    }

    /// <summary>The file form of a current-format preset; null when the text is not one or its version is above the
    /// current one.</summary>
    public static PresetFile? Deserialize(string? text)
    {
        // Only a file of the current format is parsed here: an older one is left to the version-1 readers.
        if (RootElementOf(text) != PresetFile.RootName)
        {
            return null;
        }

        var file = Deserialize<PresetFile>(text, "a preset file of the current format");

        if (file != null && file.Version > PresetFormat.CurrentVersion)
        {
            Log.Warning("ASM: skipped a preset saved by a newer mod version.");
            return null;
        }

        return file;
    }

    /// <summary>The file's content as the model; null when the type name does not match.</summary>
    public static T? DeserializeContent<T>(PresetFile file, string type) where T : class =>
        file.Type == type ? Deserialize<T>(file.Content, $"the {type} content of the preset \"{file.Source}\"") : null;

    /// <summary>The name of the first element of an XML text; null when the text is null or not XML (logged).</summary>
    internal static string? RootElementOf(string? text)
    {
        if (text == null)
        {
            return null;
        }

        try
        {
            using (var reader = XmlReader.Create(new StringReader(text)))
            {
                while (reader.Read())
                {
                    if (reader.NodeType == XmlNodeType.Element)
                    {
                        return reader.LocalName;
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Log.Error($"[ASM] A preset text is not XML: {ex}");
        }

        return null;
    }

    /// <summary>The cached serializer of a model type, aware of every rule file model.</summary>
    internal static XmlSerializer GetSerializer(Type type)
    {
        if (!serializers.TryGetValue(type, out var ser))
        {
            ser = new XmlSerializer(type, Subtypes);
            serializers[type] = ser;
        }

        return ser;
    }

    /// <summary>The name the type's XmlRoot gives it; null when it has none.</summary>
    internal static string? RootOf(Type type) =>
        (Attribute.GetCustomAttribute(type, typeof(XmlRootAttribute)) as XmlRootAttribute)?.ElementName is { Length: > 0 } name ? name : null;

    /// <summary>An uncached serializer of a type under the root its XmlRoot names, the name passed to XmlSerializer explicitly: a
    /// runtime may drop the root of an obsolete type (.NET reads Obsolete as XmlIgnore), and the Legacy DTOs all are obsolete.</summary>
    internal static XmlSerializer CreateSerializer(Type type) =>
        RootOf(type) is { } root ? new(type, new XmlRootAttribute(root)) : new(type);

    // what names the text for the log.
    private static T? Deserialize<T>(string? text, string what) where T : class
    {
        if (text == null)
        {
            return null;
        }

        try
        {
            using var r = new StringReader(text);
            return (T)GetSerializer(typeof(T)).Deserialize(r);
        }
        catch (Exception ex)
        {
            Log.Error($"[ASM] Could not read {what}: {ex}");
            return null;
        }
    }
}
