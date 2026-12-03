using System;
using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>
/// A list of defs built on first request and kept until the defs are reloaded. RimWorld replaces every
/// def object when it reloads play data — a language switch at the main menu does — while a type
/// initializer runs once per process, so a cache kept in a static constructor would hold the old
/// objects. This cache keeps the first def of its list instead and rebuilds the list when the
/// database holds another object under that def's name.
/// </summary>
public sealed class DefListCache<T> where T : Def, new()
{
    private IReadOnlyList<T>? list;
    private T? sample;

    /// <summary>The cached list; <paramref name="build"/> makes it when there is none or the defs were reloaded.</summary>
    public IReadOnlyList<T> Get(Func<IReadOnlyList<T>> build)
    {
        if (list is null || !IsCurrent())
        {
            list = build();
            sample = list.Count > 0 ? list[0] : null;
        }

        return list;
    }

    // An empty list is never current: there is no def to recognize a reload by, and building it costs nothing.
    private bool IsCurrent() => sample != null && DefDatabase<T>.GetNamedSilentFail(sample.defName) == sample;
}
