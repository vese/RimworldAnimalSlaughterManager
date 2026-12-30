using RimWorld;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Verse;

namespace ASM;

/// <summary>
/// Builds the slaughter list that replaces the vanilla <see cref="AutoSlaughterManager.AnimalsToSlaughter"/> result
/// whenever any of the mod's settings is active or a kind without sexes has a limit of its own
/// (<see cref="ReplacesGameList"/>).
///
/// Order: (1) the protection rules' stock is picked up front — protected animals are never slaughtered and count toward
/// the limits; (2) each vanilla config with limits is culled by its limits, the candidates ordered by the bucket's
/// priority rules, the tie-breaker signals (<see cref="IPawnSlaughterSignals"/>) and the age preference; (3) external
/// force-cull (see <see cref="IExternalForceCullSource"/>); (4) the force-cull rules, regardless of limits. Individual
/// protection and the protection rules both win over (3) and (4).
/// </summary>
public static class SlaughterListBuilder
{
    /// <summary>Animals of this kind the protection rules keep: each rule takes up to its own
    /// count among the animals matching it, most worth keeping first — the same choice the
    /// slaughter list is built with.</summary>
    public static int CountProtectedByRules(List<Pawn> pawns, SlaughterSettings settings, ThingDef def)
    {
        if (!settings.kindSettings.TryGetValue(def, out var kindSettings))
        {
            return 0;
        }

        return GetProtectedPawns(pawns, settings, def, kindSettings).Count;
    }

    /// <summary>Animals of this kind individually marked protected — the protection is the game's, not the map settings'.</summary>
    public static int CountIndividuallyProtected(List<Pawn> pawns, ThingDef def)
    {
        int n = 0;
        // The store is taken once: it is asked for every row of the manager's table, on every frame.
        var protection = IndividualProtectionHelper.Protection;

        foreach (var pa in pawns)
        {
            if (pa.def == def && (protection?.IsProtected(pa) ?? false))
            {
                n++;
            }
        }

        return n;
    }

    /// <summary>Whether the mod's list stands in for the game's on a map: any setting of the mod's is set, an animal
    /// of the map is individually protected (the protection is the game's, not a map's — IndividualProtectionHelper), or
    /// a kind without sexes has a limit of its own. Such a limit is no setting of the mod's, but only the mod's list
    /// can work it — the game's takes the kind's animals under the total limit alone, for they are of no sex the
    /// game asks for.</summary>
    public static bool ReplacesGameList(SlaughterSettings settings, AutoSlaughterManager mgr) =>
        settings.AnyCustomization || IndividualProtectionHelper.HasProtectedOnMap(mgr.map) || mgr.configs.Any(HasSexlessLimits);

    /// <summary>Whether a config of the game's is of a kind without sexes that has a limit of its own — the
    /// adults' or the young one; the two are kept in the fields of the females' limits. The total limit and the
    /// males' fields are the game's own to work, so they do not count.</summary>
    public static bool HasSexlessLimits(AutoSlaughterConfig config) =>
        config?.animal != null && KindSexHelper.IsSexless(config.animal) && (config.maxFemales != -1 || config.maxFemalesYoung != -1);

    public static List<Pawn> Build(
        List<Pawn> pawns,
        SlaughterSettings settings,
        AutoSlaughterManager mgr,
        SlaughterSelectionLog log)
    {
        var slaughterList = new List<Pawn>();
        var protectedPawns = GetProtectedPawns(pawns, settings);

        foreach (var config in mgr.configs)
        {
            if (config == null || config.animal == null || !HasLimits(config))
            {
                continue;
            }

            settings.kindSettings.TryGetValue(config.animal, out var kindSettings);
            FillSlaughterListByLimits(pawns, config, settings, kindSettings, slaughterList, protectedPawns, log);
        }

        int added = slaughterList.Count;
        FillSlaughterListByExternalForceCull(pawns, settings, slaughterList, protectedPawns);
        log.AddLine("external force cull: " + GetNames(slaughterList, added));

        added = slaughterList.Count;
        FillSlaughterListByForceCullRules(pawns, settings, slaughterList, protectedPawns);
        log.AddLine("force-cull rules: " + GetNames(slaughterList, added));

        // An empty list has no breakdown to show.
        if (slaughterList.Count > 0)
        {
            log.Write($"{slaughterList.Count} of {pawns.Count} animals; protected: {protectedPawns.Count} by rules, " +
                $"{pawns.Count(pawn => IndividualProtectionHelper.IsProtected(pawn))} individually");
        }

        return slaughterList;
    }

