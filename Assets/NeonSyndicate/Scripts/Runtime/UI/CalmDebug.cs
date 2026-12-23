using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Shows every situation of the calm screen on demand, for pictures and checks in Play mode. A call holds a made-up
    /// situation for some seconds; the bars, the pet, the gadgets and the place are the real ones. Off() ends it.
    /// </summary>
    public static class CalmDebug
    {
        /// <summary>Walking about: health small and quiet, the weapon as one line, the slim compass, the small pet card.</summary>
        public static void Explore(float seconds = 20f) { Start(seconds); }

        /// <summary>A fight: the big bars, the weapon card, Resonance, the pet's full card, gadgets, ward and arm.</summary>
        public static void Fight(float seconds = 20f)
        {
            CalmFacts f = Start(seconds);
            f.Fight = true;
            f.LowCharge = true;
        }

        /// <summary>Hurt, but not in a fight: the big health bar with the tonics, and the pet's full card.</summary>
        public static void Hurt(float seconds = 20f)
        {
            CalmFacts f = Start(seconds);
            f.Health = 0.4f;
            f.PetHealth = 0.4f;
        }

        /// <summary>As in a car: the map instead of the slim compass, nothing that only helps on foot.</summary>
        public static void Drive(float seconds = 20f)
        {
            CalmFacts f = Start(seconds);
            f.Vehicle = true;
            f.Slim = false;
        }

        /// <summary>Surge, glide or flight: the energy bar stays.</summary>
        public static void Fly(float seconds = 20f)
        {
            CalmFacts f = Start(seconds);
            f.Flying = true;
            f.Energy = 0.5f;
        }

        /// <summary>A siege, also between two waves: everything that helps in a fight stays.</summary>
        public static void Siege(float seconds = 20f) { Start(seconds).Siege = true; }

        /// <summary>A scene: only the goal and what is said.</summary>
        public static void Scene(float seconds = 20f) { Start(seconds).Scene = true; }

        /// <summary>Everything has just changed: money, Lumen, lead, tracker, rewards and the rest come, and go again after 4 to 12 seconds.</summary>
        public static void Changed(float seconds = 20f)
        {
            CalmFacts f = Start(seconds);
            for (int i = 0; i < (int)CalmBlock.Count; i++) f.Note((CalmBlock)i);
        }

        /// <summary>As with the HUD key held: every block at once.</summary>
        public static void Held(float seconds = 20f) { Start(seconds).Held = true; }

        /// <summary>Many messages at once: they must come one after another, with at most two notes at the left side.</summary>
        public static void Messages()
        {
            Hud h = Game.Hud;
            if (h == null) return;
            CalmHud.Mode = ScreenMode.Calm;
            h.Banner("FIRST BANNER", "It comes after the boss line.", UIKit.Gold, 4f);
            h.Banner("SECOND BANNER", "It waits for the first one.", UIKit.Cyan, 4f);
            h.Notify("First note. Notes stand at the left side.", 6f);
            h.Notify("Second note. At most two at a time.", 6f);
            h.Notify("Third note. It waits until one has gone.", 6f);
            h.Subtitle("Malik", "Somebody speaks at the same time, and nothing lies on top of these words.", 10f);
            CombatBannerH8S.ShowPhase("Test boss", 1, 3, "The line of a boss goes first.");
        }

        /// <summary>The big message in the middle: it has the place for itself.</summary>
        public static void Big()
        {
            if (Game.Hud == null) return;
            CalmHud.Mode = ScreenMode.Calm;
            Game.Hud.BigMessage("MISSION COMPLETE", "A second banner waits until this one has gone.", UIKit.Gold, 4f);
            Game.Hud.Banner("A BANNER", "It comes afterwards.", UIKit.Cyan, 4f);
        }

        /// <summary>The setting: true for the full screen as it was before, false for the calm one.</summary>
        public static void Full(bool on) { CalmHud.Mode = on ? ScreenMode.Full : ScreenMode.Calm; }

        /// <summary>Back to what really goes on.</summary>
        public static void Off() { CalmHud.Force(0f); }

        private static CalmFacts Start(float seconds)
        {
            CalmHud.Mode = ScreenMode.Calm;
            CalmFacts f = CalmHud.Facts;
            bool vehicle = f.Vehicle;
            f.Quiet();
            f.Vehicle = vehicle;
            CalmHud.Force(seconds);
            return f;
        }
    }
}
