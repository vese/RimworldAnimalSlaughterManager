namespace ASM;

/// <summary>
/// The base of the version-2 file models of the special lists' conditions (one per condition kind). The frozen file
/// format: a condition's converter (IV2ConditionConverter) maps its Settings DTO to and from the model; the
/// serializer knows every registered subtype.
/// </summary>
public abstract class V2ConditionPreset
{
}
