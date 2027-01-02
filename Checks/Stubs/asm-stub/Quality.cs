// The game's quality grades, as far as the slaughter rules read them: the hybrid quality of Vanilla Genetics Expanded is
// one of these, compared in the order of the enumeration and shown by its label.
namespace RimWorld
{
    public enum QualityCategory : byte
    {
        Awful,
        Poor,
        Normal,
        Good,
        Excellent,
        Masterwork,
        Legendary,
    }

    public static class QualityUtility
    {
        // The game's label of the grade (its translation of the enum value): the stand-in gives the value's name, so
        // that a harness can compare labels.
        public static string GetLabel(this QualityCategory category) => category.ToString();
    }
}
