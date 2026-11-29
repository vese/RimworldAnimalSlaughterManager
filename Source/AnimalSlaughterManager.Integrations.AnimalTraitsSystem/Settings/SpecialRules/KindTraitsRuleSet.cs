using System.Collections.Generic;
using System.Linq;
using Verse;

namespace ASM;

/// <summary>The trait rules of one shared special-rules list (see SpecialRulesSettings): a
/// typed view that edits only its own rule type, addressing the shared list through the
/// indices of this type's rules. The list itself belongs to the core; TElement is its element
/// type (IProtectRule or ISpecialRule), T this view's own rule type among it.</summary>
public abstract class KindTraitsRuleSet<TElement, T> : IEditableTraitsRuleSet<T>
    where TElement : class, ISpecialRule
    where T : class, ITraitRule, TElement
{
    private readonly SpecialRulesSet<TElement> set;

    protected KindTraitsRuleSet(SpecialRulesSet<TElement> set) => this.set = set;

    public abstract ITraitRulesListSection<T> GetEditor();

    public abstract string PresetsFolder { get; }

    protected abstract T Create(HediffDef trait);

    /// <summary>The list this rule set edits among the two special-rules lists.</summary>
    public abstract SpecialListKind List { get; }

    /// <summary>This type's rules of the shared list, in list order.</summary>
    public List<T> OwnRules => [.. set.rules.OfType<T>()];

    private List<int> OwnIndices => [.. set.rules.Select((rule, i) => (rule, i)).Where(x => x.rule is T).Select(x => x.i)];

    public int Count => OwnRules.Count;

    public bool HasRules => Count > 0;

    public void Add(List<HediffDef> traits)
    {
        set.rules.AddRange(traits.Select(Create));
        SettingsChangeTracker.Raise();
    }

    public void Clear()
    {
        if (!HasRules)
        {
            return;
        }

        set.rules.RemoveAll(rule => rule is T);
        SettingsChangeTracker.Raise();
    }

    public T Get(int i) => OwnRules[i];

    public void Swap(int from, int to)
    {
        var indices = OwnIndices;

        if (from < 0 || from >= indices.Count || to < 0 || to >= indices.Count || from == to)
        {
            return;
        }

        var own = OwnRules;
        var item = own[from];

        own.RemoveAt(from);
        own.Insert(from < to ? to - 1 : to, item);
        ReplaceOwn(own);
        SettingsChangeTracker.Raise();
    }

    public void CopyAt(int i)
    {
        var indices = OwnIndices;

        if (i < 0 || i >= indices.Count)
        {
            return;
        }

        set.rules.Insert(indices[i] + 1, (TElement)OwnRules[i].Copy());
        SettingsChangeTracker.Raise();
    }

    public void RemoveAt(int i)
    {
        var indices = OwnIndices;

        if (i < 0 || i >= indices.Count)
        {
            return;
        }

        set.rules.RemoveAt(indices[i]);
        SettingsChangeTracker.Raise();
    }

    public void ReplaceAt(int i, List<HediffDef> traits)
    {
        var indices = OwnIndices;

        if (i < 0 || i >= indices.Count)
        {
            return;
        }

        if (traits.Count == 1)
        {
            OwnRules[i].SetTrait(traits[0]);
            SettingsChangeTracker.Raise();

            return;
        }

        var oldRule = OwnRules[i];
        var newRules = traits.Select(t =>
        {
            var newRule = (ITraitRule)oldRule.Copy();
            newRule.SetTrait(t);

            return (TElement)newRule;
        });

        set.rules.RemoveAt(indices[i]);
        set.rules.InsertRange(indices[i], newRules);
        SettingsChangeTracker.Raise();
    }

    /// <summary>The rule set as a list preset: its own rules (the shared list's other rules
    /// stay untouched — the per-list semantics).</summary>
    public SpecialListPreset ToPreset() => new()
    {
        List = List,
        Rules = [.. OwnRules.Select(r => r.ToPreset())]
    };

    public bool FromPreset(SpecialListPreset dto)
    {
        if (dto.List != List)
        {
            return false;
        }

        ReplaceOwn([.. dto.Rules.Select(p => p.ToRule()).OfType<T>().Where(r => !r.HasNullDef)]);
        SettingsChangeTracker.Raise();

        return true;
    }

    /// <summary>Replaces this type's rules in the shared list with the given ones, keeping
    /// their block's position (appending at the end when there were none).</summary>
    protected void ReplaceOwn(List<T> own)
    {
        var indices = OwnIndices;
        var insertAt = indices.Count > 0 ? indices[0] : set.rules.Count;

        foreach (var i in indices.OrderByDescending(i => i))
        {
            set.rules.RemoveAt(i);
        }

        set.rules.InsertRange(insertAt, own);
    }
}
