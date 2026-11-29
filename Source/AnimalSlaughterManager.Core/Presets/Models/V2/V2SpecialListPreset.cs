using System.Collections.Generic;
using System.Xml.Serialization;

namespace ASM;

/// <summary>The version-2 file model of a special-list preset: the list it belongs to and its
/// rules (V2SpecialRulePreset items).</summary>
[XmlRoot("SpecialList")]
public class V2SpecialListPreset
{
    public SpecialListKind List;

    public List<V2SpecialRulePreset> Rules = [];
}
