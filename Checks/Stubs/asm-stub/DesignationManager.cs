using System.Collections.Generic;
using Verse;

namespace Verse
{
    // Vanilla's: the designations of a map (Verse/DesignationManager.cs) — the three members the mod uses. The
    // stand-in keeps them by the thing they are on, as the game does, and counts the writes (Calls): a harness tells
    // that an unchanged list adds and removes none.
    public class DesignationManager
    {
        public Dictionary<Thing, List<Designation>> thingDesignations = new();

        // The calls of AddDesignation and RemoveDesignation since the harness last read it.
        public int Calls;

        public void AddDesignation(Designation newDes)
        {
            Calls++;

            var thing = newDes.target.Thing!;

            if (DesignationOn(thing, newDes.def) != null)
            {
                Log.Error("Tried to double-add designation on Thing " + thing);

                return;
            }

            if (!thingDesignations.TryGetValue(thing, out var list))
            {
                list = [];
                thingDesignations[thing] = list;
            }

            list.Add(newDes);
        }

        public Designation? DesignationOn(Thing t, DesignationDef def)
        {
            if (!thingDesignations.TryGetValue(t, out var list))
            {
                return null;
            }

            foreach (var designation in list)
            {
                if (designation.def == def)
                {
                    return designation;
                }
            }

            return null;
        }

        public void RemoveDesignation(Designation des)
        {
            Calls++;

            if (thingDesignations.TryGetValue(des.target.Thing!, out var list))
            {
                list.Remove(des);
            }
        }
    }
}
