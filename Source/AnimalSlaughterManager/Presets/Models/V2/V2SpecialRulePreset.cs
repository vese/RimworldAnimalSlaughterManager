namespace ASM;

/// <summary>The base of the version-2 file models of the special rules (one per rule). The frozen
/// file format: a rule's converter (IV2SpecialRuleConverter) maps its Settings DTO to and from the
/// model; the serializer knows every registered subtype.</summary>
public abstract class V2SpecialRulePreset
{
}
