using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// The standing Veilwell: owns everything it made (and takes it away with itself), keeps two sets of solid boxes
    /// (the Veil's and the outer world's) and shows the tower or the disc with them, grows the mirror stairs, keeps
    /// the wheel of four, moves the hub and the four door stones, and sets him down at the foot of the tower when the
    /// floor under him stops being real. The same class carries the far shape, which only stands there.
    /// This file builds it; Live moves it; Light paints its light.
    /// </summary>
    public sealed partial class PlaceWellRig : MonoBehaviour
    {
        private const float DoorTime = 1.2f, NearRange = 250f;
        private const int Doors = 5, Stairs = PlaceWellPlan.Stairs, Sockets = PlaceWellRules.Sockets;
        private static readonly Color VeilLight = new Color(0.70f, 0.26f, 1f), Calm = new Color(0.96f, 0.84f, 0.96f), CalmLight = new Color(0.58f, 0.30f, 0.95f), Day = new Color(1f, 0.93f, 0.84f);
        private static readonly string[] Style = { "ember", "storm", "glass", "void" };

        private readonly List<Object> _owned = new List<Object>();
        private readonly List<MeshRenderer> _glowing = new List<MeshRenderer>();
        private readonly List<int> _glowSlot = new List<int>();
        private readonly List<Renderer> _zGround = new List<Renderer>(), _zRing = new List<Renderer>(), _zHalls = new List<Renderer>(), _zReal = new List<Renderer>(), _zVeil = new List<Renderer>(), _zWheel = new List<Renderer>();
        private readonly Renderer[] _stairLook = new Renderer[Stairs], _doorLook = new Renderer[Doors], _keyLook = new Renderer[Sockets];
        private readonly int[] _keySlot = { -1, -1, -1, -1 };
        private readonly Transform[] _doors = new Transform[Doors], _stair = new Transform[Stairs];
        private readonly GameObject[] _stairSolid = new GameObject[Stairs];
        private readonly float[] _doorShut = new float[Doors], _doorDrop = new float[Doors], _doorAt = new float[Doors], _growT = new float[Stairs];
        private readonly bool[] _doorOpen = new bool[Doors];
        private readonly Material[] _family = new Material[Sockets], _keyDim = new Material[Sockets];
        private Material _bone, _boneIn, _dark, _glowHot, _glowCalm;
        private GameObject _solidVeil, _solidReal, _hubSolid;
        private Transform _solids, _hub;
        private Renderer _keysReal, _keysVeil;
        private float _yaw, _hubTop;
        private int _lit, _grown, _zoneKey = -1;
        private bool _done, _far, _near = true, _moving, _built, _inner, _shown, _pausedDrain, _hooked;

        /// <summary>True once the place is done: pale and still.</summary>
        public bool Done { get { return _done; } }

        /// <summary>The sockets that are open, one bit for each.</summary>
        public int SocketsLit { get { return _lit; } }

        /// <summary>The mirror stairs that have grown (or are growing), one bit for each.</summary>
        public int StairsGrown { get { return _grown; } }

        /// <summary>True when the stones hum: the next thing he can do lies in the other world.</summary>
        public bool Humming { get; private set; }

        /// <summary>The place as the plain maths sees it now.</summary>
        internal WellState State { get { return new WellState { Inner = _inner, Grown = SolidStairs(), Hub = _hubTop }; } }

        /// <summary>Makes the frame, the materials, the five doors and the hub; the rest follows in Step.</summary>
        internal static PlaceWellRig Begin(PlaceSite s, Transform root, PlaceParts p)
        {
            GameObject go = new GameObject(string.IsNullOrEmpty(s.Name) ? "Veilwell" : s.Name);
            if (root != null) go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(s.Origin, Quaternion.Euler(0f, s.Yaw, 0f));
            PlaceWellRig rig = go.AddComponent<PlaceWellRig>();
            rig._done = s.Done;
            rig._yaw = s.Yaw;
            rig._hubTop = PlaceWellPlan.LiftHead.y;
            rig._inner = Game.Inner != null && Game.Inner.IsInner;
            rig._shown = rig._inner;
            rig.MakeMaterials();
            rig.MakeDoors(p);
            rig.MakeHub();
            p.SetDoor = rig.SetDoor;
            p.SetDone = rig.SetDone;
            return rig;
        }

        /// <summary>One step of the build (1 to PlaceWell.StepCount - 1): solid boxes first, then the stone, then light.</summary>
        internal void Step(int step)
        {
            int half = PlaceWellPlan.SolidCount / 2;
            switch (step)
            {
                case 1: MakeSolids(0, half); break;
                case 2: MakeSolids(half, PlaceWellPlan.SolidCount); ApplyWorld(); break;
                case 3: Place("place_well_ground", transform, Vector3.zero, false, true, _zGround); break;
                case 4: Place("place_well_stones", transform, Vector3.zero, false, true, _zRing); break;
                case 5: Place("place_well_hall", transform, Vector3.zero, false, true, _zRing); DressDoors(); break;
                case 6: MakeTower(); break;
                case 7: MakeWheel(); break;
                case 8: Place("place_well_breach", transform, Vector3.zero, true, true, _zHalls); PlaceMore.Add(transform, "well"); break;
                case 9:
                    Place("place_well_guard", transform, Vector3.zero, true, true, _zHalls);
                    Place("place_well_shrine", transform, Vector3.zero, true, true, _zHalls);
                    break;
                case 10: MakeGlow(); break;
                default:
                    MakeLights();
                    MakeAir(false);
                    PlaceSounds.Bed(PlaceId.Well, transform, _done);
                    TellGround();
                    if (Game.Inner != null && !_hooked) { Game.Inner.Shifted += OnShifted; _hooked = true; }
                    _built = true;
                    Apply(true);
                    ShowKeys();
                    Zones(true);
                    break;
            }
        }

        /// <summary>The far shape: the ring of stones, the disc with its ring of light, and the motes that rise while the place is not done.</summary>
        internal void MakeFar(bool done)
        {
            _far = true;
            _done = done;
            enabled = false;
            MakeMaterials();
            Place("place_well_far", transform, Vector3.zero, false, false, null);
            MakeAir(true);
            Apply(true);
        }

        // ------------------------------------------------------------------ materials

        private static Color C(float r, float g, float b) { return new Color(r, g, b); }

        private T Own<T>(T thing) where T : Object
        {
            if (thing != null) _owned.Add(thing);
            return thing;
        }

        private static Material Kit(Material m)
        {
            if (m != null && m.HasProperty("_Kit")) m.SetFloat("_Kit", 1f);
            return m;
        }

        private void MakeMaterials()
        {
            if (LookKit.On)
            {
                // Bone white stone, hewn and dry; inside the halls it is a shade warmer so the rooms read under few lights.
                LookRow bone = new LookRow { Map = "StoneTrim", Tile = 2.0f, Desat = 0.55f, Bump = 1.15f, Smooth = 0.6f, Grime = 0.45f, Moss = 0f, Dust = 0.35f, Snow = 0f, Wet = 0f };
                _bone = Kit(Own(LookMats.Make("Well bone stone", bone, LookMats.TintTo(bone, C(0.70f, 0.67f, 0.60f)))));
                _boneIn = Kit(Own(LookMats.Make("Well bone stone inside", bone, LookMats.TintTo(bone, C(0.62f, 0.58f, 0.55f)))));
                LookRow dark = new LookRow { Map = "RockDry", Tile = 2.2f, Desat = 1f, Bump = 1f, Smooth = 0.9f, SmoothAdd = 0.1f, Grime = 0.2f, Moss = 0f, Dust = 0.2f, Snow = 0f, Wet = 0f };
                _dark = Kit(Own(LookMats.Make("Well dark joint", dark, LookMats.TintTo(dark, C(0.05f, 0.046f, 0.06f)))));
            }
            if (_bone == null) _bone = Mats.Solid(C(0.70f, 0.67f, 0.60f), 0.2f);
            if (_boneIn == null) _boneIn = Mats.Solid(C(0.62f, 0.58f, 0.55f), 0.2f);
            if (_dark == null) _dark = Mats.Solid(C(0.045f, 0.042f, 0.055f), 0.4f);
            _glowHot = Lit("Well light", new Color(0.56f, 0.15f, 1f), 1.2f);
            _glowCalm = Lit("Well light calm", Calm, 1.1f);
            MakeLightMaterials();
            if (_far) return;
            for (int i = 0; i < Sockets; i++)
            {
                Color tint = BattleFx.Tint(PlaceWellRules.SocketFamily(i));
                // Real cut crystal of the family (shared with the rest of the game, so never destroyed here).
                _family[i] = LookKit.On ? LookKit.Surface("place_well", "crystal", Style[i]) : null;
                if (_family[i] == null) _family[i] = Own(new Material(Mats.Emissive(tint, 1.3f)));
                _keyDim[i] = Mats.Solid(C(tint.r * 0.16f + 0.02f, tint.g * 0.16f + 0.02f, tint.b * 0.16f + 0.025f), 0.6f);
            }
        }

        /// <summary>Cut crystal that carries its own light, one of a kind so the place can change it.</summary>
        private Material Lit(string name, Color c, float power)
        {
            Material from = LookMats.GearGlow(c, power);
            Material m = Own(new Material(from != null ? from : Mats.Emissive(c, power)));
            if (m.HasProperty("_EyeOwn")) m.SetFloat("_EyeOwn", 1f);
            m.name = name;
            return m;
        }

        private static int FamilyOf(string slot)
        {
            for (int i = 0; i < Style.Length; i++) if (Style[i] == slot) return i;
            return -1;
        }

        private Material Surface(string slot, bool inside)
        {
            int family = FamilyOf(slot);
            if (family >= 0 && _family[family] != null) return _family[family];
            switch (slot)
            {
                case "dark": return _dark;
                case "glow": return _done ? _glowCalm : _glowHot;
                default: return inside ? _boneIn : _bone;
            }
        }

        // ------------------------------------------------------------------ parts

        private static Mesh MeshOf(string name, out string[] slots)
        {
            slots = null;
            LookPart part = LookKit.Get(name);
            if (part == null || part.Levels == null || part.Levels.Length == 0 || part.Levels[0] == null) return null;
            slots = part.Slots[0];
            return part.Levels[0];
        }

        private GameObject Place(string name, Transform parent, Vector3 at, bool inside, bool shadows, List<Renderer> zone)
        {
            string[] slots;
            Mesh mesh = MeshOf(name, out slots);
            if (mesh == null)
            {
                if (!_warned) { _warned = true; Log.Warn("Veilwell: the kit part " + name + " is missing, the place stands without it."); }
                return null;
            }
            Material[] mats = new Material[slots.Length];
            int glow = -1;
            for (int i = 0; i < mats.Length; i++)
            {
                mats[i] = Surface(slots[i], inside);
                if (slots[i] == "glow") glow = i;
            }
            GameObject go = Shapes.MeshObject(name, mesh, mats, parent, shadows);
            go.transform.localPosition = at;
            MeshRenderer r = go.GetComponent<MeshRenderer>();
            if (glow >= 0) { _glowing.Add(r); _glowSlot.Add(glow); }
            if (zone != null) zone.Add(r);
            return go;
        }

        private bool _warned;

        /// <summary>The tower of the Veil, outside and inside joined into one mesh for each surface: seven draw calls instead of fourteen.</summary>
        private void MakeTower()
        {
            string[] names = { "place_well_tower", "place_well_tower_in" };
            Dictionary<string, List<CombineInstance>> bySlot = new Dictionary<string, List<CombineInstance>>();
            List<string> order = new List<string>();
            for (int n = 0; n < names.Length; n++)
            {
                string[] slots;
                Mesh mesh = MeshOf(names[n], out slots);
                if (mesh == null) continue;
                for (int i = 0; i < slots.Length; i++)
                {
                    List<CombineInstance> list;
                    if (!bySlot.TryGetValue(slots[i], out list)) { list = new List<CombineInstance>(); bySlot[slots[i]] = list; order.Add(slots[i]); }
                    list.Add(new CombineInstance { mesh = mesh, subMeshIndex = i, transform = Matrix4x4.identity });
                }
            }
            bool joined = order.Count > 0;
            List<GameObject> made = new List<GameObject>();
            for (int k = 0; k < order.Count && joined; k++)
            {
                Mesh one = Own(LookJoin.Pieces("Well tower " + order[k], bySlot[order[k]]));
                if (one == null || one.vertexCount == 0) { joined = false; break; }
                GameObject go = Shapes.MeshObject("Well tower " + order[k], one, new[] { Surface(order[k], order[k] == "bone") }, transform, order[k] == "bone");
                made.Add(go);
                MeshRenderer r = go.GetComponent<MeshRenderer>();
                if (order[k] == "glow") { _glowing.Add(r); _glowSlot.Add(0); }
                _zVeil.Add(r);
            }
            if (joined) return;
            // The kit meshes could not be joined: the two parts stand as they are.
            for (int i = 0; i < made.Count; i++) { _zVeil.Remove(made[i].GetComponent<MeshRenderer>()); Destroy(made[i]); }
            for (int n = 0; n < names.Length; n++) Place(names[n], transform, Vector3.zero, n == 1, n == 0, _zVeil);
        }

        /// <summary>The disc and the hub (outside only), the four sockets, the crystals of both worlds, the three mirror stairs.</summary>
        private void MakeWheel()
        {
            Place("place_well_disc", transform, Vector3.zero, false, true, _zReal);
            Place("place_well_hub", _hub, Vector3.zero, false, true, _zReal);
            Place("place_well_sockets", transform, Vector3.zero, false, false, _zWheel);
            _keysReal = Keys("place_well_keys_out");
            _keysVeil = Keys("place_well_keys_veil");
            float[] d = PlaceWellPlan.StairData;
            for (int i = 0; i < Stairs; i++)
            {
                GameObject go = new GameObject("Well mirror stair " + i);
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(PlaceWellPlan.TowerCentre.x, d[i * 2 + 1], PlaceWellPlan.TowerCentre.z);
                // The kit stair begins along +x; a turn about the upright axis runs the other way round than the degrees of the plan.
                go.transform.localRotation = Quaternion.Euler(0f, -d[i * 2], 0f);
                _stair[i] = go.transform;
                GameObject look = Place("place_well_stair", go.transform, Vector3.zero, false, false, null);
                if (look != null) _stairLook[i] = look.GetComponent<MeshRenderer>();
                go.transform.localScale = new Vector3(1f, _growT[i] >= 1f ? 1f : 0.01f, 1f);
            }
        }

        private Renderer Keys(string name)
        {
            GameObject go = Place(name, transform, Vector3.zero, false, false, null);
            if (go == null) return null;
            MeshRenderer r = go.GetComponent<MeshRenderer>();
            string[] slots;
            MeshOf(name, out slots);
            for (int i = 0; slots != null && i < slots.Length; i++)
            {
                int socket = FamilyOf(slots[i]);
                if (socket < 0) continue;
                _keySlot[socket] = i;
                _keyLook[socket] = r;
            }
            return r;
        }

        private Transform Group(string name)
        {
            GameObject go = new GameObject(name);
            go.layer = Layers.World;
            go.transform.SetParent(_solids, false);
            return go.transform;
        }

        private void MakeSolids(int from, int to)
        {
            if (_solids == null)
            {
                _solids = new GameObject("Veilwell solids").transform;
                _solids.SetParent(transform, false);
                _solids.gameObject.layer = Layers.World;
                _solidVeil = Group("Only in the Veil").gameObject;
                _solidReal = Group("Only outside").gameObject;
                for (int i = 0; i < Stairs; i++) { _stairSolid[i] = Group("Mirror stair " + i).gameObject; _stairSolid[i].SetActive(false); }
            }
            for (int i = from; i < to; i++)
            {
                WellSolid s = PlaceWellPlan.Solid(i);
                GameObject go = new GameObject("Solid");
                go.layer = Layers.World;
                Transform parent = s.World == 1 ? _solidVeil.transform : s.World == 2 ? _solidReal.transform : s.World >= 11 && s.World < 11 + Stairs ? _stairSolid[s.World - 11].transform : _solids;
                go.transform.SetParent(parent, false);
                go.transform.localPosition = s.At;
                go.transform.localRotation = Quaternion.Euler(s.Pitch, s.Yaw, 0f);
                go.AddComponent<BoxCollider>().size = s.Size;
            }
        }

        /// <summary>The five doors as bare transforms; the gate is the shadow and has no stone, the other four get a solid plug and, in DressDoors, their stone.</summary>
        private void MakeDoors(PlaceParts p)
        {
            float[] d = PlaceWellPlan.DoorData;
            for (int i = 0; i < Doors; i++)
            {
                int k = i * 6;
                float high = d[k + 4];
                GameObject go = new GameObject("Veilwell door " + i);
                go.layer = Layers.World;
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(d[k], d[k + 1] - high * 0.5f, d[k + 2]);
                if (i > 0)
                {
                    BoxCollider box = go.AddComponent<BoxCollider>();
                    box.size = new Vector3(d[k + 3], high, d[k + 5]);
                    box.center = new Vector3(0f, high * 0.5f, 0f);
                }
                _doors[i] = go.transform;
                _doorShut[i] = go.transform.localPosition.y;
                _doorDrop[i] = high + 0.3f;
                p.Doors[i] = _doors[i];
            }
        }

        /// <summary>The hub of the wheel: a round stone out of six turned boxes that rides down the well once the wheel is solved.</summary>
        private void MakeHub()
        {
            GameObject go = new GameObject("Veilwell hub");
            go.layer = Layers.World;
            go.transform.SetParent(transform, false);
            go.transform.localPosition = PlaceWellPlan.LiftHead;
            _hub = go.transform;
            _hubSolid = new GameObject("Hub solid");
            _hubSolid.layer = Layers.World;
            _hubSolid.transform.SetParent(_hub, false);
            for (int k = 0; k < PlaceWellPlan.HubBoxes; k++)
            {
                WellSolid s = PlaceWellPlan.HubBox(k, 0f);
                GameObject box = new GameObject("Solid");
                box.layer = Layers.World;
                box.transform.SetParent(_hubSolid.transform, false);
                box.transform.localPosition = new Vector3(0f, s.At.y, 0f);
                box.transform.localRotation = Quaternion.Euler(0f, s.Yaw, 0f);
                box.AddComponent<BoxCollider>().size = s.Size;
            }
        }

        private void DressDoors()
        {
            float[] d = PlaceWellPlan.DoorData;
            for (int i = 1; i < Doors; i++)
            {
                if (_doors[i] == null) continue;
                GameObject go = Place("place_well_door", _doors[i], Vector3.zero, true, true, null);
                if (go == null) continue;
                _doorLook[i] = go.GetComponent<MeshRenderer>();
                go.transform.localScale = new Vector3(1f, d[i * 6 + 4] / 5f, 1f);
                if (i == 4) go.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            }
        }

        /// <summary>The plinth lies on the steppe: nothing may grow through it.</summary>
        private void TellGround()
        {
            for (int k = 0; k < 5; k++) LookGround.Bare(transform.TransformPoint(new Vector3(0f, 0f, -12f + k * 31f)), 33f);
        }

        // ------------------------------------------------------------------ doors and the done state

        /// <summary>
        /// Opens or shuts a door (0 the gate, which has no stone; 1 the hall door behind the ring; 2 the way out of
        /// the breach hall; 3 the shrine door; 4 the side door out): it sinks into the floor in about 1.2 s. An open
        /// hall door also means the wheel is solved and the stairs stand (so a loaded game stands right).
        /// </summary>
        public void SetDoor(int door, bool open)
        {
            if (door < 0 || door >= Doors || _doors[door] == null) return;
            _doorOpen[door] = open;
            _moving = true;
            if (!open || door != 1 || _lit == PlaceWellRules.AllLit) return;
            _lit = PlaceWellRules.AllLit;
            for (int i = 0; i < Stairs; i++) GrowNow(i);
            ShowKeys();
        }

        /// <summary>Done: the light of the well turns pale and still, the motes rise no more, the side door stands open.</summary>
        public void SetDone(bool done)
        {
            _done = done;
            Apply(false);
        }

        private void Apply(bool atOnce)
        {
            Material glow = _done ? _glowCalm : _glowHot;
            for (int i = 0; i < _glowing.Count; i++)
            {
                if (_glowing[i] == null) continue;
                Material[] mats = _glowing[i].sharedMaterials;
                if (_glowSlot[i] >= mats.Length) continue;
                mats[_glowSlot[i]] = glow;
                _glowing[i].sharedMaterials = mats;
            }
            ApplyLight(atOnce);
            if (!_done || _far) return;
            SetDoor(4, true);
            if (!atOnce) return;
            _doorAt[4] = 1f;
            MoveDoors(0f);
        }

        private void MoveDoors(float dt)
        {
            bool moving = false;
            for (int i = 1; i < Doors; i++)
            {
                if (_doors[i] == null) continue;
                float to = _doorOpen[i] ? 1f : 0f;
                _doorAt[i] = Mathf.MoveTowards(_doorAt[i], to, dt / DoorTime);
                if (!Mathf.Approximately(_doorAt[i], to)) moving = true;
                float t = _doorAt[i] * _doorAt[i] * (3f - 2f * _doorAt[i]);
                Vector3 at = _doors[i].localPosition;
                at.y = _doorShut[i] - _doorDrop[i] * t;
                _doors[i].localPosition = at;
            }
            _moving = moving;
        }

        private void OnDestroy()
        {
            PlaceWell.Gone(this);
            if (_hooked && Game.Inner != null) Game.Inner.Shifted -= OnShifted;
            if (_pausedDrain && Game.Inner != null) Game.Inner.DrainPaused = false;
            for (int i = 0; i < _owned.Count; i++) if (_owned[i] != null) Destroy(_owned[i]);
            _owned.Clear();
        }
    }
}
