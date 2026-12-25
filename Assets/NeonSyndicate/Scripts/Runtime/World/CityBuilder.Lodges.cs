using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The timber of the Frost Wardens' lodges and their tower: posts, beams and braces over the plank walls, crossed gable
    /// boards with an ice crystal between them, tall warm windows, a framed door, a stone chimney and icicles at the eaves.
    /// Only drawn: every wall keeps the box it had.
    /// </summary>
    public sealed partial class CityBuilder
    {
        /// <summary>Dresses one lodge. ridge: the way its roof runs. face: the way its door looks.</summary>
        private void LodgeTimber(Vector3 foot, Quaternion ridge, float length, float span, float wallH, float rise, Vector3 face, int seed)
        {
            Vector3 along = ridge * Vector3.right, across = ridge * Vector3.forward;
            float hl = length * 0.5f, hs = span * 0.5f;
            bool doorOnGable = Mathf.Abs(Vector3.Dot(face, along)) > 0.5f;
            int bays = Mathf.Max(3, Mathf.RoundToInt(length / 3.4f)) | 1;
            float bay = length / bays;
            Vector3 eave = Vector3.up * wallH;
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 wall = foot + across * (s * (hs + 0.10f));
                for (int i = 0; i <= bays; i++) LogPost(wall + along * (i * bay - hl), 0.21f, wallH);
                Beam(wall + eave - Vector3.up * 0.16f - along * (hl + 0.55f), wall + eave - Vector3.up * 0.16f + along * (hl + 0.55f), 0.30f, 0.32f);
                Beam(wall + Vector3.up * (wallH * 0.36f) - along * hl, wall + Vector3.up * (wallH * 0.36f) + along * hl, 0.14f, 0.20f);
                // Braces in the outer bays, windows in the others.
                for (int i = 0; i < bays; i++)
                {
                    float at = (i + 0.5f) * bay - hl;
                    bool front = !doorOnGable && Vector3.Dot(face, across) * s > 0.5f;
                    if (front && i == bays / 2) continue;
                    if (i == 0 || i == bays - 1)
                    {
                        float lean = i == 0 ? 1f : -1f;
                        Beam(wall + along * (at - lean * bay * 0.42f) + Vector3.up * (wallH * 0.40f), wall + along * (at + lean * bay * 0.42f) + Vector3.up * (wallH - 0.34f), 0.12f, 0.18f);
                    }
                    else TallWindow(wall + along * at + Vector3.up * (wallH * 0.38f), across * s, Mathf.Min(1.15f, bay * 0.4f), wallH * 0.46f);
                }
                Icicles(foot + across * (s * (hs + 0.80f)) + eave - Vector3.up * 0.10f, along, hl + 0.5f, seed + s);
            }
            for (int e = -1; e <= 1; e += 2)
            {
                Vector3 end = foot + along * (e * (hl + 0.10f));
                for (int s = -1; s <= 1; s += 2) if (hs > 3.2f) LogPost(end + across * (s * hs * 0.5f), 0.19f, wallH);
                Beam(end + eave - Vector3.up * 0.16f - across * hs, end + eave - Vector3.up * 0.16f + across * hs, 0.26f, 0.32f);
                Beam(end + eave, end + eave + Vector3.up * (rise - 0.3f), 0.20f, 0.24f);
                // Gable boards that cross over the ridge, an ice crystal in the fork.
                Vector3 top = foot + along * (e * (hl + 0.66f)) + eave + Vector3.up * (rise + 0.16f);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 low = foot + along * (e * (hl + 0.66f)) + eave + across * (s * (hs + 0.92f)) - Vector3.up * 0.10f;
                    Vector3 way = (top - low).normalized;
                    Beam(low, top + way * 1.25f + along * (e * s * 0.07f), 0.13f, 0.34f);
                }
                LookBuild.IceCluster(top + Vector3.up * 0.18f, seed + e, 0.95f);
                if (doorOnGable && Vector3.Dot(face, along) * e > 0.5f) continue;
                if (hs > 2.4f) TallWindow(end + Vector3.up * (wallH * 0.38f), along * e, 1.0f, wallH * 0.46f);
            }
            Vector3 ridgeLow = foot + eave + Vector3.up * (rise + 0.20f);
            Beam(ridgeLow - along * (hl + 0.6f), ridgeLow + along * (hl + 0.6f), 0.26f, 0.22f);
            FramedDoor(foot + face * ((doorOnGable ? hl : hs) + 0.10f), face);
            // A chimney of field stone on the far slope.
            Vector3 stack = foot + along * (hl * 0.45f) - (doorOnGable ? across : face) * (span * 0.16f);
            float up = wallH + rise + 0.9f;
            Get(stack, Mats.WardenStone, 1.4f).Box(0, stack + Vector3.up * (wallH + (up - wallH) * 0.5f), new Vector3(1.15f, up - wallH, 1.15f), ridge, UVMode.World);
            Get(stack, Mats.WardenStone, 1.4f).Box(0, stack + Vector3.up * (up + 0.06f), new Vector3(1.40f, 0.20f, 1.40f), ridge, UVMode.World);
            Get(stack, Mats.SnowPeak, 1f).Box(0, stack + Vector3.up * (up + 0.20f), new Vector3(1.30f, 0.10f, 1.30f), ridge, UVMode.Unit);
        }

        /// <summary>The tower's frame: corner logs, crossed braces on every side, brackets under the lookout.</summary>
        private void TowerTimber(Vector3 c, float w, float d, float foot, float deck)
        {
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    Vector3 corner = c + new Vector3(sx * (w * 0.5f + 0.06f), 0f, sz * (d * 0.5f + 0.06f));
                    Get(corner, LodgeWood, 1f).Cylinder(0, corner + Vector3.up * foot, 0.27f, 0.24f, deck - foot, 8, Quaternion.identity, false);
                    Beam(corner + Vector3.up * (deck - 1.5f), c + new Vector3(sx * (w * 0.5f + 0.75f), deck - 0.05f, sz * (d * 0.5f + 0.75f)), 0.16f, 0.20f);
                }
            for (int k = 0; k < 4; k++)
            {
                Quaternion q = Quaternion.Euler(0f, k * 90f, 0f);
                float half = (k & 1) == 0 ? w * 0.5f : d * 0.5f, deep = ((k & 1) == 0 ? d : w) * 0.5f + 0.09f;
                Vector3 side = c + q * new Vector3(0f, 0f, deep), x = q * Vector3.right * (half - 0.15f);
                float mid = (foot + deck) * 0.5f;
                Beam(side - x + Vector3.up * mid, side + x + Vector3.up * mid, 0.14f, 0.24f);
                Beam(side - x + Vector3.up * (foot + 0.2f), side + x + Vector3.up * (mid - 0.15f), 0.10f, 0.19f);
                Beam(side + x + Vector3.up * (foot + 0.2f), side - x + Vector3.up * (mid - 0.15f), 0.10f, 0.19f);
                if (half > 1.6f) TallWindow(side + Vector3.up * (mid + 0.5f), q * Vector3.forward, 0.8f, 1.7f);
            }
        }

        /// <summary>Dark squared timber of the city's own houses, or the old bark.</summary>
        private static Material LodgeWood
        {
            get
            {
                Material m = GothicRealmMaterials04OB.For("timber");
                return m != null ? m : Mats.PalmTrunk;
            }
        }

        private void LogPost(Vector3 foot, float radius, float height)
        {
            Get(foot, LodgeWood, 1f).Cylinder(0, foot, radius, radius * 0.92f, height, 8, Quaternion.identity, false);
        }

        /// <summary>A squared timber from a to b: thick is its depth off the wall, high its width on the wall.</summary>
        private void Beam(Vector3 a, Vector3 b, float thick, float high)
        {
            Vector3 way = b - a;
            float l = way.magnitude;
            if (l < 0.05f) return;
            way /= l;
            Vector3 up = Mathf.Abs(way.y) > 0.98f ? Vector3.forward : Vector3.up;
            Get((a + b) * 0.5f, LodgeWood, 1f).Box(0, (a + b) * 0.5f, new Vector3(thick, high, l), Quaternion.LookRotation(way, up), UVMode.World);
        }

        /// <summary>A tall window with a pointed head: warm glass between a timber frame, a sill with snow on it. foot: its lower middle on the wall.</summary>
        private void TallWindow(Vector3 foot, Vector3 outward, float wide, float high)
        {
            Quaternion q = Quaternion.LookRotation(outward, Vector3.up);
            Vector3 r = q * Vector3.right, up = Vector3.up, c = foot + outward * 0.02f;
            float h = wide * 0.5f, spring = high - wide * 0.62f;
            MeshBuilder glass = Get(foot, Mats.WindowGlowWarm, 1f);
            Vector3 a = c - r * h, b = c + r * h, tip = c + up * high;
            Vector2 mid = new Vector2(0.5f, 0.5f);
            // Clockwise as the one outside sees it: his right hand is -r.
            glass.Quad(0, b, b + up * spring, a + up * spring, a, outward, mid, mid, mid, mid);
            glass.Triangle(0, b + up * spring, tip, a + up * spring, outward, mid, mid, mid);
            Vector3 f = outward * 0.05f;
            Beam(a + f, a + f + up * spring, 0.12f, 0.12f);
            Beam(b + f, b + f + up * spring, 0.12f, 0.12f);
            Beam(a + f + up * (spring - 0.03f), tip + f, 0.12f, 0.13f);
            Beam(b + f + up * (spring - 0.03f), tip + f, 0.12f, 0.13f);
            Beam(c + f, tip + f, 0.05f, 0.06f);
            Beam(a + f + up * (spring * 0.5f), b + f + up * (spring * 0.5f), 0.05f, 0.06f);
            Get(foot, Mats.WardenStone, 1f).Box(0, c + f - up * 0.09f, new Vector3(wide + 0.34f, 0.16f, 0.30f), q, UVMode.World);
            Get(foot, Mats.SnowPeak, 1f).Box(0, c + f + up * 0.015f, new Vector3(wide + 0.28f, 0.05f, 0.26f), q, UVMode.Unit);
        }

        private void FramedDoor(Vector3 foot, Vector3 outward)
        {
            Quaternion q = Quaternion.LookRotation(outward, Vector3.up);
            Vector3 r = q * Vector3.right, up = Vector3.up;
            Get(foot, Mats.Wood, 1f).Box(0, foot + up * 1.25f + outward * 0.02f, new Vector3(1.70f, 2.50f, 0.12f), q, UVMode.World);
            for (int s = -1; s <= 1; s += 2) LogPost(foot + r * (s * 1.02f) + outward * 0.10f, 0.20f, 2.85f);
            Beam(foot + up * 2.80f - r * 1.45f + outward * 0.10f, foot + up * 2.80f + r * 1.45f + outward * 0.10f, 0.34f, 0.36f);
            Get(foot, Mats.SnowPeak, 1f).Box(0, foot + up * 3.01f + outward * 0.10f, new Vector3(2.8f, 0.07f, 0.32f), q, UVMode.Unit);
            for (int k = 0; k < 2; k++) Get(foot, Mats.DarkMetal, 1f).Box(0, foot + up * (0.7f + k * 1.15f) + outward * 0.09f, new Vector3(1.62f, 0.10f, 0.04f), q, UVMode.Unit);
            Get(foot, Mats.DarkMetal, 1f).Box(0, foot + up * 1.25f + outward * 0.09f, new Vector3(0.05f, 2.44f, 0.04f), q, UVMode.Unit);
            Get(foot, Mats.WardenStone, 1f).Box(0, foot + up * 0.09f + outward * 0.55f, new Vector3(2.5f, 0.18f, 1.0f), q, UVMode.World);
        }

        private void Icicles(Vector3 middle, Vector3 along, float half, int seed)
        {
            MeshBuilder ice = Get(middle, Mats.GlacierIce, 1f);
            int n = Mathf.Min(44, Mathf.RoundToInt(half * 2f / 0.42f));
            for (int i = 0; i < n; i++)
            {
                float roll = MathUtil.Hash01(seed * 31 + i, 6203);
                if (roll < 0.22f) continue;
                float l = 0.16f + roll * roll * 0.62f;
                Vector3 at = middle + along * (((i + 0.5f) / n * 2f - 1f) * half + (MathUtil.Hash01(seed * 17 + i, 6211) - 0.5f) * 0.2f);
                ice.Cylinder(0, at - Vector3.up * l, 0.006f, 0.030f + l * 0.05f, l, 5, Quaternion.identity, false);
            }
        }
    }
}
