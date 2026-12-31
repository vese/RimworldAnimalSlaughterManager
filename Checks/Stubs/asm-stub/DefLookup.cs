// A stand-in for what the rule presets reach when they turn back into rules: the def lookup by type and name.
// Nothing is known until a table registers its defs.
using System;
using System.Collections.Generic;

namespace Verse
{
    public static class GenDefDatabase
    {
        private static readonly Dictionary<Type, Dictionary<string, Def>> registered = new();

        public static Def RegisterDef(Def def)
        {
            if (!registered.TryGetValue(def.GetType(), out var ofType))
            {
                ofType = new Dictionary<string, Def>();
                registered.Add(def.GetType(), ofType);
            }

            ofType[def.defName!] = def;
            return def;
        }

        public static T Register<T>(T def) where T : Def
        {
            RegisterDef(def);
            return def;
        }

        // A def the game no longer holds — the mod that gave it is off: the next lookup by its name finds nothing.
        public static void Forget(string defName)
        {
            foreach (var ofType in registered.Values)
            {
                ofType.Remove(defName);
            }
        }

        // Vanilla's lookup by the def's own type: null when nothing is registered under the name.
        // The game's DefDatabase<T>.GetNamed goes straight into Dictionary.TryGetValue with the same name at any
        // errorOnFail, so a null name throws ArgumentNullException("key") there — the stand-in keeps that behaviour.
        public static Def? GetDef(Type defType, string? defName, bool errorOnFail = true)
        {
            if (defName == null)
            {
                throw new ArgumentNullException("key");
            }

            if (registered.TryGetValue(defType, out var ofType) && ofType.TryGetValue(defName, out var def))
            {
                return def;
            }

            return null;
        }
    }
}
