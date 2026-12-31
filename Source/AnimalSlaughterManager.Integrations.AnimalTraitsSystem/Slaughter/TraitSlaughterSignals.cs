using Verse;

namespace ASM;

/// <summary>
/// Tie-breaker signal of the bucket sort by the animal's traits of Animal Traits System (Specs/slaughter-list.md,
/// «Значение черт Animal Traits System»): the share of the animal's traits, (good − bad) / all its traits, — from -1
/// (bad traits only: culled first) to 1 (good ones only: culled last). An animal without traits is 0.
/// </summary>
public sealed class TraitSlaughterSignals : IPawnSlaughterSignals
{
    /// <summary>The measurement this source brings and measures — the traits of Animal Traits System: its identifier, the
    /// keys of the label and the tooltip of its slider in the settings window and its place among the measurements. The
    /// core keeps the weight of the signal by the identifier and draws the slider while a source names the measurement.</summary>
    public static readonly SlaughterMeasurement TraitsMeasurement = new("AnimalTraitsSystem.traits", ASMKeys.SettingSignalWeightTraits, ASMKeys.SettingSignalWeightTraitsDesc, order: 10);

    public string Name => "traits";

    public SlaughterMeasurement? Measurement => TraitsMeasurement;

    public float GetSignals(Pawn pawn)
    {
        int good = 0, bad = 0;

        foreach (var def in AtsApi.KnownTraitDefs)
        {
            if (pawn.HasTrait(def))
            {
                if (def.isBad)
                {
                    bad++;
                }
                else
                {
                    good++;
                }
            }
        }

        int count = good + bad;

        return count == 0 ? 0f : (good - bad) / (float)count;
    }
}
