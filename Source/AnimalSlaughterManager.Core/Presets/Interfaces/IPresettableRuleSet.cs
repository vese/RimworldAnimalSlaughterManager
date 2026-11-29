namespace ASM;

/// <summary>A rule set that knows the preset subfolder it saves into.</summary>
public interface IPresettableRuleSet
{
    string PresetsFolder { get; }
}
