namespace ASM;

/// <summary>
/// What becomes of the slaughter settings of the launch map when its gravship flies (Odyssey) — the player's choice in the
/// mod's settings (<c>Specs/gravship-settings.md</c>). The vanilla auto-slaughter limits travel with the ship in every
/// mode: the game carries them.
/// </summary>
public enum GravshipSettingsMode
{
    /// <summary>B: the settings stay with each map — as they did before there were modes.</summary>
    StayWithMap = 0,

    /// <summary>A: the stock taken at the launch replaces the settings of the landing map, an existing one included.</summary>
    Carry = 1,

    /// <summary>C: the stock replaces the settings of a new landing map alone; an existing map keeps its own.</summary>
    CarryToNewMap = 2,
}
