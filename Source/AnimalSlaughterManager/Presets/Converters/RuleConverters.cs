using System;
using System.Collections.Generic;
using System.Linq;

namespace ASM;

/// <summary>
/// The registration of the rule converters. A converter joins the registry under its version's contract — the
/// version's dispatch resolves it there — and the common list, whose file model types every serializer must know:
/// a new version's models join by registering its converters, nothing else to wire.
/// </summary>
public static class RuleConverters
{
    private static readonly List<IRulePresetConverter> converters = [];

    /// <summary>Moves on every registration; the serializer's cache is keyed by it.</summary>
    public static int Version { get; private set; }

    public static void Add<TContract>(TContract converter) where TContract : class, IRulePresetConverter
    {
        ServiceRegistry.Add(converter);
        converters.Add(converter);
        Version++;
    }

    /// <summary>The file model types of every registered converter, of every version.</summary>
    public static Type[] FileTypes() => [.. converters.Select(c => c.FileType).Distinct()];
}
