#pragma warning disable CS0612, CS0618

using System;

namespace ASM;

/// <summary>
/// A special rule of an earlier type, kept only to read what was saved under its class name: it tells what the
/// current rules make of it. Delete together with the rest of the Legacy folder.
/// </summary>
[Obsolete]
public interface ILegacySpecialRule
{
    /// <summary>The rule in the current form, with the same fields.</summary>
    ISpecialRule ToCurrentRule();
}
