using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// The light of the Hanging Choir, and with it the wheel one can read at a glance. Every bell wears a band in the colour
    /// of the family it shows, its chime carries a gem of the same colour: that is what is asked. A bell that rings turns
    /// its band to gold and sends waves of light to the prism in the court: that is what is solved. All six, and the prism
    /// throws the beam. All of it is one painted mesh laid over the picture (never added to it, so it keeps its colour
    /// against a bright sky), repainted only when something changes or while a bell rings.
    /// </summary>
    internal sealed partial class PlaceChoirLive
    {
        private const byte Sign = 0, Gem = 1, Mouth = 2, Prism = 3, StoneLip = 4, Lamp = 5, Edge = 6, Wave = 7, WaveEdge = 8;
        private static readonly Color Gold = new Color(1f, 0.50f, 0.08f), Pale = new Color(0.16f, 0.62f, 1f), Dark = new Color(0.015f, 0.015f, 0.02f);

        private readonly List<Vector3> _lp = new List<Vector3>();
        private readonly List<Vector2> _luv = new List<Vector2>();
        private readonly List<int> _lt = new List<int>();
        private readonly List<byte> _kind = new List<byte>();
        private readonly List<sbyte> _bell = new List<sbyte>();
        private readonly List<float> _shape = new List<float>(), _phase = new List<float>();
        private readonly float[] _flash = new float[PlaceChoirPlan.Bells];
        private Mesh _light;
        private Color32[] _paint;
        private PlaceChoirHalo _halo;
        private int _opened, _struck;
        private float _surge, _repaint, _clock;

        /// <summary>The bells that ring: those the world's wheel locks report open and those struck here.</summary>
        internal int Rung { get { return (_opened | _struck) & PlaceChoirPlan.AllRung; } }

        // ------------------------------------------------------------------ building

        private void Put(Vector3 p, float u, byte kind, int bell, float shape, float phase)
        {
            _lp.Add(p); _luv.Add(new Vector2(u, 0.5f)); _kind.Add(kind); _bell.Add((sbyte)bell); _shape.Add(shape); _phase.Add(phase);
        }

        /// <summary>A soft band through points: bright along its middle, gone at both edges.</summary>
        private void Band(IList<Vector3> pts, IList<Vector3> across, byte kind, int bell, float shape, float phase, bool fadeEnds)
        {
            int first = _lp.Count;
            for (int i = 0; i < pts.Count; i++)
            {
                Vector3 w = across[Mathf.Min(i, across.Count - 1)];
                float s = fadeEnds && (i == 0 || i == pts.Count - 1) ? 0f : shape;
                Put(pts[i] - w, 0f, kind, bell, s, phase);
                Put(pts[i], 0.5f, kind, bell, s, phase);
                Put(pts[i] + w, 1f, kind, bell, s, phase);
            }
            for (int i = 0; i + 1 < pts.Count; i++)
                for (int k = 0; k < 2; k++)
                {
                    int a = first + i * 3 + k;
                    _lt.Add(a); _lt.Add(a + 1); _lt.Add(a + 4); _lt.Add(a); _lt.Add(a + 4); _lt.Add(a + 3);
                }
        }

        /// <summary>A soft round light: three crossed squares, so it is seen from every side.</summary>
        private void Blob(Vector3 at, Vector3 half, byte kind, int bell, float shape)
        {
            Vector3[] right = { new Vector3(half.x, 0f, 0f), new Vector3(0f, 0f, half.z), new Vector3(half.x, 0f, 0f) };
            Vector3[] up = { new Vector3(0f, half.y, 0f), new Vector3(0f, half.y, 0f), new Vector3(0f, 0f, half.z) };
            for (int q = 0; q < 3; q++)
            {
                int a = _lp.Count;
                for (int c = 0; c < 4; c++)
                {
                    float u = c == 1 || c == 2 ? 1f : 0f, v = c >= 2 ? 1f : 0f;
                    _lp.Add(at + right[q] * (u * 2f - 1f) + up[q] * (v * 2f - 1f));
                    _luv.Add(new Vector2(u, v)); _kind.Add(kind); _bell.Add((sbyte)bell); _shape.Add(shape); _phase.Add(0f);
                }
                _lt.Add(a); _lt.Add(a + 1); _lt.Add(a + 2); _lt.Add(a); _lt.Add(a + 2); _lt.Add(a + 3);
            }
        }

        private static Vector3[] One(Vector3 v) { return new[] { v }; }

        private void MakeLight(ChoirStone[] stones)
        {
            float low = PlaceChoirPlan.BellLow;
            Vector3 up = Vector3.up;
            for (int b = 0; b < PlaceChoirPlan.Bells; b++)
            {
                float a = PlaceChoirPlan.BellAngle[b];
                Vector3 bell = PlaceChoirPlan.Polar(PlaceChoirPlan.BellRadius, a, 0f);
                Vector3 inward = (PlaceChoirPlan.Centre - bell).normalized, side = Vector3.Cross(up, inward);
                // The band round the shoulder of the bell, a dark line above and below it.
                List<Vector3> round = new List<Vector3>();
                for (int i = 0; i <= 24; i++)
                {
                    float t = i * Mathf.PI / 12f;
                    round.Add(bell + new Vector3(3.75f * Mathf.Cos(t), low + 9.6f, 3.75f * Mathf.Sin(t)));
                }
                Band(round, One(up * 1.05f), Sign, b, 1f, 0f, false);
                for (int e = -1; e <= 1; e += 2)
                {
                    List<Vector3> line = new List<Vector3>();
                    for (int i = 0; i < round.Count; i++) line.Add(round[i] + up * (e * 1.05f));
                    Band(line, One(up * 0.3f), Edge, b, 0.85f, 0f, false);
                }
                // The gem on its chime and the glow in its mouth.
                Blob(PlaceChoirPlan.Polar(PlaceChoirPlan.ChimeRadius + 0.55f, a, 1.95f), new Vector3(0.42f, 0.6f, 0.42f), Gem, b, 1f);
                Blob(bell + up * (low + 0.15f), new Vector3(5.4f, 1.2f, 5.4f), Mouth, b, 1f);
            }
            Blob(new Vector3(0f, 4f, PlaceChoirPlan.CentreZ), new Vector3(1.7f, 3.4f, 1.7f), Prism, -1, 1f);
            for (int s = -1; s <= 1; s += 2) Blob(new Vector3(s * 2.35f, 3.45f, 4.2f), new Vector3(0.40f, 0.44f, 0.40f), Lamp, -1, 1f);
            LampPanes();
            // The lit lip of every stone, on the face he climbs: the first step is the brightest thing on the quay.
            for (int i = 0; i < stones.Length; i++)
            {
                float t = stones[i].Yaw * Mathf.Deg2Rad;
                Vector3 front = new Vector3(-Mathf.Sin(t), 0f, -Mathf.Cos(t)), along = new Vector3(Mathf.Cos(t), 0f, -Mathf.Sin(t));
                Vector3 mid = stones[i].Top + front * (PlaceChoirPlan.StoneSize * 0.5f + 0.07f) - up * 0.32f;
                Band(new[] { mid - along * 1.7f, mid + along * 1.7f }, One(up * 0.34f), StoneLip, -1, i == stones.Length - 1 ? 1f : 0.8f, 0f, false);
                Band(new[] { stones[i].Top - along * 1.7f + front * 1.75f + up * 0.03f, stones[i].Top + along * 1.7f + front * 1.75f + up * 0.03f }, One(front * 0.3f), StoneLip, -1, 0.8f, 0f, false);
            }
            // Last, the waves of every bell (they are the part that moves, so they sit together at the end).
            for (int b = 0; b < PlaceChoirPlan.Bells; b++)
            {
                float a = PlaceChoirPlan.BellAngle[b];
                Vector3 outward = PlaceChoirPlan.Polar(1f, a, 0f) - PlaceChoirPlan.Polar(0f, a, 0f), side = Vector3.Cross(outward, up);
                Vector3 from = PlaceChoirPlan.Polar(PlaceChoirPlan.BellRadius - 5.8f, a, 6.4f);
                for (int k = 0; k < 5; k++)
                {
                    float radius = 4.4f + k * 5.2f, half = (30f - k * 5f) * Mathf.Deg2Rad;
                    List<Vector3> arc = new List<Vector3>(), under = new List<Vector3>();
                    for (int i = 0; i < 7; i++)
                    {
                        float t = Mathf.Lerp(-half, half, i / 6f);
                        Vector3 p = from - outward * (radius * Mathf.Cos(t)) + side * (radius * Mathf.Sin(t)) + up * (0.12f * k);
                        arc.Add(p); under.Add(p - up * 0.5f);
                    }
                    Band(arc, One(up * 0.42f), Wave, b, 0.95f - 0.07f * k, k, true);
                    Band(arc, One(outward * 0.42f), Wave, b, 0.95f - 0.07f * k, k, true);
                    Band(under, One(up * 0.16f), WaveEdge, b, 0.7f, k, true);
                }
            }
            _light = Own(new Mesh { name = "Choir light", indexFormat = IndexFormat.UInt16 });
            _light.SetVertices(_lp);
            _light.SetUVs(0, _luv);
            _light.SetTriangles(_lt, 0);
            _light.RecalculateBounds();
            _paint = new Color32[_lp.Count];
            Material m = Own(PlaceChoirHalo.LightMaterial("Choir light"));
            GameObject go = Shapes.MeshObject("Choir light", _light, new[] { m }, transform, false);
            go.GetComponent<MeshRenderer>().receiveShadows = false;
        }

        private void MakeHalo()
        {
            _halo = PlaceChoirHalo.Make(transform, _done);
        }

        /// <summary>The far shape: rock, bells and stones as one small mesh, and the same slow ring of light.</summary>
        internal static void MakeFar(GameObject root, bool done)
        {
            PlaceChoirHalo halo = PlaceChoirHalo.Make(root.transform, done);
            LookPart far = LookKit.Get("place_choir_far");
            if (far == null) { Log.Warn("Hanging Choir: the far shape is missing (Resources/Look/Kit/place_choir_far)."); return; }
            string[] slots = far.Slots[0];
            Material[] mats = new Material[slots.Length];
            for (int i = 0; i < slots.Length; i++)
            {
                Material m = LookKit.On ? LookKit.Surface("place_choir_far", slots[i], slots[i] == "crystal" ? "glass" : slots[i] == "rock" ? "glass" : "pale") : null;
                if (m != null && slots[i] == "crystal")
                {
                    m = halo.Keep(new Material(m));
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(0.10f, 0.27f, 0.38f));
                }
                mats[i] = m != null ? m : Mats.Solid(slots[i] == "crystal" ? new Color(0.10f, 0.27f, 0.38f) : new Color(0.16f, 0.17f, 0.21f), 0.4f);
            }
            GameObject go = Shapes.MeshObject("Choir far shape", far.Levels[far.Levels.Length - 1], mats, root.transform, false);
            go.isStatic = false;
        }

        // ------------------------------------------------------------------ the wheel

        /// <summary>A wheel lock of the world opened: its bell rings for good.</summary>
        internal void Opened(int bell)
        {
            bool was = (Rung & (1 << bell)) != 0;
            _opened |= 1 << bell;
            if (!was) Ring(bell);
        }

        /// <summary>A strike near the place. True when it reached a chime, whether the bell answered or not.</summary>
        internal bool Strike(WarFamily family, Vector3 at, float reach)
        {
            if (!_ready) return false;
            int bell = PlaceChoirPlan.ChimeNear(transform.InverseTransformPoint(at), reach);
            if (bell < 0) return false;
            int now = PlaceChoirPlan.Strike(Rung, bell, family);
            if (now != Rung) { _struck |= 1 << bell; Ring(bell); }
            else if ((Rung & (1 << bell)) == 0)
            {
                // The wrong family: a dull knock and a shiver of its own colour, nothing else.
                BattleSounds.FamilyPlay(FamilySound.Light, PlaceChoirPlan.BellShows[bell], World(PlaceChoirPlan.Chime(bell)), 0.6f);
                _flash[bell] = -0.5f;
                Refresh();
            }
            return true;
        }

        /// <summary>Stills the bells he rang by striking here. Bells the world keeps open stay rung.</summary>
        internal void Still()
        {
            if (_struck == 0) return;
            _struck = 0;
            Refresh();
            if (_halo != null) _halo.Show(_done, false);
        }

        private void Ring(int bell)
        {
            _flash[bell] = 1f;
            Vector3 at = World(PlaceChoirPlan.Polar(PlaceChoirPlan.BellRadius, PlaceChoirPlan.BellAngle[bell], PlaceChoirPlan.BellLow + 1f));
            if (_ready && isActiveAndEnabled)
            {
                BattleSounds.FamilyPlay(FamilySound.Special, WarFamily.Glass, at, 1f);
                BattleFx.Ring(WarFamily.Ember, at, Vector3.up, 3f, 14f, 1.2f, 1.1f, true);
                if (PlaceChoirPlan.Solved(Rung)) BattleFx.Ring(WarFamily.Ember, World(PlaceChoirPlan.PrismTip), Vector3.up, 2f, 22f, 1.6f, 1.6f, true);
            }
            if (_halo != null) _halo.Show(_done, PlaceChoirPlan.Solved(Rung));
            Refresh();
        }

        /// <summary>Shows the place as done (quiet, lit in gold) or as it was. Taken live beside the shrine, it is the moment.</summary>
        private void SetDone(bool done)
        {
            bool was = _done;
            _done = done;
            if (_halo != null) _halo.Show(_done, PlaceChoirPlan.Solved(Rung));
            Refresh();
            if (done && !was && _ready && isActiveAndEnabled && (Game.PlayerPosition - World(PlaceChoirPlan.ShrineSpot)).sqrMagnitude < 45f * 45f) Moment();
        }

        /// <summary>The Artifact rises: every bell answers once, light runs up from the pedestal, the beam turns to gold.</summary>
        internal void Moment()
        {
            _surge = 3.5f;
            for (int b = 0; b < _flash.Length; b++) _flash[b] = 1f;
            Vector3 at = World(PlaceChoirPlan.ShrineSpot);
            BattleFx.Ring(WarFamily.Ember, at, Vector3.up, 0.4f, 5.5f, 0.7f, 1.4f, true);
            BattleFx.Motes(WarFamily.Glass, at, Vector3.up, 2.4f, 0.5f, 0.09f, 2.2f, 26);
            BattleSounds.FamilyPlay(FamilySound.Special, WarFamily.Glass, at, 1f);
            Refresh();
        }

        // ------------------------------------------------------------------ painting

        private static Color Clear(Color c) { return new Color(c.r * c.r, c.g * c.g, c.b * c.b); }

        private static Color32 Ink(Color c, float alpha)
        {
            return new Color32((byte)(Mathf.Clamp01(c.r) * 255f), (byte)(Mathf.Clamp01(c.g) * 255f), (byte)(Mathf.Clamp01(c.b) * 255f), (byte)(Mathf.Clamp01(alpha) * 255f));
        }

        private GameObject _panes;

        /// <summary>Four lit panes round each lamp at the gate: a dark box in front of a glow does not read as a lamp from close by.</summary>
        private void LampPanes()
        {
            if (_panes != null) return;
            MeshBuilder m = new MeshBuilder(1);
            Vector3 u = Vector3.up * 0.20f;
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 4; k++)
                {
                    Quaternion q = Quaternion.Euler(0f, k * 90f, 0f);
                    Vector3 n = q * Vector3.forward, r = q * Vector3.right * 0.11f, c = new Vector3(s * 2.35f, 3.4f, 4.2f) + n * 0.178f;
                    m.Quad(0, c + r - u, c + r + u, c - r + u, c - r - u, n, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                }
            _panes = Shapes.MeshObject("Gate lamps", Own(m.ToMesh("Choir lamp panes")), new[] { Mats.SignalLamp(1, true) }, transform, false);
        }

        /// <summary>Paints the whole light from the state of the wheel.</summary>
        private void Refresh()
        {
            if (_light == null || _paint == null) return;
            int rung = Rung, count = PlaceChoirPlan.Count(rung);
            bool solved = PlaceChoirPlan.Solved(rung);
            float surge = Mathf.Clamp01(_surge);
            for (int i = 0; i < _paint.Length; i++)
            {
                int b = _bell[i];
                bool lit = b >= 0 && ((rung & (1 << b)) != 0 || _done);
                float flash = b >= 0 ? _flash[b] : 0f, shape = _shape[i];
                Color family = b >= 0 ? Clear(BattleFx.Tint(PlaceChoirPlan.BellShows[b])) : Pale;
                switch (_kind[i])
                {
                    case Sign: _paint[i] = Ink(lit ? Gold : family, shape * (flash < 0f ? 0.55f : 0.92f)); break;
                    case Gem: _paint[i] = Ink(lit ? Gold : family, shape); break;
                    case Mouth: _paint[i] = Ink(lit ? Gold : family, shape * (lit ? 0.42f + 0.4f * Mathf.Max(0f, flash) : 0.16f)); break;
                    case Prism: _paint[i] = Ink(Color.Lerp(Pale, Gold, solved || _done ? 1f : 0f), shape * (0.22f + 0.1f * count + 0.2f * surge)); break;
                    case StoneLip: _paint[i] = Ink(_done ? Gold : Pale, shape * 0.9f); break;
                    case Lamp: _paint[i] = Ink(Gold, shape * 0.45f); break;
                    case Edge: _paint[i] = Ink(Dark, shape); break;
                    case WaveEdge:
                    case Wave:
                        float wave = 0f;
                        if (b >= 0 && (rung & (1 << b)) != 0) wave = 0.55f + 0.45f * Mathf.Sin(_clock * 5f - _phase[i] * 1.1f) + 0.4f * Mathf.Max(0f, flash);
                        _paint[i] = Ink(_kind[i] == Wave ? Gold : Dark, shape * wave);
                        break;
                }
            }
            _light.SetColors(_paint);
        }

        private void TickLight(float dt)
        {
            _clock += dt;
            bool busy = _surge > 0f;
            if (_surge > 0f) _surge -= dt;
            for (int b = 0; b < _flash.Length; b++)
            {
                if (_flash[b] == 0f) continue;
                _flash[b] = Mathf.MoveTowards(_flash[b], 0f, dt * 0.8f);
                busy = true;
            }
            // Waves run only while a bell rings and the wheel is not yet behind him.
            if (!busy && (Rung == 0 || _done)) return;
            _repaint -= dt;
            if (_repaint > 0f) return;
            _repaint = 0.07f;
            Refresh();
        }
    }

    /// <summary>
    /// The slow ring of light round the Choir and the beam over its prism: the one thing that moves and the one light of
    /// its own, near and far. It turns only while it is on screen, and looks at the hour twice a second for the beam.
    /// </summary>
    internal sealed class PlaceChoirHalo : MonoBehaviour
    {
        private const float TurnSeconds = 48f;
        private readonly List<UnityEngine.Object> _own = new List<UnityEngine.Object>();
        private readonly List<Vector3> _p = new List<Vector3>();
        private readonly List<Vector2> _uv = new List<Vector2>();
        private readonly List<int> _t = new List<int>();
        private readonly List<float> _a = new List<float>();
        private readonly List<byte> _part = new List<byte>();
        private Mesh _mesh;
        private Color32[] _paint;
        private bool _done, _solved, _asleep;
        private float _beam = -1f, _wait;

        internal T Keep<T>(T thing) where T : UnityEngine.Object { if (thing != null) _own.Add(thing); return thing; }

        /// <summary>The material of painted light that lies over the picture and goes down as the eye opens at night.</summary>
        internal static Material LightMaterial(string name)
        {
            Material m = BattleFx.LightMat(name, new Color(1.45f, 1.45f, 1.45f, 1f), Tex.SoftDot());
            if (m == null) return null;
            if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (m.HasProperty("_EyeShare")) m.SetFloat("_EyeShare", 1f);
            if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);
            return m;
        }

        internal static PlaceChoirHalo Make(Transform parent, bool done)
        {
            GameObject go = new GameObject("Choir halo");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, PlaceChoirPlan.HaloHeight, PlaceChoirPlan.CentreZ);
            PlaceChoirHalo halo = go.AddComponent<PlaceChoirHalo>();
            halo._done = done;
            halo.Shape();
            return halo;
        }

        private void Strip(IList<Vector3> pts, IList<Vector3> across, IList<float> alpha, byte part)
        {
            int first = _p.Count;
            for (int i = 0; i < pts.Count; i++)
                for (int k = -1; k <= 1; k++)
                {
                    _p.Add(pts[i] + across[Mathf.Min(i, across.Count - 1)] * k);
                    _uv.Add(new Vector2(0.5f + 0.5f * k, 0.5f));
                    _a.Add(alpha[Mathf.Min(i, alpha.Count - 1)]);
                    _part.Add(part);
                }
            for (int i = 0; i + 1 < pts.Count; i++)
                for (int k = 0; k < 2; k++)
                {
                    int a = first + i * 3 + k;
                    _t.Add(a); _t.Add(a + 1); _t.Add(a + 4); _t.Add(a); _t.Add(a + 4); _t.Add(a + 3);
                }
        }

        private void Shape()
        {
            const int n = 96;
            float tilt = PlaceChoirPlan.HaloTilt * Mathf.Deg2Rad, radius = PlaceChoirPlan.HaloRadius;
            List<Vector3> ring = new List<Vector3>(), flat = new List<Vector3>(), inner = new List<Vector3>(), outer = new List<Vector3>(), edge = new List<Vector3>();
            for (int i = 0; i <= n; i++)
            {
                float a = i * 2f * Mathf.PI / n;
                Vector3 dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(tilt), Mathf.Sin(a) * Mathf.Cos(tilt));
                ring.Add(dir * radius); flat.Add(dir * 0.9f); inner.Add(dir * (radius - 1.9f)); outer.Add(dir * (radius + 1.9f)); edge.Add(dir * 0.8f);
            }
            // The ring: a bright core seen from above and from the side, a dark blue line inside and outside it.
            Strip(ring, flat, new[] { 0.8f }, 0);
            Strip(ring, new[] { Vector3.up * 0.9f }, new[] { 0.8f }, 0);
            Strip(inner, edge, new[] { 0.5f }, 1);
            Strip(outer, edge, new[] { 0.5f }, 1);
            // The beam: from the tip of the prism up into the sky, wider and fainter as it climbs.
            float foot = PlaceChoirPlan.PrismTip.y - PlaceChoirPlan.HaloHeight;
            Vector3[] rise = { Vector3.up * foot, Vector3.up * (foot + 34f), Vector3.up * (foot + 105f), Vector3.up * (foot + 320f) };
            float[] strength = { 0.55f, 0.5f, 0.3f, 0f };
            Strip(rise, new[] { Vector3.right * 1.0f, Vector3.right * 2.2f, Vector3.right * 5f, Vector3.right * 13f }, strength, 2);
            Strip(rise, new[] { Vector3.forward * 1.0f, Vector3.forward * 2.2f, Vector3.forward * 5f, Vector3.forward * 13f }, strength, 2);
            _mesh = Keep(new Mesh { name = "Choir halo" });
            _mesh.SetVertices(_p);
            _mesh.SetUVs(0, _uv);
            _mesh.SetTriangles(_t, 0);
            _mesh.RecalculateBounds();
            _paint = new Color32[_p.Count];
            MeshFilter f = gameObject.AddComponent<MeshFilter>();
            f.sharedMesh = _mesh;
            MeshRenderer r = gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = Keep(LightMaterial("Choir halo"));
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            Paint(0f);
        }

        /// <summary>Gold for a place that is done, and the beam by day once the wheel is solved.</summary>
        internal void Show(bool done, bool solved)
        {
            if (done == _done && solved == _solved) return;
            _done = done; _solved = solved;
            Paint(Mathf.Max(_beam, solved || done ? 0.75f : 0f));
        }

        internal void Sleep(bool asleep) { _asleep = asleep; if (asleep) enabled = false; }

        private void Paint(float beam)
        {
            _beam = beam;
            Color core = _done ? new Color(1f, 0.55f, 0.12f) : new Color(0.04f, 0.34f, 1f), rim = _done ? new Color(0.20f, 0.07f, 0f) : new Color(0f, 0.08f, 0.16f);
            for (int i = 0; i < _paint.Length; i++)
            {
                Color c = _part[i] == 1 ? rim : core;
                float a = _a[i] * (_part[i] == 2 ? beam : 1f);
                _paint[i] = new Color32((byte)(c.r * 255f), (byte)(c.g * 255f), (byte)(c.b * 255f), (byte)(Mathf.Clamp01(a) * 255f));
            }
            _mesh.SetColors(_paint);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            transform.Rotate(0f, 360f / TurnSeconds * dt, 0f, Space.Self);
            _wait -= dt;
            if (_wait > 0f) return;
            _wait = 0.5f;
            float night = Game.Atmo != null ? Game.Atmo.NightFactor : 0f;
            float want = Mathf.Max(night, _solved || _done ? 0.75f : 0f);
            if (Mathf.Abs(want - _beam) > 0.04f) Paint(want);
        }

        private void OnBecameVisible() { if (!_asleep) enabled = true; }
        private void OnBecameInvisible() { enabled = false; }

        private void OnDestroy()
        {
            for (int i = 0; i < _own.Count; i++) if (_own[i] != null) Destroy(_own[i]);
            _own.Clear();
        }
    }
}
