namespace ASM;

/// <summary>The base of the version-2 file models of the priority rules (one per rule). The frozen
/// file format: a rule's converter (IV2PriorityRuleConverter) maps its Settings DTO to and from the
/// model, so the DTO may change while the file does not.</summary>
public abstract class V2RulePreset
{
}
