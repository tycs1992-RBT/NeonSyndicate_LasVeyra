using UnityEngine;

namespace NeonSyndicate
{
    public static partial class FormPoseBook
    {
        /// <summary>
        /// Small writing help for the Void and Glass forms. A hand is not given as a point but as a direction from its own
        /// shoulder and a share of the arm's length, so "the arm is straight and points there" stays true whatever the body does
        /// in that key. The weapon rides the forearm, so the weapon's direction of a key is the forearm's direction.
        /// </summary>
        private static class KB
        {
            /// <summary>Upper arm and forearm of a body of unit height, and the longest line from shoulder to wrist.</summary>
            private const float Upper = 0.29f, Fore = 0.26f, Long = 0.55f;

            /// <summary>Where one arm goes: direction from the shoulder, share of the arm's length (1 = straight), side of the elbow.</summary>
            public struct Aim
            {
                public Vector3 Dir, Pole;
                public float Ext;
            }

            /// <summary>An arm with the usual elbow (down, out and a little back).</summary>
            public static Aim A(float x, float y, float z, float ext)
            {
                Aim a;
                a.Dir = new Vector3(x, y, z);
                a.Ext = ext;
                a.Pole = Vector3.zero;
                return a;
            }

            /// <summary>An arm with the side its elbow points to.</summary>
            public static Aim A(float x, float y, float z, float ext, float px, float py, float pz)
            {
                Aim a = A(x, y, z, ext);
                a.Pole = new Vector3(px, py, pz);
                return a;
            }

            /// <summary>A key in the space of his feet (he faces +Z).</summary>
            public static FormKey K(float yaw, float twist, float pitch, float drop, float step, float back, float wide, Aim r, Aim l)
            {
                return Make(yaw, twist, pitch, drop, step, back, wide, r, l);
            }

            /// <summary>A movement of three keys.</summary>
            public static FormMove M(FormKey wind, FormKey hit, FormKey end, float snap)
            {
                FormMove m;
                m.Set = true;
                m.Wind = wind;
                m.Hit = hit;
                m.End = end;
                m.Snap = Mathf.Clamp(snap, 0.35f, 1f);
                return m;
            }

            /// <summary>A movement whose hand passes a point halfway into the hit, so the blow is an arc and not a straight push.</summary>
            public static FormMove M(FormKey wind, FormKey hit, FormKey end, float snap, Aim mid)
            {
                float yaw = (wind.Yaw + hit.Yaw) * 0.5f, twist = (wind.Twist + hit.Twist) * 0.5f, pitch = (wind.Pitch + hit.Pitch) * 0.5f;
                Vector3 sh = Shoulder(1, yaw, twist, pitch, (wind.Drop + hit.Drop) * 0.5f, (wind.Step - wind.Back + hit.Step - hit.Back) * 0.5f);
                Vector3 pole = mid.Pole.sqrMagnitude < 1e-6f ? new Vector3(0.6f, -1f, -0.3f) : mid.Pole;
                hit.RMid = sh + Nrm(mid.Dir) * (Long * mid.Ext);
                hit.RBladeMid = ForearmWay(sh, hit.RMid, pole);
                hit.HasMid = true;
                return M(wind, hit, end, snap);
            }

            /// <summary>One pose held (the rest in a fight).</summary>
            public static FormMove Hold(FormKey k)
            {
                return M(k, k, k, 1f);
            }

            private static FormKey Make(float yaw, float twist, float pitch, float drop, float step, float back, float wide, Aim r, Aim l)
            {
                FormKey k = new FormKey();
                k.Yaw = yaw; k.Twist = twist; k.Pitch = pitch; k.Drop = drop; k.Step = step; k.Back = back; k.Wide = wide;
                Vector3 shR = Shoulder(1, yaw, twist, pitch, drop, step - back), shL = Shoulder(-1, yaw, twist, pitch, drop, step - back);
                k.RPole = r.Pole.sqrMagnitude < 1e-6f ? new Vector3(0.6f, -1f, -0.3f) : r.Pole;
                k.LPole = l.Pole.sqrMagnitude < 1e-6f ? new Vector3(-0.6f, -1f, -0.3f) : l.Pole;
                k.R = Clear(shR + Nrm(r.Dir) * (Long * r.Ext), yaw, twist, pitch, drop, step - back);
                k.L = Clear(shL + Nrm(l.Dir) * (Long * l.Ext), yaw, twist, pitch, drop, step - back);
                k.HasL = true;
                k.RBlade = ForearmWay(shR, k.R, k.RPole);
                k.REdge = Vector3.up;
                return k;
            }

