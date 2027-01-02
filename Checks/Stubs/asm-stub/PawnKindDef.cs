namespace Verse;

/// <summary>A kind of pawn — what the game's PawnKindDef is to the mod: the race it belongs to, and the extensions a mod
/// puts on the kind. The rest of the game's kind is not stood in for.</summary>
public class PawnKindDef : Def
{
    public ThingDef? race;
}
