using System;

namespace ASM;

/// <summary>The save form of the force-cull rule from before the TraitCullRule rename: the
/// saves carry the class name (Scribe's Class attribute), so the old name must still resolve.
/// Loads as a full rule and re-saves under the new name. Delete together with the rest of
/// the Legacy folder.</summary>
[Obsolete]
public class TraitRule : TraitCullRule
{
}