    // Protected animals are never slaughtered (it overrides even force-cull) AND they count toward the limits — part of
    // the limit rather than kept on top of it. Each rule selects its own stock (see IProtectRule).
    private static HashSet<Pawn> GetProtectedPawns(List<Pawn> pawns, SlaughterSettings settings)
    {
        var result = new HashSet<Pawn>();

        foreach (var (def, kindSettings) in settings.kindSettings)
        {
            if (kindSettings.specialRules.protectRules.rules.Count == 0)
            {
                continue;
            }

            result.UnionWith(GetProtectedPawns(pawns, settings, def, kindSettings));
        }

        return result;
    }

    // The animals of one kind its protection rules keep: the candidates come most worth keeping first, by the age
    // preference of each pawn's bucket, so a rule fills its stock in that order.
    private static HashSet<Pawn> GetProtectedPawns(List<Pawn> pawns, SlaughterSettings settings, ThingDef def, KindSettings kindSettings)
    {
        var result = new HashSet<Pawn>();
        var rules = kindSettings.specialRules.protectRules.rules;

        if (rules.Count == 0)
        {
            return result;
        }

        var kindPawns = pawns
            .Where(p => p.def == def)
            .OrderBy(p => GetKeepPriority(p, settings, kindSettings))
            .ToList();

        foreach (var rule in rules)
        {
            result.AddRange(rule.SelectProtected(kindPawns));
        }

        return result;
    }

    // Lower comes first: the age read in the keeping direction of the pawn's bucket, the
    // opposite of the cull order (OldestFirst culls the oldest, so the youngest are kept).
    private static long GetKeepPriority(Pawn pawn, SlaughterSettings settings, KindSettings? kindSettings)
    {
        // The pawn's own bucket; an animal of a sex the kind's buckets don't have goes by its sex, as every animal did
        // before the kinds without sexes got buckets of their own.
        var bucket = RuleBuckets.GetBucket(pawn.def, pawn) ?? RuleBuckets.GetBucket(pawn.gender == Gender.Male, pawn.ageTracker.CurLifeStage.reproductive);
        var preference = GetPreference(settings, kindSettings, bucket);
        var keepYoungest = preference == SlaughterPreference.OldestFirst;
        var age = pawn.ageTracker.AgeBiologicalTicks;

        return keepYoungest ? age : -age;
    }

    // The bucket's age preference: the kind's own or, for a kind untouched in the mod's
    // settings, the global default.
    private static SlaughterPreference GetPreference(SlaughterSettings settings, KindSettings? kindSettings, RuleBucket bucket) =>
        ((BasePreferenceSettings?)kindSettings?.preferenceSettings ?? settings.globalSettings.preferenceSettings).Get(bucket);

    // Whether any vanilla limit is set for the kind: with all five unset the limit stage
    // cannot cull anything, whatever the pregnant and bonded flags say.
    private static bool HasLimits(AutoSlaughterConfig config) =>
        config.maxTotal != -1 || config.maxMales != -1 || config.maxFemales != -1 || config.maxMalesYoung != -1 || config.maxFemalesYoung != -1;

