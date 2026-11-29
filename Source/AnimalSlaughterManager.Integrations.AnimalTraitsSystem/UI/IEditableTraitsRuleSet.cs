using System.Collections.Generic;
using Verse;

namespace ASM;

/// <summary>An editable view of one special-rules list: what the list sections edit — the
/// list's rules, the reorder/copy/remove operations, the trait adding, and the list
/// preset.</summary>
public interface IEditableTraitsRuleSet<T> : IPresettableRuleSet where T : ITraitRule
{
    /// <summary>The special-rules list this set edits.</summary>
    SpecialListKind List { get; }

    int Count { get; }
    bool HasRules { get; }
    void Clear();
    void Swap(int from, int to);
    T Get(int i);
    void Add(List<HediffDef> traits);
    void CopyAt(int i);
    void RemoveAt(int i);
    void ReplaceAt(int i, List<HediffDef> items);

    SpecialListPreset ToPreset();

    bool FromPreset(SpecialListPreset dto);
}
