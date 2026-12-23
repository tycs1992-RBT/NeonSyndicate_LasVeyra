using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Lets a Sunderheart blast count as a weak point hit. The orb bursts a moment after it lands, and the blast used to
    /// strike the middle of the body, so a clean hit on a core or a head never counted. This remembers where on the body the
    /// orb landed (it moves with the bone it hit) and marks the one hit that belongs to it. Bodies that are only near the
    /// blast never count.
    /// </summary>
    public static class LookGunBlast
    {
        private struct Landing
        {
            public int Shot;
            public Transform On;
            public Vector3 Local;
        }

        private static readonly Landing[] _landings = new Landing[8];
        private static int _next;

        /// <summary>True while the damage of the body the orb struck is being dealt.</summary>
        public static bool Direct { get; private set; }

        /// <summary>Clears everything (chained from LookGunFx.ResetStatics).</summary>
        public static void ResetStatics()
        {
            for (int i = 0; i < _landings.Length; i++) _landings[i] = new Landing();
            _next = 0;
            Direct = false;
        }

        /// <summary>An orb landed on a living body.</summary>
        public static void Land(int shot, Collider on, Vector3 at)
        {
            if (on == null) return;
            _landings[_next] = new Landing { Shot = shot, On = on.transform, Local = on.transform.InverseTransformPoint(at) };
            _next = (_next + 1) % _landings.Length;
        }

        /// <summary>The damage of the struck body begins: returns where the orb sits on it now.</summary>
        public static Vector3 Begin(int shot, Vector3 fallback)
        {
            Direct = true;
            for (int i = 0; i < _landings.Length; i++)
            {
                if (_landings[i].Shot != shot || _landings[i].On == null) continue;
                return _landings[i].On.TransformPoint(_landings[i].Local);
            }
            return fallback;
        }

        /// <summary>The damage of the struck body is done.</summary>
        public static void End()
        {
            Direct = false;
        }

        /// <summary>True for the one hit of a blast that may count as a weak point hit.</summary>
        public static bool Counts(DamageInfo info)
        {
            return Direct && info.Type == DamageType.Explosion && info.Focus04N == CrystalBehavior.Sunderheart;
        }

        /// <summary>True when that hit landed on a person's head without a helmet (a beast asks its own weak points).</summary>
        public static bool OnHead(DamageInfo info, CharacterHealth h)
        {
            if (h == null || info.Headshot || !Counts(info) || h.Owner is Creature) return false;
            if (h.Plates != null && h.Plates.Intact(ArmorPiece.Helmet)) return false;
            return info.Point.y > h.transform.position.y + h.HeadHeight;
        }
    }
}
