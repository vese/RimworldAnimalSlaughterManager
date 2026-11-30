using System;
using System.Collections.Generic;

namespace ASM;

/// <summary>
/// An accumulated rule group of one animal axis (pregnancy, training, health, traits): stores the rules with their list
/// indices and the data it took from them, then runs the closure check over its axes.
/// </summary>
public interface IRuleGroup
{
    /// <summary>The rules registered in this group by type, with their list indices.</summary>
    IReadOnlyDictionary<Type, List<(int index, BasePriorityRule rule)>> Rules { get; }

    /// <summary>Takes the rule with its index and accumulates the data it carries.</summary>
    void Accept(BasePriorityRule rule, int index);

    /// <summary>
    /// Closure check over the accumulated rules in list order: a rule whose states are all closed is redundant, a rule
    /// that closes the last open state exhausts the group.
    /// </summary>
    void ValidateClosure(Action<int, string> addProblem);
}
