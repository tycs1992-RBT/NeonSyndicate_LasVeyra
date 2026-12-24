using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// The standing Stormcage Spire: owns everything it made (and takes it away with itself), moves the five doors, the
    /// lift, the hoist and the sled, keeps the wheel of the three engines, and turns the place pale and quiet when it
    /// is done. The same class carries the far shape, which only stands there and never ticks. This file builds it;
    /// Live moves it; Light paints its light and its lightning.
    /// </summary>
    public sealed partial class PlaceCageRig : MonoBehaviour
    {
        private const float DoorTime = 1.2f, NearRange = 250f;
        private const int Doors = 5;
        /// <summary>The surfaces everything that never moves is joined by: one mesh and one draw call each.</summary>
        private static readonly string[] SurfaceOrder = { "iron", "rust", "sand", "crystal", "f0", "f2", "f3" };
        private static readonly Color Storm = new Color(0.25f, 0.92f, 1f), Pale = new Color(0.80f, 0.95f, 1f), Calm = new Color(0.72f, 0.86f, 0.92f);
        private static bool _warned;

        private readonly List<UnityEngine.Object> _owned = new List<UnityEngine.Object>();
        private readonly Dictionary<string, List<CombineInstance>> _by = new Dictionary<string, List<CombineInstance>>(StringComparer.Ordinal);
        private readonly Transform[] _doors = new Transform[Doors];
        private readonly Renderer[] _doorLook = new Renderer[Doors];
        private readonly BoxCollider[] _doorBox = new BoxCollider[Doors];
        private readonly float[] _doorShut = new float[Doors], _doorDrop = new float[Doors], _doorAt = new float[Doors];
        private readonly bool[] _doorOpen = new bool[Doors];
        private readonly Transform[] _mover = new Transform[PlaceCagePlan.Movers];
        private readonly Vector3[] _moverAt = new Vector3[PlaceCagePlan.Movers];
        private readonly Material[] _surface = new Material[SurfaceOrder.Length];
        private Material _iron;
        private Mesh _liftMesh, _doorMesh;
        private Transform _solids;
        private float _yaw;
        private bool _done, _far, _near = true, _moving, _built;

        /// <summary>True once the place is done: pale, quiet, the gate and the sled gate open.</summary>
        public bool Done { get { return _done; } }

        /// <summary>The engines that run, one bit for each.</summary>
        public int EnginesLit { get { return _wheel.Lit; } }

        internal static void ResetStatics() { _warned = false; }

        /// <summary>Makes the frame, the materials, the five doors and the three runners; the rest follows in Step.</summary>
        internal static PlaceCageRig Begin(PlaceSite s, Transform root, PlaceParts p)
        {
            GameObject go = new GameObject(string.IsNullOrEmpty(s.Name) ? "Stormcage Spire" : s.Name);
            if (root != null) go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(s.Origin, Quaternion.Euler(0f, s.Yaw, 0f));
            PlaceCageRig rig = go.AddComponent<PlaceCageRig>();
            rig._done = s.Done;
            rig._yaw = s.Yaw;
            rig.MakeMaterials();
            rig.MakeDoors(p);
            rig.MakeMovers();
            p.SetDoor = rig.SetDoor;
            p.SetDone = rig.SetDone;
            return rig;
        }

        /// <summary>One step of the build (1 to PlaceCage.StepCount - 1): solid boxes first, then the iron one surface a step, then light.</summary>
        internal void Step(int step)
        {
            int third = PlaceCagePlan.SolidCount / 3;
            switch (step)
            {
                case 1: MakeSolids(0, third); break;
                case 2: MakeSolids(third, third * 2); break;
                case 3: MakeSolids(third * 2, PlaceCagePlan.SolidCount); break;
                case 4: GatherAll(); break;
                case 5: case 6: case 7: case 8: case 9: case 10: case 11: Join(step - 5); break;
                case 12: DressMovers(); DressDoors(); break;
                case 13: MakeGlow(); MakeHoop(); break;
                case 14: MakeSky(); break;
                default:
                    _by.Clear();
                    MakeLights();
                    PlaceSounds.Bed(PlaceId.Cage, transform, _done);
                    // The round plate of the foot and the pad of the sled stay bare: no grass grows through iron.
                    LookGround.Bare(transform.TransformPoint(PlaceCagePlan.Axis), PlaceCagePlan.PlinthRadius + 1f);
                    LookGround.Bare(transform.TransformPoint(PlaceCagePlan.SledFoot), 9f);
                    _built = true;
                    _strikeClock = PlaceCageRules.StrikeEvery - 2f;
                    Apply(true);
                    break;
            }
        }

        /// <summary>The far shape: the tower in one mesh, the hoop that turns, the lightning and its ring. Three draw calls, no script ticks.</summary>
        internal void MakeFar(bool done)
        {
            _far = true;
            _done = done;
            enabled = false;
            MakeMaterials();
            LookPart part = Part("place_cage_far");
            if (part != null) Shapes.MeshObject("Cage far", part.Levels[0], new[] { _iron }, transform, false);
            MakeFarSky();
        }

        // ------------------------------------------------------------------ materials

        private static Color C(float r, float g, float b) { return new Color(r, g, b); }

        private T Own<T>(T thing) where T : UnityEngine.Object
        {
            if (thing != null) _owned.Add(thing);
            return thing;
        }

        private static Material Kit(Material m)
        {
            if (m != null && m.HasProperty("_Kit")) m.SetFloat("_Kit", 1f);
            return m;
        }

        private static LookPart Part(string name)
        {
            LookPart part = LookKit.Get(name);
            if (part != null && part.Levels != null && part.Levels.Length > 0 && part.Levels[0] != null) return part;
            if (!_warned)
            {
                _warned = true;
                Log.Warn("Stormcage Spire: kit part " + name + " is missing (Resources/Look/Kit/place_cage_*); the place stays solid but is partly unseen.");
            }
            return null;
        }

        private void MakeMaterials()
        {
            Material rust = null, sand = null, crystal = null;
            if (LookKit.On)
            {
                // Dead iron: dark, riveted plate with a dull sheen. Rust for the straps and the rivet bands, glass sand at the foot.
                LookRow iron = new LookRow { Map = "MetalPlate2", Tile = 1.6f, Desat = 1f, Bump = 1.4f, Metal = 0.45f, Smooth = 0.75f, SmoothAdd = 0.04f, Grime = 0.5f, Moss = 0f, Dust = 0.2f, Snow = 0f, Wet = 0f };
                _iron = Kit(Own(LookMats.Make("Cage iron", iron, LookMats.TintTo(iron, C(0.235f, 0.250f, 0.280f)))));
                LookRow red = new LookRow { Map = "MetalRust", Tile = 1.4f, Bump = 1.2f, Metal = 0.3f, Smooth = 0.5f, Grime = 0.45f, Moss = 0f, Dust = 0.25f, Snow = 0f, Wet = 0f };
                rust = Kit(Own(LookMats.Make("Cage rust", red, LookMats.TintTo(red, C(0.24f, 0.115f, 0.065f)))));
                LookRow glass = new LookRow { Map = "Sand", Tile = 3.2f, Bump = 0.7f, Smooth = 0.75f, SmoothAdd = 0.1f, Grime = 0f, Moss = 0f, Dust = 0f, Snow = 0f, Wet = 0f };
                sand = Kit(Own(LookMats.Make("Cage glass sand", glass, LookMats.TintTo(glass, C(0.36f, 0.39f, 0.37f)))));
                crystal = LookMats.FamilyCrystal("storm");
            }
            if (_iron == null) _iron = Mats.Solid(C(0.20f, 0.215f, 0.24f), 0.4f);
            if (rust == null) rust = Mats.Solid(C(0.22f, 0.11f, 0.06f), 0.2f);
            if (sand == null) sand = Mats.Solid(C(0.36f, 0.39f, 0.37f), 0.5f);
            if (crystal == null) crystal = Lit("Cage crystal", Storm, 1.4f);
            _surface[0] = _iron;
            _surface[1] = rust;
            _surface[2] = sand;
            _surface[3] = crystal;
            if (_far) { MakeLightMaterials(); return; }
            // What the engines show and what they ask for: the crystal of that family, as the war shows it everywhere.
            _surface[4] = Family("ember", WarFamily.Ember);
            _surface[5] = Family("void", WarFamily.Void);
            _surface[6] = Family("glass", WarFamily.Glass);
            MakeLightMaterials();
        }

        private Material Family(string style, WarFamily f)
        {
            Material m = LookKit.On ? LookMats.FamilyCrystal(style) : null;
            return m != null ? m : Lit("Cage " + style, BattleFx.Tint(f), 1.4f);
        }

        /// <summary>Cut crystal that carries its own light, one of a kind so the place may keep it.</summary>
        private Material Lit(string name, Color c, float power)
        {
            Material from = LookMats.GearGlow(c, power);
            Material m = Own(new Material(from != null ? from : Mats.Emissive(c, power)));
            if (m.HasProperty("_EyeOwn")) m.SetFloat("_EyeOwn", 1f);
            m.name = name;
            return m;
        }

        // ------------------------------------------------------------------ the iron that never moves

        private static void Gather(Dictionary<string, List<CombineInstance>> by, LookPart part, Matrix4x4 at, int family, bool oneSurface)
        {
            string[] slots = part.Slots[0];
            for (int s = 0; s < slots.Length && s < part.Levels[0].subMeshCount; s++)
            {
                string slot = oneSurface ? "iron" : slots[s];
                // The gem of another family wears that family's crystal; Storm is the crystal of the place itself.
                if (slot == "crystal" && family >= 0 && family != (int)WarFamily.Storm) slot = "f" + family;
                else if (Array.IndexOf(SurfaceOrder, slot) < 0) slot = "iron";
                List<CombineInstance> list;
                if (!by.TryGetValue(slot, out list)) by[slot] = list = new List<CombineInstance>();
                list.Add(new CombineInstance { mesh = part.Levels[0], subMeshIndex = s, transform = at });
            }
        }

        /// <summary>Sorts every standing piece of the plan by its surface. Only lists are made here; Join makes the meshes.</summary>
        private void GatherAll()
        {
            _by.Clear();
            int n = PlaceCagePlan.PieceCount;
            for (int i = 0; i < n; i++)
            {
                CagePiece q = PlaceCagePlan.Piece(i);
                LookPart part = Part(q.Part);
                if (part == null) continue;
                Gather(_by, part, Matrix4x4.TRS(q.At, Quaternion.Euler(q.Pitch, q.Yaw, 0f), q.Scale), q.Family, false);
            }
        }

        /// <summary>One surface of the standing iron as one mesh: one draw call. Iron and rust throw shadows.</summary>
        private void Join(int surface)
        {
            if (surface < 0 || surface >= SurfaceOrder.Length || _surface[surface] == null) return;
            List<CombineInstance> list;
            if (!_by.TryGetValue(SurfaceOrder[surface], out list) || list.Count == 0) return;
            Mesh mesh = Own(LookJoin.Pieces("Cage " + SurfaceOrder[surface], list));
            if (mesh == null) return;
            Shapes.MeshObject("Cage " + SurfaceOrder[surface], mesh, new[] { _surface[surface] }, transform, surface < 2);
        }

        /// <summary>A part of the kit as one mesh of one surface (iron), so each runner and each door is a single draw call.</summary>
        private Mesh Whole(string name)
        {
            LookPart part = Part(name);
            if (part == null) return null;
            Dictionary<string, List<CombineInstance>> by = new Dictionary<string, List<CombineInstance>>(StringComparer.Ordinal);
            Gather(by, part, Matrix4x4.identity, -1, true);
            List<CombineInstance> list;
            return by.TryGetValue("iron", out list) ? Own(LookJoin.Pieces(name + " whole", list)) : null;
        }

        private void MakeSolids(int from, int to)
        {
            if (_solids == null)
            {
                _solids = new GameObject("Cage solids").transform;
                _solids.SetParent(transform, false);
                _solids.gameObject.layer = Layers.World;
            }
            for (int i = from; i < to; i++)
            {
                CageSolid s = PlaceCagePlan.Solid(i);
                GameObject go = new GameObject("Solid");
                go.layer = Layers.World;
                go.transform.SetParent(_solids, false);
                go.transform.localPosition = s.At;
                go.transform.localRotation = Quaternion.Euler(s.Pitch, s.Yaw, 0f);
                go.AddComponent<BoxCollider>().size = s.Size;
            }
        }

        private static BoxCollider Box(Transform on, CageSolid s, Vector3 pivot)
        {
            BoxCollider box = on.gameObject.AddComponent<BoxCollider>();
            box.size = s.Size;
            box.center = s.At - pivot;
            return box;
        }

        private Transform Moving(string name, Vector3 pivot)
        {
            GameObject go = new GameObject(name);
            go.layer = Layers.World;
            go.transform.SetParent(transform, false);
            go.transform.localPosition = pivot;
            return go.transform;
        }

        /// <summary>The five doors as bare transforms with their solid plug; they get their iron in DressDoors.</summary>
        private void MakeDoors(PlaceParts p)
        {
            for (int i = 0; i < Doors; i++)
            {
                CageSolid s = PlaceCagePlan.Door(i);
                Vector3 pivot = new Vector3(s.At.x, s.At.y - s.Size.y * 0.5f, s.At.z);
                _doors[i] = Moving("Cage door " + i, pivot);
                _doorBox[i] = Box(_doors[i], s, pivot);
                _doorShut[i] = pivot.y;
                _doorDrop[i] = s.Size.y + 0.3f;
                p.Doors[i] = _doors[i];
            }
        }

        /// <summary>The lift, the hoist and the sled as a floor with two side rails; they get their iron in DressMovers.</summary>
        private void MakeMovers()
        {
            for (int m = 0; m < PlaceCagePlan.Movers; m++)
            {
                // The lift waits at the foot, the hoist at the wheel room, the sled at the head of its rail.
                _goal[m] = m == PlaceCagePlan.Hoist ? 1 : 0;
                _from[m] = _goal[m];
                Vector3 top = PlaceCagePlan.Stop(m, _goal[m]);
                _moverAt[m] = top;
                _mover[m] = Moving("Cage runner " + m, top);
                Box(_mover[m], PlaceCagePlan.MoverFloor(top), top);
                Box(_mover[m], PlaceCagePlan.MoverRailBox(m, top, 0), top);
                Box(_mover[m], PlaceCagePlan.MoverRailBox(m, top, 1), top);
            }
        }

        private void DressMovers()
        {
            _liftMesh = Whole("place_cage_lift");
            if (_liftMesh == null) return;
            for (int m = 0; m < PlaceCagePlan.Movers; m++)
            {
                GameObject go = Shapes.MeshObject("Cage runner look", _liftMesh, new[] { _iron }, _mover[m], true);
                if (m == PlaceCagePlan.Hoist) go.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            }
        }

        private void DressDoors()
        {
            _doorMesh = Whole("place_cage_door");
            if (_doorMesh == null) return;
            for (int i = 0; i < Doors; i++)
            {
                if (_doors[i] == null) continue;
                CageSolid s = PlaceCagePlan.Door(i);
                // The shutter of the kit is 3.6 m wide and 4.5 m high; a door that lies along z is that shutter turned a quarter.
                bool alongX = s.Size.x > s.Size.z;
                GameObject go = Shapes.MeshObject("Cage door look", _doorMesh, new[] { _iron }, _doors[i], true);
                go.transform.localRotation = Quaternion.Euler(0f, alongX ? 0f : 90f, 0f);
                go.transform.localScale = new Vector3((alongX ? s.Size.x : s.Size.z) / 3.6f, s.Size.y / 4.5f, 1f);
                _doorLook[i] = go.GetComponent<MeshRenderer>();
            }
        }

        // ------------------------------------------------------------------ doors and the done state

        /// <summary>
        /// Opens or shuts a door (0 the gate of the lift, 1 the wheel door to the hoist, 2 the dock of the top ring,
        /// 3 the shrine door, 4 the gate of the sled): it sinks in about 1.2 s. An open gate also means the lift runs,
        /// an open wheel door that the three engines run (so a loaded game stands right).
        /// </summary>
        public void SetDoor(int door, bool open)
        {
            if (door < 0 || door >= Doors || _doors[door] == null) return;
            _doorOpen[door] = open;
            _moving = true;
            if (open && door == 1 && !_wheel.Solved)
            {
                _wheel = PlaceCageRules.SolvedWheel();
                _liveDirty = true;
            }
        }

        /// <summary>Done: the storm light turns pale and steady, the lightning rests, the gate and the sled gate stand open.</summary>
        public void SetDone(bool done)
        {
            _done = done;
            Apply(false);
        }

        private void Apply(bool atOnce)
        {
            ApplyLight();
            if (!_done || _far) return;
            SetDoor(0, true);
            SetDoor(4, true);
            if (!atOnce) return;
            _doorAt[0] = 1f;
            _doorAt[4] = 1f;
            MoveDoors(0f);
        }

        private void MoveDoors(float dt)
        {
            bool moving = false;
            for (int i = 0; i < Doors; i++)
            {
                if (_doors[i] == null) continue;
                float to = _doorOpen[i] ? 1f : 0f;
                _doorAt[i] = Mathf.MoveTowards(_doorAt[i], to, dt / DoorTime);
                if (!Mathf.Approximately(_doorAt[i], to)) moving = true;
                float t = _doorAt[i] * _doorAt[i] * (3f - 2f * _doorAt[i]);
                Vector3 at = _doors[i].localPosition;
                at.y = _doorShut[i] - _doorDrop[i] * t;
                _doors[i].localPosition = at;
                // A door that has sunk all the way is not drawn.
                if (_doorLook[i] != null) _doorLook[i].enabled = _doorAt[i] < 1f;
                if (_doorBox[i] != null) _doorBox[i].enabled = _doorAt[i] < 1f;
            }
            _moving = moving;
        }

        private void OnDestroy()
        {
            PlaceCage.Gone(this);
            for (int i = 0; i < _owned.Count; i++) if (_owned[i] != null) Destroy(_owned[i]);
            _owned.Clear();
        }
    }
}
