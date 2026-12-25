using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>The parts of the richer Veil that are pure light: the sky with its broken moon, and the streams that lead somewhere.</summary>
    public sealed partial class LookVeil
    {
        private const float MoonHeight = 25f, MoonWide = 7.2f;
        private Material _skyMat, _moonMat;
        private Transform _moon;
        private Task<LookVeilMoon.Data> _moonWork;
        private float _moonYaw;

        private sealed class Stream
        {
            public Material Mat;
            public GameObject Go;
            public readonly Vector3[] Points = new Vector3[8];
            public float Fade;
            public bool Fresh = true;
            public Vector3 Goal;
            public float Power = 0.85f;
        }

        private Stream[] _streams;
        private readonly List<LookVeilRules.Lead> _leads = new List<LookVeilRules.Lead>(), _wanted = new List<LookVeilRules.Lead>();
        private readonly List<Vector3> _rifts = new List<Vector3>();
        private readonly Vector3[] _eight = new Vector3[8];
        private readonly List<Vector3> _line = new List<Vector3>(48);
        private static readonly int[] IdPoints = { Shader.PropertyToID("_P0"), Shader.PropertyToID("_P1"), Shader.PropertyToID("_P2"), Shader.PropertyToID("_P3"), Shader.PropertyToID("_P4"), Shader.PropertyToID("_P5"), Shader.PropertyToID("_P6"), Shader.PropertyToID("_P7") };
        private float _leadNext;
        private Vector3 _chest;

        private static Vector3 MoonWay(float yaw)
        {
            float a = yaw * Mathf.Deg2Rad, h = MoonHeight * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(a) * Mathf.Cos(h), Mathf.Sin(h), Mathf.Cos(a) * Mathf.Cos(h));
        }

        private GameObject Shape(string name, Mesh mesh, Material mat)
        {
            GameObject go = Shapes.MeshObject(name, mesh, new[] { mat }, _root, false);
            MeshRenderer r = go.GetComponent<MeshRenderer>();
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            r.motionVectorGenerationMode = MotionVectorGenerationMode.Camera;
            OwnedMeshes.Track(go, mesh);
            return go;
        }

        private void MakeSky()
        {
            // A dome from a little below the horizon to the top.
            const int rings = 9, sides = 24;
            List<Vector3> v = new List<Vector3>();
            List<int> t = new List<int>();
            for (int r = 0; r <= rings; r++)
                for (int s = 0; s <= sides; s++)
                {
                    float up = Mathf.Lerp(-4f, 90f, r / (float)rings) * Mathf.Deg2Rad, a = s * Mathf.PI * 2f / sides;
                    v.Add(new Vector3(Mathf.Cos(a) * Mathf.Cos(up), Mathf.Sin(up), Mathf.Sin(a) * Mathf.Cos(up)));
                    if (r == rings || s == sides) continue;
                    int i = r * (sides + 1) + s;
                    t.Add(i); t.Add(i + 1); t.Add(i + sides + 1);
                    t.Add(i + 1); t.Add(i + sides + 2); t.Add(i + sides + 1);
                }
            Mesh m = new Mesh { name = "Veil sky" };
            m.SetVertices(v);
            m.SetTriangles(t, 0, false);
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 100000f);
            _skyMat = Light("Look veil sky", 2f, new Color(0.10f, 0.42f, 0.50f), new Color(0.62f, 0.13f, 0.70f));
            _skyMat.renderQueue = 2910;
            Shape("Veil sky", m, _skyMat);
        }

        /// <summary>Makes the moon when the worker thread has its shape; false while it still computes.</summary>
        private bool MakeMoon()
        {
            if (_moonWork == null) _moonWork = Task.Run(() => LookVeilMoon.Make());
            if (!_moonWork.IsCompleted) return false;
            if (_moonWork.IsFaulted) { Log.Exception("Veil moon", _moonWork.Exception); return true; }
            _moonMat = Light("Look veil moon", 3f, new Color(0.62f, 0.57f, 0.72f), new Color(2.6f, 0.42f, 1.9f));
            _moonMat.SetFloat(IdCull, 2f);
            _moonMat.SetFloat(IdWrites, 1f);
            _moonMat.renderQueue = 2912;
            Mesh m = LookVeilMoon.Build(_moonWork.Result);
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 100000f);
            _moon = Shape("Broken moon", m, _moonMat).transform;
            _moonWork = null;
            return true;
        }

        private void TickSky(float blend)
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            Vector3 way = MoonWay(_moonYaw);
            _skyMat.SetVector(IdTo, way);
            _skyMat.SetFloat(IdFade, blend * (0.72f + 0.28f * _beat));
            if (_moon == null) return;
            // Not the far plane of the camera: only mountains are drawn out there (LookHorizon).
            float far = Settings.ViewDistance * 0.80f;
            _moon.position = cam.transform.position + way * far;
            _moon.localScale = Vector3.one * (far * Mathf.Tan(MoonWide * Mathf.Deg2Rad));
            // The broken side looks to the left, toward the middle of the player's first view, and is the lit one. It turns very slowly.
            _moon.rotation = Quaternion.LookRotation(-way, Vector3.up) * Quaternion.Euler(0f, Mathf.Sin(Time.time * 0.011f) * 9f, 11f + Mathf.Sin(Time.time * 0.017f) * 3f);
            Vector3 light = Quaternion.AngleAxis(58f, Vector3.up) * -way + Vector3.up * 0.55f;
            _moonMat.SetVector(IdFrom, light.normalized);
            _moonMat.SetFloat(IdFade, blend);
        }

        // ------------------------------------------------------------------ streams

        private void MakeStreams()
        {
            const int strands = 5, steps = 88;
            List<Vector3> v = new List<Vector3>();
            List<int> t = new List<int>();
            for (int s = 0; s < strands; s++)
                for (int i = 0; i <= steps; i++)
                {
                    float u = i / (float)steps * 0.985f;
                    v.Add(new Vector3(u, -1f, s));
                    v.Add(new Vector3(u, 1f, s));
                    if (i == steps) continue;
                    int k = v.Count - 2;
                    t.Add(k); t.Add(k + 1); t.Add(k + 2);
                    t.Add(k + 1); t.Add(k + 3); t.Add(k + 2);
                }
            _streams = new Stream[2];
            for (int i = 0; i < _streams.Length; i++)
            {
                Mesh m = new Mesh { name = "Veil stream" };
                m.SetVertices(v);
                m.SetTriangles(t, 0, false);
                m.bounds = new Bounds(Vector3.zero, Vector3.one * 100000f);
                Stream s = new Stream { Mat = Light("Look veil stream " + i, 0f, Color.white, Color.white) };
                s.Go = Shape("Veil stream " + i, m, s.Mat);
                s.Go.SetActive(false);
                _streams[i] = s;
            }
        }

        private void TickStreams(Vector3 player, float blend, float dt)
        {
            if (Time.time > _leadNext)
            {
                _leadNext = Time.time + 0.25f;
                FindLeads(player);
            }
            for (int i = 0; i < _streams.Length; i++)
            {
                Stream s = _streams[i];
                // Another goal than before: the old light goes out where it is, then the new one comes.
                bool used = i < _leads.Count && (s.Fresh || MathUtil.FlatSqrDistance(s.Goal, _leads[i].At) < 9f);
                float left = used ? MathUtil.FlatDistance(player, _leads[i].At) : 0f;
                s.Fade = Mathf.MoveTowards(s.Fade, used ? LookVeilRules.LeadFade(left) : 0f, dt * (used ? 1.2f : 2.5f));
                if (s.Fade <= 0.001f)
                {
                    if (s.Go.activeSelf) s.Go.SetActive(false);
                    s.Fresh = true;
                    continue;
                }
                if (!s.Go.activeSelf) s.Go.SetActive(true);
                if (used) Lay(s, _leads[i], player, dt);
                s.Mat.SetFloat(IdFade, s.Fade * blend * s.Power);
            }
        }

        private void FindLeads(Vector3 player)
        {
            _rifts.Clear();
            for (int i = 0; i < RiftTear.OpenRifts.Count; i++)
            {
                RiftTear r = RiftTear.OpenRifts[i];
                if (r != null && r.IsAlive && !r.Closed) _rifts.Add(r.transform.position);
            }
            bool quest = Game.Gps != null && Game.Gps.HasTarget;
            int most = Mathf.Min(_amount.Streams, _streams.Length);
            LookVeilRules.Leads(player, quest, quest ? Game.Gps.ActiveTarget : Vector3.zero, _rifts, most, _wanted);
            // Nothing calls: a paler light leads to the nearest chest that is still closed.
            if (_wanted.Count == 0 && most > 0 && Game.LootWorld != null)
            {
                LootChestKind kind;
                float far;
                if (Game.LootWorld.NearestUnopened(player, out _chest, out kind, out far) && far < LookVeilRules.ChestFar && Mathf.Abs(_chest.y - player.y) < 6f) _wanted.Add(new LookVeilRules.Lead { Kind = LookVeilRules.Goal.Chest, At = _chest });
            }
            _leads.Clear();
            _leads.AddRange(_wanted);
        }

        private void Lay(Stream s, LookVeilRules.Lead lead, Vector3 player, float dt)
        {
            s.Goal = lead.At;
            bool route = lead.Kind == LookVeilRules.Goal.Quest && Game.Gps != null;
            float left, length = LookVeilRules.Points(player, route ? Game.Gps.Route : null, lead.At, _line, _eight, out left);
            // The heights are looked up a few at a time: the ground hardly changes from one frame to the next.
            float ease = s.Fresh ? 1f : 1f - Mathf.Exp(-dt * 5f);
            for (int i = 0; i < 8; i++)
            {
                float y = s.Points[i].y;
                if (s.Fresh || (Time.frameCount + i) % 8 == 0)
                {
                    Vector3 g;
                    y = LookPeople.Ground(_eight[i], player.y + 7f, out g) ? g.y : player.y;
                    // Over a wall or a roof the light stays near the height of the street.
                    if (y > player.y + 3.5f && i < 3) y = player.y + 0.4f;
                    s.Points[i].y = s.Fresh ? y : Mathf.Lerp(s.Points[i].y, y, 0.6f);
                }
                s.Points[i] = new Vector3(Mathf.Lerp(s.Points[i].x, _eight[i].x, ease), s.Points[i].y, Mathf.Lerp(s.Points[i].z, _eight[i].z, ease));
                s.Mat.SetVector(IdPoints[i], s.Points[i]);
            }
            s.Fresh = false;
            bool rift = lead.Kind == LookVeilRules.Goal.Rift, chest = lead.Kind == LookVeilRules.Goal.Chest;
            s.Power = chest ? 0.5f : 0.85f;
            s.Mat.SetColor(IdBase, rift ? new Color(1.5f, 0.22f, 0.75f) : chest ? new Color(0.45f, 0.95f, 1.25f) : new Color(1.45f, 0.92f, 0.34f));
            s.Mat.SetColor(IdSecond, rift ? new Color(0.65f, 0.16f, 1.6f) : chest ? new Color(0.30f, 0.50f, 1.4f) : new Color(1.5f, 0.50f, 0.22f));
            s.Mat.SetVector(IdFrom, new Vector4(0f, 0f, 0f, length));
            s.Mat.SetVector(IdTo, new Vector4(0f, 0f, 0f, Mathf.Repeat(left, 5000f)));
        }
    }
}
