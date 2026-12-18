using System.Xml.Serialization;
using ASM;

#pragma warning disable CS0612, CS0618

// The preset readers over the user's files, through the mod's own code: the ATS legacy reader registered as the game
// registers it. An old format is recognised by its root; what cannot be read is printed by the Log stub.
static class Program
{
    static int Main(string[] args)
    {
        ServiceRegistry.Add<ILegacySpecialRulesReader>(new LegacySpecialRules());

        foreach (var file in Directory.GetFiles(args[0], "*.xml", SearchOption.AllDirectories).OrderBy(f => f))
        {
            var text = File.ReadAllText(file);
            var name = Path.GetRelativePath(args[0], file);

            try
            {
                var envelope = PresetSerializer.Deserialize(text);

                if (envelope != null)
                {
                    Console.WriteLine($"{name}: current format v{envelope.Version} {envelope.Scope}/{envelope.Type}");
                    continue;
                }

                var list = LegacyPresets.TryReadSpecialList(text, name);

                if (list != null)
                {
                    Console.WriteLine($"{name}: special list {list.List}, {list.Rules.Count} rule(s)");
                    continue;
                }

                var all = LegacyPresets.TryReadAll(text, name);

                if (all != null)
                {
                    Console.WriteLine($"{name}: main's preset, {all.Kinds.Count} kind(s)");

                    foreach (var kind in all.Kinds)
                    {
                        var traits = string.Join(", ", kind.ProtectRules.Cast<TraitProtectRulePreset>().Select(p => $"{p.trait} x{p.keepCount} {p.ageScope}/{p.genderScope}"));
                        Console.WriteLine($"    {kind.AnimalDefName}: protect {kind.ProtectRules.Count} [{traits}], force-cull {kind.ForceCullRules.Count}, rules AM {kind.Priorities.PriorityRulesAdultMale.Count} YM {kind.Priorities.PriorityRulesYoungMale.Count} AF {kind.Priorities.PriorityRulesAdultFemale.Count} YF {kind.Priorities.PriorityRulesYoungFemale.Count}");
                    }

                    continue;
                }

                var conditions = LegacyPresets.TryReadConditions(text, name);

                if (conditions != null)
                {
                    Console.WriteLine($"{name}: condition-list file, {conditions.Count} rule(s): {string.Join(", ", conditions.Select(c => c.GetType().Name))}");
                    continue;
                }

                var rules = LegacyPresets.ReadRulePreset(text, name);
                Console.WriteLine(rules != null ? $"{name}: rule-list file, {rules.Count} rule(s)" : $"{name}: no reader takes it");
            }
            catch (Exception e)
            {
                Console.WriteLine($"{name}: EXCEPTION {e.GetBaseException().GetType().Name}: {e.GetBaseException().Message}");
            }
        }

        return 0;
    }
}
