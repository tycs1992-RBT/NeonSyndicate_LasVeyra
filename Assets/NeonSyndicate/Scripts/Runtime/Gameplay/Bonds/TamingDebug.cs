using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Taming in Play mode with one line of code each (also buttons on F2, page Pets): a tameable jackal or wyvern in front
    /// of the player, a taming that ends well at once, both tamed companions, and one of them called along.
    /// </summary>
    public static class TamingDebug
    {
        /// <summary>A badly hurt wild jackal four metres in front of the player: it kneels at once.</summary>
        public static string Jackal() { return PetDebug.SpawnTameable("neon_jackal"); }

        /// <summary>A badly hurt wild wyvern in front of the player.</summary>
        public static string Wyvern() { return PetDebug.SpawnTameable("violet_wyvern"); }

        /// <summary>The kneeling (or the nearest tameable) wild one is tame at once.</summary>
        public static string Finish() { return Game.Bonds != null ? Game.Bonds.DebugFinishTaming() : "No bonds."; }

        /// <summary>Both tamed kinds join the roster.</summary>
        public static string GiveBoth() { return Game.Bonds != null ? Game.Bonds.DebugGiveBoth() : "No bonds."; }

        /// <summary>Calls one of them along ("neon_jackal" or "violet_wyvern").</summary>
        public static string Bring(string archetype) { return Game.Bonds != null ? Game.Bonds.DebugBring(archetype) : "No bonds."; }

        /// <summary>Puts the player into the den at the sanctuary: the resting companions appear within a few seconds.</summary>
        public static string GoToDen()
        {
            Vector3 at = Vector3.zero;
            if (Game.Player == null || StarterHabitat.Instance == null || !StarterHabitat.Instance.VisitPoint(out at)) return "The sanctuary is not ready yet: it opens when no mission runs.";
            Game.Player.Teleport(at + Vector3.up * 0.1f, 0f);
            return "Resting companions here: " + (Game.Bonds != null ? Game.Bonds.DenCount : 0) + " (they need a moment).";
        }

        /// <summary>The buttons on the Pets page, next to the weak jackal. Returns what was answered, or the old answer.</summary>
        public static string Buttons(float x, float y, float w, string said)
        {
            if (UIKit.Button(new Rect(x, y, w, 36f), "Weak wild wyvern", false, 18)) said = Wyvern();
            if (UIKit.Button(new Rect(x + w + 10f, y, w, 36f), "Tame it now", false, 18)) said = Finish();
            if (UIKit.Button(new Rect(x + (w + 10f) * 2f, y, w, 36f), "Give jackal and wyvern", false, 18)) said = GiveBoth();
            if (UIKit.Button(new Rect(x + (w + 10f) * 3f, y, w, 36f), "Go to the den", false, 18)) said = GoToDen();
            return said;
        }
    }
}
