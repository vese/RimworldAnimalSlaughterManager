using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace ASM;

/// <summary>
/// Builds the slaughter list that replaces the vanilla
/// <see cref="AutoSlaughterManager.AnimalsToSlaughter"/> result when any customization is active.
///
/// Order: (1) the protection rules' stock is reserved up front — reserved animals are never
/// slaughtered and count toward the limits; (2) each vanilla config is culled by its limits,
/// the candidates ordered by the bucket's priority rules, the tie-breaker signals
/// (<see cref="IPawnSlaughterSignals"/>) and the age preference; (3) external force-cull (see
/// <see cref="IExternalForceCullSource"/>); (4) the force-cull rules, regardless of limits.
/// Individual protection and the reservation both win over (3) and (4).
/// </summary>
public static class SlaughterListBuilder
{
    public static List<Pawn> Build(ASM_MapComp comp, AutoSlaughterManager mgr)
    {
        var slaughter = new List<Pawn>();
        var reserved = ReserveProtectRules(comp);

        foreach (var config in mgr.configs)
        {
            if (config == null || config.animal == null || !config.AnyLimit)
            {
                continue;
            }

            comp.settings.kindSettings.TryGetValue(config.animal, out var kindSettings);
            CullByLimits(comp, config, kindSettings, slaughter, reserved);
        }

        AddExternalForceCull(comp, slaughter, reserved);
        AddForceCullRules(comp, slaughter, reserved);
        return slaughter;
    }

    /// <summary>Animals of this kind that match a protection rule and are protected from slaughter.</summary>
    public static int CountKeptByRules(ASM_MapComp comp, ThingDef def)
    {
        // TODO: считает всех подходящих под правила (Matches), а не реально зарезервированных —
        // SelectKeepReserved ограничивает выбор keepCount. Брать фактический резерв: кэшировать
        // его на компе при пересборке списка или пересчитывать по виду.
        if (!comp.settings.kindSettings.TryGetValue(def, out var ks)
            || !ks.specialRules.protectRules.HasRules)
        {
            return 0;
        }

        var rules = ks.specialRules.protectRules.rules;
        int n = 0;

        foreach (var pa in comp.map.mapPawns.SpawnedColonyAnimals)
        {
            if (pa.def == def && rules.Any(r => r.Matches(pa)))
            {
                n++;
            }
        }

        return n;
    }

    /// <summary>Animals of this kind individually marked protected.</summary>
    public static int CountIndividuallyProtected(ASM_MapComp comp, ThingDef def)
    {
        int n = 0;
        foreach (var pa in comp.map.mapPawns.SpawnedColonyAnimals)
        {
            if (pa.def == def && comp.settings.individualProtection.IsProtected(pa))
            {
                n++;
            }
        }
        return n;
    }

    // The protection rules' stock is reserved up front: reserved animals are never slaughtered
    // (it overrides even force-cull) AND they count toward the limits, so a reserved animal is
    // part of the limit rather than kept on top of it. Each rule selects its own stock
    // (see IProtectRule).
    private static HashSet<Pawn> ReserveProtectRules(ASM_MapComp comp)
    {
        var reserved = new HashSet<Pawn>();

        foreach (var (def, kindSettings) in comp.settings.kindSettings)
        {
            var rules = kindSettings.specialRules.protectRules.rules;

            if (rules.Count == 0)
            {
                continue;
            }

            // The candidates come most worth keeping first, by the age preference of each
            // pawn's bucket (the kind's own or the global default), so a rule fills its stock
            // in that order.
            var kindPawns = comp.map.mapPawns.SpawnedColonyAnimals
                .Where(p => p.def == def)
                .OrderBy(p => KeepPriority(p, comp.settings, kindSettings))
                .ToList();

            foreach (var rule in rules)
            {
                reserved.AddRange(rule.SelectKeepReserved(kindPawns));
            }
        }

        return reserved;
    }

    // Lower comes first: the age read in the keeping direction of the pawn's bucket, the
    // opposite of the cull order (OldestFirst culls the oldest, so the youngest are kept).
    private static long KeepPriority(Pawn pawn, SlaughterSettings settings, KindSettings? kindSettings)
    {
        var preference = GetPreference(settings, kindSettings, pawn.gender == Gender.Male, pawn.ageTracker.CurLifeStage.reproductive);
        var keepYoungest = preference == SlaughterPreference.OldestFirst;
        var age = pawn.ageTracker.AgeBiologicalTicks;

        return keepYoungest ? age : -age;
    }

    // The bucket's age preference: the kind's own or, for a kind untouched in the mod's
    // settings, the global default.
    private static SlaughterPreference GetPreference(SlaughterSettings settings, KindSettings? kindSettings, bool male, bool adult) =>
        ((BasePreferenceSettings?)kindSettings?.preferenceSettings ?? settings.globalSettings.preferenceSettings).Get(male, adult);