    // The candidates of one vanilla config: each sex × age bucket is ordered and culled down to
    // (limit − protectedCount); the remaining animals are then culled down to the total limit.
    private static void FillSlaughterListByLimits(
        List<Pawn> pawns,
        AutoSlaughterConfig config,
        SlaughterSettings settings,
        KindSettings? kindSettings,
        List<Pawn> slaughterList,
        HashSet<Pawn> protectedPawns,
        SlaughterSelectionLog log)
    {
        var sources = ServiceRegistry.GetServices<IPawnSlaughterSignals>();
        // Precompute each pawn's rule matches and signals once, so the sorts don't re-walk the rules or
        // re-scan hediffs per comparison.
        var signals = new Dictionary<Pawn, (float Signal, string Parts, bool Sick)>();
        // The bucket's rules the pawn matches, in the list's order, and the bucket's rule count: the rank is the
        // first of them over the count (GetRuleRank), the next ones order the animals of one rank behind it
        // (CompareNextMatches); no matches and the count zero when the bucket has no rules.
        var ranks = new Dictionary<Pawn, (int[] Rules, int RuleCount)>();
        // The signals take their place in the order while the mod's setting keeps them on.
        bool useSignals = IsSignalOrderOn();
        // The kind's general priority list while the player has set its order: the animals of the total limit are
        // ranked by the places of the rules they matched in it (GetGeneralRanks) instead of by their buckets' lists.
        IReadOnlyList<GeneralPriorityEntry>? generalOrder = null;
        Dictionary<BasePriorityRule, int>? generalPlaces = null;

        if (kindSettings?.prioritySettings is { HasGeneralOrder: true } generalSettings)
        {
            generalOrder = generalSettings.general.GetDisplayOrder(generalSettings, config.animal);
            generalPlaces = generalSettings.general.GetPlaces(generalSettings);
        }

        var generalRanks = new Dictionary<Pawn, (int[] Rules, int RuleCount)>();
        var pregnantSlaughterMode = settings.pregnantSlaughter.Resolve(config.animal, config.allowSlaughterPregnant);

        // A kind without sexes has its animals in the two not-male buckets, of Gender.None: they take the females'
        // limits and are buckets of the kind's own, with its rule lists and age preferences (CullBucket.Rules). The
        // kind's male buckets stay empty, as a sexed kind's do without such animals: an animal the kind has a sex for
        // after all is in no bucket (GetBucket).
        var sexless = KindSexHelper.IsSexless(config.animal);
        var males = new CullBucket(Gender.Male, true, config.maxMales);
        var malesYoung = new CullBucket(Gender.Male, false, config.maxMalesYoung);
        var females = new CullBucket(sexless ? Gender.None : Gender.Female, true, config.maxFemales);
        var femalesYoung = new CullBucket(sexless ? Gender.None : Gender.Female, false, config.maxFemalesYoung);
        // In vanilla's cull order; the sort and the bucket lookup do not depend on it.
        var buckets = new[] { females, femalesYoung, males, malesYoung };
        var pregnantFemales = new List<Pawn>();
        // The animals still within their bucket's limit; the total limit then applies to them.
        var remaining = new HashSet<Pawn>();
        // The pregnant females a limit came up at and dropped instead of slaughtering (Defer mode).
        var deferred = new List<Pawn>();
        int added;

        string limits = sexless
            ? $"sexless {GetLimit(females.Limit)} / young {GetLimit(femalesYoung.Limit)}"
            : $"females {GetLimit(females.Limit)} / young {GetLimit(femalesYoung.Limit)}, males {GetLimit(males.Limit)} / young {GetLimit(malesYoung.Limit)}";
        log.AddLine($"{config.animal.label}: total limit {GetLimit(config.maxTotal)}, {limits}; pregnant: {pregnantSlaughterMode}; " +
            $"bonded: {(config.allowSlaughterBonded ? "candidates" : "spared")}");

        // The general priority list the total limit goes by, when its order is set: its rows with their buckets, top first.
        if (log.Enabled && generalOrder != null && generalPlaces != null)
        {
            log.AddLine($"general priority list: {generalPlaces.Count} rules — {string.Join(", ", generalOrder.Select(e => $"{e.rule.Label} ({GetRuleBucketName(e.bucket)})"))}", 1);
        }

        // Protected animals of this kind fill their bucket's limit but are never culled, so they
        // stay out of the buckets themselves.
        foreach (var pawn in protectedPawns)
        {
            if (pawn.def != config.animal)
            {
                continue;
            }

            var bucket = GetBucket(pawn, buckets, sexless);

            if (bucket != null)
            {
                bucket.ProtectedCount++;
            }
        }

        foreach (var pawn in pawns)
        {
            if (pawn.def != config.animal || !CanAutoSlaughterNow(pawn, protectedPawns) ||
                !config.allowSlaughterBonded && pawn.relations.GetDirectRelationsCount(PawnRelationDefOf.Bond) > 0)
            {
                continue;
            }

            // An animal of a sex the kind's buckets don't have — one of a kind without sexes that has a sex after
            // all — only counts toward the total limit.
            var bucket = GetBucket(pawn, buckets, sexless);

            // The rules of the animal's own bucket rank it; an animal without a bucket has none.
            var rules = bucket == null ? null : kindSettings?.prioritySettings.Get(bucket.Rules);

            signals[pawn] = GetSignals(pawn, sources, log.Enabled);
            ranks[pawn] = GetRuleMatches(pawn, rules);

            if (generalPlaces != null)
            {
                generalRanks[pawn] = GetGeneralRanks(ranks[pawn], rules, generalPlaces);
            }

            // A pregnant animal of the females bucket follows the kind's PregnantSlaughterMode instead: Always — into
            // the pregnant list, appended to the bucket after its sort (culled last);
            // Defer — into her bucket, counting toward the limit but spared if culled; Never —
            // no candidate at all. A pregnancy another mod gave an animal of a kind that cannot have one is
            // honored the same way.
            if (bucket == females && PregnancyAndEggUtility.IsPregnantOrCarryingEgg(pawn))
            {
                if (pregnantSlaughterMode == PregnantSlaughterMode.Always)
                {
                    pregnantFemales.Add(pawn);
                }
                else if (pregnantSlaughterMode == PregnantSlaughterMode.Defer)
                {
                    females.Pawns.Add(pawn);
                    remaining.Add(pawn);
                }

                continue;
            }

            bucket?.Pawns.Add(pawn);
            remaining.Add(pawn);
        }

        // Every bucket gets its order, front = culled first: a bucket with a limit is culled by it, and the log
        // shows the others' too.
        foreach (var bucket in buckets)
        {
            SortBucket(bucket.Pawns, ranks, signals, GetPreference(settings, kindSettings, bucket.Rules), useSignals);
        }

        if (pregnantSlaughterMode == PregnantSlaughterMode.Always)
        {
            // As in vanilla: behind the other females, the ones closest to birth first.
            pregnantFemales.SortByDescending(PregnancyAndEggUtility.GetPregnancyProgress);
            females.Pawns.AddRange(pregnantFemales);
            remaining.UnionWith(pregnantFemales);
        }

        foreach (var bucket in buckets)
        {
            added = slaughterList.Count;
            deferred.Clear();

            if (bucket.Limit != -1)
            {
                FillSlaughterListToLimit(bucket.Pawns, bucket.Limit, bucket.ProtectedCount, pregnantSlaughterMode, slaughterList, remaining, deferred);
            }

            // A bucket without candidates has nothing to tell.
            int candidates = bucket.Pawns.Count;

            if (candidates == 0)
            {
                continue;
            }

            string limit = bucket.Limit == -1 ? "no limit" : $"limit {bucket.Limit} ({bucket.ProtectedCount} protected)";
            log.AddLine($"{GetBucketName(bucket)}: {limit} — {candidates} {(candidates == 1 ? "candidate" : "candidates")}, " +
                $"culled {slaughterList.Count - added}: {GetNames(slaughterList, added)}; pregnant deferred: {GetNames(deferred, 0)}", 2);

            // Out of the list are the animals the step culled and the pregnant ones it dropped instead. In Always
            // mode the pregnant females close their bucket, ordered by their pregnancy.
            LogAnimals(bucket.Pawns, (slaughterList.Count - added) + deferred.Count, deferred, null, false, pregnantFemales, ranks, signals, log);
        }

        // Only when the total limit will cull any of them: each by its rank among its own bucket's rules, then by
        // the next rules it matches there, then the signals, then oldest first regardless of the preference.
        if (config.maxTotal != -1)
        {
            var total = remaining.ToList();
            // By the general priority list while its order is set, by the buckets' lists as before otherwise.
            var orderRanks = generalPlaces != null ? generalRanks : ranks;
            SortBucket(total, orderRanks, signals, SlaughterPreference.OldestFirst, useSignals);
            // Every animal the protection rules keep counts, in a bucket or out of one.
            int protectedTotal = protectedPawns.Count(pawn => pawn.def == config.animal);
            added = slaughterList.Count;
            deferred.Clear();
            FillSlaughterListToLimit(total, config.maxTotal, protectedTotal, pregnantSlaughterMode, slaughterList, remaining, deferred);
            log.AddLine($"total: limit {config.maxTotal} ({protectedTotal} protected) — {total.Count} left after the buckets, " +
                $"culled {slaughterList.Count - added}: {GetNames(slaughterList, added)}; pregnant deferred: {GetNames(deferred, 0)}", 2);

            // The list mixes the buckets, so each animal names its own; it orders the pregnant females like the rest.
            LogAnimals(total, (slaughterList.Count - added) + deferred.Count, deferred, buckets, sexless, [], orderRanks, signals, log);
        }
    }

