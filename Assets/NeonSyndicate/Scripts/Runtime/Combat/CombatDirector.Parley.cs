using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The talk before a fight: people who speak to Malik first hold their attack until the talk is over, or until he strikes. So a new
    /// player can read what is said without being shot meanwhile. They still come closer and take their places.
    /// </summary>
    public sealed partial class CombatDirector
    {
        private static float _parleySince = -1f;
        private static int _parleyShots;

        /// <summary>A talk of the story begins.</summary>
        public static void BeginParley()
        {
            _parleySince = Time.time;
            _parleyShots = Game.Player != null && Game.Player.Weapons != null ? Game.Player.Weapons.ShotsFired : 0;
        }

        /// <summary>The talk is over, was skipped or was broken off.</summary>
        public static void EndParley() { _parleySince = -1f; }

        /// <summary>True while everybody holds the attack on the player.</summary>
        public static bool Parley
        {
            get
            {
                if (_parleySince < 0f) return false;
                bool talk = Game.Missions != null && Game.Missions.Active != null && Game.Missions.Active.Now.Kind == StepKind.Talk;
                if (!talk || Struck()) _parleySince = -1f;
                return _parleySince >= 0f;
            }
        }

        /// <summary>Malik fired, or somebody was hurt by him, since the talk began.</summary>
        private static bool Struck()
        {
            PlayerController p = Game.Player;
            if (p == null || (p.Weapons != null && p.Weapons.ShotsFired != _parleyShots)) return true;
            for (int i = 0; i < NpcController.All.Count; i++)
            {
                NpcController n = NpcController.All[i];
                if (n != null && n.Health != null && n.Health.LastDamageTime > _parleySince && n.Health.LastAttacker == p.gameObject) return true;
            }
            return false;
        }
    }
}
