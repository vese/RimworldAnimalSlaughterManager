// The skill an animal is trained in, as far as the game's training rule and the mod's training submenu read it.
using System.Collections.Generic;
using UnityEngine;

namespace RimWorld
{
    public class TrainableDef : Verse.Def
    {
        public float minBodySize;

        public List<string> tags = new();

        public bool defaultTrainable;

        public Verse.TrainabilityDef? requiredTrainability;

        public string? icon;

        public bool specialTrainable;

        // Vanilla loads the texture from the icon's path; nothing is loaded outside the game.
        public Texture2D? Icon { get; set; }

        public bool MatchesTag(string tag)
        {
            if (tag == defName)
            {
                return true;
            }

            foreach (string other in tags)
            {
                if (other == tag)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
