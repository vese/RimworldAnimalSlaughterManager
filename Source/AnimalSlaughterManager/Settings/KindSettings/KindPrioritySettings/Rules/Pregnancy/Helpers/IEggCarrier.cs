namespace ASM;

/// <summary>
/// One egg carrier of an animal: the game's CompEggLayer (GameEggCarrier), the framework's
/// VEF.AnimalBehaviours.CompExplodingEggLayer (FrameworkEggCarrier), and the next mod's own component beside
/// them. The pregnancy helper asks its two questions — a fertilized egg; the egg's progress — of the first
/// carrier the animal has.
/// </summary>
internal interface IEggCarrier
{
    /// <summary>Whether the egg the carrier forms is fertilized — only such an egg counts as a pregnancy.</summary>
    bool HasFertilizedEgg { get; }

    /// <summary>The progress (0..1) of the forming egg: the "closest to birth first" order reads it, nothing else does.</summary>
    float GetProgress();
}
