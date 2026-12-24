using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// A braided cable of light between two points for a moment (the heavy blow of the whip): three thin strands wound
    /// around each other, never wider than BattleFxHitRules.CableWidth, each with a dark line under it, and a crack of
    /// forks where it ends. Drawn into the two meshes of the family effects: no draw call and no light of its own.
    /// </summary>
    public static partial class BattleFx
    {
        private const int CableCap = 4, CableSteps = 14;

        private struct FCable
        {
            public Vector3 A, B;
            public float Age, Life;
            public WarFamily F;
            public bool Live;
        }

        private static readonly FCable[] _cable = new FCable[CableCap];
        private static int _cableNext, _cableLive;

        private static void ResetCables()
        {
            for (int i = 0; i < CableCap; i++) _cable[i].Live = false;
            _cableNext = 0;
            _cableLive = 0;
        }

        /// <summary>
        /// A braided cable of light of a family from one point to another for some seconds, with a crack at its far end.
        /// It is thin on purpose: what it strikes stays visible.
        /// </summary>
        public static void Cable(WarFamily f, Vector3 from, Vector3 to, float seconds)
        {
            if (!FamilyReady()) return;
            if ((to - from).sqrMagnitude < 0.01f) return;
            CamNow();
            int i = _cableNext;
            _cableNext = (i + 1) % CableCap;
            _cable[i] = new FCable { Live = true, F = f, A = from, B = to, Life = Mathf.Clamp(seconds, 0.08f, 1f) };
            _famAwake = true;
            // The crack: a short bright core and a few forks that jump off the end.
            Vector3 way = (to - from).normalized, side, lift;
            HitFrame(way, out side, out lift);
            HitCore(f, to - way * 0.05f, 1f);
            int forks = FCalm ? 2 : 4;
            for (int k = 0; k < forks; k++)
            {
                float a = (k + FRnd(-0.3f, 0.3f)) * 6.2832f / forks;
                Vector3 d = (side * Mathf.Cos(a) + lift * Mathf.Sin(a) - way * FRnd(0.1f, 0.5f)).normalized;
                NewBolt(f, to, to + d * FRnd(0.35f, 0.6f), 0.016f, 0.06f, 0.14f, 0.04f, 4, false);
            }
        }

        private static void StepCables(float dt)
        {
            _cableLive = 0;
            for (int i = 0; i < CableCap; i++)
            {
                if (!_cable[i].Live) continue;
                FCable c = _cable[i];
                c.Age += dt;
                if (c.Age >= c.Life) { _cable[i].Live = false; continue; }
                _cable[i] = c;
                _cableLive++;
                Vector3 line = c.B - c.A;
                float len = line.magnitude, life = c.Age / c.Life;
                Vector3 dir = line / len, p1 = Vector3.Cross(dir, Vector3.up);
                if (p1.sqrMagnitude < 0.01f) p1 = Vector3.Cross(dir, Vector3.right);
                p1.Normalize();
                Vector3 p2 = Vector3.Cross(dir, p1);
                // It shoots out in the first fifth and thins away from the fist in the last third.
                float head = Mathf.Clamp01(life / 0.2f), tail = Mathf.Clamp01((life - 0.66f) / 0.34f), strong = 1f - tail * tail;
                Color edge = BattleFxHitRules.Edge(c.F), body = BattleFxHitRules.Body(c.F);
                if (c.F == WarFamily.Void) edge *= VoidGlow;
                for (int s = 0; s < BattleFxHitRules.CableStrands; s++)
                {
                    Vector3 last = c.A;
                    for (int k = 1; k <= CableSteps; k++)
                    {
                        float u = k / (float)CableSteps;
                        if (u > head) break;
                        Vector2 off = BattleFxHitRules.CableOffset(u, s, len, c.Age);
                        Vector3 to = c.A + line * u + p1 * off.x + p2 * off.y;
                        if (u > tail)
                        {
                            FLine(true, last, to, BattleFxHitRules.CableDark, BattleFxHitRules.CableDark, Tone(body, 0.7f * strong), Tone(body, 0.7f * strong));
                            FLine(false, last, to, BattleFxHitRules.CableLight, BattleFxHitRules.CableLight, Tone(edge, strong), Tone(edge, strong));
                        }
                        last = to;
                    }
                }
            }
        }
    }
}
