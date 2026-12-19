using RimWorld;
using Verse;

namespace ASM;

/// <summary>Animals-tab checkbox column: toggles an animal's individual protection; the header is the shield
/// icon.</summary>
public class PawnColumnWorker_IndivProtection : PawnColumnWorker_Checkbox
{
    protected override bool HasCheckbox(Pawn pawn) =>
        pawn.RaceProps.Animal && pawn.Faction == Faction.OfPlayer && pawn.SpawnedOrAnyParentSpawned;

    // The protection is the animal's (the game's store) and is read wherever the animal is; the checkbox itself is offered on a map alone (HasCheckbox).
    protected override bool GetValue(Pawn pawn) => IndividualProtectionHelper.IsProtected(pawn);

    protected override void SetValue(Pawn pawn, bool value, PawnTable table)
    {
        if (value != IndividualProtectionHelper.IsProtected(pawn))
        {
            IndividualProtectionHelper.Toggle(pawn);
        }
    }

    protected override string GetTip(Pawn pawn) => ASMKeys.ProtectHeaderTip.Translate();

    protected override string GetHeaderTip(PawnTable table) => ASMKeys.ProtectHeaderTip.Translate();
}
