using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The crown of a clash and the fan of a parry. The crown is two half rings of real splinters, one of each family, that
    /// stand where the streams meet and lean towards the loser; the seam and the chevrons are painted in the winner's colour
    /// (never white). The fan of a parry is painted: eight thin shards and a thin ring in both colours.
    /// </summary>
    public static partial class BattleFx
    {
        /// <summary>One half of the crown: splinters round the way (z), splayed outwards and a little forwards. Made once and kept.</summary>
        internal static Mesh ClashCrownMesh(WarFamily f)
        {
            return Kept("clash crown " + (int)f, () =>
            {
                List<Vector3> p = new List<Vector3>(), n = new List<Vector3>();
                List<int> t = new List<int>();
                float thick = f == WarFamily.Ember ? 0.058f : f == WarFamily.Storm ? 0.038f : f == WarFamily.Void ? 0.085f : 0.050f;
                float longer = f == WarFamily.Void ? 0.85f : f == WarFamily.Storm ? 1.15f : 1f;
                int salt = 57 + (int)f * 7;
                for (int k = 0; k < ClashCrownRules.Splinters; k++)
                {
                    float a = k * Mathf.PI * 2f / ClashCrownRules.Splinters + 0.2f;
                    Vector3 out1 = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                    Vector3 d = (out1 + Vector3.forward * 0.42f).normalized;
                    LookGear.Shard(p, n, t, out1 * 0.07f, d, thick, (0.36f + 0.14f * Hash(k, salt)) * longer, a);
                }
                Mesh mesh = Bake(p, n, t);
                mesh.name = "Clash crown " + f;
                return mesh;
            });
        }

        /// <summary>Stands one half of the crown at the meeting point. look looks from me to them; side 1 is my half.</summary>
        internal static void CrownHalf(MeshRenderer r, Vector3 meet, Quaternion look, float balance, int side, float grown, float kick, float turn)
        {
            if (r == null) return;
            if (grown <= 0.01f) { r.enabled = false; return; }
            float size = ClashCrownRules.Size(balance, side) * grown * (1f + 0.15f * kick);
            r.transform.SetPositionAndRotation(meet, look * Quaternion.AngleAxis(turn * 0.4f * side + (side < 0 ? 20f : 0f), Vector3.forward));
            r.transform.localScale = new Vector3(size, size, size * ClashCrownRules.Sweep(balance, side));
            r.enabled = true;
        }

        /// <summary>The painted part of the crown: a short seam and the chevrons that march towards the loser, in the winner's colour.</summary>
        internal static void CrownPaint(MomentSheet sheet, WarFamily mine, WarFamily theirs, Vector3 meet, Vector3 way, float balance, float grown, float kick, float age)
        {
            Vector3 toEye = sheet.Eye - meet;
            Vector3 across = Vector3.Cross(way, toEye);
            across = across.sqrMagnitude < 1e-6f ? Vector3.up : across.normalized;
            toEye = toEye.sqrMagnitude < 1e-6f ? Vector3.up : toEye.normalized;
            WarFamily lead = balance >= 0f ? mine : theirs;
            Vector3 push = balance >= 0f ? way : -way;
            float front = (0.16f + 0.08f * kick) * grown;
            sheet.Hard(meet - across * front, meet + across * front, 0.012f, Tint(lead), 1f, 1f);
            int marks = ClashCrownRules.Chevrons(balance);
            for (int k = 0; k < marks; k++)
            {
                // In front of the stream, so the crystal does not hide them.
                Vector3 tip = meet + push * ClashCrownRules.ChevronAt(k, age) + toEye * 0.32f;
                float arm = (0.36f - 0.05f * k) * grown;
                Color32 dark = sheet.Dark(0.8f), ink = sheet.Ink(Tint(lead), 1f, 0.95f - 0.2f * k);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 end = tip - push * arm + across * (arm * s);
                    sheet.Line(tip, end, 0.11f, 0.05f, dark, dark);
                    sheet.Line(tip, end, 0.065f, 0.022f, ink, ink);
                }
            }
        }

        /// <summary>
        /// The fan of a parry at the point of contact: eight thin shards by turns in my colour and in the enemy's, snapping open
        /// away from the enemy, and a thin ring, one half in each colour. Gone after ParryFanRules.Seconds.
        /// </summary>
        internal static void ParryFan(MomentSheet sheet, Vector3 at, Vector3 toEnemy, WarFamily theirs, float size, float t)
        {
            float alpha = ParryFanRules.Alpha(t);
            if (alpha <= 0f) return;
            float open = ParryFanRules.Open(t), mid = sheet.Angle(toEnemy) + Mathf.PI;
            for (int k = 0; k < ParryFanRules.Shards; k++)
            {
                WarFamily f = ParryFanRules.Mine(k) ? Mine : theirs;
                float a = mid + ParryFanRules.Angle(k) * Mathf.Deg2Rad * open;
                Vector3 d = sheet.Right * Mathf.Cos(a) + sheet.Up * Mathf.Sin(a);
                float reach = ParryFanRules.Length(k) * size * (0.3f + 0.7f * open);
                Color32 dark = sheet.Dark(0.75f * alpha), body = sheet.Ink(Tint(f), 1f, alpha), tip = sheet.Ink(Tint(f), 0.7f, alpha);
                sheet.Kite(at - d * 0.02f, d, reach * 1.05f, ParryFanRules.Wide * 2.2f * size, dark, dark);
                sheet.Kite(at, d, reach, ParryFanRules.Wide * size, body, tip);
            }
            float ring = ParryFanRules.Ring(t) * size;
            sheet.Arc(theirs, at, ring, mid - 1.5708f, mid + 1.5708f, 0.014f * size, 1f, alpha, 10);
            sheet.Arc(Mine, at, ring, mid + 1.5708f, mid + 4.7124f, 0.014f * size, 1f, alpha, 10);
        }
    }
}
