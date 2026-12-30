using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ASM;

/// <summary>
/// The weights of the measurements of the slaughter signal — the mod's settings (Specs/slaughter-list.md, «Веса
/// измерений в настройках мода»): the weight of a measurement in percent, the signal as the weighted mean of the
/// measurements, the measurement of a source, the measurements that are measured and the snap of a slider to the
/// step of the weights. A measurement is a <see cref="SlaughterMeasurement"/> — the core's own diseases or one an
/// integration brings with its source; nothing here tells one from another. The game's slider does not round: the
/// settings window snaps its value itself.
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

    /// <summary>The weight of the measurement in percent, from the mod's settings, cut to the range of the measurement;
    /// without a kept weight, without the settings of the mod — the default of the measurement; a source without a
    /// measurement (<see langword="null"/>) — the default.</summary>
    public static int GetWeight(SlaughterMeasurement? measurement)
    {
        if (measurement == null || ASMMod.Settings?.GetSignalWeight(measurement) is not int weight)
        {
            return measurement?.Default ?? Default;
        }

        return Math.Max(measurement.Min, Math.Min(measurement.Max, weight));
    }

    /// <summary>The signal as the weighted mean of the measurements, each from −1 to 1: the sum of the weight times the
    /// value over the sum of the weights. A measurement without data (0) stays in it under its weight; the sum of the
    /// weights 0 — the signal 0 for every animal, whatever its measurements.</summary>
    public static float GetSignal(IReadOnlyList<(SlaughterMeasurement? Measurement, float Value)> parts)
    {
        float sum = 0f;
        int weights = 0;

        foreach (var (measurement, value) in parts)
        {
            int weight = GetWeight(measurement);
            sum += weight * value;
            weights += weight;
        }

        return weights == 0 ? 0f : sum / weights;
    }

    /// <summary>The measurement a source names; a source without one and a source that fails on the read — <see langword="null"/>,
    /// so that a foreign source breaks neither the settings window nor the log.</summary>
    public static SlaughterMeasurement? GetMeasurement(IPawnSlaughterSignals source)
    {
        try
        {
            var measurement = source.Measurement;

            // A measurement without an identifier — a broken integration brought it — is no measurement.
            return string.IsNullOrEmpty(measurement?.Id) ? null : measurement;
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>The measurements that are measured now, in the order of the settings window: those the registered
    /// sources bring — each once by its identifier — and the diseases always, by the core; by the place the measurements
    /// name, the diseases last. The settings window shows the slider of a measurement only then.</summary>
    public static IReadOnlyList<SlaughterMeasurement> GetMeasured()
    {
        var measured = new List<SlaughterMeasurement>();

        foreach (var source in ServiceRegistry.GetServices<IPawnSlaughterSignals>())
        {
            var measurement = GetMeasurement(source);

            if (measurement != null && !measured.Any(named => named.Id == measurement.Id))
            {
                measured.Add(measurement);
            }
        }

        measured.Add(SlaughterMeasurement.Diseases);

        return measured.OrderBy(measurement => measurement.Order).ToList();
    }

    /// <summary>Whether the measurement is measured now: the diseases always, by the core; another one — while a registered
    /// source names it.</summary>
    public static bool IsMeasured(SlaughterMeasurement measurement) => GetMeasured().Any(named => named.Id == measurement.Id);

    /// <summary>The slider's value, in percent, snapped to the step of the weights and cut to the range of the measurement.</summary>
    public static int Snap(float percent, SlaughterMeasurement measurement)
    {
        int snapped = (int)Math.Round(percent / Step, MidpointRounding.AwayFromZero) * Step;

        return Math.Max(measurement.Min, Math.Min(measurement.Max, snapped));
    }

    /// <summary>The weight as the log line names it behind the measurement: nothing at the default, otherwise « ×N»
    /// with N = the weight over 100 without the trailing zeros (« ×0.05», « ×1.5», « ×3»).</summary>
    public static string DescribeWeight(int weight)
    {
        return weight == Default ? "" : " ×" + (weight / 100f).ToString("0.###", CultureInfo.InvariantCulture);
    }
}
