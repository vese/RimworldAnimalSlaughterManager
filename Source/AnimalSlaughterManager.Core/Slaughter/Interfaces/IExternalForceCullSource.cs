using Verse;

namespace ASM;

/// <summary>
/// Force-cull decided by the foreign mod itself (its own UI). With no source deciding anything the whole pass is
/// skipped.
/// </summary>
public interface IExternalForceCullSource
{
    /// <summary>Whether the source decides anything at all (gates the pass).</summary>
    bool HasCullRules { get; }

    /// <summary>True when the foreign mod wants this animal culled.</summary>
    bool ShouldCull(Pawn pawn);
}