    // The animal's sex × age bucket; null for an animal of a sex the kind's buckets don't have — for a kind without
    // sexes every animal that has one, whoever gave it.
    private static CullBucket? GetBucket(Pawn pawn, CullBucket[] buckets, bool sexless) =>
        !sexless || pawn.gender == Gender.None ? buckets.FirstOrDefault(bucket => bucket.Matches(pawn)) : null;

    // A pawn the pipeline may slaughter: passes vanilla's readiness check, is not individually
    // protected and was not picked by a protection rule.
    private static bool CanAutoSlaughterNow(Pawn pawn, HashSet<Pawn> protectedPawns) =>
        AutoSlaughterManager.CanAutoSlaughterNow(pawn)
        && !IndividualProtectionHelper.IsProtected(pawn)
        && !protectedPawns.Contains(pawn);

    // The pawn's slaughter tie-breaker signal: the mean of the values of the registered sources (each from -1 to 1; a
    // source without data or one that fails — 0; no sources — 0), and whether it is sick (the vanilla criterion,
    // HediffSet.AnyHediffMakesSickThought). The smaller signal is culled first. With <paramref name="describe"/> the
    // signal names every source's part of it, for the log of the cull choice; without it the animal carries no text.
    private static (float Signal, string Parts, bool Sick) GetSignals(
        Pawn pawn,
        IReadOnlyList<IPawnSlaughterSignals> sources,
        bool describe)
    {
        float sum = 0f;
        var parts = describe ? new List<string>() : null;

        foreach (var source in sources)
        {
            var (value, name) = GetSourcePart(source, pawn);
            sum += value;
            parts?.Add($"{name} {value.ToString("0.00", CultureInfo.InvariantCulture)}");
        }

        float signal = sources.Count == 0 ? 0f : sum / sources.Count;

        return (signal, parts == null ? "" : string.Join(", ", parts), pawn.health?.hediffSet?.AnyHediffMakesSickThought == true);
    }

