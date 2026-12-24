using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// The standing Tidegrave: owns everything it made (and takes it away with itself), moves the five doors, the five
    /// pull slabs and the lift stone, keeps the wheel of the tide stones, sets him back on the jetty when he falls into
    /// the sand, shows only the rooms he can see, and turns the place pale and still when it is done. The same class
    /// carries the far shape, which only stands there. This file builds it; Live moves it; Light paints its light.
    /// </summary>
    public sealed partial class PlaceTideRig : MonoBehaviour
    {
        private const float DoorTime = 1.2f, NearRange = 250f;
        private const int Doors = 5;
        private static readonly Color Violet = new Color(0.56f, 0.22f, 1f), Vein = new Color(0.40f, 0.10f, 0.92f), Calm = new Color(0.62f, 0.50f, 1f), Pale = new Color(0.80f, 0.76f, 1f), SandLight = new Color(0.60f, 0.47f, 0.33f);

        private readonly List<Object> _owned = new List<Object>();
        private readonly List<MeshRenderer> _veined = new List<MeshRenderer>();
        private readonly List<int> _veinSlot = new List<int>();
        private readonly List<Renderer> _out = new List<Renderer>(), _inWheel = new List<Renderer>(), _inTides = new List<Renderer>(), _inBreach = new List<Renderer>(), _inGuard = new List<Renderer>();
        private readonly Transform[] _doors = new Transform[Doors];
        private readonly Renderer[] _doorLook = new Renderer[Doors];
        private readonly float[] _doorShut = new float[Doors], _doorDrop = new float[Doors], _doorAt = new float[Doors];
        private readonly bool[] _doorOpen = new bool[Doors];
        private readonly Transform[] _slab = new Transform[PlaceTidePlan.Slabs];
        private readonly float[] _slabT = new float[PlaceTidePlan.Slabs];
        private readonly bool[] _slabPulled = new bool[PlaceTidePlan.Slabs];
        private Material _basaltOut, _basaltIn, _pale, _sand, _veinHot, _veinCalm, _crystal;
        private readonly Material[] _tideLit = new Material[PlaceTideRules.Stones], _tideDim = new Material[PlaceTideRules.Stones];
        private readonly int[] _tideSlot = { -1, -1, -1, -1 };
        private MeshRenderer _tides;
        private Transform _solids, _lift;
        private GameObject _wall;
        private float _yaw;
        private bool _done, _far, _near = true, _moving, _wallStands = true, _built;

        /// <summary>True once the place is done: pale, still, the gate and the lift open.</summary>
        public bool Done { get { return _done; } }

        /// <summary>The slabs that lie in their places, one bit for each.</summary>
        public int SlabsIn
        {
            get
            {
                int bits = 0;
                for (int i = 0; i < _slabT.Length; i++) if (_slabT[i] >= 1f) bits |= 1 << i;
                return bits;
            }
        }

        /// <summary>The tide stones that are awake, one bit for each.</summary>
        public int StonesLit { get { return _wheel.Lit; } }

        /// <summary>Makes the frame, the materials, the five doors and everything that moves; the rest follows in Step.</summary>
        internal static PlaceTideRig Begin(PlaceSite s, Transform root, PlaceParts p)
        {
            GameObject go = new GameObject(string.IsNullOrEmpty(s.Name) ? "Tidegrave" : s.Name);
            if (root != null) go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(s.Origin, Quaternion.Euler(0f, s.Yaw, 0f));
            PlaceTideRig rig = go.AddComponent<PlaceTideRig>();
            rig._done = s.Done;
            rig._yaw = s.Yaw;
            rig.MakeMaterials();
            rig.MakeDoors(p);
            rig.MakeMovers();
            p.SetDoor = rig.SetDoor;
            p.SetDone = rig.SetDone;
            return rig;
        }

        /// <summary>One step of the build (1 to PlaceTide.StepCount - 1): solid boxes first, then the stone, then light.</summary>
        internal void Step(int step)
        {
            int half = PlaceTidePlan.SolidCount / 2;
            switch (step)
            {
                case 1: MakeSolids(0, half); break;
                case 2: MakeSolids(half, PlaceTidePlan.SolidCount); break;
                case 3: Place("place_tide_ring", transform, Vector3.zero, false, true, _out); break;
                case 4: Place("place_tide_pit", transform, Vector3.zero, false, true, _out); DressMovers(); break;
                case 5:
                    Place("place_tide_wheel", transform, Vector3.zero, true, true, _inWheel); PlaceDress.Add(transform, "tide");
                    GameObject tides = Place("place_tide_tides", transform, Vector3.zero, true, false, _inTides);
                    if (tides != null) _tides = tides.GetComponent<MeshRenderer>();
                    break;
                case 6: Place("place_tide_breach", transform, Vector3.zero, true, true, _inBreach); break;
                case 7: Place("place_tide_guard", transform, Vector3.zero, true, true, _inGuard); break;
                case 8: DressDoors(); MakeGlow(); break;
                default:
                    MakeLights();
                    MakeAir();
                    PlaceSounds.Bed(PlaceId.Tide, transform, _done);
                    _built = true;
                    Apply(true);
                    ShowTides();
                    Zones(true);
                    break;
            }
        }

        /// <summary>The far shape: the ring with the light on its inner rim, and the stones that rise while the place is not done.</summary>
        internal void MakeFar(bool done)
        {
            _far = true;
            _done = done;
            enabled = false;
            MakeMaterials();
            Place("place_tide_far", transform, Vector3.zero, false, false, null);
            if (!done) _stones = Stones(true);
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
                // Basalt: black, hewn, a dull sheen; inside it is a shade lighter so the rooms read under few lights.
                LookRow basalt = new LookRow { Map = "RockDry", Tile = 2.2f, Desat = 1f, Bump = 1.2f, Smooth = 0.95f, SmoothAdd = 0.10f, Grime = 0.15f, Moss = 0f, Dust = 0.35f, Snow = 0f, Wet = 0f };
                _basaltOut = Kit(Own(LookMats.Make("Tide basalt", basalt, LookMats.TintTo(basalt, C(0.060f, 0.058f, 0.074f)))));
                _basaltIn = Kit(Own(LookMats.Make("Tide basalt inside", basalt, LookMats.TintTo(basalt, C(0.125f, 0.120f, 0.150f)))));
                LookRow pale = new LookRow { Map = "StoneTrim", Tile = 1.8f, Desat = 0.3f, Bump = 1f, Smooth = 0.7f, Grime = 0.35f, Moss = 0f, Dust = 0.4f, Snow = 0f, Wet = 0f };
                _pale = Kit(Own(LookMats.Make("Tide pale stone", pale, LookMats.TintTo(pale, C(0.60f, 0.56f, 0.52f)))));
                // The desert's own ground: the floor of the opening and the land around it are one.
                Material land = LiveGroundMaterialsL3.Floor;
                if (land != null) _sand = Kit(Own(new Material(land) { name = "Tide sand" }));
            }
            if (_basaltOut == null) _basaltOut = Mats.Solid(C(0.045f, 0.043f, 0.055f), 0.45f);
            if (_basaltIn == null) _basaltIn = Mats.Solid(C(0.11f, 0.105f, 0.13f), 0.4f);
            if (_pale == null) _pale = Mats.Solid(C(0.60f, 0.56f, 0.52f), 0.2f);
            if (_sand == null) _sand = Mats.Solid(C(0.62f, 0.49f, 0.32f), 0.05f);
            _veinHot = Lit("Tide vein", Vein, 0.85f);
            _veinCalm = Lit("Tide vein calm", Calm, 0.8f);
            // The grown crystal of the Void: cut stone with depth, not a lamp. In here it keeps its light by night too.
            Material grown = LookKit.On ? LookMats.FamilyCrystal("void") : null;
            _crystal = Kit(grown != null ? Own(new Material(grown) { name = "Tide crystal" }) : _veinHot);
            if (grown != null && _crystal.HasProperty("_NightLook")) _crystal.SetVector("_NightLook", new Vector4(0f, 0f, 1f, -1f));
            if (_far) return;
            for (int i = 0; i < PlaceTideRules.Stones; i++)
            {
                Color tint = BattleFx.Tint(PlaceTideRules.StoneFamily(i));
                _tideLit[i] = Lit("Tide stone lit " + i, tint, 1.6f);
                _tideDim[i] = Mats.Solid(C(tint.r * 0.13f + 0.015f, tint.g * 0.13f + 0.015f, tint.b * 0.13f + 0.02f), 0.6f);
            }
            MakeLightMaterials();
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

        private Material Surface(string slot, bool inside)
        {
            switch (slot)
            {
                case "pale": return _pale;
                case "sand": return _sand;
                case "vein": return _done ? _veinCalm : _veinHot;
                case "crystal": return _crystal;
                default: return inside ? _basaltIn : _basaltOut;
            }
        }

        // ------------------------------------------------------------------ parts

        private GameObject Place(string name, Transform parent, Vector3 at, bool inside, bool shadows, List<Renderer> zone)
        {
            LookPart part = LookKit.Get(name);
            if (part == null || part.Levels == null || part.Levels.Length == 0 || part.Levels[0] == null) return null;
            string[] slots = part.Slots[0];
            Material[] mats = new Material[slots.Length];
            int vein = -1;
            bool tides = name == "place_tide_tides";
            for (int i = 0; i < mats.Length; i++)
            {
                mats[i] = Surface(slots[i], inside);
                if (slots[i] == "vein") vein = i;
                if (!tides) continue;
                int stone = slots[i] == "ember" ? 0 : slots[i] == "glass" ? 1 : slots[i] == "storm" ? 2 : slots[i] == "void" ? 3 : -1;
                if (stone < 0) continue;
                _tideSlot[stone] = i;
                mats[i] = _tideDim[stone];
            }
            GameObject go = Shapes.MeshObject(name, part.Levels[0], mats, parent, shadows);
            go.transform.localPosition = at;
            MeshRenderer r = go.GetComponent<MeshRenderer>();
            if (vein >= 0)
            {
                _veined.Add(r);
                _veinSlot.Add(vein);
            }
            if (zone != null) zone.Add(r);
            return go;
        }

        private void MakeSolids(int from, int to)
        {
            if (_solids == null)
            {
                _solids = new GameObject("Tidegrave solids").transform;
                _solids.SetParent(transform, false);
                _solids.gameObject.layer = Layers.World;
            }
            for (int i = from; i < to; i++)
            {
                TideSolid s = PlaceTidePlan.Solid(i);
                GameObject go = new GameObject("Solid");
                go.layer = Layers.World;
                go.transform.SetParent(_solids, false);
                go.transform.localPosition = s.At;
                go.transform.localRotation = Quaternion.Euler(s.Pitch, s.Yaw, 0f);
                go.AddComponent<BoxCollider>().size = s.Size;
            }
        }

        private Transform Solid(string name, TideSolid s, Vector3 pivot)
        {
            GameObject go = new GameObject(name);
            go.layer = Layers.World;
            go.transform.SetParent(transform, false);
            go.transform.localPosition = pivot;
            BoxCollider box = go.AddComponent<BoxCollider>();
            box.size = s.Size;
            box.center = s.At - pivot;
            return go.transform;
        }

        /// <summary>The five doors as bare transforms with their solid plug; they get their stone in DressDoors.</summary>
        private void MakeDoors(PlaceParts p)
        {
            float[] d = PlaceTidePlan.DoorData;
            for (int i = 0; i < Doors; i++)
            {
                int k = i * 6;
                float high = d[k + 4];
                TideSolid s = new TideSolid { At = new Vector3(d[k], d[k + 1], d[k + 2]), Size = new Vector3(d[k + 3], high, d[k + 5]) };
                _doors[i] = Solid("Tidegrave door " + i, s, new Vector3(d[k], d[k + 1] - high * 0.5f, d[k + 2]));
                _doorShut[i] = _doors[i].localPosition.y;
                _doorDrop[i] = high + 0.3f;
                p.Doors[i] = _doors[i];
            }
        }

        /// <summary>The five slabs, the cracked wall and the lift stone as solid boxes; they get their stone in DressMovers.</summary>
        private void MakeMovers()
        {
            for (int i = 0; i < _slab.Length; i++)
            {
                Vector3 top = PlaceTidePlan.SlabPark(i);
                _slab[i] = Solid("Tidegrave slab " + i, PlaceTidePlan.SlabBox(top), top);
            }
            TideSolid wall = PlaceTidePlan.WallBox();
            _wall = Solid("Tidegrave cracked wall", wall, PlaceTidePlan.WallAt).gameObject;
            _liftTop = PlaceTidePlan.LiftHead.y;
            _lift = Solid("Tidegrave lift stone", PlaceTidePlan.LiftBox(_liftTop), PlaceTidePlan.LiftHead);
        }

        private void DressMovers()
        {
            for (int i = 0; i < _slab.Length; i++) Place("place_tide_slab", _slab[i], Vector3.zero, false, true, _out);
            Place("place_tide_wall", _wall.transform, Vector3.zero, false, true, _out);
            Place("place_tide_lift", _lift, Vector3.zero, false, true, null);
        }

        private void DressDoors()
        {
            float[] d = PlaceTidePlan.DoorData;
            for (int i = 0; i < Doors; i++)
            {
                if (_doors[i] == null) continue;
                // The way out of the wheel room is shut by sand, the others by a door stone; the lift grille is that stone turned a quarter.
                GameObject go = Place(i == 1 ? "place_tide_dune" : "place_tide_door", _doors[i], Vector3.zero, i > 0, true, null);
                if (go == null) continue;
                _doorLook[i] = go.GetComponent<MeshRenderer>();
                if (i == 1) continue;
                go.transform.localScale = new Vector3(1f, d[i * 6 + 4] / 4.5f, 1f);
                if (i == 4) go.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            }
        }

        // ------------------------------------------------------------------ doors and the done state

        /// <summary>
        /// Opens or shuts a door (0 gate, 1 the sand before the way out of the wheel room, 2 breach, 3 shrine, 4 the
        /// grille of the lift): it sinks into the floor in about 1.2 s. An open gate also means the five slabs lie in
        /// their places, an open wheel door that the four tide stones are awake (so a loaded game stands right).
        /// </summary>
        public void SetDoor(int door, bool open)
        {
            if (door < 0 || door >= Doors || _doors[door] == null) return;
            _doorOpen[door] = open;
            _moving = true;
            if (open && door == 0) SlabsHome();
            if (open && door == 1 && !_wheel.Solved)
            {
                _wheel = PlaceTideRules.SolvedWheel();
                ShowTides();
            }
        }

        /// <summary>Done: the violet turns pale and still, the stones in the air rise no more, the gate and the lift stand open.</summary>
        public void SetDone(bool done)
        {
            _done = done;
            Apply(false);
        }

        private void Apply(bool atOnce)
        {
            Material vein = _done ? _veinCalm : _veinHot;
            for (int i = 0; i < _veined.Count; i++)
            {
                if (_veined[i] == null) continue;
                Material[] mats = _veined[i].sharedMaterials;
                if (_veinSlot[i] >= mats.Length) continue;
                mats[_veinSlot[i]] = vein;
                _veined[i].sharedMaterials = mats;
            }
            ApplyLight(atOnce);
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
                // The sand runs away as it sinks.
                if (i == 1) _doors[i].localScale = new Vector3(1f, 1f - 0.9f * t, 1f);
            }
            _moving = moving;
        }

        // ------------------------------------------------------------------ what is shown

        private static void Show(List<Renderer> zone, bool on)
        {
            for (int i = 0; i < zone.Count; i++) if (zone[i] != null && zone[i].enabled != on) zone[i].enabled = on;
        }

        private static void Show(Renderer r, bool on) { if (r != null && r.enabled != on) r.enabled = on; }

        /// <summary>Shows the outside while he is outside and only the rooms he can see while he is under the ground: that keeps the draw calls few.</summary>
        private void Zones(bool force)
        {
            Vector3 local = transform.InverseTransformPoint(Game.PlayerPosition);
            bool under = PlaceTidePlan.Under(local);
            float z = local.z;
            bool outside = !under || z < 52f;
            bool wheel = under && z < 84f && (z > PlaceTidePlan.NaveFrom || _doorAt[0] > 0f);
            bool tides = wheel && z > 44f;
            // From the guardian's hall he still looks up the stair into the breach room.
            bool breach = under && z > 46f;
            // The shaft of the lift is part of the guardian's rooms: it shows too while the stone is down and he looks into the hole.
            bool guard = (under && z > 80f) || _liftTop < PlaceTidePlan.LiftHead.y - 0.2f;
            int key = (outside ? 1 : 0) | (wheel ? 2 : 0) | (tides ? 4 : 0) | (breach ? 8 : 0) | (guard ? 16 : 0);
            if (!force && key == _zoneKey) return;
            _zoneKey = key;
            Show(_out, outside);
            Show(_inWheel, wheel);
            Show(_inTides, tides);
            Show(_inBreach, breach);
            Show(_inGuard, guard);
            Show(_doorLook[0], outside || wheel);
            Show(_doorLook[1], tides || breach);
            Show(_doorLook[2], breach || guard);
            Show(_doorLook[3], guard);
            Show(_doorLook[4], guard);
        }

        private int _zoneKey = -1;

        private void OnDestroy()
        {
            PlaceTide.Gone(this);
            for (int i = 0; i < _owned.Count; i++) if (_owned[i] != null) Destroy(_owned[i]);
            _owned.Clear();
        }
    }
}