    // The candidates of one vanilla config. Each sex × age bucket is ordered (its priority
    // rules, then the signals, then the age preference) and culled down to (limit − reserved);
    // the survivors are then culled down to the total limit, oldest first.
    private static void CullByLimits(ASM_MapComp comp, AutoSlaughterConfig config, KindSettings? kindSettings, List<Pawn> slaughter, HashSet<Pawn> reserved)
    {
        var sources = ServiceRegistry.GetServices<IPawnSlaughterSignals>();
        // Precompute each pawn's signals once, so the sorts don't re-scan hediffs per comparison.
        var signals = new Dictionary<Pawn, (int Good, int Bad, bool Sick)>();
        var pregnantMode = comp.settings.pregnantSlaughter.Resolve(config.animal, config.allowSlaughterPregnant);

        var males = new CullBucket(Gender.Male, true, config.maxMales);
        var malesYoung = new CullBucket(Gender.Male, false, config.maxMalesYoung);
        var females = new CullBucket(Gender.Female, true, config.maxFemales);
        var femalesYoung = new CullBucket(Gender.Female, false, config.maxFemalesYoung);
        var buckets = new[] { males, malesYoung, females, femalesYoung };
        var pregnantFemales = new List<Pawn>();
        var total = new List<Pawn>();

        // Reserved animals of this kind fill their bucket's limit but are never culled, so they
        // stay out of the buckets themselves.
        foreach (var pawn in reserved)
        {
            var bucket = GetBucket(pawn, buckets);

            if (pawn.def == config.animal && bucket != null)
            {
                bucket.Reserved++;
            }
        }

        foreach (var pawn in comp.map.mapPawns.SpawnedColonyAnimals)
        {
            if (pawn.def != config.animal || !EligibleForSlaughter(comp, pawn, reserved)
                || (!config.allowSlaughterBonded && pawn.relations.GetDirectRelationsCount(PawnRelationDefOf.Bond) > 0))
            {
                continue;
            }

            signals[pawn] = GetSignals(pawn, sources);

            // A genderless animal only counts toward the total limit.
            var bucket = GetBucket(pawn, buckets);

            // A pregnant adult female follows the kind's PregnantMode instead: Always — into
            // the pregnant list, appended to the females bucket after its sort (culled last);
            // Defer — into her bucket, counting toward the limit but spared if culled; Never —
            // no candidate at all.
            if (bucket == females && PregnancyUtility.IsPregnantOrCarryingEgg(pawn))
            {
                if (pregnantMode == PregnantMode.Always)
                {
                    pregnantFemales.Add(pawn);
                }
                else if (pregnantMode == PregnantMode.Defer)
                {
                    females.Pawns.Add(pawn);
                    total.Add(pawn);
                }

                continue;
            }

            bucket?.Pawns.Add(pawn);
            total.Add(pawn);
        }

        foreach (var bucket in buckets)
        {
            var rules = kindSettings?.prioritySettings.Get(bucket.Male, bucket.Adult);
            SortBucket(bucket.Pawns, GetPreference(comp.settings, kindSettings, bucket.Male, bucket.Adult), signals, rules);
        }

        if (pregnantMode == PregnantMode.Always)
        {
            // As in vanilla: behind the other females, the ones closest to birth first.
            pregnantFemales.SortByDescending(PregnancyUtility.PregnancyProgress);
            females.Pawns.AddRange(pregnantFemales);
            total.AddRange(pregnantFemales);
        }

        // The buckets in vanilla's order, then the survivors, oldest first regardless of the
        // preference.
        foreach (var bucket in new[] { females, femalesYoung, males, malesYoung })
        {
            CullToLimit(bucket.Pawns, bucket.Limit, bucket.Reserved, pregnantMode, slaughter, total);
        }

        SortBucket(total, SlaughterPreference.OldestFirst, signals, null);
        CullToLimit(total, config.maxTotal, buckets.Sum(b => b.Reserved), pregnantMode, slaughter, null);
    }

    // The animal's sex × age bucket; null for a genderless one.
    private static CullBucket? GetBucket(Pawn pawn, CullBucket[] buckets) =>
        buckets.FirstOrDefault(bucket => bucket.Matches(pawn));

    // A pawn the pipeline may slaughter: passes vanilla's readiness check, is not individually
    // protected and is not reserved by a protection rule.
    private static bool EligibleForSlaughter(ASM_MapComp comp, Pawn pawn, HashSet<Pawn> reserved) =>
        AutoSlaughterManager.CanAutoSlaughterNow(pawn)
        && !comp.settings.individualProtection.IsProtected(pawn)
        && !reserved.Contains(pawn);

