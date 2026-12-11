using System;
using System.Xml;

namespace ASM;

/// <summary>
/// Reads a condition of the special lists from a save of an earlier build of the mod, which kept a rule of the
/// priority lists as the condition: the element of the condition names that rule's class. The mod reads the kinds of
/// its own, an integration the kinds of its own; registered unconditionally.
/// </summary>
[Obsolete]
public interface ILegacyConditionReader
{
    /// <summary>The condition the element holds, or null when the class is not this reader's.</summary>
    SpecialRuleCondition? Read(string earlierClass, XmlNode node);
}
