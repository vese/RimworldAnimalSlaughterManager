// What the slaughter ranking reads of a pawn outside the game: its sex, life stage and age, and the constants its
// formulas name. The members exist so that SlaughterListBuilder's methods load and JIT against the stand-in assembly;
// the vanilla manager the engine asks is in Slaughter.cs.
namespace Verse
{
    public enum Gender : byte
    {
        None,
        Male,
        Female
    }

    public class Pawn_AgeTracker
    {
        public long AgeBiologicalTicks { get; set; }
        public RimWorld.LifeStageDef CurLifeStage { get; set; } = new();
    }
}

namespace RimWorld
{
    public class LifeStageDef : Verse.Def
    {
        public bool reproductive;

        public float bodySizeFactor = 1f;
    }

    public static class GenDate
    {
        public const int TicksPerYear = 3600000;
    }
}
