using System;

namespace ASM;

/// <summary>
/// Closure inside each rule group, event-sourced over axis states: a rule is redundant when every axis state it matches
/// was already closed by earlier rules of the group; a rule that closes the last open state exhausts the group. The
/// groups hold the axis logic; this validator only dispatches to them.
/// </summary>
public sealed class SetClosureValidator : IRuleSetValidator
{
    public void Validate(RuleValidationContext context, Action<int, string> addProblem)
    {
        foreach (var set in context.Sets)
        {
            set.ValidateClosure(addProblem);
        }
    }
}
