namespace ASM;

/// <summary>A settings object that builds its preset model from its state and reads the state back from it.</summary>
public interface IPresettable<TPreset>
{
    TPreset ToPreset();

    void FromPreset(TPreset preset);
}
