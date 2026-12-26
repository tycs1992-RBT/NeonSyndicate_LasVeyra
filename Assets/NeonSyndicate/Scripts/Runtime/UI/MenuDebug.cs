using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Debug lines for the menus: open any page or group, steer the map cross, turn the help pages, and show the
    /// controller texts without a controller. Every call answers with a short text.
    /// </summary>
    public static class MenuDebug
    {
        /// <summary>Shows controller buttons in the menus also when no controller is used (for pictures).</summary>
        public static bool ForcePad;

        /// <summary>Holds the weapon wheel open without a button (for pictures).</summary>
        public static bool HoldWheel;

        /// <summary>True when the menus should show controller buttons.</summary>
        public static bool PadShown { get { return ForcePad || Pad.Connected && Pad.LastUsed; } }

        public static void ResetStatics()
        {
            ForcePad = false;
            HoldWheel = false;
        }

        /// <summary>Opens the pause menu on a page, for example Open("WAR").</summary>
        public static string Open(string page)
        {
            return Game.Menus == null ? "no menu" : Game.Menus.OpenPage(page) ? "open: " + page : "no page " + page + "\n" + Game.Menus.ListPages();
        }

        /// <summary>Opens the pause menu on a group, 1 to 6.</summary>
        public static string Group(int number)
        {
            return Game.Menus == null ? "no menu" : Game.Menus.OpenGroup(number - 1) ? "open: " + MenuGroups.Name(number - 1) : "group " + number + " has no page now";
        }

        /// <summary>All groups with their pages.</summary>
        public static string List()
        {
            return Game.Menus == null ? "no menu" : Game.Menus.ListPages();
        }

        /// <summary>Opens the map with the cross and moves it: x east, y north (-1 to 1), zoom 1 to 12.</summary>
        public static string Map(float x, float y, float zoom)
        {
            string s = Open("MAP");
            if (Game.Menus != null) Game.Menus.SteerMap(new Vector2(x, y), zoom, false, false);
            return s;
        }

        /// <summary>The map cross goes to the next mark; with setWaypoint it also presses A there.</summary>
        public static string NextMark(bool setWaypoint)
        {
            if (Game.Menus != null) Game.Menus.SteerMap(Vector2.zero, 0f, true, setWaypoint);
            return Game.Gps != null && Game.Gps.HasWaypoint ? "waypoint " + Game.Gps.Waypoint : "no waypoint";
        }

        /// <summary>Opens a page of the settings: 1 General, 2 Combat and controller, 3 Graphics, 4 Colours and hits, 5 Sounds.</summary>
        public static string SettingsPage(int number)
        {
            return Game.Menus != null && Game.Menus.OpenSettings(number - 1) ? "settings page " + number : "no menu";
        }

        /// <summary>Turns the high contrast colours on or off and says which red step and number size are set.</summary>
        public static string Contrast(bool on)
        {
            Settings.SetMarkColors(on ? MarkColorSet.HighContrast : MarkColorSet.Standard);
            return Settings.MarkSet + ", red " + Settings.HitRed + ", hit numbers " + Settings.HitNumberSize.ToString("0.00");
        }

        /// <summary>The red picture of a hard hit in one of the three steps, 0 to 2, without hurting Malik.</summary>
        public static string Red(int level)
        {
            Settings.HitRed = (HitRedLevel)Mathf.Clamp(level, 0, 2);
            if (Game.Hud != null) Game.Hud.DamageFlash(new DamageInfo { Amount = 60f });
            return "red when hit: " + SeeingRules.RedName(Settings.HitRed);
        }

        /// <summary>Opens the F1 help, turns its page, closes it after the last one.</summary>
        public static string Help()
        {
            if (Game.Hud == null) return "no HUD";
            Game.Hud.TurnHelp();
            return "help";
        }
    }
}
