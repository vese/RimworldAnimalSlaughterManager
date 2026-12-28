// The base of the game's checkbox columns, as far as the mod's protection column (PawnColumnWorker_IndivProtection)
// overrides it: which pawns get the checkbox, the checkbox's value, what a click on it sets, and the two tips. The
// signatures are the game's (the reference assemblies of 1.6 and 1.7 agree): HasCheckbox, GetTip and GetHeaderTip are
// virtual and answer as vanilla's do, GetValue and SetValue are abstract. The cell, the header and the click of the
// game are not here — outside the game the harness asks these members through reflection.
using Verse;

namespace RimWorld
{
    public abstract class PawnColumnWorker_Checkbox : PawnColumnWorker
    {
        protected virtual string GetTip(Pawn pawn) => null!;

        protected virtual bool HasCheckbox(Pawn pawn) => true;

        protected abstract bool GetValue(Pawn pawn);

        protected abstract void SetValue(Pawn pawn, bool value, PawnTable table);

        protected override string GetHeaderTip(PawnTable table) => string.Empty;
    }
}
