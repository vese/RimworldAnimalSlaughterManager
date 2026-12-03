#pragma warning disable CS0612, CS0618

using System;
using System.Collections.Generic;
using System.Xml;
using System.Xml.Serialization;

namespace ASM;

/// <summary>The version-1 XML plumbing: the serializer of a legacy DTO type, wrapping detached section
/// elements into a kind element, and the section DTO deserialization. Used by the Legacy readers and the
/// integrations' ReadSection seams. Delete together with the rest of the Legacy folder.</summary>
[Obsolete]
public static class PresetSectionSerialization
{
    // XmlSerializer generates a serialization assembly on first use — cache the instances.
    private static readonly Dictionary<Type, XmlSerializer> serializers = [];

    /// <summary>The name the type's XmlRoot gives it; null when it has none.</summary>
    public static string? RootOf(Type type) =>
        (Attribute.GetCustomAttribute(type, typeof(XmlRootAttribute)) as XmlRootAttribute)?.ElementName is { Length: > 0 } name ? name : null;

    /// <summary>The cached serializer of a legacy DTO type under the root its XmlRoot names, the name passed to
    /// XmlSerializer explicitly: a runtime may drop the root of an obsolete type (.NET reads Obsolete as XmlIgnore),
    /// and the Legacy DTOs all are obsolete. No subtypes — the legacy forms are monomorphic.</summary>
    public static XmlSerializer GetSerializer(Type type)
    {
        if (!serializers.TryGetValue(type, out var ser))
        {
            ser = RootOf(type) is { } root ? new(type, new XmlRootAttribute(root)) : new(type);
            serializers[type] = ser;
        }

        return ser;
    }

    /// <summary>A Kind element carrying the sections as children (imported, so from any document).</summary>
    public static XmlElement Wrap(IEnumerable<XmlElement> sections)
    {
        var doc = new XmlDocument();
        var kind = doc.CreateElement("Kind");

        foreach (var s in sections)
        {
            kind.AppendChild(doc.ImportNode(s, true));
        }

        return kind;
    }

    /// <summary>Deserializes the object from the element (the element matches the DTO's root).</summary>
    public static T? Deserialize<T>(XmlElement element) where T : class
    {
        using var reader = new XmlNodeReader(element);
        return (T?)GetSerializer(typeof(T)).Deserialize(reader);
    }
}