    // Whether the signals order the animals behind the rules: the mod's setting, on where there are no settings
    // of the mod — as ImpossibleItemsHelper.IsSettingOn reads its own.
    private static bool IsSignalOrderOn() => ASMMod.Settings?.useSlaughterSignals ?? true;

    // The source's part of the animal's signal: its value as the core counts it and the name the log line calls it by. A
    // source that fails on the call — throws, or is built against the former contract — is no data: 0 under the name of
    // its type, still one measurement of the mean, and the game's log gets a line per such type: a broken source does
    // not break the slaughter list.
    private static (float Value, string Name) GetSourcePart(IPawnSlaughterSignals source, Pawn pawn)
    {
        try
        {
            return (GetSourceValue(source.GetSignals(pawn)), source.Name);
        }
        catch (Exception exception)
        {
            var type = source.GetType();
            string key = type.FullName ?? type.Name;
            LogHelper.ErrorOnce(pawn.Map, $"The slaughter signal source {type.Name} failed on {pawn}: {exception}", key.GetHashCode());
            return (0f, type.Name);
        }
    }

    // The source's value as the core counts it: cut to the range of the signal; a value that is not a finite number
    // (NaN, infinity — a damaged record of a foreign save) is no data, 0. The addition turns a negative zero into the
    // plain one, so that the log line does not show «-0.00».
    private static float GetSourceValue(float value) =>
        float.IsNaN(value) || float.IsInfinity(value) ? 0f : Math.Max(-1f, Math.Min(1f, value)) + 0f;

