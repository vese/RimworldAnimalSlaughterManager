using System.Collections.Generic;
using Verse;

namespace ASM;

public class PriorityRuleSet
{
    public List<BasePriorityRule> rules = [];

    // Tagged with the SettingsChangeTracker version it was computed at: any settings change moves the version, and the
    // next read recomputes. Tagged with the kind it answered for too: a read for another kind, or without one,
    // recomputes — the alert's count asks with the kind, as the window of the rules does.
    private List<List<string>>? validationCache;
    private int validationVersion = -1;
    private ThingDef? validationKind;

    public bool HasRules => rules != null && rules.Count > 0;

    private bool IsCacheValid(ThingDef? kind) =>
        validationCache != null && validationVersion == SettingsChangeTracker.Version && ReferenceEquals(validationKind, kind);

    /// <summary>Number of rules with validation problems in this bucket, for the kind's animals (<see cref="Validate"/>).</summary>
    public int GetProblemCount(ThingDef? kind)
    {
        var count = 0;

        foreach (var problems in Validate(kind))
        {
            if (problems is not null && problems.Count > 0)
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>
    /// Empties the list and reports the change when there was something to undo: a confirmed reset marks the slaughter lists
    /// stale itself, not at the game's next Notify_* (Specs/kind-settings.md, spec 5).
    /// </summary>
    public void Reset()
    {
        var hadRules = rules.Count > 0;

        rules.Clear();
        validationVersion = -1;

        if (hadRules)
        {
            SettingsChangeTracker.Raise();
        }
    }

    public void Add(BasePriorityRule rule)
    {
        rules.Add(rule);
        SettingsChangeTracker.Raise();
    }

    public void RemoveAt(int index)
    {
        rules.RemoveAt(index);
        SettingsChangeTracker.Raise();
    }

    public void ChangeVariant(int index)
    {
        rules[index].ChangeVariant();
    }

    public void CopyAt(int index)
    {
        rules.Insert(index + 1, rules[index].Clone());
        SettingsChangeTracker.Raise();
    }

    public void Move(int from, int to)
    {
        if (from < 0 || to < 0 || from == to || from >= rules.Count || to > rules.Count)
        {
            return;
        }

        var rule = rules[from];
        rules.RemoveAt(from);

        if (from < to)
        {
            rules.Insert(to - 1, rule);
        }
        else
        {
            rules.Insert(to, rule);
        }

        SettingsChangeTracker.Raise();
    }

    public void ReplaceAll(List<BasePriorityRule> replacement)
    {
        rules.Clear();
        rules.AddRange(replacement);
        SettingsChangeTracker.Raise();
    }

    public void Clear()
    {
        rules.Clear();
        SettingsChangeTracker.Raise();
    }

    /// <summary>
    /// What a list needs once its data is read, whatever pass brings it: a list whose node the save lacked is null and
    /// becomes empty, dead entries go. Called from the settings' post-load pass and from FitBuckets — either may come
    /// first.
    /// </summary>
    public void AfterLoad()
    {
        if (rules is null)
        {
            rules = [];
        }
        else
        {
            // A def may resolve to null when the mod that defined it (e.g. Animal Traits System) was disabled: drop the
            // dead entries.
            rules.RemoveAll(c => c is null || c.HasNullDef);
        }

        validationVersion = -1;
    }

    /// <summary>
    /// Per-rule problem messages (null when the rule is fine). Each rule accumulates into its rule groups (IRuleGroup),
    /// then every registered validator runs once over the accumulated data. Cached against the SettingsChangeTracker
    /// version. <paramref name="kind"/> — the kind whose list it is: the rule groups whose closure depends on the
    /// kind's animals get it; without a kind such a group closes by its kindless model. Cached against the
    /// SettingsChangeTracker version and the kind.
    /// </summary>
    public List<List<string>> Validate(ThingDef? kind = null)
    {
        if (IsCacheValid(kind))
        {
            return validationCache!;
        }

        validationCache = ComputeValidation(kind);
        validationVersion = SettingsChangeTracker.Version;
        validationKind = kind;
        return validationCache;
    }

    private List<List<string>> ComputeValidation(ThingDef? kind)
    {
        var problems = new List<List<string>?>(rules.Count);

        for (int i = 0; i < rules.Count; i++)
        {
            problems.Add(null);
        }

        void AddProblem(int index, string message)
        {
            problems[index] ??= [];

            // A rule shows a message once, whatever validator repeats it.
            if (!problems[index]!.Contains(message))
            {
                problems[index]!.Add(message);
            }
        }

        var context = new RuleValidationContext(kind);

        for (int i = 0; i < rules.Count; i++)
        {
            context.Add(rules[i], i);
        }

        foreach (var validator in context.Validators)
        {
            validator.Validate(context, AddProblem);
        }

        return problems!;
    }

}
