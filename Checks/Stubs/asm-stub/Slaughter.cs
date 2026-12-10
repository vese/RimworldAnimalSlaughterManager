// What the slaughter engine reaches outside the game — SlaughterListBuilder.Build and the manager table's counts:
// the vanilla auto-slaughter config and readiness check, the map and its colony animals, the components of a thing
// and the egg layer. CanAutoSlaughterNow is a copy of vanilla's; nothing is known until a table gives its pawns and
// configs. A pawn's owner, relations and inventory are in Stub.cs, the kind's sexes and stages in Training.cs.
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace Verse
{
    // Vanilla's: the stages of a kind's race, each with the age it starts at.
    public class LifeStageAge
    {
        public RimWorld.LifeStageDef def = new();
        public float minAge;
    }

    // Vanilla's component holder; a thing without components is a plain Thing.
    public class ThingWithComps : Thing
    {
        public List<ThingComp> comps = new();
    }

    public abstract class ThingComp
    {
        public ThingWithComps parent = null!;
    }

    public static class ThingCompUtility
    {
        // Vanilla's lookup: the first component of the asked type, null when the thing has none.
        public static T? TryGetComp<T>(this Thing thing) where T : ThingComp => (thing as ThingWithComps)?.comps.OfType<T>().FirstOrDefault();
    }

    // Only the type: vanilla's readiness returns null for a pawn without one, as every table's pawn is.
    public class Lord
    {
    }

    public class MapPawns
    {
        public List<Pawn> SpawnedColonyAnimals { get; } = new();
    }

    public class Map
    {
        public MapPawns mapPawns = new();
        public AutoSlaughterManager autoSlaughterManager = new();
    }

    public abstract class MapComponent : IExposable
    {
        public readonly Map map;

        protected MapComponent(Map map)
        {
            this.map = map;
        }

        public virtual void ExposeData()
        {
        }

        public virtual void FinalizeInit()
        {
        }

        public virtual void MapRemoved()
        {
        }
    }

    // Vanilla's config of one kind in the auto-slaughter manager; a limit is -1 while it is unset.
    public class AutoSlaughterConfig
    {
        public ThingDef animal = null!;
        public int maxTotal = -1;
        public int maxMales = -1;
        public int maxMalesYoung = -1;
        public int maxFemales = -1;
        public int maxFemalesYoung = -1;
        public bool allowSlaughterPregnant;
        public bool allowSlaughterBonded;
    }

    public sealed class AutoSlaughterManager
    {
        public Map map = null!;
        public List<AutoSlaughterConfig> configs = new();

        // Vanilla's drops the cached list; here a table can count the asks.
        public int Changes;

        public void Notify_ConfigChanged() => Changes++;

        // A copy of vanilla's two checks: the pawn is the player's and not a dryad, has no lord and is not told to
        // unload.
        public static bool CanEverAutoSlaughter(Pawn animal) => animal.HomeFaction == Faction.OfPlayer && !animal.RaceProps.Dryad;

        public static bool CanAutoSlaughterNow(Pawn animal) =>
            CanEverAutoSlaughter(animal)
            && animal.Lord == null
            && (animal.inventory == null || !animal.inventory.UnloadEverything);
    }
}

namespace RimWorld
{
    public class Faction
    {
        public static Faction OfPlayer { get; } = new();
    }

    public class Pawn_InventoryTracker
    {
        public bool UnloadEverything { get; set; }
    }

    public class PawnRelationDef : Def
    {
    }

    public static class PawnRelationDefOf
    {
        // Null until a table gives one: the game's is null before the defs load.
        public static PawnRelationDef? Bond;
    }

    // The relations of a pawn as far as the engine reads them: how many of a relation it has.
    public class Pawn_RelationsTracker
    {
        public Pawn pawn = null!;
        public readonly Dictionary<PawnRelationDef, int> Counts = new();

        public int GetDirectRelationsCount(PawnRelationDef def, Predicate<Pawn>? predicate = null) => Counts.TryGetValue(def, out int count) ? count : 0;
    }

    public class CompProperties_EggLayer
    {
        public float eggLayIntervalDays;
        public Verse.ThingDef eggUnfertilizedDef = null!;
        public Verse.ThingDef eggFertilizedDef = null!;
    }

    // The egg layer as far as the engine reads it: whether the egg it carries is fertilized, and the progress the mod
    // reads by the field's name.
    public class CompEggLayer : Verse.ThingComp
    {
        public CompProperties_EggLayer Props { get; } = new();
        private int fertilizationCount;
        private float eggProgress;

        // A table's way to set the progress of the forming egg; the mod reads the field by its name.
        public void SetProgress(float progress) => eggProgress = progress;

        public Verse.ThingDef NextEggType() => fertilizationCount > 0 ? Props.eggFertilizedDef : Props.eggUnfertilizedDef;

        // A table's way to fertilize: vanilla's Fertilize counts the male's visits up to the maximum.
        public void Fertilize() => fertilizationCount++;
    }
}
