using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// Pictures of the pets, taken in the game from their real bodies: the face (cut round, for the pet block) and the whole
    /// animal with its outline (for Pause > BONDS), for each pet in each stage. Each is taken once, the first time somebody
    /// asks for it, at most one in a frame, on a small stage high above the city with lamps of its own. Nothing is saved.
    /// </summary>
    public static class PetFaces
    {
        private const int FaceSize = 160, WholeSize = 256;
        private static readonly Vector3 StageAt = new Vector3(0f, 6400f, 0f);

        private sealed class Shot
        {
            public string Archetype;
            public int Stage;
            public CompanionBodyFactory.Job Job;
            public Texture2D Face, Whole, Edge;
            public bool Done;
        }

        private static readonly Dictionary<int, Shot> Shots = new Dictionary<int, Shot>();
        private static readonly List<Shot> Waiting = new List<Shot>();
        private static bool _warned;

        public static void ResetStatics()
        {
            Shots.Clear();
            Waiting.Clear();
            _warned = false;
        }

        /// <summary>The face of this pet in this stage (null until its picture is taken).</summary>
        public static Texture2D Face(string archetype, int stage) { Shot s = Ask(archetype, stage); return s != null ? s.Face : null; }

        /// <summary>The whole animal in this stage (null until its picture is taken).</summary>
        public static Texture2D Whole(string archetype, int stage) { Shot s = Ask(archetype, stage); return s != null ? s.Whole : null; }

        /// <summary>The white outline of the whole animal, the same size as Whole (null until its picture is taken).</summary>
        public static Texture2D Edge(string archetype, int stage) { Shot s = Ask(archetype, stage); return s != null ? s.Edge : null; }

        private static Shot Ask(string archetype, int stage)
        {
            int pet = PetBattleRules.Index(archetype);
            if (pet < 0) return null;
            stage = PetStageRules.Limit(stage);
            Shot s;
            if (Shots.TryGetValue(pet * PetStageRules.Count + stage, out s)) return s;
            s = new Shot { Archetype = archetype, Stage = stage };
            Shots[pet * PetStageRules.Count + stage] = s;
            Waiting.Add(s);
            return s;
        }

        /// <summary>Once a frame: orders the next body on a worker thread and takes its picture when it is there.</summary>
        public static void Step()
        {
            if (Waiting.Count == 0) return;
            Shot s = Waiting[0];
            if (s.Job == null)
            {
                s.Job = CompanionBodyFactory.RequestStage(s.Archetype, 7, s.Stage, "", CompanionLooks.DetailFor(s.Archetype, GraphicsPreset.High));
                return;
            }
            if (!s.Job.Finished) return;
            Waiting.RemoveAt(0);
            CreatureBody body = s.Job.Body;
            s.Job = null;
            s.Done = true;
            if (body == null) return;
            try { Take(s, body); }
            catch (Exception e)
            {
                if (!_warned) Log.Exception("Pet pictures", e);
                _warned = true;
            }
        }

        private static void Take(Shot s, CreatureBody body)
        {
            Mesh mesh = CreatureRig.MakeMesh(body);
            if (mesh == null) return;
            LookBeast.Grow(mesh, s.Stage + 1);
            bool fog = RenderSettings.fog;
            AmbientMode mode = RenderSettings.ambientMode;
            Color ambient = RenderSettings.ambientLight;
            List<Light> suns = new List<Light>();
            Light[] lights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            GameObject stage = new GameObject("Pet picture stage");
            stage.transform.position = StageAt;
            try
            {
                for (int i = 0; i < lights.Length; i++)
                {
                    if (lights[i] == null || !lights[i].enabled || lights[i].type != LightType.Directional) continue;
                    suns.Add(lights[i]);
                    lights[i].enabled = false;
                }
                RenderSettings.fog = false;
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.34f, 0.36f, 0.44f);
                GameObject pet = new GameObject("Pet");
                pet.transform.SetParent(stage.transform, false);
                pet.AddComponent<MeshFilter>().sharedMesh = mesh;
                MeshRenderer r = pet.AddComponent<MeshRenderer>();
                r.sharedMaterial = CreatureRig.MaterialFor(body, mesh);
                r.shadowCastingMode = ShadowCastingMode.Off;
                Lamp(stage.transform, Quaternion.Euler(34f, 205f, 0f), new Color(1f, 0.96f, 0.9f), 1.35f);
                Lamp(stage.transform, Quaternion.Euler(12f, 20f, 0f), new Color(0.55f, 0.72f, 1f), 1.0f);
                GameObject eye = new GameObject("Eye");
                eye.transform.SetParent(stage.transform, false);
                Camera cam = eye.AddComponent<Camera>();
                cam.enabled = false;
                cam.fieldOfView = 24f;
                cam.nearClipPlane = 0.02f;
                cam.farClipPlane = 80f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.allowHDR = false;
                cam.aspect = 1f;
                Vector3 centre;
                float radius;
                FaceFrame(body, mesh, out centre, out radius);
                // Every picture is taken at the same size: on a head of five centimetres the shading of the renderer goes black.
                float big = 0.9f / Mathf.Max(0.01f, radius);
                pet.transform.localScale = Vector3.one * big;
                Look(cam, centre * big, radius * big, 28f, 6f);
                s.Face = Cut(cam, FaceSize, true, null);
                Bounds b = mesh.bounds;
                float whole = Mathf.Max(0.12f, b.extents.magnitude * 0.80f);
                big = 1.6f / whole;
                pet.transform.localScale = Vector3.one * big;
                Look(cam, b.center * big, whole * big, 34f, 10f);
                Texture2D[] edge = new Texture2D[1];
                s.Whole = Cut(cam, WholeSize, false, edge);
                s.Edge = edge[0];
            }
            finally
            {
                for (int i = 0; i < suns.Count; i++) if (suns[i] != null) suns[i].enabled = true;
                RenderSettings.fog = fog;
                RenderSettings.ambientMode = mode;
                RenderSettings.ambientLight = ambient;
                UnityEngine.Object.DestroyImmediate(stage);
                UnityEngine.Object.Destroy(mesh);
            }
        }

        /// <summary>Where the face is: the points that belong to the head and the jaw, without the tips of a tall crown.</summary>
        private static void FaceFrame(CreatureBody body, Mesh mesh, out Vector3 centre, out float radius)
        {
            centre = body.HeadPoint;
            radius = Mathf.Max(0.1f, body.Height * 0.2f);
            BoneWeight[] w = mesh.boneWeights;
            Vector3[] at = mesh.vertices;
            List<string> names = body.Skeleton.Names;
            Vector3 sum = Vector3.zero;
            int n = 0;
            for (int i = 0; i < at.Length && i < w.Length; i++)
            {
                string name = names[w[i].boneIndex0];
                if (name != "Head" && name != "Jaw") continue;
                sum += at[i];
                n++;
            }
            if (n < 24) return;
            Vector3 mid = sum / n;
            float far = 0f;
            for (int i = 0; i < at.Length && i < w.Length; i++)
            {
                string name = names[w[i].boneIndex0];
                if (name == "Head" || name == "Jaw") far += (at[i] - mid).magnitude;
            }
            centre = mid;
            radius = Mathf.Max(0.05f, far / n * 1.75f);
        }

        private static void Look(Camera cam, Vector3 centre, float radius, float yaw, float up)
        {
            Vector3 dir = Quaternion.Euler(-up, yaw, 0f) * Vector3.forward;
            float far = radius / Mathf.Sin(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            cam.transform.position = StageAt + centre + dir * far;
            cam.transform.rotation = Quaternion.LookRotation(-dir, Vector3.up);
            cam.nearClipPlane = Mathf.Max(0.02f, far - radius * 6f);
            cam.farClipPlane = far + radius * 6f;
        }

        private static void Lamp(Transform t, Quaternion turn, Color c, float strength)
        {
            GameObject go = new GameObject("Lamp");
            go.transform.SetParent(t, false);
            go.transform.rotation = turn;
            Light l = go.AddComponent<Light>();
            l.type = LightType.Directional;
            l.color = c;
            l.intensity = strength;
            l.shadows = LightShadows.None;
        }

        /// <summary>One picture with a clear ground: taken once on black and once on white, the difference is what shines through.</summary>
        private static Texture2D Cut(Camera cam, int size, bool round, Texture2D[] edge)
        {
            Color32[] dark = Shoot(cam, size, Color.black), light = Shoot(cam, size, Color.white);
            Color32[] cut = new Color32[dark.Length];
            float half = size * 0.5f;
            for (int i = 0; i < cut.Length; i++)
            {
                int dr = light[i].r - dark[i].r, dg = light[i].g - dark[i].g, db = light[i].b - dark[i].b;
                float a = 1f - Mathf.Clamp01(Mathf.Min(dr, Mathf.Min(dg, db)) / 255f);
                if (round)
                {
                    float x = (i % size) + 0.5f - half, y = (i / size) + 0.5f - half;
                    a *= Mathf.Clamp01(half - 1f - Mathf.Sqrt(x * x + y * y));
                }
                Color32 k = dark[i];
                k.a = (byte)Mathf.RoundToInt(a * 255f);
                cut[i] = k;
            }
            if (edge != null) edge[0] = Rim(cut, size);
            return Picture(cut, size, round ? "Pet face" : "Pet picture");
        }

        private static Color32[] Shoot(Camera cam, int size, Color ground)
        {
            RenderTexture rt = RenderTexture.GetTemporary(size, size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4);
            RenderTexture was = RenderTexture.active;
            Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
            try
            {
                cam.backgroundColor = ground;
                cam.targetTexture = rt;
                cam.Render();
                cam.targetTexture = null;
                RenderTexture.active = rt;
                t.ReadPixels(new Rect(0f, 0f, size, size), 0, 0, false);
                return t.GetPixels32();
            }
            finally
            {
                RenderTexture.active = was;
                RenderTexture.ReleaseTemporary(rt);
                UnityEngine.Object.Destroy(t);
            }
        }

        /// <summary>A white line, about two points wide, round everything the picture shows.</summary>
        private static Texture2D Rim(Color32[] cut, int size)
        {
            const int wide = 2;
            Color32[] rim = new Color32[cut.Length];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int most = 0;
                    for (int dy = -wide; dy <= wide; dy++)
                    {
                        int yy = y + dy;
                        if (yy < 0 || yy >= size) continue;
                        for (int dx = -wide; dx <= wide; dx++)
                        {
                            int xx = x + dx;
                            if (xx < 0 || xx >= size || dx * dx + dy * dy > wide * wide + 1) continue;
                            int a = cut[yy * size + xx].a;
                            if (a > most) most = a;
                        }
                    }
                    int own = cut[y * size + x].a;
                    rim[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.Max(0, most - own));
                }
            }
            return Picture(rim, size, "Pet outline");
        }

        private static Texture2D Picture(Color32[] c, int size, string name)
        {
            Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            t.SetPixels32(c);
            t.Apply(false, true);
            return t;
        }
    }
}
