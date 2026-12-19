// The inheritance data AtsApi.IsInheritable asks for. The repository's Checks/Stubs/ats-stub has none: there a rule
// with the filter «inheritable» matches no named trait. A table that needs the data registers ATS as running
// (LoadedModManager.Mods) and fills the chances; the real component reads them from its own list.
using System.Collections.Generic;

namespace AnimalTraitExtension
{
    public class AnimalTraitsGameComponent
    {
        public static readonly Dictionary<string, int> InheritanceChances = new();

        public static int GetTraitInheritanceChance(string traitDefName) =>
            InheritanceChances.TryGetValue(traitDefName, out var chance) ? chance : 0;
    }
}
