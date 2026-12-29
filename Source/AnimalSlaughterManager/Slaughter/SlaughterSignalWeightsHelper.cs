using System;
using System.Collections.Generic;
using System.Globalization;

namespace ASM;

/// <summary>
/// The weights of the measurements of the slaughter signal — the mod's settings (Specs/slaughter-list.md, «Веса
/// измерений в настройках мода»): the weight of a dimension in percent, the signal as the weighted mean of the
/// measurements, the dimension of a source, whether a dimension is measured at all and the snap of a slider to the
/// step of the weights. The game's slider does not round: the settings window snaps its value itself.
/// </summary>
public static class SlaughterSignalWeightsHelper
{
    /// <summary>The default weight of every measurement, in percent: all equal — the plain mean.</summary>
    public const int Default = 100;

    /// <summary>The least weight, in percent: the measurement does not count.</summary>
    public const int Min = 0;

    /// <summary>The greatest weight, in percent.</summary>
    public const int Max = 1000;

    /// <summary>The step of the sliders, in percent.</summary>
    public const int Step = 5;

    /// <summary>The weight of the dimension in percent, from the mod's settings, cut to the range; without the settings
    /// of the mod — the default, as a third-party source's dimension does.</summary>
    public static int GetWeight(SlaughterSignalDimension dimension)
    {
        int? weight = dimension switch
        {
            SlaughterSignalDimension.Traits => ASMMod.Settings?.signalWeightTraits,
            SlaughterSignalDimension.GeneticTraits => ASMMod.Settings?.signalWeightGeneticTraits,
            SlaughterSignalDimension.Diseases => ASMMod.Settings?.signalWeightDiseases,
            _ => Default,
        };

        return weight.HasValue ? Math.Max(Min, Math.Min(Max, weight.Value)) : Default;
    }

    /// <summary>The signal as the weighted mean of the measurements, each from −1 to 1: the sum of the weight times the
    /// value over the sum of the weights. A measurement without data (0) stays in it under its weight; the sum of the
    /// weights 0 — the signal 0 for every animal, whatever its measurements.</summary>
    public static float GetSignal(IReadOnlyList<(SlaughterSignalDimension Dimension, float Value)> parts)
    {
        float sum = 0f;
        int weights = 0;

        foreach (var (dimension, value) in parts)
        {
            int weight = GetWeight(dimension);
            sum += weight * value;
            weights += weight;
        }

        return weights == 0 ? 0f : sum / weights;
    }

    /// <summary>The dimension a source measures: the one it names; a source that fails on the read — <see cref="SlaughterSignalDimension.Other"/>,
    /// so that a foreign source breaks neither the settings window nor the log.</summary>
    public static SlaughterSignalDimension GetDimension(IPawnSlaughterSignals source)
    {
        try
        {
            return source.Dimension;
        }
        catch (Exception)
        {
            return SlaughterSignalDimension.Other;
        }
    }

    /// <summary>Whether the dimension is measured now: the diseases always, by the core; another one — while a registered
    /// source names it. The settings window shows the slider of a dimension only then.</summary>
    public static bool IsMeasured(SlaughterSignalDimension dimension)
    {
        if (dimension == SlaughterSignalDimension.Diseases)
        {
            return true;
        }

        foreach (var source in ServiceRegistry.GetServices<IPawnSlaughterSignals>())
        {
            if (GetDimension(source) == dimension)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The slider's value, in percent, snapped to the step of the weights and cut to their range.</summary>
    public static int Snap(float percent)
    {
        int snapped = (int)Math.Round(percent / Step, MidpointRounding.AwayFromZero) * Step;

        return Math.Max(Min, Math.Min(Max, snapped));
    }

    /// <summary>The weight as the log line names it behind the measurement: nothing at the default, otherwise « ×N»
    /// with N = the weight over 100 without the trailing zeros (« ×0.05», « ×1.5», « ×3»).</summary>
    public static string DescribeWeight(int weight)
    {
        return weight == Default ? "" : " ×" + (weight / 100f).ToString("0.###", CultureInfo.InvariantCulture);
    }
}
