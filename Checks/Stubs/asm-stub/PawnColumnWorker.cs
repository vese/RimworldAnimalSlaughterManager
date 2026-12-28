// The base of a column of a pawns table: the game makes a worker of the def's class itself and hands it the column's
// def (the field, as in the game — the constructor takes nothing). Nothing is drawn here.
using Verse;

namespace RimWorld
{
    public abstract class PawnColumnWorker
    {
        public PawnColumnDef def = null!;

        protected virtual string GetHeaderTip(PawnTable table) => string.Empty;
    }
}
