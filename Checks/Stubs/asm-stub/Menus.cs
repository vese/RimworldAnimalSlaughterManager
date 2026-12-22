// The float menus the add-rule options open: an option keeps its label and its action, the stack keeps what was
// added to it — a table then clicks the options the way the player would. Nothing here draws.
using System;
using System.Collections.Generic;
using RimWorld.Planet;
using UnityEngine;

namespace RimWorld.Planet
{
    // The type: the menu option's constructor names it. With what a map's name is read from its parent — LabelCap
    // (RimWorld.Planet/WorldObject.cs:138), the member the mod's assembly names.
    public class WorldObject
    {
        public string label = "";

        public string LabelCap => label;
    }
}

namespace Verse
{
    // The names of the game's; the values matter only where a table passes one on.
    public enum MenuOptionPriority : byte
    {
        DisabledOption,
        GoHere,
        VeryLow,
        Low,
        Default,
        High,
        AttackEnemy,
        InitiateSocial,
        RescueOrCapture,
        SummonThreat
    }

    // The names of the game's.
    public enum HorizontalJustification
    {
        Left,
        Right
    }

    public class FloatMenuOption
    {
        public string Label { get; }

        public Action action;

        public Texture2D? Icon { get; }

        public Color IconColor { get; }

        // The constructor the mod's add menus call, with the game's own parameters.
        public FloatMenuOption(string label, Action action, MenuOptionPriority priority = MenuOptionPriority.Default, Action<Rect>? mouseoverGuiAction = null, Thing? revalidateClickTarget = null, float extraPartWidth = 0f, Func<Rect, bool>? extraPartOnGUI = null, WorldObject? revalidateWorldClickTarget = null, bool playSelectionSound = true, int orderInPriority = 0)
        {
            Label = label;
            this.action = action;
        }

        // The one the training submenu calls — the same with an icon and its color — with the game's own parameters
        // (1.6 and 1.7 agree).
        public FloatMenuOption(string label, Action action, Texture2D? iconTex, Color iconColor, MenuOptionPriority priority = MenuOptionPriority.Default, Action<Rect>? mouseoverGuiAction = null, Thing? revalidateClickTarget = null, float extraPartWidth = 0f, Func<Rect, bool>? extraPartOnGUI = null, WorldObject? revalidateWorldClickTarget = null, bool playSelectionSound = true, int orderInPriority = 0, HorizontalJustification iconJustification = HorizontalJustification.Left, bool extraPartRightJustified = false)
        {
            Label = label;
            this.action = action;
            Icon = iconTex;
            IconColor = iconColor;
        }

        // Vanilla's; the mod's gray option overrides it. Nothing is drawn outside the game.
        public virtual bool DoGUI(Rect rect, bool colonistOrdering, FloatMenu floatMenu) => false;
    }

    public class FloatMenu : Window
    {
        public List<FloatMenuOption> Options { get; }

        public FloatMenu(List<FloatMenuOption> options)
        {
            Options = options;
        }
    }

    // What the menus reach — what was added, in order — and what a closing reaches: TryRemove walks vanilla's
    // steps, and every removal is remembered with the sound it was asked with.
    public class WindowStack
    {
        public List<Window> Windows { get; } = new();
        public List<(Window Window, bool Sound)> Removals { get; } = new();

        // Vanilla's own count and indexer, as the game's stack gives them.
        public int Count => Windows.Count;

        public Window this[int index] => Windows[index];

        public void Add(Window window)
        {
            Windows.Add(window);
        }

        // Vanilla's: a window not in the stack is not closed (false); one that refuses stays (OnCloseRequest).
        public bool TryRemove(Window window, bool doCloseSound = true)
        {
            if (!Windows.Contains(window) || !window.OnCloseRequest())
            {
                return false;
            }

            window.PreClose();
            Windows.Remove(window);
            window.PostClose();
            Removals.Add((window, doCloseSound));
            return true;
        }
    }

    public static class Find
    {
        public static WindowStack WindowStack { get; } = new();

        // The game's current map; a harness sets it as the game does on a switch (Game.CurrentMap).
        public static Map? CurrentMap { get; set; }
    }
}
