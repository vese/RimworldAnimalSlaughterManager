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

        // Vanilla's: every component of the thing, as the game's own — the mod walks it for a component of a
        // foreign mod, which the typed lookup of TryGetComp never finds.
        public List<ThingComp> AllComps => comps;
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
        // Vanilla's: the map's name in the game's own log (Map.ToString) — "Map-<id>", "-PlayerHome" for the home map.
        public int uniqueID = -1;
        public bool IsPlayerHome;

        public override string ToString() => "Map-" + uniqueID + (IsPlayerHome ? "-PlayerHome" : "");

        public MapPawns mapPawns = new();
        public AutoSlaughterManager autoSlaughterManager = new();
        // Vanilla's: the components of the map (Game.cs, at the top of the file, tells who makes them); a table adds
        // the mod's one itself.
        public List<MapComponent> components = new();

        // Vanilla's Map.Parent (Verse/Map.cs: info.parent — RimWorld.Planet.MapParent); a harness gives it by hand, or
        // leaves it null: a map without a parent.
        public RimWorld.Planet.MapParent? Parent { get; set; }

        // Vanilla's lookup: the first component of the asked type, null when the map has none — the game's own loop
        // (Map.GetComponent<T>, Verse/Map.cs:1205), not OfType().FirstOrDefault(): the stand-in must not allocate where the
        // game does not (alert-maps-check counts the bytes of a repeated ask of the alert's list).
        public T? GetComponent<T>() where T : class
        {
            for (var i = 0; i < components.Count; i++)
            {
                if (components[i] is T result)
                {
                    return result;
                }
            }

            return null;
        }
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

        // Vanilla's AnimalsToSlaughter (AutoSlaughterManager.cs): the list its own code fills. The stand-in keeps it as
        // a field a harness fills or leaves empty; the getter itself is what the mod and other mods patch — the real
        // Harmony patches it (sexless-animals-check).
        public List<Pawn> animalsToSlaughterCached = new();

        public List<Pawn> AnimalsToSlaughter
        {
            get
            {
                return animalsToSlaughterCached;
            }
        }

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

    public class CompProperties_EggLayer : CompProperties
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
