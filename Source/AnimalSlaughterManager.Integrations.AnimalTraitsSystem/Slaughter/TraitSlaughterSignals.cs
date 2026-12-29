using Verse;

namespace ASM;

/// <summary>
/// Tie-breaker signal of the bucket sort by the animal's traits of Animal Traits System (Specs/slaughter-list.md,
/// «Значение черт Animal Traits System»): the share of the animal's traits, (good − bad) / all its traits, — from -1
/// (bad traits only: culled first) to 1 (good ones only: culled last). An animal without traits is 0.
/// </summary>
public sealed class TraitSlaughterSignals : IPawnSlaughterSignals
{
    public string Name => "traits";

    public SlaughterSignalDimension Dimension => SlaughterSignalDimension.Traits;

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
