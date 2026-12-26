using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The pane of a guard: while Malik holds his guard with the gauntlets on, a pane of his off hand's crystal hangs in
    /// front of his forearm, 0.8 m wide and 1.1 m high, bent a little around him so it has depth from the side. Its face is
    /// all but clear, its edge thin and bright with a dark line outside, and each family has its own pane: Ember a slab with
    /// glowing cracks, Storm a lattice of needles, Void a black plate with a violet rim, Glass a clear pane with a glint.
    /// A blow on it: a ring of cracks runs out from the point of the hit for a quarter second and the pane is pushed back a
    /// hand's width and springs. One painted sheet, one draw call, nothing while no guard is held or a caught bolt sits in his palm.
    /// </summary>
    public static partial class BattleFx
    {
        private const int GuardPaneCap = 2;
        /// <summary>The pane is a piece of a tube of this radius, 35 degrees to each side.</summary>
        private const float PaneRadius = 0.6974f, PaneAngle = 0.6109f;

        private static readonly GuardPane[] _panes = new GuardPane[GuardPaneCap];
        private static float _guardDemoUntil = -9f, _guardDemoHit = -9f;
        private static WarFamily _guardDemoFamily;
        private static int _guardStruckFrame = -1;

        private static void ResetGuard()
        {
            for (int i = 0; i < GuardPaneCap; i++) _panes[i] = null;
            _guardDemoUntil = -9f;
            _guardDemoHit = -9f;
            _guardStruckFrame = -1;
        }

        private static GuardPane Pane(int i)
        {
            if (_panes[i] == null || _panes[i].Sheet == null || _panes[i].Sheet.Render == null) _panes[i] = new GuardPane { Sheet = new MomentSheet(Root) };
            return _panes[i];
        }

        /// <summary>Shows the guard on Malik for a picture: pane and pose for these seconds, with one blow on the pane after hitAfter seconds.</summary>
        private static void GuardDemo(WarFamily f, float seconds, float hitAfter)
        {
            _guardDemoUntil = Time.unscaledTime + seconds;
            _guardDemoHit = Time.unscaledTime + hitAfter;
            _guardDemoFamily = f;
        }

        /// <summary>
        /// A blow lands on a guard at this point: the cracks and the push on the pane he holds, or, where nobody holds one
        /// (a stranger, a picture), a pane of its own for a moment.
        /// </summary>
        private static void GuardHit(Vector3 at, Vector3 back, WarFamily attack, float size)
        {
            if (Root == null) return;
            _guardStruckFrame = Time.frameCount;
            GuardPane held = _panes[0];
            GuardPane p;
            if (held != null && held.Grow > 0.05f && (held.Centre - at).sqrMagnitude < 4f) p = held;
            else
            {
                p = Pane(1);
                p.Family = Mine;
                p.Centre = at;
                p.Facing = new Vector3(back.x, 0f, back.z).sqrMagnitude > 1e-4f ? new Vector3(back.x, 0f, back.z).normalized : Vector3.forward;
                p.Left = AnswerFeel.GuardSpringSeconds;
                p.Size = Mathf.Clamp(size, 0.4f, 1.5f);
            }
            Vector3 right = new Vector3(p.Facing.z, 0f, -p.Facing.x), off = at - p.Centre;
            p.HitX = Mathf.Clamp(Vector3.Dot(off, right), -0.3f, 0.3f);
            p.HitY = Mathf.Clamp(off.y, -0.38f, 0.38f);
            p.HitAge = 0f;
            p.HitFamily = attack;
            p.Seed++;
            Vector3 on = p.Centre + right * p.HitX + Vector3.up * p.HitY;
            Shards(attack, on + p.Facing * 0.08f, p.Facing + Vector3.up * 0.3f, 4f, 0.9f, 0.07f * size, 0.45f, 4);
            Motes(attack, on + p.Facing * 0.08f, p.Facing, 3f, 1f, 0.04f * size, 0.3f, 3);
        }

        /// <summary>A guard was struck and no look named the point (a late guard): the pane he holds cracks in its middle.</summary>
        private static void GuardStruck(WarFamily attack)
        {
            if (Time.frameCount == _guardStruckFrame) return;
            GuardPane held = _panes[0];
            if (held == null || held.Grow <= 0.05f) return;
            GuardHit(held.Centre + Vector3.up * 0.1f, held.Facing, attack, 1f);
        }

        private static void StepGuard(float dt)
        {
            PlayerController player = Game.Player;
            float now = Time.unscaledTime;
            bool demo = now < _guardDemoUntil;
            bool on = player != null && !player.IsDead && player.Rig != null && player.Rig.ForearmL != null && player.Rig.HandL != null
                && (demo || (player.Combat != null && player.Combat.Guarding && player.Combat.GauntletsOn && ArmWeapons.CaughtBolts == 0));
            GuardPane p = _panes[0];
            if (on)
            {
                p = Pane(0);
                Vector3 ahead = new Vector3(player.transform.forward.x, 0f, player.transform.forward.z);
                ahead = ahead.sqrMagnitude < 1e-4f ? Vector3.forward : ahead.normalized;
                Vector3 want = (player.Rig.ForearmL.position + player.Rig.HandL.position) * 0.5f + ahead * 0.2f;
                // The pane hangs level with the chest however the arm shakes.
                want.y = Mathf.Lerp(want.y, player.ChestPosition.y, 0.5f);
                if (p.Grow <= 0.001f) p.Centre = want;
                else p.Centre = Vector3.Lerp(p.Centre, want, 1f - Mathf.Exp(-30f * dt));
                p.Facing = ahead;
                p.Family = demo ? _guardDemoFamily : GauntletRules.Family(Gauntlets.Off);
                p.Size = 1f;
                p.Grow = Mathf.MoveTowards(p.Grow, 1f, dt / 0.08f);
                PoseHold(player, AnswerPose.Guard, 0f);
                if (demo && _guardDemoHit > 0f && now >= _guardDemoHit)
                {
                    _guardDemoHit = -9f;
                    GuardHit(p.Centre + Vector3.up * 0.12f + new Vector3(ahead.z, 0f, -ahead.x) * 0.08f, ahead, (WarFamily)(((int)_guardDemoFamily + 1) & 3), 1f);
                }
            }
            else if (p != null && p.Grow > 0f)
            {
                p.Grow = Mathf.MoveTowards(p.Grow, 0f, dt / 0.12f);
                if (player != null) PoseRelease(player, AnswerPose.Guard);
            }
            if (p != null) p.Step(dt);

            GuardPane loose = _panes[1];
            if (loose == null) return;
            if (loose.Left > 0f)
            {
                loose.Left -= dt;
                loose.Grow = Mathf.MoveTowards(loose.Grow, loose.Left > 0.12f ? 1f : 0f, dt / 0.08f);
            }
            else loose.Grow = Mathf.MoveTowards(loose.Grow, 0f, dt / 0.12f);
            loose.Step(dt);
        }

        /// <summary>One pane of a guard and what a blow does to it.</summary>
        internal sealed class GuardPane
        {
            public MomentSheet Sheet;
            public WarFamily Family, HitFamily;
            public Vector3 Centre, Facing = Vector3.forward;
            /// <summary>0 gone to 1 fully there; seconds a loose pane still stays; seconds since the last blow (negative: none).</summary>
            public float Grow, Left, HitAge = -1f, Size = 1f;
            /// <summary>Where the last blow landed on the pane, in metres from its middle.</summary>
            public float HitX, HitY;
            public int Seed;

            private float _age;

            public void Step(float dt)
            {
                if (Sheet == null || Sheet.Render == null) return;
                if (Grow <= 0.001f)
                {
                    Sheet.Hide();
                    HitAge = -1f;
                    return;
                }
                _age += dt;
                if (HitAge >= 0f)
                {
                    HitAge += dt;
                    if (HitAge > AnswerFeel.GuardSpringSeconds) HitAge = -1f;
                }
                Draw();
            }

            /// <summary>How high the pane reaches above (top) or below its middle at a place across it, as a share: each family has its own outline.</summary>
            private float Reach(float u, bool top)
            {
                float a = Mathf.Abs(u);
                switch (Family)
                {
                    case WarFamily.Ember: return 1f - 0.16f * u * u - 0.14f * Mathf.Max(0f, (top ? u : -u) - 0.1f);
                    case WarFamily.Storm: return 1f - 0.42f * a;
                    case WarFamily.Void: return a > 0.5f ? 1f - 0.34f * (a - 0.5f) : 1f;
                    default: return 1f - 0.5f * Mathf.Max(0f, a - 0.5f);
                }
            }

            /// <summary>A point of the pane: u across (-1 left edge to 1 right edge), v up (-1 to 1 of the full height).</summary>
            private Vector3 At(Vector3 right, float push, float u, float v)
            {
                float th = u * PaneAngle, k = Grow * Size;
                return Centre + right * (PaneRadius * Mathf.Sin(th) * k) + Facing * (PaneRadius * (Mathf.Cos(th) - 1f) * k - push) + Vector3.up * (v * AnswerFeel.GuardTall * 0.5f * k);
            }

            /// <summary>The same from metres on the pane, kept inside its outline.</summary>
            private Vector3 On(Vector3 right, float push, float x, float y)
            {
                float u = Mathf.Clamp(x / (AnswerFeel.GuardWide * 0.5f), -0.97f, 0.97f), v = y / (AnswerFeel.GuardTall * 0.5f);
                v = Mathf.Clamp(v, -Reach(u, false) * 0.96f, Reach(u, true) * 0.96f);
                return At(right, push, u, v);
            }

            private void Draw()
            {
                MomentSheet s = Sheet;
                s.Begin(Centre);
                WarFamily f = Family;
                Vector3 right = new Vector3(Facing.z, 0f, -Facing.x);
                float push = HitAge >= 0f ? AnswerFeel.GuardSpring(HitAge) : 0f, show = Mathf.Clamp01(Grow * 1.5f);
                Color tint = BattleFx.Tint(f), hot = BattleFx.Hot(f);
                // The edge keeps the colour of the family (a hot edge is only white by day).
                Color edge = f == WarFamily.Ember ? new Color(1f, 0.42f, 0.06f) : f == WarFamily.Storm ? new Color(0.1f, 0.8f, 0.78f) : f == WarFamily.Void ? tint : new Color(0.45f, 0.75f, 1f);
                const float edgeLit = 1f;
                const int cols = 4;

                // The face: all but clear (Void: a black plate).
                float faceA = AnswerFeel.GuardFace * show;
                // A deep tone of the family at a quarter cover, never white: what is bright in a pane is its edge, its
                // lattice and its cracks.
                Color32 face = f == WarFamily.Void ? s.Dark(0.62f * show) : s.Ink(edge, 0.4f, faceA);
                Color32 sheen = f == WarFamily.Glass ? s.Ink(edge, 0.75f, faceA * 1.4f) : face;
                for (int i = 0; i < cols; i++)
                {
                    float u0 = -1f + 2f * i / cols, u1 = -1f + 2f * (i + 1) / cols;
                    s.Quad(At(right, push, u0, -Reach(u0, false)), At(right, push, u0, Reach(u0, true)), At(right, push, u1, Reach(u1, true)), At(right, push, u1, -Reach(u1, false)), face, sheen, face, face);
                }

                // What is in the pane.
                if (f == WarFamily.Ember)
                {
                    // Cracks that glow from below, as in a slab off the fire.
                    float pulse = 0.8f + 0.2f * Mathf.Sin(_age * 9f);
                    for (int k = 0; k < 5; k++)
                    {
                        float x = (-0.3f + 0.15f * k + 0.05f * (Hash(k, 21) - 0.5f)), y = -0.5f;
                        Vector3 was = On(right, push, x, y);
                        for (int j = 1; j <= 3; j++)
                        {
                            x += (Hash(k * 4 + j, 22) - 0.5f) * 0.16f;
                            y += 0.2f + 0.16f * Hash(k * 4 + j, 23);
                            Vector3 p = On(right, push, x, y);
                            float w = 0.011f * (1f - (j - 1) / 3.5f);
                            s.Line(was, p, w * 2.2f, w * 1.8f, s.Dark(0.6f * show), s.Dark(0.6f * show));
                            s.Line(was, p, w, w * 0.6f, s.Ink(hot, pulse, show), s.Ink(tint, pulse, show));
                            was = p;
                        }
                    }
                }
                else if (f == WarFamily.Storm)
                {
                    // A lattice of needles: two sets that cross, each needle thin at both ends.
                    for (int k = 0; k < 14; k++)
                    {
                        bool lean = (k & 1) == 0;
                        float x = -0.34f + 0.68f * (k / 2) / 6f, tilt = lean ? 0.2f : -0.2f, flick = Hash(k, Mathf.FloorToInt(_age * 12f)) > 0.82f ? 1.6f : 1f;
                        Vector3 a = On(right, push, x - tilt, -0.5f), m = On(right, push, x, 0f), b = On(right, push, x + tilt, 0.5f);
                        Color32 c = s.Ink(edge, flick, 0.9f * show), thin = s.Ink(tint, 1f, 0.3f * show);
                        s.Line(a, m, 0.002f, 0.007f, thin, c);
                        s.Line(m, b, 0.007f, 0.002f, c, thin);
                    }
                }
                else if (f == WarFamily.Void)
                {
                    // Black stone: only a thin violet seam inside the rim, and it breathes.
                    float breath = 0.7f + 0.3f * Mathf.Sin(_age * 3f);
                    Color32 seam = s.Ink(hot, breath, 0.8f * show);
                    for (int i = 0; i < cols; i++)
                    {
                        float u0 = (-1f + 2f * i / cols) * 0.8f, u1 = (-1f + 2f * (i + 1) / cols) * 0.8f;
                        s.Line(At(right, push, u0, Reach(u0, true) * 0.82f), At(right, push, u1, Reach(u1, true) * 0.82f), 0.012f, 0.012f, seam, seam);
                        s.Line(At(right, push, u0, -Reach(u0, false) * 0.82f), At(right, push, u1, -Reach(u1, false) * 0.82f), 0.012f, 0.012f, seam, seam);
                    }
                }
                else
                {
                    // Clear glass: one glint that runs up across the pane, and a second faint one.
                    float run = Mathf.Repeat(_age * 0.45f, 1.4f) - 0.2f;
                    for (int k = 0; k < 2; k++)
                    {
                        float y = (run - 0.3f * k) * 1.0f - 0.5f;
                        Color32 g = s.Ink(edge, 1f, (k == 0 ? 0.6f : 0.35f) * show), none = s.Ink(edge, 1f, 0f);
                        s.Line(On(right, push, -0.36f, y - 0.14f), On(right, push, 0.36f, y + 0.14f), 0.03f, 0.03f, none, g);
                    }
                }

                // The edge: a dark line outside, the bright line of 0.02 m on it.
                float e = AnswerFeel.GuardEdge * 0.5f, outer = e * 2.2f;
                Color32 bright = s.Ink(edge, edgeLit, show), dark = s.Dark(0.85f * show);
                for (int pass = 0; pass < 2; pass++)
                {
                    float w = pass == 0 ? outer : e;
                    Color32 c = pass == 0 ? dark : bright;
                    for (int i = 0; i < cols; i++)
                    {
                        float u0 = -1f + 2f * i / cols, u1 = -1f + 2f * (i + 1) / cols;
                        s.Line(At(right, push, u0, Reach(u0, true)), At(right, push, u1, Reach(u1, true)), w, w, c, c);
                        s.Line(At(right, push, u0, -Reach(u0, false)), At(right, push, u1, -Reach(u1, false)), w, w, c, c);
                    }
                    s.Line(At(right, push, -1f, -Reach(-1f, false)), At(right, push, -1f, Reach(-1f, true)), w, w, c, c);
                    s.Line(At(right, push, 1f, -Reach(1f, false)), At(right, push, 1f, Reach(1f, true)), w, w, c, c);
                }

                // A blow: a ring of cracks runs out from the point of the hit, with spokes, in the colour of the attack.
                if (HitAge >= 0f && HitAge < AnswerFeel.GuardCrackSeconds)
                {
                    float ran = AnswerFeel.GuardCrack(HitAge), radius = 0.5f * ran, a = 1f - HitAge / AnswerFeel.GuardCrackSeconds;
                    Color crack = BattleFx.Tint(HitFamily);
                    const int n = 12;
                    Vector3 was = Vector3.zero;
                    for (int j = 0; j <= n; j++)
                    {
                        int jj = j % n;
                        float ang = jj * 6.2832f / n, r = radius * (0.78f + 0.44f * Hash(jj, Seed));
                        Vector3 p = On(right, push, HitX + Mathf.Cos(ang) * r, HitY + Mathf.Sin(ang) * r);
                        if (j > 0) s.Hard(was, p, 0.007f, crack, 1f, a);
                        if ((jj & 1) == 0 && j < n) s.Hard(On(right, push, HitX + Mathf.Cos(ang) * r * 0.2f, HitY + Mathf.Sin(ang) * r * 0.2f), p, 0.005f, crack, 1f, a);
                        was = p;
                    }
                    // The point itself: a small hard star.
                    Vector3 hit = On(right, push, HitX, HitY);
                    for (int k = 0; k < 4; k++)
                    {
                        float ang = k * 1.5708f + 0.6f;
                        Vector3 d = s.Right * Mathf.Cos(ang) + s.Up * Mathf.Sin(ang);
                        s.Kite(hit, d, 0.12f * (1f - ran * 0.5f), 0.025f, s.Ink(Color.white, 1f, a), s.Ink(BattleFx.Hot(HitFamily), 1f, a));
                    }
                }
                s.End();
            }
        }
    }
}
