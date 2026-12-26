using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The ways into a clash in an ordinary fight. FIST: every crystal blow of an enemy shows a short glint on his fist
    /// before it lands; a blow of the player's hands that strikes at him round that glint locks fists. BEAM: the Twin Beam
    /// and a caster's beam that point at each other lock where they meet, and a caster who sees the Twin Beam come at him
    /// answers with his own. Not more than one clash in nine seconds, captains and champions always.
    /// </summary>
    public sealed partial class CrewBattle
    {
        private const int GlintCap = 4;
        private const float GlintSeconds = 0.3f, FistReach = 3.2f;

        private readonly NpcController[] _glintOn = new NpcController[GlintCap];
        private readonly float[] _glintAt = new float[GlintCap];
        private BattleFx.MomentSheet _glints;
        private int _glintNext;

        private void TickWays(PlayerController p)
        {
            if (GameTime.Paused || p == null || p.IsDead || p.Combat == null || p.InVehicle || p.IsRagdolled) { HideGlints(); return; }
            DifficultyLevel d = Settings.Difficulty;
            bool rested = Time.time - _lastClashAt >= ClashRules.Rest, open = !GInput.GameplayBlocked;
            bool blow = open && p.Combat.HandBlowLive;
            Vector3 from = Vector3.zero, way = Vector3.forward;
            bool beam = open && ArmWeapons.Instance != null && ArmWeapons.Instance.ClashBeam(p, out from, out way);
            Vector3 me = p.ChestPosition, ahead = p.transform.forward;
            for (int i = 0; i < NpcController.All.Count; i++)
            {
                NpcController n = NpcController.All[i];
                if (n == null || !n.FightsWithCrystal || n.IsDead) continue;
                Vector3 to = n.ChestPosition - me;
                float far = to.magnitude;
                if (far > 20f) continue;
                bool may = rested || n.ClashAlways;
                float lands;
                if (n.ClashBlow(out lands))
                {
                    // The glint is a promise: strike now and the fists meet. So it only shows when a clash may begin.
                    if (may && n.ClashGlintDue(lands)) Glint(n);
                    if (blow && may && far < FistReach && Vector3.Angle(ahead, MathUtil.Flat(to)) < 70f && ClashRules.FistMeets(lands, d) && BeginWith(p, n, ClashKind.Fist)) break;
                }
                if (!beam || n.CrewKind != CrewKind.Caster) continue;
                float mine = Vector3.Angle(way, n.ChestPosition - from);
                if (mine > ClashRules.BeamAngle || far > ClashRules.BeamReach) continue;
                Vector3 theirFrom, theirWay;
                if (!n.ClashBeamOn(out theirFrom, out theirWay)) n.ClashSeesBeam(ClashRules.BeamAnswer(d));
                else if (may && ClashRules.BeamsMeet(mine, Vector3.Angle(theirWay, from - theirFrom), far) && BeginWith(p, n, ClashKind.Beam)) break;
            }
            PaintGlints();
        }

        private static bool BeginWith(PlayerController p, NpcController n, ClashKind kind)
        {
            float charge = kind == ClashKind.Fist ? p.Combat.Charged : 0f;
            if (!BeginKind(n, n.CrewFamily, charge, kind == ClashKind.Beam ? n.CrewHand : n.ClashFist, n.ClashOver, kind)) return false;
            n.ClashGrab();
            if (kind == ClashKind.Beam && ArmWeapons.Instance != null) ArmWeapons.Instance.ClashTookBeam();
            return true;
        }

        /// <summary>
        /// Game seconds until the middle of the window in which a blow of his hands would lock fists with the nearest crew
        /// enemy whose crystal blow is on its way. 99 and null when there is none, when the nine seconds between two
        /// clashes are not over, or when that blow cannot clash.
        /// </summary>
        public static float FistClashIn(out NpcController who)
        {
            who = null;
            CrewBattle b = Instance;
            PlayerController p = Game.Player;
            if (b == null || b._with != null || p == null || p.IsDead || p.Combat == null) return 99f;
            bool rested = Time.time - b._lastClashAt >= ClashRules.Rest;
            float best = 99f, near = FistReach * FistReach;
            for (int i = 0; i < NpcController.All.Count; i++)
            {
                NpcController n = NpcController.All[i];
                if (n == null || !n.FightsWithCrystal || n.IsDead || !rested && !n.ClashAlways) continue;
                float sqr = (n.ChestPosition - p.ChestPosition).sqrMagnitude, lands;
                if (sqr >= near || !n.ClashBlow(out lands)) continue;
                float middle = ClashRules.FistMiddle(lands, Settings.Difficulty);
                if (middle >= 99f) continue;
                near = sqr;
                best = middle;
                who = n;
            }
            return best;
        }

        /// <summary>
        /// For looking at it: starts a clash at once with the nearest crew enemy (fist: within 6 m, beam: within 16 m),
        /// whatever he is doing and without the nine seconds. False when there is nobody.
        /// </summary>
        public static bool DebugClash(bool beam)
        {
            PlayerController p = Game.Player;
            if (Instance == null || p == null || p.Combat == null) return false;
            NpcController pick = null;
            float near = beam ? ClashRules.BeamReach : 6f;
            for (int i = 0; i < NpcController.All.Count; i++)
            {
                NpcController n = NpcController.All[i];
                if (n == null || !n.FightsWithCrystal || n.IsDead || n.IsRagdolled) continue;
                float far = Vector3.Distance(n.transform.position, p.transform.position);
                if (far >= near) continue;
                near = far;
                pick = n;
            }
            return pick != null && BeginWith(p, pick, beam ? ClashKind.Beam : ClashKind.Fist);
        }

        // ------------------------------------------------------------------ the glint on an enemy's fist

        private void Glint(NpcController n)
        {
            _glintOn[_glintNext] = n;
            _glintAt[_glintNext] = Time.time;
            _glintNext = (_glintNext + 1) % GlintCap;
            BattleSounds.Play(BattleSounds.Clip.ParryRing, n.CrewFamily, n.ChestPosition, 0.35f, 1.5f);
        }

        private void HideGlints()
        {
            for (int i = 0; i < GlintCap; i++) _glintOn[i] = null;
            if (_glints != null && _glints.Render != null) _glints.Hide();
        }

        /// <summary>
        /// A hard four pointed star on the fist, in the enemy's family with a dark edge: it snaps open and is gone in 0.3 s.
        /// All glints are one painted sheet (one draw call, nothing made while it runs).
        /// </summary>
        private void PaintGlints()
        {
            bool any = false;
            for (int i = 0; i < GlintCap; i++)
            {
                NpcController n = _glintOn[i];
                if (n == null) continue;
                if (n.IsDead || Time.time - _glintAt[i] > GlintSeconds) { _glintOn[i] = null; continue; }
                any = true;
            }
            if (!any)
            {
                if (_glints != null && _glints.Render != null) _glints.Hide();
                return;
            }
            if (_glints == null || _glints.Render == null)
            {
                if (BattleFx.Root == null) return;
                _glints = new BattleFx.MomentSheet(BattleFx.Root);
            }
            bool begun = false;
            for (int i = 0; i < GlintCap; i++)
            {
                NpcController n = _glintOn[i];
                if (n == null) continue;
                Vector3 fist = n.ClashFist();
                if (!begun) { _glints.Begin(fist); begun = true; }
                float u = Mathf.Clamp01((Time.time - _glintAt[i]) / GlintSeconds), open = Mathf.Clamp01(u / 0.25f), fade = 1f - u * u;
                float size = (BattleFx.Calm ? 0.22f : 0.3f) * (0.4f + 0.6f * open);
                Vector3 toEye = _glints.Eye - fist;
                Vector3 c = fist + (toEye.sqrMagnitude < 1e-6f ? Vector3.up : toEye.normalized) * 0.12f;
                Color tint = BattleFx.Tint(n.CrewFamily);
                Color32 dark = _glints.Dark(0.85f * fade), ink = _glints.Ink(tint, 1.5f, fade);
                for (int k = 0; k < 4; k++)
                {
                    // Long up and down, shorter to the sides: a glint, not a ball.
                    float a = k * 1.5708f + 0.2f, reach = size * ((k & 1) == 0 ? 1f : 0.6f);
                    Vector3 dir = _glints.Right * Mathf.Cos(a) + _glints.Up * Mathf.Sin(a);
                    _glints.Kite(c - dir * 0.02f, dir, reach * 1.12f, size * 0.3f, dark, dark);
                    _glints.Kite(c, dir, reach, size * 0.15f, ink, ink);
                }
            }
            if (begun) _glints.End();
        }
    }
}
