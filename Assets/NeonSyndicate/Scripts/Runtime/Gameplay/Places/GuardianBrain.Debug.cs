using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>Calls for trying a guardian out without playing through his place (from a debug page or a test scene).</summary>
    public sealed partial class GuardianBrain
    {
        private static GuardianBrain Tried
        {
            get
            {
                if (_debug != null) return _debug;
                for (int i = All.Count - 1; i >= 0; i--)
                    if (All[i] != null && !All[i].Fallen) return All[i];
                return null;
            }
        }

        /// <summary>Puts the guardian of a place (0 Kiln to 5 Well) six metres in front of the player, in his seal. An older one from this call leaves.</summary>
        public static NpcController DebugSpawn(int place)
        {
            PlayerController p = Game.Player;
            if (p == null) return null;
            if (_debug != null)
            {
                GuardianBrain old = _debug;
                _debug = null;
                old.EndGreat();
                if (old._look != null) old._look.Remove();
                old._look = null;
                old._stage = Stage.Gone;
                old.Unbind();
                if (old.Npc != null) Destroy(old.Npc.gameObject);
            }
            place = GuardianRules.Place(place);
            Vector3 ahead = MathUtil.Flat(p.transform.forward);
            if (ahead.sqrMagnitude < 0.01f) ahead = Vector3.forward;
            ahead.Normalize();
            Vector3 at = p.transform.position + ahead * 6f;
            PlaceSite site = new PlaceSite { Id = (PlaceId)place, Name = GuardianRules.Name(place), Family = GuardianRules.Family(place), Origin = at };
            NpcController n = Spawn(site, at, MathUtil.YawOf(-ahead));
            _debug = n != null ? n.GetComponent<GuardianBrain>() : null;
            if (_debug != null) _debug.SetHall(at, 40f, at + ahead * 10f);
            return n;
        }

        /// <summary>Breaks the seal of the guardian tried last.</summary>
        public static void DebugUnward()
        {
            GuardianBrain b = Tried;
            if (b != null) b.Unward();
        }

        /// <summary>Makes him begin his great attack now (it does not count as one of the two).</summary>
        public static void DebugGreat()
        {
            GuardianBrain b = Tried;
            PlayerController p = Game.Player;
            if (b == null || p == null || b._stage != Stage.Fight && b._stage != Stage.Entrance) return;
            if (b.Npc.Health != null) b.Npc.Health.Invulnerable = false;
            int fired = b._fired;
            b.BeginGreat(p);
            b._fired = fired;
        }

        /// <summary>Sets his health to a share (0 to 1) of the whole. The great attacks follow by themselves.</summary>
        public static void DebugTo(float healthShare)
        {
            GuardianBrain b = Tried;
            if (b == null || b.Npc == null || b.Npc.Health == null || b.Fallen) return;
            b.Npc.Health.Health = Mathf.Max(1f, b.Npc.Health.MaxHealth * Mathf.Clamp01(healthShare));
        }

        /// <summary>Makes him fall now.</summary>
        public static void DebugFall()
        {
            GuardianBrain b = Tried;
            if (b == null || b.Fallen) return;
            if (b._stage == Stage.Sealed) b.Unward();
            b.Lethal(default(DamageInfo));
        }

        /// <summary>One line about the guardian tried last.</summary>
        public static string DebugState()
        {
            GuardianBrain b = Tried;
            if (b == null || b.Npc == null) return "no guardian";
            CharacterHealth h = b.Npc.Health;
            return GuardianRules.Name(b.Place) + ": " + b._stage + ", " + b.Family + ", health " + (h != null ? Mathf.RoundToInt(h.Health) + " of " + Mathf.RoundToInt(h.MaxHealth) : "none")
                + ", great attacks " + b._fired + " of 2, npc " + b.Npc.State + (b._stage == Stage.Great ? ", " + GuardianRules.GreatName(b.Place) + " answer " + b._best : "")
                + ", duel planned " + Mathf.RoundToInt(GuardianRules.Lasts(Settings.Difficulty)) + " s";
        }
    }
}
