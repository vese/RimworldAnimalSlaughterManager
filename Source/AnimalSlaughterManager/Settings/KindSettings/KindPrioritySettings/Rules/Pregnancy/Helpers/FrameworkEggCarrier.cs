using System;
using System.Reflection;
using Verse;

namespace ASM;

/// <summary>
/// The egg carrier of Vanilla Expanded Framework: VEF.AnimalBehaviours.CompExplodingEggLayer, a ThingComp that
/// is no CompEggLayer. The mod knows it by the full type name alone — no reference to the framework's
/// assembly — and reads its private members by name.
/// </summary>
internal sealed class FrameworkEggCarrier : IEggCarrier
{
    // The framework's component by its full name, exact: no subclasses — a foreign mod's component is found
    // among the pawn's components by this name alone.
    private const string ComponentType = "VEF.AnimalBehaviours.CompExplodingEggLayer";

    // The members are looked up once for the met type and cached; the fields are not readonly, so a harness
    // can clear them to play a component whose members do not read.
    private static FieldInfo? fertilizationCountField;
    private static FieldInfo? eggProgressField;
    private static Type? carrierType;

    // The lines are literals, like the game carrier's: a member that does not read answers "none" and 0.
    private const string ProgressLine = "The progress of a forming egg reads as 0 — VEF.AnimalBehaviours.CompExplodingEggLayer.eggProgress is not found; pregnant egg-layers keep no \"closest to birth first\" order.";
    private const string FertilizationLine = "The fertilization of a forming egg reads as none — VEF.AnimalBehaviours.CompExplodingEggLayer.fertilizationCount is not found; the animal is culled as not pregnant.";

    private readonly Pawn? pawn;
    private readonly ThingComp component;

    private FrameworkEggCarrier(Pawn? pawn, ThingComp component)
    {
        this.pawn = pawn;
        this.component = component;
    }

    // The pawn's components walked for the framework's type: a silent miss when the mod or the framework is
    // not there — no assembly is scanned, no error is written.
    public static FrameworkEggCarrier? GetCarrier(Pawn? p)
    {
        foreach (var comp in p?.AllComps ?? [])
        {
            if (comp.GetType().FullName != ComponentType)
            {
                continue;
            }

            CacheMembers(comp.GetType());
            return new FrameworkEggCarrier(p, comp);
        }

        return null;
    }

    public bool HasFertilizedEgg
    {
        get
        {
            var countField = fertilizationCountField;

            if (countField == null)
            {
                PregnancyAndEggUtility.ReportEggRead(pawn, FertilizationLine);
                return false;
            }

            try
            {
                return (int)countField.GetValue(component)! > 0;
            }
            catch (Exception ex)
            {
                PregnancyAndEggUtility.ReportEggRead(pawn, $"The fertilization of a forming egg reads as none — it could not be read: {ex}; the animal is culled as not pregnant.");
                return false;
            }
        }
    }

    public float GetProgress()
    {
        var field = eggProgressField;

        if (field == null)
        {
            PregnancyAndEggUtility.ReportEggRead(pawn, ProgressLine);
            return 0f;
        }

        try
        {
            return (float)field.GetValue(component)!;
        }
            catch (Exception ex)
            {
                PregnancyAndEggUtility.ReportEggRead(pawn, $"The progress of a forming egg reads as 0 — it could not be read: {ex}; pregnant egg-layers keep no \"closest to birth first\" order.");
                return 0f;
            }
    }

    // The private members by name, once for the met type: another version of the framework may miss one —
    // then the carrier answers "none" and 0, and the report tells it once.
    private static void CacheMembers(Type type)
    {
        if (carrierType == type)
        {
            return;
        }

        carrierType = type;
        fertilizationCountField = type.GetField("fertilizationCount", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        eggProgressField = type.GetField("eggProgress", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
    }
}