    // Sort so index 0 is culled first: by the priority rank (top = keep, bottom = cull), then by the other rules
    // the animal matches, then by the signals while they are in use, then by the age preference.
    private static void SortBucket(
        List<Pawn> pawns,
        Dictionary<Pawn, (int[] Rules, int RuleCount)> ranks,
        Dictionary<Pawn, (float Signal, string Parts, bool Sick)> signals,
        SlaughterPreference preference,
        bool useSignals)
    {
        pawns.Sort((a, b) =>
        {
            // The lower the animal's priority, the higher the rank; the higher rank is culled
            // first. An animal matching no rule ranks below every rule.
            int c = GetRuleRank(ranks[b]).CompareTo(GetRuleRank(ranks[a]));

            if (c != 0)
            {
                return c;
            }

            c = CompareNextMatches(ranks[a], ranks[b]);

            if (c != 0)
            {
                return c;
            }

            if (useSignals)
            {
                c = CompareSignals(signals[a], signals[b]);

                if (c != 0)
                {
                    return c;
                }
            }

            return CompareAge(a, b, preference);
        });
    }

    // The animal's priority as a cull rank: 0 is the top rule, 1 an animal matching no rule (or a bucket without
    // rules) — the least prioritized. Relative to the list's length, so animals from buckets with rule lists of
    // different lengths are comparable.
    private static float GetRuleRank((int[] Rules, int RuleCount) rank) =>
        rank.Rules.Length == 0 ? 1f : (float)rank.Rules[0] / rank.RuleCount;

    // The bucket's rules the animal matches, in the list's order, and how many rules the bucket has: no matches
    // when none matches or the bucket has none.
    private static (int[] Rules, int RuleCount) GetRuleMatches(Pawn pawn, List<BasePriorityRule>? rules)
    {
        if (rules == null)
        {
            return ([], 0);
        }

        var matches = new List<int>();

        for (int i = 0; i < rules.Count; i++)
        {
            if (rules[i].Matches(pawn))
            {
                matches.Add(i);
            }
        }

        return (matches.ToArray(), rules.Count);
    }

    // The animal's rule matches by the kind's general priority list: the places in the list of the rules it matched
    // — the same ones, the first match first — and the list's length as the count; a rule without a row stands behind the last one.
    private static (int[] Rules, int RuleCount) GetGeneralRanks((int[] Rules, int RuleCount) rank, List<BasePriorityRule>? rules, Dictionary<BasePriorityRule, int> places)
    {
        var general = new int[rank.Rules.Length];

        for (int k = 0; k < rank.Rules.Length; k++)
        {
            general[k] = rules != null && places.TryGetValue(rules[rank.Rules[k]], out var place) ? place : places.Count;
        }

        return (general, places.Count);
    }

    // A rule bucket as the log names the buckets (GetBucketName): by sex and age; a bucket of a kind without
    // sexes is "sexless".
    private static string GetRuleBucketName(RuleBucket bucket) => bucket switch
    {
        RuleBucket.AdultMale => "adult males",
        RuleBucket.YoungMale => "adult males young",
        RuleBucket.AdultFemale => "adult females",
        RuleBucket.YoungFemale => "adult females young",
        RuleBucket.AdultSexless => "sexless",
        _ => "sexless young"
    };

