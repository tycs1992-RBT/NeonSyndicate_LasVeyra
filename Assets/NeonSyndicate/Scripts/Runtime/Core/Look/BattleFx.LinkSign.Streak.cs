using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The broad streak that says that one blow has run into the next one: at the instant the second move begins it stands there whole,
    /// from the place where the first blow fell into the second one, in the colour of his hands. Pointed at both ends, a dark edge, a
    /// bright core; after a third of a second its tail has run after its head.
    /// </summary>
    public static partial class LinkSign
    {
        private const int StreakParts = 18;

        private static WarFamily _streakForm;
        private static Vector3 _streakFrom, _streakTo;
        private static CharacterBase _streakWho;
        private static PlayerController _streakP;
        private static int _streakLink;
        private static float _streakAt = -999f, _streakFloor;
        private static readonly float[] _thick = new float[24];

        /// <summary>Seconds since the last streak began, for whoever wants to photograph it (a large number while there was none).</summary>
        public static float StreakAge { get { return Time.time - _streakAt; } }

        private static void ResetStreak()
        {
            _streakWho = null;
            _streakP = null;
            _streakAt = -999f;
        }

        /// <summary>The second move begins now: from the place of the first blow into the second one.</summary>
        private static void StartStreak(ref Mark m, int link)
        {
            if (m.P == null) return;
            _streakForm = m.F;
            _streakP = m.P;
            _streakWho = m.Who;
            _streakLink = link;
            _streakAt = Time.time;
            _streakFloor = m.P.transform.position.y;
            _streakFrom = link == LinkRules.Pound ? SeedAside(m.P.ChestPosition, m.Last) : m.First;
            // The uppercut met him where he stood; when the sign opened he was up in the air already.
            if (link == LinkRules.Giant) _streakFrom.y = Mathf.Min(_streakFrom.y, m.P.ChestPosition.y - 0.15f);
            _streakTo = m.Who != null ? m.Who.ChestPosition : ArmWeapons.HandPoint(m.P, false);
            if (_streakFrom.sqrMagnitude < 0.01f) _streakFrom = _streakTo;
            Wake();
        }

        /// <summary>The seed of his clap that lies furthest to the open side of the picture, but still in it: from there the light comes into his fists.</summary>
        private static Vector3 SeedAside(Vector3 hero, Vector3 last)
        {
            Vector3 best = SeedsMiddle(last);
            float most = 0.4f;
            for (int i = 0; i < _seeds.Length; i++)
            {
                if (!_seeds[i].On || _seeds[i].Bursts >= 0f) continue;
                float aside = Vector3.Dot(_seeds[i].At - hero, _right);
                if (aside <= most || aside > 4.2f) continue;
                most = aside;
                best = _seeds[i].At + _seeds[i].Up * 0.35f;
            }
            return best;
        }

        private static bool DrawStreak()
        {
            float age = _now - _streakAt;
            if (age < 0f || age >= LinkRules.StreakSeconds || _streakP == null) return false;
            // It ends where the second blow falls: at the one it is about, and for the pound in the fists that come down.
            if (_streakLink == LinkRules.Pound || _streakWho == null) _streakTo = ArmWeapons.HandPoint(_streakP, false);
            else _streakTo = _streakWho.ChestPosition;
            StreakShape(_streakForm, _streakFrom, _streakTo, _streakP.ChestPosition, _streakFloor, age);
            return true;
        }

        /// <summary>The streak itself, from numbers only (the pictures made without the engine use it as well).</summary>
        private static void StreakShape(WarFamily f, Vector3 from, Vector3 to, Vector3 hero, float floor, float age)
        {
            Vector3 view = (to - _cam).normalized, flat = to - from;
            flat -= view * Vector3.Dot(flat, view);
            // Further away everything of it is larger, so that it stays as large on the picture.
            float scale = Mathf.Max(1f, (to - _cam).magnitude / 7f), least = LinkRules.StreakLong * scale;
            float side = Vector3.Dot((from + to) * 0.5f - hero, _right) < -0.35f * scale ? -1f : 1f, far = flat.magnitude;
            // Seen from behind him the two places can lie one behind the other. On the picture the streak is long all the same: it begins further out then.
            if (far < least)
            {
                Vector3 away = far > 0.6f ? flat * (-1f / far) : (_right * (0.94f * side) - _up * 0.34f);
                from += away * (least - far);
                far = least;
            }
            from.y = Mathf.Max(from.y, floor + 0.25f);
            // It swings out to the side where he does not stand, or his own back would hide it.
            float bow = Mathf.Lerp(0.95f, 0.5f, Mathf.Clamp01((far / scale - 1.5f) / 2.5f)) * scale, calm = Calm ? 0.65f : 1f;
            Vector3 mid = (from + to) * 0.5f + (_right * side + _up * 0.4f) * (bow * 2f);
            float tail = LinkRules.StreakTail(age), fade = LinkRules.StreakFade(age), depth = (hero - _cam).magnitude + 0.5f;
            for (int i = 0; i <= StreakParts; i++)
            {
                float v = i / (float)StreakParts, u = Mathf.Lerp(tail, 1f, v), w = 1f - u;
                Vector3 at = from * (w * w) + mid * (2f * u * w) + to * (u * u);
                if (f == WarFamily.Storm && i > 1 && i < StreakParts - 1) at += (_right * 0.6f + _up) * ((i & 1) == 0 ? 0.09f : -0.09f);
                // Drawn no further away than he himself stands: nothing that burns there hides it, and on the picture it stays where it is.
                float d = (at - _cam).magnitude, near = d > depth ? depth / d : 1f;
                _path[i] = _cam + (at - _cam) * near;
                _thick[i] = LinkRules.StreakBroad(v) * scale * near * calm;
            }
            Color hot = HandFistRules.Edge(f), full = HandFistRules.Light(f) * 0.72f, dark = HandFistRules.Body(f);
            float rough = f == WarFamily.Glass ? 0.10f : 0.34f;
            Band(true, 1.75f, 0.10f, rough, Fade(dark, fade));
            Band(false, 1f, 0f, rough * 0.7f, Fade(full, fade));
            Band(false, 0.38f, 0f, 0f, Fade(hot, fade));
            // Splinters of the crystal fly along both sides of it, so one sees which way it goes.
            int n = Calm ? 3 : 8;
            for (int i = 0; i < n; i++)
            {
                int k = 2 + (i * 5) % (StreakParts - 4);
                Vector3 way = (_path[k + 2] - _path[k]).normalized, off = Vector3.Cross(way, _path[k] - _cam).normalized * ((i & 1) == 0 ? 1f : -1f);
                float size = Mathf.Max(0.3f, _thick[k] / LinkRules.StreakWide);
                Vector3 root = _path[k] + off * (_thick[k] * 0.62f);
                Thorn(f, root, root + (way * 0.44f + off * 0.13f) * size, 0.12f * size, fade);
            }
            // The place where the first blow fell burns once more.
            DrawHand(f, _path[0], (1f - age / LinkRules.StreakSeconds) * 1.2f, 0f);
        }

        /// <summary>One layer of the streak along the path: a share of its breadth, a fixed rim more on each side, and how rough its edge is.</summary>
        private static void Band(bool dark, float share, float rim, float rough, Color c)
        {
            Vector3 oldA = Vector3.zero, oldB = Vector3.zero;
            for (int i = 0; i <= StreakParts; i++)
            {
                Vector3 way = _path[Mathf.Min(StreakParts, i + 1)] - _path[Mathf.Max(0, i - 1)], side = Vector3.Cross(way, _path[i] - _cam);
                side = side.sqrMagnitude < 1e-8f ? _right : side.normalized;
                float half = _thick[i] * 0.5f * share + (i == 0 || i == StreakParts ? 0f : rim * 0.5f * Mathf.Min(1f, _thick[i] * 8f));
                Vector3 a = _path[i] - side * (half * (1f + rough * (Rnd(i * 1.7f + 0.3f) - 0.4f))), b = _path[i] + side * (half * (1f + rough * (Rnd(i * 2.9f + 4.1f) - 0.4f)));
                if (i > 0) Quad(dark, oldA, oldB, b, a, c, c, c, c, Face);
                oldA = a;
                oldB = b;
            }
        }
    }
}
