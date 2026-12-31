namespace VEF.AnimalBehaviours
{
    // The egg layer of Vanilla Expanded Framework as far as the engine reads it: a component of its own that is
    // no CompEggLayer — the mod knows it by the full type name and reads its private members by name.
    public class CompExplodingEggLayer : Verse.ThingComp
    {
        private int fertilizationCount;
        private float eggProgress;

        // A table's way to fertilize: the framework's Fertilize sets the count to the maximum, and the only race
        // of Alpha Animals with this component keeps the maximum at one.
        public void Fertilize() => fertilizationCount = 1;

        // A table's way to set the progress of the forming egg; the mod reads the field by its name.
        public void SetProgress(float progress) => eggProgress = progress;
    }
}
