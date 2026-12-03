using System;

namespace ASM;

/// <summary>
/// A rule's converter of any file-format version. The converters register through RuleConverters; the serializer's
/// subtypes are the file model types of all of them.
/// </summary>
public interface IRulePresetConverter
{
    /// <summary>The Settings-side DTO the converter reads.</summary>
    Type DtoType { get; }

    /// <summary>The file model of the converter's version.</summary>
    Type FileType { get; }
}
