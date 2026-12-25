using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// Puts the carved things of the squares and the cacti of the desert in their places (CourtRules, kit_court.py), and lets
    /// the water of the fountains fall. Every call answers false when its part is missing: then the old plain shape is built.
    /// </summary>
    public static class LookCourt
    {
        private static Mesh _falls;
        private static Material _water;

        /// <summary>Fountains, other pieces and cacti placed since the last start (debug).</summary>
        public static int Fountains { get; private set; }
        public static int Pieces { get; private set; }
        public static int Cacti { get; private set; }

        public static void ResetStatics()
        {
            _falls = null;
            _water = null;
            Fountains = Pieces = Cacti = 0;
        }

        public static bool Has(string part) { return LookKit.On && LookKit.Has(part); }

        private static int Seed(Vector3 p) { return Mathf.Abs(MathUtil.Hash(Mathf.RoundToInt(p.x * 4f), Mathf.RoundToInt(p.z * 4f))); }

        private static bool Put(string part, Vector3 p, float yaw, string stone, float size = 1f)
        {
            if (!Has(part) || !LookField.Add(part, CourtRules.Style + stone, LookStandIn.Frame(p, yaw, Vector3.one * size))) return false;
            Pieces++;
            return true;
        }

        /// <summary>A stone bench; who sits on it looks along the yaw.</summary>
        public static bool Bench(Vector3 p, float yaw)
        {
            string stone = LookBuild.Stone(p);
            return Put(CourtRules.Broken(Seed(p), stone) && Has(CourtRules.OldBench) ? CourtRules.OldBench : CourtRules.Bench, p, yaw + 180f, stone);
        }

        public static bool Table(Vector3 p, float yaw) { return Put(CourtRules.Table, p, Seed(p) % 2 == 0 ? yaw : yaw + 180f, LookBuild.Stone(p)); }

        public static bool Planter(Vector3 p, float yaw) { return Put(CourtRules.Planter, p, yaw + 90f * (Seed(p) % 4), LookBuild.Stone(p)); }

        /// <summary>The ring of the ball game: the ball flies through it along the yaw.</summary>
        public static bool Ring(Vector3 p, float yaw) { return Put(CourtRules.Ring, p, yaw, LookBuild.Stone(p)); }

        /// <summary>A cactus of the height that always stood here, with blossoms of the crystal of the land.</summary>
        public static bool Cactus(Vector3 p, int seed)
        {
            float size;
            string part = CourtRules.Cacti[CourtRules.Cactus(seed, out size)];
            if (!Has(part) || !LookField.Add(part, CourtRules.Desert + LandmarkRules.FamilyAt(p.x, p.z).ToString().ToLowerInvariant(), LookStandIn.Frame(p, Mathf.Abs(seed) % 360, Vector3.one * size))) return false;
            Cacti++;
            return true;
        }

        /// <summary>The great fountain, scaled to the basin that was planned here. Its water surfaces are added by the caller.</summary>
        public static bool Fountain(Vector3 p, float radius, Transform parent, out float size)
        {
            size = radius / 4.5f;
            string stone = LookBuild.Stone(p);
            if (!Put(CourtRules.Font, p, 0f, stone, size)) return false;
            Fountains++;
            string family = CourtRules.Family(stone);
            LookNight.Note(p, 6f * size, family);
            LookFarLights.Note(p + Vector3.up * (5.2f * size), 0.5f, LookFarLightRules.Of(family == "ember" ? WarFamily.Ember : family == "storm" ? WarFamily.Storm : family == "void" ? WarFamily.Void : WarFamily.Glass));
            Material water = Water();
            if (water == null) return true;
            GameObject go = new GameObject("Fountain water");
            go.transform.SetParent(parent, false);
            go.transform.position = p;
            go.transform.localScale = Vector3.one * size;
            go.AddComponent<MeshFilter>().sharedMesh = Falls();
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = water;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = true;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            // Thin water is not worth a draw from the other end of the park.
            LODGroup far = go.AddComponent<LODGroup>();
            far.SetLODs(new[] { new LOD(0.045f, new Renderer[] { r }) });
            far.RecalculateBounds();
            return true;
        }

        private static Material Water()
        {
            if (_water != null) return _water;
            Shader s = LookMats.On ? LookMats.LoadShader("LookFall", "NeonSyndicate/Look Fall") : null;
            if (s == null || !s.isSupported) return null;
            _water = new Material(s) { name = "Look falling water" };
            return _water;
        }

        /// <summary>
        /// The jets as two crossed ribbons each and a ring of foam where they meet the water. The second texture coordinate is
        /// the time a drop has been falling, so the pattern stretches as the water gets faster. Colour: a number for each jet,
        /// 1 for foam, 0, strength.
        /// </summary>
        private static Mesh Falls()
        {
            if (_falls != null) return _falls;
            const int steps = 9;
            List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<Color> c = new List<Color>();
            List<int> t = new List<int>();
            CourtJet[] jets = CourtRules.Jets();
            for (int i = 0; i < jets.Length; i++)
            {
                CourtJet j = jets[i];
                float own = Mathf.Repeat(i * 0.37f + 0.11f, 1f);
                Vector3 side = Vector3.Cross(Vector3.up, j.Out);
                for (int k = 0; k < 2; k++)
                {
                    int first = v.Count;
                    for (int s = 0; s <= steps; s++)
                    {
                        float at = j.Time * s / steps;
                        Vector3 along = (j.Out * j.Speed + Vector3.down * (2f * CourtRules.Pull * at)).normalized;
                        Vector3 w = k == 0 ? side : Vector3.Cross(along, side).normalized;
                        float half = j.Half * (k == 0 ? 1f : 0.62f) * (1f + 1.1f * s / steps);
                        Vector3 p = j.At(at);
                        v.Add(p - w * half);
                        v.Add(p + w * half);
                        uv.Add(new Vector2(-1f, at));
                        uv.Add(new Vector2(1f, at));
                        Color own4 = new Color(own + k * 0.5f, 0f, s / (float)steps, 1f);
                        for (int e = 0; e < 2; e++) { n.Add(j.Out); c.Add(own4); }
                        if (s == 0) continue;
                        int b = first + s * 2;
                        t.Add(b - 2); t.Add(b - 1); t.Add(b); t.Add(b); t.Add(b - 1); t.Add(b + 1);
                    }
                }
                // The foam, a finger over the water.
                Vector3 mid = j.At(j.Time) + Vector3.up * 0.018f;
                float r = i < 8 ? 0.34f : 0.22f;
                int q = v.Count;
                for (int e = 0; e < 4; e++)
                {
                    float a = (e + 0.5f) * Mathf.PI / 2f, x = Mathf.Cos(a) * 1.414f, z = Mathf.Sin(a) * 1.414f;
                    v.Add(mid + new Vector3(x * r, 0f, z * r));
                    uv.Add(new Vector2(x, z));
                    n.Add(Vector3.up);
                    c.Add(new Color(own, 1f, 0f, 1f));
                }
                t.Add(q); t.Add(q + 2); t.Add(q + 1); t.Add(q); t.Add(q + 3); t.Add(q + 2);
            }
            _falls = new Mesh { name = "Look fountain jets" };
            _falls.SetVertices(v);
            _falls.SetNormals(n);
            _falls.SetUVs(0, uv);
            _falls.SetColors(c);
            _falls.SetTriangles(t, 0);
            _falls.RecalculateBounds();
            _falls.UploadMeshData(true);
            return _falls;
        }
    }
}
