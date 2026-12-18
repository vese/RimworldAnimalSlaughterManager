// A stand-in for the Animal Traits System assembly: the types AtsApi reaches when it asks whether a trait applies
// to a kind — with the fields and their defaults as the real mod has them. No behaviour: the check under test
// supplies all of it.
using System.Collections.Generic;
using Verse;

namespace AnimalTraitExtension
{
    public class AnimalTraitExtension : DefModExtension
    {
        public bool isAnimalTrait;
        public string traitName = "";
        public int defaultWeight = 10;
        public List<string> occurOnlyInAnimals = new();
        public List<string> exclusiveWithAnimalTrait = new();
        public int inheritChance;
    }

    public class AnimalExclusion : IExposable
    {
        public string animalKindDefName = "";
        public bool noTraitsAtAll = true;
        public List<string> forbiddenTraitDefNames = new();

        public AnimalExclusion()
        {
        }

        public AnimalExclusion(string defName, bool noTraits = true)
        {
            animalKindDefName = defName;
            noTraitsAtAll = noTraits;
        }

        public void ExposeData() { }
    }

    public class AnimalTraitsSettings : ModSettings
    {
        public List<AnimalExclusion> animalExclusions = new();
        public bool enableTraitInheritance = true;
    }

    public static class AnimalTraitsModInitializer
    {
        public static AnimalTraitsSettings? Settings { get; set; }
    }
}