    // The pawn's slaughter tie-breaker signals: the (good, bad) counts summed over the
    // registered sources, and whether it has a disease hediff (HediffDef.makesSickThought).
    private static (int Good, int Bad, bool Sick) GetSignals(Pawn pawn, IReadOnlyList<IPawnSlaughterSignals> sources)
    {
        var hediffSet = pawn.health?.hediffSet;

        if (hediffSet == null)
        {
            return default;
        }

        int good = 0, bad = 0;

        foreach (var source in sources)
        {
            var (sourceGood, sourceBad) = source.SignalsOf(pawn);
            good += sourceGood;
            bad += sourceBad;
        }

        return (good, bad, IsSick(hediffSet));
    }

    private static bool IsSick(HediffSet hediffSet) =>
        hediffSet.hediffs?.Any(h => h?.def != null && h.def.makesSickThought) == true;

    // Sort so index 0 is culled first: by the bucket's priority rules (top = keep, bottom =
    // cull), then by the signals, then by the age preference.
    private static void SortBucket(List<Pawn> pawns, SlaughterPreference preference, Dictionary<Pawn, (int Good, int Bad, bool Sick)> signals, List<BasePriorityRule>? rules)
    {
        var ranks = new Dictionary<Pawn, float>();

        if (rules != null && rules.Count > 0)
        {
            foreach (var pawn in pawns)
            {
                ranks[pawn] = GetRuleRank(pawn, rules);
            }
        }

        pawns.Sort((a, b) =>
        {
            // Rank = the index of the first rule the pawn matches; an unmatched pawn lands in
            // the middle band (count/2). The higher rank is culled first.
            int c = ranks.Count > 0 ? ranks[b].CompareTo(ranks[a]) : 0;

            if (c != 0)
            {
                return c;
            }

            c = CompareSignals(signals[a], signals[b]);

            return c != 0 ? c : CompareAge(a, b, preference);
        });
    }

    private static float GetRuleRank(Pawn pawn, List<BasePriorityRule> rules)
    {
        for (int i = 0; i < rules.Count; i++)
        {
            if (rules[i].Matches(pawn))
            {
                return i;
            }
        }

        return rules.Count / 2f;
    }

    // Fewer good signals first, then more bad ones, then the sick ones.
    private static int CompareSignals((int Good, int Bad, bool Sick) a, (int Good, int Bad, bool Sick) b)
    {
        int c = a.Good.CompareTo(b.Good);

        if (c != 0)
        {
            return c;
        }

        c = b.Bad.CompareTo(a.Bad);

        return c != 0 ? c : b.Sick.CompareTo(a.Sick);
    }

    // The age preference: oldest or youngest first.
    private static int CompareAge(Pawn a, Pawn b, SlaughterPreference preference)
    {
        long ageA = a.ageTracker.AgeBiologicalTicks, ageB = b.ageTracker.AgeBiologicalTicks;
        return preference == SlaughterPreference.YoungestFirst ? ageA.CompareTo(ageB) : ageB.CompareTo(ageA);
    }

    // Cull an ordered list down to (limit − reserved): reserved animals already fill part of
    // the limit, so fewer others are kept. The front goes first, and each culled animal is also
    // dropped from the total. In Defer mode a pregnant female that comes up is deferred (kept
    // alive, removed from the counts) rather than slaughtered, so she does not take a kept slot.
    private static void CullToLimit(List<Pawn> ordered, int limit, int reserved, PregnantMode pregnantMode, List<Pawn> slaughter, List<Pawn>? total)
    {
        if (limit == -1)
        {
            return;
        }

        int keep = Math.Max(0, limit - reserved);

        while (ordered.Count > keep)
        {
            var pawn = ordered.PopFront();
            total?.Remove(pawn);

            if (pregnantMode == PregnantMode.Defer && PregnancyUtility.IsPregnantOrCarryingEgg(pawn))
            {
                continue;
            }

            slaughter.Add(pawn);
        }
    }

    private static void AddExternalForceCull(ASM_MapComp comp, List<Pawn> slaughter, HashSet<Pawn> reserved)
    {
        var sources = ServiceRegistry.GetServices<IExternalForceCullSource>().Where(s => s.HasCullRules).ToList();

        if (sources.Count == 0)
        {
            return;
        }

        foreach (var pawn in comp.map.mapPawns.SpawnedColonyAnimals)
        {
            if (!slaughter.Contains(pawn) && EligibleForSlaughter(comp, pawn, reserved) && sources.Any(s => s.ShouldCull(pawn)))
            {
                slaughter.Add(pawn);
            }
        }
    }

    private static void AddForceCullRules(ASM_MapComp comp, List<Pawn> slaughter, HashSet<Pawn> reserved)
    {
        foreach (var (def, kindSettings) in comp.settings.kindSettings)
        {
            var rules = kindSettings.specialRules.forceCullRules.rules;

            if (rules.Count == 0)
            {
                continue;
            }

            foreach (var pawn in comp.map.mapPawns.SpawnedColonyAnimals)
            {
                if (pawn.def == def && !slaughter.Contains(pawn) && EligibleForSlaughter(comp, pawn, reserved) && rules.Any(r => r.Matches(pawn)))
                {
                    slaughter.Add(pawn);
                }
            }
        }
    }
}