            /// <summary>Where a shoulder is for these numbers of the body, as the pose solver builds it (hips, spine, chest).</summary>
            private static Vector3 Shoulder(int side, float yaw, float twist, float pitch, float drop, float lean)
            {
                Quaternion hips = QMath.AY(yaw);
                Quaternion spine = hips * (QMath.AX(pitch * 0.55f) * QMath.AY(twist * 0.45f));
                Quaternion chest = spine * (QMath.AX(pitch * 0.45f) * QMath.AY(twist * 0.55f));
                Vector3 pelvis = new Vector3(0f, 0.95f - drop - 0.02f, lean * 0.45f);
                return pelvis + hips * new Vector3(0f, 0.1f, 0f) + spine * new Vector3(0f, 0.24f, 0f) + chest * new Vector3(side < 0 ? -0.2f : 0.2f, 0.19f, 0f);
            }

            /// <summary>A hand that would sink into the body or the head is laid against it instead (a fist is about 0.05 thick).</summary>
            private static Vector3 Clear(Vector3 hand, float yaw, float twist, float pitch, float drop, float lean)
            {
                Quaternion hips = QMath.AY(yaw);
                Quaternion spine = hips * (QMath.AX(pitch * 0.55f) * QMath.AY(twist * 0.45f));
                Quaternion chest = spine * (QMath.AX(pitch * 0.45f) * QMath.AY(twist * 0.55f));
                Vector3 low = new Vector3(0f, 0.95f - drop - 0.02f, lean * 0.45f);
                Vector3 high = low + hips * new Vector3(0f, 0.1f, 0f) + spine * new Vector3(0f, 0.24f, 0f) + chest * new Vector3(0f, 0.25f, 0f);
                Vector3 along = high - low, front = chest * Vector3.forward;
                Vector3 near = low + along * Mathf.Clamp01(Vector3.Dot(hand - low, along) / along.sqrMagnitude);
                hand = Outside(hand, near, front, 0.15f);
                return Outside(hand, high + chest * new Vector3(0f, 0.09f, 0f) + new Vector3(0f, 0.1f, 0f), front, 0.155f);
            }

            private static Vector3 Outside(Vector3 hand, Vector3 middle, Vector3 front, float least)
            {
                Vector3 off = hand - middle;
                float d = off.magnitude;
                if (d >= least) return hand;
                Vector3 way = d > 0.03f ? Nrm(off / d + front * 0.35f) : front;
                return middle + way * least;
            }

            /// <summary>The way the forearm points when the hand is there and the elbow leans to the pole.</summary>
            private static Vector3 ForearmWay(Vector3 shoulder, Vector3 hand, Vector3 pole)
            {
                Vector3 to = hand - shoulder;
                float d = to.magnitude;
                if (d < 1e-4f) return Vector3.forward;
                Vector3 n = to / d;
                if (d >= Upper + Fore - 0.002f) return n;
                float a = (Upper * Upper - Fore * Fore + d * d) / (2f * d);
                float h = Mathf.Sqrt(Mathf.Max(0f, Upper * Upper - a * a));
                Vector3 p = pole - n * Vector3.Dot(pole, n);
                if (p.sqrMagnitude < 1e-6f) p = Vector3.down - n * Vector3.Dot(Vector3.down, n);
                Vector3 elbow = shoulder + n * a + Nrm(p) * h;
                return Nrm(hand - elbow);
            }

            private static Vector3 Nrm(Vector3 v)
            {
                float m = v.magnitude;
                return m < 1e-6f ? Vector3.forward : v / m;
            }
        }
    }
}
