// A stat and a capacity a trait's modifier names: the trait table builds a column per stat and per capacity.
// Outside the game a column reads the defName and the label only — both are Def's.
using System.Globalization;
using RimWorld;

namespace RimWorld
{
    public class StatDef : Verse.Def
    {
    }

    // Vanilla's: a stat with its offset. Outside the game the offset text is counted from the value alone — the
    // game asks the stat's worker, which does not exist here.
    public class StatModifier
    {
        public StatDef stat = null!;
        public float value;

        public string ValueToStringAsOffset => (value >= 0f ? "+" : "") + value.ToString("0.##", CultureInfo.InvariantCulture);
    }
}

namespace Verse
{
    public class PawnCapacityDef : Def
    {
    }

    // Vanilla's: a capacity with its offset; setMax, postFactor and the rest are not read by the mod.
    public class PawnCapacityModifier
    {
        public PawnCapacityDef capacity = null!;
        public float offset;
    }

    // Vanilla's stage of a hediff (a trait of Animal Traits System is one): what it adds to stats and capacities.
    public class HediffStage
    {
        public List<PawnCapacityModifier> capMods = new();
        public List<StatModifier>? statOffsets;
        public List<StatModifier>? statFactors;
    }

    // Vanilla's styles and senses. The members stand in vanilla's order: the mod's compiled code names them by value,
    // not by name — another order here would read as another style.
    public enum ToStringStyle : byte
    {
        Integer,
        FloatOne,
        FloatTwo,
        FloatThree,
        FloatMaxOne,
        FloatMaxTwo,
        FloatMaxThree,
        FloatTwoOrThree,
        PercentZero,
        PercentOne,
        PercentTwo,
        Temperature,
        TemperatureOffset,
        WorkAmount,
        Money
    }
}
