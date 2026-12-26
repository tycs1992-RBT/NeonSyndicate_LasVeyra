using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>A beam of one family between two points. Set it every frame while it burns; Off gives it back.</summary>
    public sealed class BeamLook
    {
        internal BattleFx.BeamBody Body;
        internal WarFamily Family;

        /// <summary>Shows the beam from one point to another with this width in metres. Call it every frame while it burns.</summary>
        public void Set(Vector3 from, Vector3 to, float width)
        {
            if (Body == null)
            {
                // It was put out (by Off, or because nobody set it for a while): it lights again.
                Body = BattleFx.TakeBeam(Family);
                if (Body == null) return;
                Body.Owner = this;
            }
            Body.Set(from, to, width);
        }

        /// <summary>Puts the beam out and gives its parts back. Set lights it again.</summary>
        public void Off() { if (Body != null) Body.Free(); }
    }

    /// <summary>A field of crystal on the ground. It ends by itself; End lets it shrink away early.</summary>
    public sealed class ZoneLook
    {
        internal BattleFx.ZoneBody Body;

        /// <summary>True while the field still stands.</summary>
        public bool Live { get { return Body != null; } }

        /// <summary>Lets the field shrink away now.</summary>
        public void End() { if (Body != null) Body.Close(); }
    }

    public static partial class BattleFx
    {
        private const int BeamCap = 10, ZoneCap = 8, BeamPoints = 12, WindPoints = 40;
        private static readonly Vector3[] _windPts = new Vector3[WindPoints];

        private static readonly List<BeamBody> _beams = new List<BeamBody>();
        private static readonly List<ZoneBody> _zones = new List<ZoneBody>();
        private static readonly Vector3[] _beamPts = new Vector3[BeamPoints];

        private static void ResetBeams()
        {
            _beams.Clear();
            ResetBeamLight();
        }
        private static void ResetZones()
        {
            _zones.Clear();
            _fieldLine = null;
            for (int i = 0; i < _fieldLight.Length; i++) _fieldLight[i] = null;
        }

        private static readonly Material[] _fieldLight = new Material[4];
        private static Material _fieldLine;

        /// <summary>The light under a field: cut rays in the deep colour of its family, laid over the ground (added light turned cream on pale sand).</summary>
        private static Material FieldLight(WarFamily f)
        {
            int i = (int)f & 3;
            if (_fieldLight[i] == null)
            {
                Color c = PowerFlareRules.Deepen(Tint(f));
                _fieldLight[i] = PowerFx.Laid(LightMat("Battle field light " + f, new Color(c.r * 1.3f, c.g * 1.3f, c.b * 1.3f, 0.66f), Tex.PowerFlare(f)));
            }
            return _fieldLight[i];
        }

        /// <summary>The rim of a field, laid over the ground for the same reason. Its colour comes from the line itself.</summary>
        private static Material FieldLine
        {
            get
            {
                if (_fieldLine == null) _fieldLine = PowerFx.Laid(LightMat("Battle field rim", new Color(1.35f, 1.35f, 1.35f, 1f), null));
                return _fieldLine;
            }
        }

        /// <summary>
        /// A beam of a family: a burning lance, forked lightning, a black bar with a violet rim that pulls light in, or a
        /// thin clean ray. Call Set every frame and Off when it ends (a beam nobody sets for half a second puts itself out).
        /// </summary>
        public static BeamLook Beam(WarFamily f)
        {
            BeamLook look = new BeamLook { Family = f };
            BeamBody body = TakeBeam(f);
            if (body == null) return look;
            body.Owner = look;
            look.Body = body;
            return look;
        }

        internal static BeamBody TakeBeam(WarFamily f)
        {
            if (Root == null) return null;
            BeamBody body = null;
            for (int i = 0; i < _beams.Count && body == null; i++) if (!_beams[i].Taken && _beams[i].Root != null) body = _beams[i];
            if (body == null)
            {
                if (_beams.Count >= BeamCap) return null;
                body = new BeamBody();
                _beams.Add(body);
            }
            body.Begin(f);
            return body;
        }

        private static void StepBeams(float dt)
        {
            StepThreads();
            for (int i = 0; i < _beams.Count; i++) if (_beams[i].Taken) _beams[i].Step(dt);
        }

        /// <summary>
        /// A field of crystal that breaks out of the ground, stays dangerous for these seconds and shrinks away. Its rim is
        /// drawn on the ground in the outline of its family, so its edge is never in doubt.
        /// </summary>
        public static ZoneLook Zone(Vector3 at, float radius, WarFamily f, float seconds)
        {
            ZoneLook look = new ZoneLook();
            if (Root == null) return look;
            ZoneBody body = null;
            for (int i = 0; i < _zones.Count && body == null; i++) if (_zones[i].Owner == null && _zones[i].Root != null) body = _zones[i];
            if (body == null)
            {
                if (_zones.Count >= ZoneCap) return look;
                body = new ZoneBody();
                _zones.Add(body);
            }
            body.Begin(look, at, Mathf.Max(0.4f, radius), f, Mathf.Max(0.3f, seconds));
            return look;
        }

        private static void StepZones(float dt)
        {
            for (int i = 0; i < _zones.Count; i++) if (_zones[i].Owner != null) _zones[i].Step(dt);
        }

        /// <summary>A cluster of crystals over a disc one unit wide and one unit tall, the way each family grows.</summary>
        private static Mesh FieldMesh(WarFamily f)
        {
            return Kept("field " + f, () => GrownField(f) ?? PlainField(f));
        }

        /// <summary>A field is far wider than tall and its mesh is stretched to that: this makes every crystal slim enough to end up in its natural shape.</summary>
        private const float FieldSlim = 0.42f;
        /// <summary>The first grown crystal of the kit for each family.</summary>
        private static readonly int[] FieldFirst = { 8, 4, 1, 6 };

        /// <summary>The field from the kit's grown crystals of the family, one mesh; null when a part is missing.</summary>
        private static Mesh GrownField(WarFamily f)
        {
            if (!LookMats.On) return null;
            int kinds = f == WarFamily.Void ? 3 : 2, count = f == WarFamily.Void ? 12 : f == WarFamily.Storm ? 24 : 20;
            List<CombineInstance> pieces = new List<CombineInstance>();
            for (int k = 0; k < count; k++)
            {
                LookPart part = LookKit.Get("solo_" + (FieldFirst[(int)f & 3] + k % kinds));
                if (part == null || part.Levels.Length == 0) return null;
                int level = Mathf.Min(1, part.Levels.Length - 1), slot = System.Array.IndexOf(part.Slots[level], "crystal");
                if (slot < 0) return null;
                float share = (k + 0.5f) / count, r = Mathf.Sqrt(share) * 0.88f, a = k * 2.39996f;
                float tall = Mathf.Lerp(1f, 0.42f, share) * (0.78f + 0.22f * ((k * 5) % 4) / 3f);
                float lean = f == WarFamily.Void ? -14f * r : f == WarFamily.Glass ? 34f * r : 24f * r;
                Quaternion q = Quaternion.Euler(0f, 90f - a * Mathf.Rad2Deg, 0f) * Quaternion.Euler(lean, 0f, 0f) * Quaternion.Euler(0f, k * 77f, 0f);
                Vector3 foot = new Vector3(Mathf.Cos(a) * r, -0.05f, Mathf.Sin(a) * r);
                CombineInstance one = new CombineInstance { mesh = part.Levels[level], subMeshIndex = slot };
                one.transform = Matrix4x4.Translate(foot) * Matrix4x4.Scale(new Vector3(FieldSlim, 1f, FieldSlim)) * Matrix4x4.Rotate(q) * Matrix4x4.Scale(Vector3.one * (tall / Mathf.Max(0.05f, part.Bounds.max.y)));
                pieces.Add(one);
            }
            return LookJoin.Pieces("field " + f, pieces);
        }

        private static Material FieldCrystal(WarFamily f)
        {
            string style = f == WarFamily.Ember ? "ember" : f == WarFamily.Storm ? "storm" : f == WarFamily.Void ? "void" : "glass";
            return LookMats.On && LookKit.Get("solo_" + FieldFirst[(int)f & 3]) != null ? LookMats.FightSurface("solo_" + FieldFirst[(int)f & 3], "crystal", style) : null;
        }

        private static Mesh PlainField(WarFamily f)
        {
            {
                List<Vector3> p = new List<Vector3>(), n = new List<Vector3>();
                List<int> t = new List<int>();
                int count = f == WarFamily.Ember ? 22 : f == WarFamily.Storm ? 30 : f == WarFamily.Void ? 11 : 18;
                for (int k = 0; k < count; k++)
                {
                    float share = (k + 0.5f) / count, r = Mathf.Sqrt(share) * 0.90f, a = k * 2.39996f;
                    Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    float tall = Mathf.Lerp(1f, 0.45f, share) * (0.8f + 0.2f * ((k * 5) % 4) / 3f);
                    switch (f)
                    {
                        case WarFamily.Ember:
                            LookGear.Shard(p, n, t, d * r - Vector3.up * 0.1f, (Vector3.up + d * (0.35f * r)).normalized, 0.050f, tall, a);
                            break;
                        case WarFamily.Storm:
                            LookGear.Shard(p, n, t, d * r - Vector3.up * 0.1f, (Vector3.up + d * (0.5f * r)).normalized, 0.026f, tall * 0.85f, a);
                            LookGear.Shard(p, n, t, d * r + Vector3.up * (tall * 0.35f), (Vector3.up * 0.5f + new Vector3(-d.z, 0f, d.x)).normalized, 0.016f, tall * 0.35f, a);
                            break;
                        case WarFamily.Void:
                            LookGear.Shard(p, n, t, d * r - Vector3.up * 0.1f, (Vector3.up - d * (0.22f * r)).normalized, 0.115f, tall * 0.62f, a);
                            break;
                        default:
                            LookGear.Shard(p, n, t, d * r - Vector3.up * 0.1f, (Vector3.up + d * (0.85f * r)).normalized, 0.040f, tall * 0.9f, a);
                            break;
                    }
                }
                return Bake(p, n, t);
            }
        }

        // ------------------------------------------------------------------ one pooled beam

        internal sealed partial class BeamBody
        {
            public Transform Root;
            public BeamLook Owner;
            public bool Taken;

            private readonly LineRenderer _sheath, _core, _fork;
            private WarFamily _family;
            private Vector3 _from, _to;
            private float _width, _idle, _jag, _end;
            private bool _shown;

            public BeamBody()
            {
                GameObject go = new GameObject("Beam");
                go.transform.SetParent(BattleFx.Root, false);
                Root = go.transform;
                _sheath = MakeLine("Sheath", 0);
                _fork = MakeLine("Fork", 1);
                _core = MakeLine("Core", 2);
                GrowShards();
                go.SetActive(false);
            }

            private LineRenderer MakeLine(string name, int order)
            {
                GameObject go = new GameObject(name);
                go.transform.SetParent(Root, false);
                LineRenderer l = go.AddComponent<LineRenderer>();
                l.useWorldSpace = true;
                l.sharedMaterial = BeamCore;
                l.widthCurve = BeamShape;
                l.numCapVertices = 4;
                l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                l.receiveShadows = false;
                l.sortingOrder = order;
                l.positionCount = 2;
                return l;
            }

            public void Begin(WarFamily f)
            {
                Taken = true;
                _family = f;
                _idle = 0f;
                _jag = 0f;
                _end = 0f;
                _shown = false;
                Color light = PowerFlareRules.Deepen(PowerFlareRules.Deep(f)), hot = Hot(f);
                bool dark = f == WarFamily.Void, storm = f == WarFamily.Storm;
                _sheath.sharedMaterial = _fork.sharedMaterial = BeamSheath;
                _sheath.startColor = _sheath.endColor = new Color(light.r, light.g, light.b, f == WarFamily.Glass ? 0.70f : 0.88f);
                _core.sharedMaterial = dark ? BeamDark : BeamCore;
                _core.startColor = _core.endColor = dark ? new Color(0.015f, 0.004f, 0.03f, 0.94f) : hot;
                _fork.startColor = _fork.endColor = light;
                _fork.enabled = storm || f == WarFamily.Ember;
                _sheath.positionCount = storm ? BeamPoints : 2;
                _fork.positionCount = storm ? BeamPoints : WindPoints;
                _fork.numCornerVertices = storm ? 0 : 3;
                _core.positionCount = 2;
                DressShards(f);
            }

            public void Free()
            {
                if (Owner != null) Owner.Body = null;
                Owner = null;
                Taken = false;
                _shown = false;
                if (Root != null) Root.gameObject.SetActive(false);
            }

            public void Set(Vector3 from, Vector3 to, float width)
            {
                _from = from;
                _to = to;
                _width = Mathf.Max(0.02f, width) * (Calm ? 0.8f : 1f);
                _idle = 0f;
                if (!_shown)
                {
                    _shown = true;
                    _jag = 0.05f;
                    Root.gameObject.SetActive(true);
                    Draw(true);
                    Fly(0f);
                    return;
                }
                Draw(false);
            }

            private void Jag(LineRenderer line, float wild)
            {
                for (int i = 0; i < BeamPoints; i++)
                {
                    float s = i / (float)(BeamPoints - 1);
                    _beamPts[i] = Vector3.Lerp(_from, _to, s) + Random.insideUnitSphere * (wild * Mathf.Sin(s * Mathf.PI));
                }
                line.SetPositions(_beamPts);
            }

            /// <summary>
            /// A thread of fire that winds round the beam and runs along it. A jagged line, which it used to be, folds into a
            /// flat zigzag as soon as one looks along the beam, and the one it is aimed at always does.
            /// </summary>
            private void Wind(LineRenderer line, float radius)
            {
                Vector3 way = _to - _from;
                float l = way.magnitude;
                if (l < 0.05f) return;
                way /= l;
                Quaternion face = Quaternion.LookRotation(way, Mathf.Abs(way.y) > 0.95f ? Vector3.forward : Vector3.up);
                float turns = Mathf.Clamp(l / 3.2f, 1f, 3.5f), start = Time.time * (Calm ? 4f : 11f);
                for (int i = 0; i < WindPoints; i++)
                {
                    float s = i / (float)(WindPoints - 1), a = s * turns * Mathf.PI * 2f - start;
                    float r = radius * Mathf.Min(1f, Mathf.Sin(s * Mathf.PI) * 1.6f) * (0.86f + 0.14f * Mathf.Sin(a * 2.7f + start));
                    _windPts[i] = _from + way * (s * l) + face * new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f);
                }
                line.SetPositions(_windPts);
            }

            private void Draw(bool jag)
            {
                // The soft rims take half of a line's width, so it is drawn wider; it beats like something alive.
                float w = _width * (Calm ? 1.8f : 1.8f + 0.16f * Mathf.Sin(Time.time * 37f) + 0.08f * Mathf.Sin(Time.time * 91f));
                _core.SetPosition(0, _from);
                _core.SetPosition(1, _to);
                switch (_family)
                {
                    case WarFamily.Ember:
                        _sheath.SetPosition(0, _from); _sheath.SetPosition(1, _to);
                        _sheath.widthMultiplier = w;
                        _core.widthMultiplier = w * 0.38f;
                        _fork.widthMultiplier = Mathf.Min(w * 0.20f, 0.17f);
                        Wind(_fork, Mathf.Min(w * 0.42f, 0.62f));
                        break;
                    case WarFamily.Storm:
                        _sheath.widthMultiplier = w * 0.34f;
                        _fork.widthMultiplier = Mathf.Min(w * 0.22f, 0.16f);
                        _core.widthMultiplier = w * 0.16f;
                        // On a short way a wild line folds into a scribble: it may swing out by a share of its length only.
                        float calm = (_to - _from).magnitude;
                        if (jag) { Jag(_sheath, Mathf.Min(calm * 0.09f, Mathf.Clamp(w * 1.6f, 0.12f, 0.5f))); Jag(_fork, Mathf.Min(calm * 0.15f, Mathf.Clamp(w * 2.6f, 0.2f, 0.9f))); }
                        break;
                    case WarFamily.Void:
                        _sheath.SetPosition(0, _from); _sheath.SetPosition(1, _to);
                        _sheath.widthMultiplier = w * 1.45f;
                        _core.widthMultiplier = w;
                        break;
                    default:
                        _sheath.SetPosition(0, _from); _sheath.SetPosition(1, _to);
                        _sheath.widthMultiplier = w * 0.55f;
                        _core.widthMultiplier = w * 0.16f;
                        break;
                }
            }

            public void Step(float dt)
            {
                if (Root == null) { Free(); return; }
                if (!_shown) { _idle += dt; if (_idle > 6f) Free(); return; }
                _idle += dt;
                if (_idle > 0.5f) { Free(); return; }
                Fly(dt);
                _jag -= dt;
                if (_jag <= 0f)
                {
                    _jag = _family == WarFamily.Storm ? 0.045f : 0.07f;
                    Draw(true);
                }
                _end -= dt;
                if (_end > 0f) return;
                _end = Calm ? 0.16f : 0.08f;
                Vector3 way = (_to - _from).normalized, along = Vector3.Lerp(_from, _to, Random.value);
                switch (_family)
                {
                    case WarFamily.Ember:
                        Motes(_family, along, Vector3.up, 1.2f, 0.6f, 0.05f, 0.8f, 1);
                        Motes(_family, _to, -way + Vector3.up, 3f, 0.9f, 0.06f, 0.6f, 2);
                        break;
                    case WarFamily.Storm:
                        Motes(_family, _to, -way, 7f, 1.1f, 0.05f, 0.2f, 3);
                        break;
                    case WarFamily.Void:
                        Inward(_family, along, Mathf.Max(0.5f, _width * 3f), 2, 0.05f);
                        Inward(_family, _to, Mathf.Max(0.6f, _width * 3.5f), 2, 0.06f);
                        break;
                    default:
                        Motes(_family, _to, -way, 1.5f, 1f, 0.035f, 0.5f, 2);
                        break;
                }
            }
        }

        // ------------------------------------------------------------------ one pooled field

        internal sealed class ZoneBody
        {
            public Transform Root;
            public ZoneLook Owner;

            private readonly MeshRenderer _field, _veins;
            private readonly MeshFilter _fieldMesh;
            private readonly LineRenderer _rim;
            private WarFamily _family;
            private float _age, _seconds, _radius, _tall, _tick;

            public ZoneBody()
            {
                GameObject go = new GameObject("Field");
                go.transform.SetParent(BattleFx.Root, false);
                Root = go.transform;
                _field = Part("Crystals", Root, null, null);
                _fieldMesh = _field.GetComponent<MeshFilter>();
                _veins = Part("Light", Root, Square(), null);
                _veins.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                GameObject rim = new GameObject("Rim");
                rim.transform.SetParent(Root, false);
                rim.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                rim.transform.localPosition = Vector3.up * 0.07f;
                _rim = rim.AddComponent<LineRenderer>();
                _rim.useWorldSpace = false;
                _rim.loop = true;
                _rim.alignment = LineAlignment.TransformZ;
                _rim.sharedMaterial = FieldLine;
                _rim.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _rim.receiveShadows = false;
                go.SetActive(false);
            }

            public void Begin(ZoneLook owner, Vector3 at, float radius, WarFamily f, float seconds)
            {
                Owner = owner;
                owner.Body = this;
                _family = f;
                _age = 0f;
                _tick = 0f;
                _seconds = seconds;
                _radius = radius;
                _tall = Mathf.Clamp(radius * 0.5f, 0.55f, 1.4f) * (Calm ? 0.7f : 1f);
                Vector3 normal;
                Vector3 ground = Ground(at, out normal);
                Root.SetPositionAndRotation(ground, Quaternion.FromToRotation(Vector3.up, normal) * Quaternion.Euler(0f, Random.value * 360f, 0f));
                _fieldMesh.sharedMesh = FieldMesh(f);
                _field.sharedMaterial = FieldCrystal(f) ?? (f == WarFamily.Ember ? Lit(f) : Stone(f));
                _veins.sharedMaterial = FieldLight(f);
                _veins.transform.localPosition = Vector3.up * (f == WarFamily.Void ? 0.10f : 0.06f);
                _veins.transform.localScale = Vector3.one * (radius * (f == WarFamily.Void ? 1.5f : 2.2f));
                _rim.positionCount = PulseShape(f).Length;
                _rim.SetPositions(Scaled(f, radius));
                Color c = PowerFlareRules.Deepen(Tint(f));
                c.a = 0.9f;
                _rim.startColor = _rim.endColor = c;
                Root.gameObject.SetActive(true);
                Shards(f, ground + Vector3.up * 0.2f, Vector3.up, 4.5f, 0.8f, 0.09f, 0.7f, 8);
                BattleFx.Ring(f, ground + normal * 0.1f, normal, f == WarFamily.Void ? radius * 1.5f : radius * 0.2f, f == WarFamily.Void ? radius * 0.2f : radius * 1.25f, 0.10f, 0.3f, true);
                Glint(ground + Vector3.up * 0.6f, f, 2.6f, radius * 2.5f + 3f, 0.2f);
                Step(0f);
            }

            public void Close()
            {
                if (_seconds - _age > 0.5f) _seconds = _age + 0.5f;
            }

            private void Free()
            {
                if (Owner != null) Owner.Body = null;
                Owner = null;
                if (Root != null) Root.gameObject.SetActive(false);
            }

            public void Step(float dt)
            {
                if (Root == null) { Free(); return; }
                _age += dt;
                if (_age >= _seconds) { Free(); return; }
                float size = BattleFxMath.Zone(_age, _seconds);
                _veins.transform.localScale = Vector3.one * Mathf.Max(0.001f, _radius * (_family == WarFamily.Void ? 1.5f : 2.2f) * Mathf.Min(1f, size));
                _field.transform.localScale = new Vector3(_radius, Mathf.Max(0.001f, _tall * size), _radius);
                // The rim keeps its width in metres and thins out only while the field leaves.
                _rim.widthMultiplier = 0.085f * Mathf.Min(1f, size);
                _tick -= dt;
                if (_tick > 0f) return;
                _tick = Calm ? 0.3f : 0.14f;
                Vector2 spot = Random.insideUnitCircle * (_radius * 0.9f);
                Vector3 at = Root.position + Root.rotation * new Vector3(spot.x, 0.15f, spot.y);
                switch (_family)
                {
                    case WarFamily.Ember: Motes(_family, at, Vector3.up, 1.4f, 0.4f, 0.06f, 1.1f, 2); break;
                    case WarFamily.Storm: Motes(_family, at + Vector3.up * (_tall * 0.6f), Random.onUnitSphere, 6f, 0.6f, 0.05f, 0.18f, 3); break;
                    case WarFamily.Void: Inward(_family, Root.position + Vector3.up * (_tall * 0.5f), _radius * 1.2f, 2, 0.06f); break;
                    default: Motes(_family, at + Vector3.up * _tall, Vector3.down, 0.3f, 0.6f, 0.035f, 0.9f, 2); break;
                }
            }
        }
    }
}
