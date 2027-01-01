// A stand-in for the game's Assembly-CSharp: what the mod's legacy preset readers reference on their read paths and
// what the priority-rule validation references. Everything is empty — the types exist so that the mod's types load
// and its methods compile outside the game.
using System.Collections.Generic;
using System.Linq;
using RimWorld;

namespace Verse
{
    public static class Log
    {
        // Every error and warning logged since the table last cleared them: a table expects none where the game would show none.
        public static readonly List<string> Errors = new();
        // Every message logged since the table last cleared them.
        public static readonly List<string> Messages = new();

        public static void Error(string text)
        {
            Errors.Add(text);
            Console.WriteLine("[Log.Error] " + text);
        }

        public static void Error(object text) => Error(text?.ToString() ?? "");

        public static void ErrorOnce(string text, int key) => Error(text);

        public static void Warning(string text)
        {
            Errors.Add(text);
            Console.WriteLine("[Log.Warning] " + text);
        }

        public static void Message(string text)
        {
            Messages.Add(text);
            Console.WriteLine("[Log.Message] " + text);
        }
    }

    public interface IExposable
    {
        void ExposeData();
    }

    // Vanilla's base of Thing. The mod's compiled code names LabelShort here: it binds the property to the
    // declaration of the base class.
    public class Entity
    {
        public virtual string LabelShort { get; set; } = "";
    }

    public class Thing : Entity
    {
        public ThingDef def = null!;
        public int thingIDNumber;

        // Vanilla's: the map the thing is on — null for a thing off the maps (a caravan, a container).
        public Map? Map { get; set; }

        // Vanilla's read-only: Spawned — the thing stands on a map; SpawnedOrAnyParentSpawned — it stands on one or lies
        // in something that does (a carrier, a transport pod). Here a table sets both, as it sets Map: the gizmo and the
        // checkbox column of the individual protection ask them (ASM-0043).
        public bool Spawned { get; set; }

        public bool SpawnedOrAnyParentSpawned { get; set; }

        // Vanilla's is the thing's faction, read-only (factionInt): the player's for a colony animal, null for a thing
        // without one. Settable here — a table makes the animal of another faction by setting it.
        public virtual Faction? Faction { get; set; }
    }

    // As in the game, a pawn is a thing with components (ThingWithComps, Slaughter.cs).
    public class Pawn : ThingWithComps
    {
        public Gender gender;
        public Pawn_AgeTracker ageTracker = new();
        public Pawn_HealthTracker health = new();
        public RimWorld.Pawn_TrainingTracker? training;
        public Pawn_RelationsTracker relations = new();

        // Null until a table gives one: no inventory, nothing to unload.
        public Pawn_InventoryTracker? inventory;

        // Vanilla's is the faction the pawn was born into; a table's pawn is the player's unless it says otherwise.
        public Faction HomeFaction { get; set; } = Faction.OfPlayer;

        // Vanilla's lord — the one a draft or a mental state gives; none unless a table gives one.
        public Lord? Lord { get; set; }

        public RaceProperties RaceProps => def.race;

        // Vanilla's: the body size of the pawn's life stage.
        public float BodySize => ageTracker.CurLifeStage.bodySizeFactor * RaceProps.baseBodySize;
    }

    public class Pawn_HealthTracker
    {
        public HediffSet hediffSet = new();
    }

    // The hediffs a pawn carries, each with its def, for the rules that ask whether it has one.
    public class HediffSet
    {
        public List<Hediff> hediffs = new();
        public Hediff? GetFirstHediffOfDef(HediffDef def, bool mustBeVisible = false) => hediffs.FirstOrDefault(hediff => hediff.def == def);

        public bool HasHediff(HediffDef def, bool mustBeVisible = false) => hediffs.Any(hediff => hediff.def == def);

        public bool AnyHediffMakesSickThought => hediffs.Any(hediff => hediff.def.makesSickThought);
    }

    public class Def
    {
        public string? defName;
        public List<DefModExtension>? modExtensions;
        public string? label;
        // Vanilla's description of the def; HediffDef.Description gives it back.
        public string? description;

        public virtual string Label => label ?? defName ?? "";

        public TaggedString LabelCap => Label.Length > 0 ? char.ToUpper(Label[0]) + Label[1..] : Label;

        // Vanilla's lookup: the first extension of the asked type, null when there is none.
        // Virtual, so that a table can count the asks or fail one.

        public virtual T? GetModExtension<T>() where T : DefModExtension
        {
            if (modExtensions != null)
            {
                foreach (var extension in modExtensions)
                {
                    if (extension is T match)
                    {
                        return match;
                    }
                }
            }

            return null;
        }
    }

    public class ThingDef : Def
    {
        // Null for a def that is not a pawn's, as in the game.
        public RaceProperties race = null!;

        // The comps the def is made of, as far as a table sets them: whether a def has a comp is asked
        // (the gatherable kinds of Animal Genetics).
        public List<CompProperties> comps = new();

        public bool HasComp(Type compType) => comps.Any(comp => comp.compClass == compType);

        // Vanilla's lookup: the first comp of the asked type, null when the def has none (a row of the manager's table
        // asks for the egg layer of its kind).
        public T? GetCompProperties<T>() where T : CompProperties => comps.OfType<T>().FirstOrDefault();
    }

    // The properties of a comp of a def: the class the comp is made of.
    public class CompProperties
    {
        public Type? compClass;
    }

