using RimWorld;
using Verse;

namespace Verse
{
    // Vanilla's LocalTargetInfo as far as a designation on an animal takes it: the thing it is on (Verse/LocalTargetInfo.cs).
    public struct LocalTargetInfo
    {
        public Thing? Thing;

        public LocalTargetInfo(Thing thing)
        {
            Thing = thing;
        }

        public static implicit operator LocalTargetInfo(Thing thing) => new(thing);
    }

    // Vanilla's: what a designation is for — a thing or a cell (Verse/DesignationDef.cs).
    public class DesignationDef : Def
    {
    }

    // Vanilla's: one mark of a designation def on its target (Verse/Designation.cs). The stand-in keeps the two fields
    // the mod reads; the color def is the game's third parameter, unused here.
    public class Designation
    {
        public DesignationDef def = null!;
        public LocalTargetInfo target;

        public Designation(LocalTargetInfo target, DesignationDef def, ColorDef? colorDef = null)
        {
            this.target = target;
            this.def = def;
        }
    }
}

namespace RimWorld
{
    // Vanilla's: the color a designation draws with (RimWorld/ColorDef.cs) — the third parameter of a designation.
    public class ColorDef : Def
    {
    }

    // Vanilla's: the designation defs of the game (RimWorld/DesignationDefOf.cs). A harness gives the two the mod asks.
    public static class DesignationDefOf
    {
        public static DesignationDef Slaughter = null!;
        public static DesignationDef ReleaseAnimalToWild = null!;
    }
}
