// The game as the mod's map component reaches it: which game is current, the maps it holds and the game's steps
// around the components of a map — the decompiled source's (1.6). The components of a map are made by
// Map.ConstructComponents (a map being generated: MapGenerator.GenerateMap; a map being loaded: Map.ExposeData), and
// the ones of a loaded map are then read from the save in their place; a table adds the mod's component itself.
// FinalizeInit comes to the components when the map is loaded or generated (MapComponentUtility.FinalizeInit),
// MapRemoved — when the game removes the map (Game.DeinitAndRemoveMap); a game that is left gets nothing: Current.Game
// is only replaced. A table plays these steps by hand.
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace Verse
{
    // The game being played; null in the main menu. Loading a save, a new game and the main menu only replace it.
    public static class Current
    {
        public static Game? Game { get; set; }
    }

    // Vanilla's base of the game's components (GameComponent.cs): a component is saved with the game and made by the
    // game itself — an instance of every non-abstract subclass of GameComponent (Game.FillComponents, 1.6: the game's
    // constructor and every load in LoadingVars) —, so no def of the mod's is needed for it.
    public abstract class GameComponent : IExposable
    {
        public virtual void ExposeData()
        {
        }

        public virtual void FinalizeInit()
        {
        }
    }

    public class Game
    {
        // Vanilla's Game.components (Game.cs:21): the game's components; Game.ExposeData saves them as one deep list
        // under "components" with the game for the constructor, and the load fills in what the save has not brought.
        public List<GameComponent> components = new();

        // Vanilla's Game(): the components are made before anything is loaded.
        public Game()
        {
            FillComponents();
        }

        // Vanilla's FillComponents (Game.cs:472): every non-abstract subclass of GameComponent that the game has no
        // instance of yet gets one, made with the game as its only constructor argument.
        public void FillComponents()
        {
            components.RemoveAll(component => component == null);

            foreach (var type in Subclasses())
            {
                if (GetComponent(type) == null)
                {
                    components.Add((GameComponent)Activator.CreateInstance(type, this));
                }
            }
        }

        private static IEnumerable<Type> Subclasses()
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type[] types;

                try
                {
                    types = assembly.GetTypes();
                }
                catch (ReflectionTypeLoadException loadError)
                {
                    // The types that did load are still worth a look: one of another assembly that did not keeps the rest.
                    types = loadError.Types.Where(type => type != null).ToArray()!;
                }

                foreach (var type in types)
                {
                    if (type.IsSubclassOf(typeof(GameComponent)) && !type.IsAbstract)
                    {
                        yield return type;
                    }
                }
            }
        }

        // Vanilla's lookups (Game.cs:683, :695): the first component of the asked type, null when the game has none.
        public T? GetComponent<T>() where T : GameComponent => components.OfType<T>().FirstOrDefault();

        public GameComponent? GetComponent(Type type) => components.FirstOrDefault(type.IsInstanceOfType);

        // Vanilla's Game.maps: the maps the game holds; a map the game removes leaves the list first.
        public List<Map> maps = new();

        public List<Map> Maps => maps;

        // Vanilla's Game.CurrentMap (Verse/Game.cs): the map at currentMapIndex, none at -1. Its setter takes the index of
        // the map among the game's and then the game tells its map UI and the ambient sound of the switch (nothing of it
        // here); a map that is not among the game's is not set. Find.CurrentMap is this property in the game (Verse/Find.cs:
        // Current.Game?.CurrentMap) — the setter carries it along, as a harness sets it by hand for a switch of its own.
        private sbyte currentMapIndex = -1;

        public Map? CurrentMap
        {
            get => currentMapIndex < 0 ? null : maps[currentMapIndex];
            set
            {
                var index = value == null ? -1 : maps.IndexOf(value);

                if (index < 0 && value != null)
                {
                    return;
                }

                currentMapIndex = (sbyte)index;
                Find.CurrentMap = CurrentMap;
            }
        }
    }

    public static class GameComponentUtility
    {
        public static void FinalizeInit(Game game)
        {
            foreach (GameComponent component in game.components)
            {
                component.FinalizeInit();
            }
        }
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