    // The animals of one rank by the rules they match behind the first: one rule after another from the top of the
    // list, the animal matching the higher one is culled later. An animal with no rule left goes before the one
    // that still matches one. Every rule counts by its place relative to its list, as the rank does, so animals
    // from buckets with rule lists of different lengths are comparable.
    private static int CompareNextMatches((int[] Rules, int RuleCount) a, (int[] Rules, int RuleCount) b)
    {
        int count = Math.Max(a.Rules.Length, b.Rules.Length);

        for (int k = 1; k < count; k++)
        {
            int c = GetMatchPlace(b, k).CompareTo(GetMatchPlace(a, k));

            if (c != 0)
            {
                return c;
            }
        }

        return 0;
    }

    // The place of the animal's k-th matched rule relative to its list; 1 when it has no such rule — behind
    // every rule there is.
    private static float GetMatchPlace((int[] Rules, int RuleCount) rank, int k) =>
        k < rank.Rules.Length ? (float)rank.Rules[k] / rank.RuleCount : 1f;

    // The rank as the log shows it: its value and the rule behind it, the top rule numbered first, then the other
    // rules the animal matches, numbered the same way.
    private static string DescribeRank((int[] Rules, int RuleCount) rank)
    {
        if (rank.RuleCount == 0)
        {
            return "1 (no rules)";
        }

        if (rank.Rules.Length == 0)
        {
            return "1 (no rule)";
        }

        string first = $"{GetRuleRank(rank).ToString("0.###", CultureInfo.InvariantCulture)} (rule {rank.Rules[0] + 1} of {rank.RuleCount})";

        return rank.Rules.Length == 1
            ? first
            : $"{first}, also {(rank.Rules.Length == 2 ? "rule" : "rules")} {string.Join(", ", rank.Rules.Skip(1).Select(rule => rule + 1))}";
    }

    // The smaller signal first — the worse animal, whatever its dimension says —, then the sick ones.
    private static int CompareSignals((float Signal, string Parts, bool Sick) a, (float Signal, string Parts, bool Sick) b)
    {
        int c = a.Signal.CompareTo(b.Signal);

        return c != 0 ? c : b.Sick.CompareTo(a.Sick);
    }

    private static int CompareAge(Pawn a, Pawn b, SlaughterPreference preference)
    {
        long ageA = a.ageTracker.AgeBiologicalTicks, ageB = b.ageTracker.AgeBiologicalTicks;
        return preference == SlaughterPreference.YoungestFirst ? ageA.CompareTo(ageB) : ageB.CompareTo(ageA);
    }

    // The bucket as the log names it: its sex and age group; a bucket of a kind without sexes is "sexless".
    private static string GetBucketName(CullBucket bucket)
    {
        string sex = bucket.Sexless ? "sexless" : bucket.Male ? "males" : "females";
        return sex + (bucket.Adult ? "" : " young");
    }

    private static string GetLimit(int limit)
    {
        return limit == -1 ? "none" : limit.ToString();
    }

    // Fills the slaughter list from the front of an ordered list while it exceeds (limit − protectedCount): protected
    // animals already fill part of the limit. Each culled animal is dropped from the remaining animals; in Defer mode a
    // pregnant female that comes up is dropped without being slaughtered, so she does not take a kept slot, and goes to
    // the deferred list.
    private static void FillSlaughterListToLimit(
        List<Pawn> pawns,
        int limit,
        int protectedCount,
        PregnantSlaughterMode pregnantSlaughterMode,
        List<Pawn> slaughterList,
        HashSet<Pawn> remaining,
        List<Pawn> deferred)
    {
        if (limit == -1)
        {
            return;
        }

        int keep = Math.Max(0, limit - protectedCount);

        // The front goes first: the animals before the keep-th one are the ones over the limit.
        for (int i = 0; i < pawns.Count - keep; i++)
        {
            var pawn = pawns[i];
            remaining.Remove(pawn);

            if (pregnantSlaughterMode == PregnantSlaughterMode.Defer && PregnancyAndEggUtility.IsPregnantOrCarryingEgg(pawn))
            {
                deferred.Add(pawn);
                continue;
            }

            slaughterList.Add(pawn);
        }
    }

