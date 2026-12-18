// The game as the mod's map component reaches it: which game is current, the maps it holds and the game's steps
// around the components of a map — the decompiled source's (1.6). The components of a map are made by
// Map.ConstructComponents (a map being generated: MapGenerator.GenerateMap; a map being loaded: Map.ExposeData), and
// the ones of a loaded map are then read from the save in their place; a table adds the mod's component itself.
// FinalizeInit comes to the components when the map is loaded or generated (MapComponentUtility.FinalizeInit),
// MapRemoved — when the game removes the map (Game.DeinitAndRemoveMap); a game that is left gets nothing: Current.Game
// is only replaced. A table plays these steps by hand.
using System.Collections.Generic;

namespace Verse
{
    // The game being played; null in the main menu. Loading a save, a new game and the main menu only replace it.
    public static class Current
    {
        public static Game? Game { get; set; }
    }

    public class Game
    {
        // Vanilla's Game.maps: the maps the game holds; a map the game removes leaves the list first.
        public List<Map> maps = new();

        public List<Map> Maps => maps;
    }

    public static class MapComponentUtility
    {
        public static void FinalizeInit(Map map)
        {
            foreach (MapComponent component in map.components)
            {
                component.FinalizeInit();
            }
        }

        public static void MapRemoved(Map map)
        {
            foreach (MapComponent component in map.components)
            {
                component.MapRemoved();
            }
        }
    }
}
