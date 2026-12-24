using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What is seen of the crystal powers: crystals that grow out of the ground, a crystal that falls from the sky, the ring
    /// that warns of it, lightning, dark spheres with their inward pull, and the glow in Malik's hands. Everything lives in
    /// fixed pools under Abilities and is posed once per frame; nothing here deals damage. Shapes and materials are made in
    /// PowerFx.Shapes.cs.
    /// </summary>
    public sealed partial class PowerFx : MonoBehaviour
    {
        private const int Growths = 56, Lines = 26, Halos = 14, Balls = 5, Rings = 5, RingPoints = 40, BoltPoints = 9;
        private const float Flicker = 0.045f;

        private sealed class Growth
        {
            public Transform Body;
            public MeshFilter Filter;
            public MeshRenderer Renderer;
            public bool Live, Falls;
            public float Age, Rise, Hold, Fade, Full;
            public Vector3 From, To;
        }

        private sealed class Line
        {
            public LineRenderer View;
            public bool Live, Jagged;
            public float Age, Life, Jitter, NextShake;
            public Vector3 From, To;
        }

        private sealed class Halo
        {
            public Transform Body;
            public MeshRenderer Renderer;
            public bool Live;
            public float Age, Life, Start, End, Roll;
            public Vector3 At;
            /// <summary>A hand the glow follows, or null when it stays where it is.</summary>
            public Transform Follow;
        }

        private sealed class Ball
        {
            public Transform Body;
            public bool Live;
            public float Age, Life, Size;
        }

        private sealed class Ring
        {
            public LineRenderer Edge, Closing;
            public bool Live;
            public float Age, Life;
            public Vector3 Centre;
            public readonly Vector3[] Points = new Vector3[RingPoints];
        }

        private readonly Growth[] _growths = new Growth[Growths];
        private readonly Line[] _lines = new Line[Lines];
        private readonly Halo[] _halos = new Halo[Halos];
        private readonly Ball[] _balls = new Ball[Balls];
        private readonly Ring[] _rings = new Ring[Rings];
        private readonly Vector3[] _bolt = new Vector3[BoltPoints];
        private readonly Vector3[] _loop = new Vector3[RingPoints];
        private bool _ready;

        /// <summary>Fewer lights and particles, chosen in the settings.</summary>
        public static bool Calm { get { return Game.CrystalCombat != null && Game.CrystalCombat.ReducedEffects; } }

        /// <summary>Makes the pools under a parent.</summary>
        public static PowerFx Create(Transform parent)
        {
            GameObject go = new GameObject("Crystal power effects");
            go.transform.SetParent(parent, false);
            PowerFx fx = go.AddComponent<PowerFx>();
            fx.Build();
            return fx;
        }

        private void Build()
        {
            for (int i = 0; i < _growths.Length; i++)
            {
                GameObject go = Piece("Crystal", null);
                _growths[i] = new Growth { Body = go.transform, Filter = go.GetComponent<MeshFilter>(), Renderer = go.GetComponent<MeshRenderer>() };
            }
            for (int i = 0; i < _lines.Length; i++) _lines[i] = new Line { View = Wire("Bolt", BoltPoints, false) };
            for (int i = 0; i < _halos.Length; i++)
            {
                GameObject go = Piece("Halo", Shapes.QuadMesh);
                _halos[i] = new Halo { Body = go.transform, Renderer = go.GetComponent<MeshRenderer>() };
            }
            for (int i = 0; i < _balls.Length; i++)
            {
                GameObject go = Piece("Dark sphere", Shapes.SphereMesh);
                go.GetComponent<MeshRenderer>().sharedMaterial = Dark;
                _balls[i] = new Ball { Body = go.transform };
            }
            for (int i = 0; i < _rings.Length; i++) _rings[i] = new Ring { Edge = Wire("Warning ring", RingPoints, true), Closing = Wire("Closing ring", RingPoints, true) };
            _ready = true;
        }

        private GameObject Piece(string name, Mesh mesh)
        {
            GameObject go = Shapes.MeshObject(name, mesh, new Material[1], transform, false);
            go.SetActive(false);
            return go;
        }

        private LineRenderer Wire(string name, int points, bool loop)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            LineRenderer lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.positionCount = points;
            lr.loop = loop;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.enabled = false;
            return lr;
        }

        // ================================================================== what the powers ask for

        /// <summary>One crystal of a family shoots up out of the ground, stands for a while and shrinks away.</summary>
        public void Grow(WarFamily f, bool cluster, Vector3 at, Quaternion turn, float height, float rise, float hold, float fade)
        {
            Growth g = Spare();
            if (g == null) return;
            Dress(g, f, cluster, height);
            g.Body.SetPositionAndRotation(at, turn);
            g.Falls = false;
            g.Age = 0f;
            g.Rise = Mathf.Max(0.01f, rise);
            g.Hold = hold;
            g.Fade = Mathf.Max(0.01f, fade);
            g.Body.localScale = Vector3.one * 0.001f;
            Begin(g);
        }

        /// <summary>A crystal comes down on a point, tip first, and is there after a number of seconds.</summary>
        public void Fall(WarFamily f, Vector3 to, Vector3 from, float height, float seconds)
        {
            Growth g = Spare();
            if (g == null) return;
            Dress(g, f, true, height);
            Vector3 way = to - from;
            g.Body.SetPositionAndRotation(from, way.sqrMagnitude > 0.01f ? Quaternion.FromToRotation(Vector3.up, way.normalized) : Quaternion.identity);
            g.Falls = true;
            g.From = from;
            g.To = to - way.normalized * (height * 0.8f);
            g.Age = 0f;
            g.Rise = Mathf.Max(0.05f, seconds);
            g.Hold = 0f;
            g.Fade = 0.05f;
            g.Body.localScale = Vector3.one * g.Full;
            Begin(g);
        }

        /// <summary>Lightning between two points.</summary>
        public void Bolt(Vector3 a, Vector3 b, float width, float seconds)
        {
            Line l = SpareLine();
            if (l == null) return;
            l.Jagged = true;
            l.Jitter = Mathf.Clamp(Vector3.Distance(a, b) * 0.07f, 0.06f, 0.45f);
            l.NextShake = 0f;
            Begin(l, a, b, width, seconds, WarFamily.Storm);
        }

        /// <summary>A short straight line of light that runs from one point to another (needle tracks, the pull of the Void).</summary>
        public void Streak(WarFamily f, Vector3 a, Vector3 b, float width, float seconds)
        {
            Line l = SpareLine();
            if (l == null) return;
            l.Jagged = false;
            Begin(l, a, b, width, seconds, f);
        }

        /// <summary>A flare of cut rays that grows or shrinks at a point.</summary>
        public void Glow(WarFamily f, Vector3 at, float from, float to, float seconds)
        {
            Halo h = SpareHalo();
            if (h == null) return;
            Begin(h, f, from, to, seconds);
            h.Follow = null;
            h.At = at;
            h.Body.position = at;
        }

        /// <summary>The glow of a family in one hand for a moment.</summary>
        public void Hand(WarFamily f, Transform hand, float size, float seconds)
        {
            if (hand == null) return;
            Halo h = SpareHalo();
            if (h == null) return;
            Begin(h, f, size, size * 0.35f, seconds);
            h.Follow = hand;
            h.Body.position = hand.position;
        }

        /// <summary>A dark sphere that drags light into itself.</summary>
        public void Orb(Vector3 at, float size, float seconds)
        {
            for (int i = 0; i < _balls.Length; i++)
            {
                Ball b = _balls[i];
                if (b.Live) continue;
                b.Live = true;
                b.Age = 0f;
                b.Life = Mathf.Max(0.05f, seconds);
                b.Size = size;
                b.Body.position = at;
                b.Body.localScale = Vector3.one * 0.001f;
                b.Body.gameObject.SetActive(true);
                break;
            }
            Glow(WarFamily.Void, at, size * 3.6f, size * 1.1f, seconds);
            int streaks = Calm ? 3 : 7;
            for (int i = 0; i < streaks; i++)
            {
                Vector3 out_ = Random.onUnitSphere;
                out_.y = Mathf.Abs(out_.y) * 0.7f;
                Streak(WarFamily.Void, at + out_ * (size * Random.Range(2.2f, 3.4f)), at + out_ * (size * 0.4f), 0.035f, seconds * Random.Range(0.6f, 1f));
            }
        }

        /// <summary>The warning on the ground: a ring that hugs the street and a second one that closes in until the time is up.</summary>
        public void Warn(WarFamily f, Vector3 centre, float radius, float seconds)
        {
            for (int i = 0; i < _rings.Length; i++)
            {
                Ring r = _rings[i];
                if (r.Live) continue;
                r.Live = true;
                r.Age = 0f;
                r.Life = Mathf.Max(0.05f, seconds);
                r.Centre = centre + Vector3.up * 0.06f;
                for (int k = 0; k < RingPoints; k++)
                {
                    float a = k * Mathf.PI * 2f / RingPoints;
                    Vector3 p = centre + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * radius;
                    RaycastHit hit;
                    if (Physics.Raycast(p + Vector3.up * 2.5f, Vector3.down, out hit, 6f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) p.y = hit.point.y;
                    r.Points[k] = p + Vector3.up * 0.06f;
                }
                r.Edge.SetPositions(r.Points);
                r.Edge.sharedMaterial = r.Closing.sharedMaterial = Beam(f);
                r.Edge.widthMultiplier = 0.11f;
                r.Closing.widthMultiplier = 0.07f;
                r.Edge.enabled = r.Closing.enabled = true;
                Pose(r);
                return;
            }
        }

        // ================================================================== pools

        private Growth Spare()
        {
            if (!_ready) return null;
            for (int i = 0; i < _growths.Length; i++) if (!_growths[i].Live) return _growths[i];
            return null;
        }

        private Line SpareLine()
        {
            if (!_ready) return null;
            for (int i = 0; i < _lines.Length; i++) if (!_lines[i].Live) return _lines[i];
            return null;
        }

        private Halo SpareHalo()
        {
            if (!_ready) return null;
            for (int i = 0; i < _halos.Length; i++) if (!_halos[i].Live) return _halos[i];
            return null;
        }

        private static void Begin(Growth g)
        {
            g.Live = true;
            g.Body.gameObject.SetActive(true);
        }

        private void Begin(Line l, Vector3 a, Vector3 b, float width, float seconds, WarFamily f)
        {
            l.Live = true;
            l.Age = 0f;
            l.Life = Mathf.Max(0.03f, seconds);
            l.From = a;
            l.To = b;
            l.View.positionCount = l.Jagged ? BoltPoints : 2;
            l.View.sharedMaterial = Beam(f);
            l.View.widthMultiplier = width;
            l.View.enabled = true;
            Pose(l);
        }

        private void Begin(Halo h, WarFamily f, float from, float to, float seconds)
        {
            h.Live = true;
            h.Age = 0f;
            h.Life = Mathf.Max(0.03f, seconds);
            h.Start = from;
            h.End = to;
            h.Renderer.sharedMaterial = Soft(f);
            h.Roll = Random.value * 360f;
            h.Body.localScale = Vector3.one * from;
            h.Body.gameObject.SetActive(true);
        }

        // ================================================================== motion

        private void LateUpdate()
        {
            if (!_ready) return;
            float dt = Time.deltaTime;
            for (int i = 0; i < _growths.Length; i++)
            {
                Growth g = _growths[i];
                if (!g.Live) continue;
                g.Age += dt;
                if (g.Age >= g.Rise + g.Hold + g.Fade)
                {
                    g.Live = false;
                    g.Body.gameObject.SetActive(false);
                    continue;
                }
                Pose(g);
            }
            for (int i = 0; i < _lines.Length; i++)
            {
                Line l = _lines[i];
                if (!l.Live) continue;
                l.Age += dt;
                if (l.Age >= l.Life)
                {
                    l.Live = false;
                    l.View.enabled = false;
                    continue;
                }
                Pose(l);
            }
            Quaternion face = Game.Cam != null ? Game.Cam.transform.rotation : Quaternion.identity;
            for (int i = 0; i < _halos.Length; i++)
            {
                Halo h = _halos[i];
                if (!h.Live) continue;
                h.Age += dt;
                if (h.Age >= h.Life)
                {
                    h.Live = false;
                    h.Follow = null;
                    h.Body.gameObject.SetActive(false);
                    continue;
                }
                float k = h.Age / h.Life;
                h.Body.position = h.Follow != null ? h.Follow.position : h.At;
                h.Body.rotation = face * Quaternion.Euler(0f, 0f, h.Roll);
                h.Body.localScale = Vector3.one * Mathf.Max(0.001f, Mathf.Lerp(h.Start, h.End, k) * Mathf.Min(1f, (1f - k) * 3f));
            }
            for (int i = 0; i < _balls.Length; i++)
            {
                Ball b = _balls[i];
                if (!b.Live) continue;
                b.Age += dt;
                if (b.Age >= b.Life)
                {
                    b.Live = false;
                    b.Body.gameObject.SetActive(false);
                    continue;
                }
                float k = b.Age / b.Life;
                b.Body.localScale = Vector3.one * Mathf.Max(0.001f, b.Size * Mathf.Min(1f, k * 6f) * (1f - k * k));
            }
            for (int i = 0; i < _rings.Length; i++)
            {
                Ring r = _rings[i];
                if (!r.Live) continue;
                r.Age += dt;
                if (r.Age >= r.Life)
                {
                    r.Live = false;
                    r.Edge.enabled = r.Closing.enabled = false;
                    continue;
                }
                Pose(r);
            }
        }

        private static void Pose(Growth g)
        {
            if (g.Falls)
            {
                float t = Mathf.Clamp01(g.Age / g.Rise);
                g.Body.position = Vector3.Lerp(g.From, g.To, t * t);
                g.Body.Rotate(0f, 220f * Time.deltaTime, 0f, Space.Self);
                if (Game.Fx != null && !Calm && Random.value < 0.75f) Game.Fx.FirePuff(g.Body.position + Random.insideUnitSphere * 0.5f, 1.1f);
                return;
            }
            float up = Mathf.Clamp01(g.Age / g.Rise), gone = Mathf.Clamp01((g.Age - g.Rise - g.Hold) / g.Fade);
            float grow = (1f - (1f - up) * (1f - up)) * (1f + 0.16f * Mathf.Sin(up * Mathf.PI)) * (1f - gone * gone);
            g.Body.localScale = Vector3.one * Mathf.Max(0.001f, g.Full * grow);
        }

        private void Pose(Line l)
        {
            float k = Mathf.Clamp01(l.Age / l.Life);
            if (!l.Jagged)
            {
                l.View.SetPosition(0, Vector3.Lerp(l.From, l.To, Mathf.Clamp01(k * 1.5f - 0.5f)));
                l.View.SetPosition(1, Vector3.Lerp(l.From, l.To, Mathf.Clamp01(k * 1.5f + 0.1f)));
                return;
            }
            if (l.Age < l.NextShake) return;
            l.NextShake = l.Age + Flicker;
            float wild = l.Jitter * (1f - k * 0.4f);
            for (int i = 0; i < BoltPoints; i++)
            {
                float f = i / (BoltPoints - 1f);
                _bolt[i] = Vector3.Lerp(l.From, l.To, f) + Random.insideUnitSphere * (wild * Mathf.Sin(f * Mathf.PI));
            }
            l.View.SetPositions(_bolt);
        }

        private void Pose(Ring r)
        {
            float left = 1f - Mathf.Clamp01(r.Age / r.Life);
            for (int i = 0; i < RingPoints; i++) _loop[i] = Vector3.Lerp(r.Centre, r.Points[i], Mathf.Max(0.04f, left));
            r.Closing.SetPositions(_loop);
            r.Edge.widthMultiplier = 0.09f + 0.05f * Mathf.Sin(r.Age * 34f) * (1f - left);
        }
    }
}
