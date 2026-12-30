// A stand-in for the Animal Genetics assembly: the types AgApi reaches — the list of the mod's genetic traits, their
// names, the genetic trait reader, the comps the mod gathers from and its own stats — with the shape the real mod has
// them. The reader returns the values a table gives an animal (Genes.SetGene); an animal without a record has
// the norm, 1.0. No behaviour of the real mod beyond that: the check under test supplies all of it.
using System.Runtime.CompilerServices;
using RimWorld;
using Verse;

namespace AnimalGenetics
{
    // The mod's own stats, as the real mod adds them to the database from its loader; a table registers them.
    public static class AnimalGenetics
    {
        public static readonly StatDef Damage = new() { defName = "Damage", label = "damage" };

        public static readonly StatDef Health = new() { defName = "Health", label = "health" };

        public static readonly StatDef GatherYield = new() { defName = "GatherYield", label = "resource yield" };
    }

    public static class Constants
    {
        // The genetic traits of the mod in its order: its own stats and the vanilla ones it multiplies. The vanilla ones
        // (StatDefOf) and the wildness switch are a table's; the table calls Rebuild once they are set — the real
        // mod keeps the wildness in the list only while its own setting has it on.
        public static readonly List<StatDef> AffectedStats = new(8);

        public static readonly List<StatDef> InvertedStats = new(1);

        public static bool WildnessMode = true;

        // The names the mod gives its genetic traits; a stat without one is named by its own label.
        public static readonly Dictionary<StatDef, string> Labels = new();

        public static void Rebuild()
        {
            AffectedStats.Clear();
            AffectedStats.AddRange([AnimalGenetics.Health, AnimalGenetics.Damage, StatDefOf.MoveSpeed, StatDefOf.CarryingCapacity, StatDefOf.MeatAmount, StatDefOf.LeatherAmount]);

            InvertedStats.Clear();

            if (WildnessMode && StatDefOf.Wildness != null)
            {
                AffectedStats.Add(StatDefOf.Wildness);
                InvertedStats.Add(StatDefOf.Wildness);
            }

            AffectedStats.Add(AnimalGenetics.GatherYield);
        }

        public static string GetLabel(StatDef stat) => Labels.TryGetValue(stat, out var label) ? label : stat.label;
    }

    public static class Genes
    {
        private static readonly ConditionalWeakTable<Pawn, Dictionary<StatDef, float>> Records = new();

        public static float GetGene(Pawn pawn, StatDef gene) =>
            Records.TryGetValue(pawn, out var records) && records.TryGetValue(gene, out var value) ? value : 1f;

        // The table's way to give an animal a genetic trait, as the mod's own records would.
        public static void SetGene(Pawn pawn, StatDef gene, float value) => Records.GetOrCreateValue(pawn)[gene] = value;
    }
}

namespace AnimalGenetics.HarmonyPatches
{
    public static class AnimalGeneticsAssemblyLoader
    {
        // The comps the mod gathers from; the real mod's list starts with the vanilla three, a table fills it.
        public static readonly List<Type> GatherableTypes = new(3);
    }
}

namespace RimWorld
{
    // The vanilla stats the mod makes genetic traits of; a table registers them before the genetic traits are built.
    public static class StatDefOf
    {
        public static StatDef MoveSpeed = null!;

        public static StatDef CarryingCapacity = null!;

        public static StatDef MeatAmount = null!;

        public static StatDef LeatherAmount = null!;

        public static StatDef? Wildness;
    }
}