    public class HediffDef : Def
    {
        public bool isBad;
        public bool makesSickThought;
        public bool countsAsAddedPartOrImplant;
        public bool isInfection;
        // The class a hediff of the def is made of; vanilla's is Hediff itself.
        public Type? hediffClass;
        // Vanilla's stages of the hediff with what they add to stats and capacities.
        public List<HediffStage>? stages;

        // Vanilla's: descriptionShort when the def has one, otherwise description (the stand-in holds the one field).
        // Vanilla's: a hediff of the def is made of the addiction class.
        public bool IsAddiction => hediffClass != null && typeof(Hediff_Addiction).IsAssignableFrom(hediffClass);

        public string? Description => description;
    }

    // Vanilla's classes of hediffs, as far as the mod reads them: a hediff, one with comps — the injury, the missing
    // part, the implant and the pregnancy among them — and the component that makes an injury permanent.
    public class Hediff
    {
        public HediffDef def = null!;

        // Vanilla's: how bad the hediff is — the progress of a pregnancy.
        public float Severity { get; set; }
    }

    public class HediffComp
    {
        public Hediff parent = null!;
    }

    // Vanilla's flag of a scar: an injury that healed and stayed; a harness sets it.
    public class HediffComp_GetsPermanent : HediffComp
    {
        public bool IsPermanent;
    }

    public class HediffWithComps : Hediff
    {
        private readonly List<HediffComp> comps = new();

        public T? TryGetComp<T>() where T : HediffComp => comps.OfType<T>().FirstOrDefault();

        // Not in vanilla: a harness gives a hediff a component the game would give it by the def.
        public T AddComp<T>() where T : HediffComp, new()
        {
            var comp = new T { parent = this };
            comps.Add(comp);
            return comp;
        }
    }

    public class Hediff_Injury : HediffWithComps
    {
    }

    public class Hediff_Pregnant : HediffWithComps
    {
    }

    public static class HediffUtility
    {
        // Vanilla's: an injury with the component that became permanent; nothing else is.
        public static bool IsPermanent(this Hediff hediff) =>
            hediff is HediffWithComps withComps && withComps.TryGetComp<HediffComp_GetsPermanent>()?.IsPermanent == true;
    }

    public class Hediff_MissingPart : HediffWithComps
    {
    }

    public class Hediff_Addiction : Hediff
    {
    }

    public class Hediff_Implant : HediffWithComps
    {
    }

    public class Hediff_AddedPart : Hediff_Implant
    {
    }

    public static class DefDatabase<T> where T : Def, new()
    {
        // No defs exist outside the game: every lookup misses, silently or not.
        public static T? GetNamed(string defName, bool errorOnFail = true) => null;

        // Vanilla's lookup without an error: the def a table listed under the name, null when there is none.
        public static T? GetNamedSilentFail(string defName) => AllDefsListForReading.FirstOrDefault(def => def.defName == defName);

        // No defs exist outside the game unless a table lists them.
        public static readonly List<T> AllDefsListForReading = new();
        public static IEnumerable<T> AllDefs => AllDefsListForReading;
    }

    public readonly struct TaggedString
    {
        public readonly string RawText;

        public TaggedString(string text)
        {
            RawText = text ?? "";
        }

        public static implicit operator TaggedString(string text) => new TaggedString(text);

        public static implicit operator string(TaggedString tagged) => tagged.RawText;

        // Vanilla's three: a tagged string joined with another one or with a string stays tagged.
        public static TaggedString operator +(TaggedString t1, TaggedString t2) => new(t1.RawText + t2.RawText);

        public static TaggedString operator +(string t1, TaggedString t2) => new(t1 + t2.RawText);

        public static TaggedString operator +(TaggedString t1, string t2) => new(t1.RawText + t2);

        public string Resolve() => RawText;

        public TaggedString Formatted(params NamedArgument[] args) => new TaggedString(TranslatorFormattedStringExtensions.Format(RawText, args));

        public override string ToString() => RawText;
    }

    public struct NamedArgument
    {
        public object arg;

        public string? label;

        public NamedArgument(object arg, string? label)
        {
            this.arg = arg;
            this.label = label;
        }

        public static implicit operator NamedArgument(int value) => new NamedArgument(value, null);

        public static implicit operator NamedArgument(float value) => new NamedArgument(value, null);

        public static implicit operator NamedArgument(string value) => new NamedArgument(value, null);

        public static implicit operator NamedArgument(TaggedString value) => new NamedArgument(value, null);

        public override string ToString() => (label is null ? "unnamed" : label) + "->" + arg;
    }

    public static class Translator
    {
        public static TaggedString Translate(this string key) => new TaggedString(key);
    }

    public static class TranslatorFormattedStringExtensions
    {
        public static TaggedString Translate(this string key, NamedArgument arg1) => Translator.Translate(key).Formatted(arg1);

        // Vanilla's own overloads for two and three arguments: the game's mod picks them, not the params one.
        public static TaggedString Translate(this string key, NamedArgument arg1, NamedArgument arg2) => Translator.Translate(key).Formatted(arg1, arg2);

        public static TaggedString Translate(this string key, NamedArgument arg1, NamedArgument arg2, NamedArgument arg3) => Translator.Translate(key).Formatted(arg1, arg2, arg3);

        public static TaggedString Translate(this string key, params NamedArgument[] args) => Translator.Translate(key).Formatted(args);

        // No language data outside the game: the key is the text, the arguments follow it in brackets.
        internal static string Format(string key, params NamedArgument[] args) =>
            key.IndexOf('{') >= 0 ? string.Format(key, args.Select(a => a.arg).ToArray()) : key + "[" + string.Join(", ", args.Select(a => a.arg)) + "]";
    }
}