    // The animals of an ordered list under its line, the front first: each with the rank and the signals it was
    // ordered by, its age and what became of it. The first <paramref name="removed"/> are out of the list — culled,
    // or a pregnant female dropped instead; the rest stay. <paramref name="byProgress"/> are the pregnant females that
    // close a bucket in Always mode, ordered by their pregnancy rather than by the rank. A list of several buckets
    // (<paramref name="buckets"/>) names each animal's own; a bucket's own list passes null. A kind without sexes
    // (<paramref name="sexless"/>) has no bucket for an animal that has a sex.
    private static void LogAnimals(
        List<Pawn> ordered,
        int removed,
        List<Pawn> deferred,
        CullBucket[]? buckets,
        bool sexless,
        List<Pawn> byProgress,
        Dictionary<Pawn, (int[] Rules, int RuleCount)> ranks,
        Dictionary<Pawn, (float Signal, string Parts, bool Sick)> signals,
        SlaughterSelectionLog log)
    {
        if (!log.Enabled)
        {
            return;
        }

        for (int i = 0; i < ordered.Count; i++)
        {
            var pawn = ordered[i];
            var bucket = buckets == null ? null : GetBucket(pawn, buckets, sexless);
            string name = bucket == null ? pawn.LabelShort : $"{pawn.LabelShort} ({GetBucketName(bucket)})";
            string outcome = i < removed ? (deferred.Contains(pawn) ? "deferred as pregnant" : "culled") : "kept";
            string detail = byProgress.Contains(pawn)
                ? "pregnant, closest to birth first"
                : $"rank {DescribeRank(ranks[pawn])}; signals: {DescribeSignals(signals[pawn])}; age {DescribeAge(pawn)}";

            log.AddLine($"{i + 1}. {name} — {detail}; {outcome}", 3);
        }
    }

    // The animal's signal for its log line: the mean, then the part of every source by the source's name (nothing
    // without sources), then whether it is sick.
    private static string DescribeSignals((float Signal, string Parts, bool Sick) signals) =>
        $"{signals.Signal.ToString("0.00", CultureInfo.InvariantCulture)}{(signals.Parts.Length == 0 ? "" : $" ({signals.Parts})")}, " +
        $"{(signals.Sick ? "sick" : "not sick")}";

    // The biological age in years, as the last tie-breaker reads it.
    private static string DescribeAge(Pawn pawn) =>
        (pawn.ageTracker.AgeBiologicalTicks / (float)GenDate.TicksPerYear).ToString("0.0", CultureInfo.InvariantCulture);

    private static void FillSlaughterListByExternalForceCull(List<Pawn> pawns, SlaughterSettings settings, List<Pawn> slaughterList, HashSet<Pawn> protectedPawns)
    {
        var sources = ServiceRegistry.GetServices<IExternalForceCullSource>().Where(s => s.HasCullRules).ToList();

        if (sources.Count == 0)
        {
            return;
        }

        foreach (var pawn in pawns)
        {
            if (!slaughterList.Contains(pawn) && CanAutoSlaughterNow(pawn, protectedPawns) && sources.Any(s => s.ShouldCull(pawn)))
            {
                slaughterList.Add(pawn);
            }
        }
    }

    // The animals of the list from the index on, by name; "none" when there are none.
    private static string GetNames(List<Pawn> pawns, int from)
    {
        return from == pawns.Count ? "none" : string.Join(", ", pawns.Skip(from).Select(pawn => pawn.LabelShort));
    }

    private static void FillSlaughterListByForceCullRules(List<Pawn> pawns, SlaughterSettings settings, List<Pawn> slaughterList, HashSet<Pawn> protectedPawns)
    {
        foreach (var (def, kindSettings) in settings.kindSettings)
        {
            var rules = kindSettings.specialRules.forceCullRules.rules;

            if (rules.Count == 0)
            {
                continue;
            }

            foreach (var pawn in pawns)
            {
                if (pawn.def == def && !slaughterList.Contains(pawn) && CanAutoSlaughterNow(pawn, protectedPawns) && rules.Any(r => r.Matches(pawn)))
                {
                    slaughterList.Add(pawn);
                }
            }
        }
    }
}
