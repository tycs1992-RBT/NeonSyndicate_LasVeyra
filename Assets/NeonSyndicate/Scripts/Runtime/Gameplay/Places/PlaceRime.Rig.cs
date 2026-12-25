using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// The standing Rimehollow: owns everything it made (and takes it away with itself), moves its doors, keeps the
    /// line of the five bowls, the two ice doors and the wind of the gallery, shows only the rooms he can see, and
    /// turns the place calm when it is done. The same class carries the far shape, which only stands there.
    /// This file builds it; Live moves it; Light paints its light.
    /// </summary>
    public sealed partial class PlaceRimeRig : MonoBehaviour
    {
        private const float DoorTime = 1.2f, NearRange = 250f;
        /// <summary>The doors of the contract: 0 the gate (the hole in the fall, which nothing shuts), 1 the end of the gallery, 2 the guardian door, 3 the shrine door, 4 the short cut through the foot of the fall.</summary>
        private const int Doors = 5;
        private static readonly Color Fire = new Color(1f, 0.40f, 0.07f), IceLight = new Color(0.25f, 0.62f, 1f), Calm = new Color(0.80f, 0.90f, 1f), Violet = new Color(0.56f, 0.22f, 1f), Ribbon = new Color(0.25f, 1f, 0.62f), Gold = new Color(1f, 0.80f, 0.40f);

        private readonly List<Object> _owned = new List<Object>();
        private readonly List<MeshRenderer> _veined = new List<MeshRenderer>();
        private readonly List<int> _veinSlot = new List<int>();
        private readonly List<Renderer> _out = new List<Renderer>(), _crag = new List<Renderer>(), _inGallery = new List<Renderer>(), _inHollow = new List<Renderer>(), _inStair = new List<Renderer>(), _inGuard = new List<Renderer>(), _air = new List<Renderer>();
        private readonly Transform[] _doors = new Transform[Doors];
        private readonly Renderer[] _doorLook = new Renderer[Doors + 1];
        private readonly float[] _doorShut = new float[Doors], _doorDrop = new float[Doors], _doorAt = new float[Doors];
        private readonly bool[] _doorOpen = new bool[Doors];
        private readonly GameObject[] _ice = new GameObject[PlaceRimePlan.IceDoors];
        private readonly float[] _iceAt = new float[PlaceRimePlan.IceDoors];
        private readonly int[][] _bowlTris = new int[PlaceRimePlan.Bowls][];
        private Material _stoneOut, _stoneIn, _pale, _snow, _iceDeep, _iceClear, _fire, _fireFar, _cold, _veinHot, _veinCalm, _void, _voidGlow;
        private MeshRenderer _gallery;
        private Mesh _fires;
        private int[] _fireTris;
        private int _windSlot = -1;
        private Transform _solids;
        private float _yaw;
        private bool _done, _far, _near = true, _moving, _built, _warned;

        /// <summary>True once the place is done: calm, the short cut through the foot of the fall open.</summary>
        public bool Done { get { return _done; } }

        /// <summary>How many bowls of the line burn.</summary>
        public int BowlsLit { get { return _line.Lit; } }

        /// <summary>Makes the frame, the materials, the doors and the ice; the rest follows in Step.</summary>
        internal static PlaceRimeRig Begin(PlaceSite s, Transform root, PlaceParts p)
        {
            GameObject go = new GameObject(string.IsNullOrEmpty(s.Name) ? "Rimehollow" : s.Name);
            if (root != null) go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(s.Origin, Quaternion.Euler(0f, s.Yaw, 0f));
            PlaceRimeRig rig = go.AddComponent<PlaceRimeRig>();
            rig._done = s.Done;
            rig._yaw = s.Yaw;
            rig.MakeMaterials();
            rig.MakeDoors(p);
            p.SetDoor = rig.SetDoor;
            p.SetDone = rig.SetDone;
            // The floors of the place stay free of grass and stones.
            float[] bare = PlaceRimePlan.BareData;
            for (int i = 0; i + 2 < bare.Length; i += 3)
            {
                try { LookGround.Bare(go.transform.TransformPoint(new Vector3(bare[i], 0f, bare[i + 1])), bare[i + 2]); }
                catch (System.Exception e) { Log.Exception("Rimehollow bare ground", e); break; }
            }
            return rig;
        }

        /// <summary>One step of the build (1 to PlaceRime.StepCount - 1): solid boxes first, then the stone and the ice, then light.</summary>
        internal void Step(int step)
        {
            int half = PlaceRimePlan.SolidCount / 2;
            switch (step)
            {
                case 1: MakeSolids(0, half); break;
                case 2: MakeSolids(half, PlaceRimePlan.SolidCount); break;
                case 3: Place("place_rime_fall", transform, Vector3.zero, false, true, _out); break;
                case 4: Place("place_rime_crag", transform, Vector3.zero, false, true, _crag); break;
                case 5: Place("place_rime_butte", transform, Vector3.zero, false, true, _out); break;
                case 6: Place("place_rime_land", transform, Vector3.zero, false, true, _out); break;
                case 7:
                    GameObject gallery = Place("place_rime_gallery", transform, Vector3.zero, true, true, _inGallery);
                    if (gallery != null) _gallery = gallery.GetComponent<MeshRenderer>();
                    MakeFires();
                    break;
                case 8: Place("place_rime_breach", transform, Vector3.zero, true, true, _inHollow); break;
                case 9: Place("place_rime_stair", transform, Vector3.zero, true, true, _inStair); break;
                case 10: Place("place_rime_guard", transform, Vector3.zero, true, true, _inGuard); DressDoors(); PlaceDress.Add(transform, "rime"); PlaceMore.Add(transform, "rime"); break;
                default:
                    MakeGlow();
                    MakeLights();
                    MakeAir(false);
                    PlaceSounds.Bed(PlaceId.Rime, transform, _done);
                    _built = true;
                    if (_done) _line = PlaceRimeRules.SolvedLine();
                    Apply(true);
                    ShowLine();
                    Zones(true);
                    break;
            }
        }

        /// <summary>The far shape: the horn and the ice with the fire in it (two surfaces), and the ribbon of light that drifts over it.</summary>
        internal void MakeFar(bool done)
        {
            _far = true;
            _done = done;
            enabled = false;
            MakeMaterials();
            Place("place_rime_far", transform, Vector3.zero, false, false, null);
            MakeAir(true);
            ApplyLight(true);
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

        private void Warn(string what)
        {
            if (_warned) return;
            _warned = true;
            Log.Warn("Rimehollow: " + what + " is missing, plain stand-ins are shown.");
        }

        private void MakeMaterials()
        {
            if (LookKit.On)
            {
                // Blue black basalt outside, snow on every head from the ground up; inside a shade of blue slate, lifted so the rooms read under few lights.
                LookRow rock = new LookRow { Map = "RockCliff", Tile = 2.6f, Desat = 1f, Bump = 1.15f, Smooth = 0.7f, Grime = 0.15f, Moss = 0f, Dust = 0f, Snow = 1f, Wet = 0f };
                _stoneOut = Kit(Own(LookMats.Make("Rime stone", rock, LookMats.TintTo(rock, C(0.27f, 0.295f, 0.345f)))));
                if (_stoneOut != null && _stoneOut.HasProperty("_SnowLine")) _stoneOut.SetFloat("_SnowLine", -60f);
                LookRow slate = new LookRow { Map = "RockDry", Tile = 2.2f, Desat = 1f, Bump = 1.2f, Smooth = 0.9f, SmoothAdd = 0.08f, Grime = 0.15f, Moss = 0f, Dust = 0.2f, Snow = 0f, Wet = 0.2f };
                _stoneIn = Kit(Own(LookMats.Make("Rime stone inside", slate, LookMats.TintTo(slate, C(0.135f, 0.150f, 0.185f)))));
                LookRow pale = new LookRow { Map = "StoneTrim", Tile = 1.8f, Desat = 0.6f, Bump = 1f, Smooth = 0.7f, Grime = 0.3f, Moss = 0f, Dust = 0.2f, Snow = 0f, Wet = 0f };
                _pale = Kit(Own(LookMats.Make("Rime pale stone", pale, LookMats.TintTo(pale, C(0.50f, 0.54f, 0.60f)))));
                LookRow snow = new LookRow { Map = "RockDry", Tile = 3.4f, Desat = 1f, Bump = 1.15f, Smooth = 0.45f, Grime = 0.05f, Moss = 0f, Dust = 0f, Snow = 0.45f, Wet = 0f };
                _snow = Kit(Own(LookMats.Make("Rime snow", snow, LookMats.TintTo(snow, C(0.52f, 0.60f, 0.72f)))));
                // Ice with depth: a deep blue body for the massive ice, a clearer one for columns, blades and icicles. Never white.
                _iceDeep = Kit(Own(LookMats.Crystal("Rime deep ice", C(0.10f, 0.24f, 0.44f), C(0.010f, 0.035f, 0.10f), C(0.004f, 0.020f, 0.060f), 0.45f)));
                _iceClear = Kit(Own(LookMats.Crystal("Rime ice", C(0.20f, 0.42f, 0.66f), C(0.020f, 0.080f, 0.20f), C(0.015f, 0.060f, 0.15f), 0.14f)));
                _void = Kit(Own(LookMats.FamilyCrystal("void")));
            }
            if (_stoneOut == null || _iceClear == null) Warn("the look kit or the crystal shader");
            if (_stoneOut == null) _stoneOut = Mats.Solid(C(0.26f, 0.27f, 0.30f), 0.2f);
            if (_stoneIn == null) _stoneIn = Mats.Solid(C(0.13f, 0.145f, 0.18f), 0.35f);
            if (_pale == null) _pale = Mats.Solid(C(0.50f, 0.54f, 0.60f), 0.2f);
            if (_snow == null) _snow = Mats.Solid(C(0.56f, 0.64f, 0.76f), 0.1f);
            if (_iceDeep == null) _iceDeep = Mats.Solid(C(0.05f, 0.14f, 0.30f), 0.85f);
            if (_iceClear == null) _iceClear = Mats.Solid(C(0.12f, 0.30f, 0.52f), 0.9f);
            if (_void == null) _void = Mats.Solid(C(0.034f, 0.020f, 0.058f), 0.8f);
            // The far shape draws its fire as ice with a low vertex alpha: the crystal shader shows those faces as plain light.
            _fireFar = _iceDeep;
            if (_far && _iceDeep.HasProperty("_ArcColor")) _iceDeep.SetColor("_ArcColor", new Color(2.0f, 0.62f, 0.09f));
            _fire = Lit("Rime fire", Fire, 1.5f);
            _cold = _iceDeep;
            _veinHot = Lit("Rime vein", IceLight, PlaceMoreRules.FloorLine(1.2f));
            _veinCalm = Lit("Rime vein calm", Calm, 1.0f);
            _voidGlow = Lit("Rime wind mouth", Violet, 1.4f);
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
                case "snow": return _snow;
                case "ice": return _iceDeep;
                case "crystal": return _far ? _fireFar : _iceClear;
                case "fire": return _fire;
                case "vein": return _done ? _veinCalm : _veinHot;
                case "void": return _void;
                case "voidglow": return _voidGlow;
                default: return inside ? _stoneIn : _stoneOut;
            }
        }

        // ------------------------------------------------------------------ parts

        private GameObject Place(string name, Transform parent, Vector3 at, bool inside, bool shadows, List<Renderer> zone)
        {
            LookPart part = LookKit.Get(name);
            if (part == null || part.Levels == null || part.Levels.Length == 0 || part.Levels[0] == null)
            {
                Warn("the part " + name);
                return null;
            }
            string[] slots = part.Slots[0];
            Material[] mats = new Material[slots.Length];
            int vein = -1;
            for (int i = 0; i < mats.Length; i++)
            {
                mats[i] = Surface(slots[i], inside);
                if (slots[i] == "vein") vein = i;
                if (slots[i] == "voidglow" && name == "place_rime_gallery") _windSlot = i;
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

        /// <summary>
        /// The great fire, the five bowl fires and the channels between them. The kit part has one surface for each
        /// bowl; here they become three (the great fire, what burns, what is cold), so the line costs three draw calls
        /// however it stands.
        /// </summary>
        private void MakeFires()
        {
            LookPart part = LookKit.Get("place_rime_fires");
            if (part == null || part.Levels == null || part.Levels.Length == 0 || part.Levels[0] == null) { Warn("the part place_rime_fires"); return; }
            string[] slots = part.Slots[0];
            Mesh from = part.Levels[0];
            if (!from.isReadable)
            {
                // The mesh cannot be cut up: one surface for each bowl then, which costs three draw calls more.
                Material[] plain = new Material[slots.Length];
                for (int i = 0; i < slots.Length; i++)
                {
                    int b = slots[i].Length == 2 && slots[i][0] == 'b' ? slots[i][1] - '0' : -1;
                    plain[i] = b >= 0 ? _cold : _fire;
                    if (b >= 0 && b < PlaceRimePlan.Bowls) _bowlSlot[b] = i;
                }
                _firesPlain = Shapes.MeshObject("place_rime_fires", from, plain, transform, false).GetComponent<MeshRenderer>();
                _inGallery.Add(_firesPlain);
                return;
            }
            _fireTris = new int[0];
            for (int i = 0; i < slots.Length && i < from.subMeshCount; i++)
            {
                if (slots[i] == "fire") { _fireTris = from.GetTriangles(i); continue; }
                int bowl = slots[i].Length == 2 && slots[i][0] == 'b' ? slots[i][1] - '0' : -1;
                if (bowl >= 0 && bowl < PlaceRimePlan.Bowls) _bowlTris[bowl] = from.GetTriangles(i);
            }
            _fires = Own(Instantiate(from));
            _fires.name = "Rime fires";
            _fires.MarkDynamic();
            GameObject go = Shapes.MeshObject("place_rime_fires", _fires, new[] { _fire, _fire, _cold }, transform, false);
            _inGallery.Add(go.GetComponent<MeshRenderer>());
        }

        private void MakeSolids(int from, int to)
        {
            if (_solids == null)
            {
                _solids = new GameObject("Rimehollow solids").transform;
                _solids.SetParent(transform, false);
                _solids.gameObject.layer = Layers.World;
            }
            for (int i = from; i < to; i++)
            {
                RimeSolid s = PlaceRimePlan.Solid(i);
                GameObject go = new GameObject("Solid");
                go.layer = Layers.World;
                go.transform.SetParent(_solids, false);
                go.transform.localPosition = s.At;
                go.transform.localRotation = Quaternion.Euler(s.Pitch, s.Yaw, 0f);
                go.AddComponent<BoxCollider>().size = s.Size;
            }
        }

        private static void AddBox(Transform t, RimeSolid s)
        {
            BoxCollider box = t.gameObject.AddComponent<BoxCollider>();
            box.size = s.Size;
            box.center = s.At - t.localPosition;
        }

        private Transform Mover(string name, Vector3 pivot)
        {
            GameObject go = new GameObject(name);
            go.layer = Layers.World;
            go.transform.SetParent(transform, false);
            go.transform.localPosition = pivot;
            return go.transform;
        }

        /// <summary>
        /// The doors as bare transforms with their solid plugs; they get their stone and ice in DressDoors. Door 0, the
        /// gate, is the hole in the fall: nothing shuts it, its transform only marks the spot. Door 4, the short cut,
        /// carries both sheets of ice at the foot of the fall. The two ice doors of the gallery are the place's own.
        /// </summary>
        private void MakeDoors(PlaceParts p)
        {
            _doors[0] = Mover("Rimehollow gate", PlaceRimePlan.PorchSpot);
            for (int i = 1; i < Doors; i++)
            {
                RimeSolid s = PlaceRimePlan.DoorBox(i == 4 ? 0 : i);
                _doors[i] = Mover("Rimehollow door " + i, new Vector3(s.At.x, s.At.y - s.Size.y * 0.5f, s.At.z));
                AddBox(_doors[i], s);
                if (i == 4) AddBox(_doors[i], PlaceRimePlan.DoorBox(4));
                _doorShut[i] = _doors[i].localPosition.y;
                _doorDrop[i] = s.Size.y + 0.3f;
            }
            _doorOpen[0] = true;
            _doorAt[0] = 1f;
            for (int i = 0; i < Doors; i++) p.Doors[i] = _doors[i];
            for (int i = 0; i < _ice.Length; i++)
            {
                RimeSolid s = PlaceRimePlan.IceBox(i);
                Transform t = Mover("Rimehollow ice door " + i, new Vector3(s.At.x, s.At.y - s.Size.y * 0.5f, s.At.z));
                AddBox(t, s);
                _ice[i] = t.gameObject;
            }
        }

        private void DressDoors()
        {
            for (int i = 1; i < Doors; i++)
            {
                if (_doors[i] == null) continue;
                GameObject go = Place(i == 4 ? "place_rime_melt" : "place_rime_door", _doors[i], Vector3.zero, i < 4, true, null);
                if (go != null) _doorLook[i] = go.GetComponent<MeshRenderer>();
            }
            if (_doors[4] != null)
            {
                // The inner sheet of the short cut stands a little deeper in the fall.
                float deep = PlaceRimePlan.DoorBox(4).At.z - PlaceRimePlan.DoorBox(0).At.z;
                GameObject inner = Place("place_rime_melt", _doors[4], new Vector3(0f, 0f, deep), true, false, null);
                if (inner != null) _doorLook[Doors] = inner.GetComponent<MeshRenderer>();
            }
            for (int i = 0; i < _ice.Length; i++) if (_ice[i] != null) Place("place_rime_melt", _ice[i].transform, Vector3.zero, true, false, _inGallery);
        }

        // ------------------------------------------------------------------ doors and the done state

        /// <summary>
        /// Opens or shuts a door (0 the gate, which is the hole in the fall and always open, 1 the end of the gallery,
        /// 2 the guardian door, 3 the shrine door, 4 the short cut through the foot of the fall): it sinks into the
        /// floor in about 1.2 s. An open gallery door also means the line of the five bowls is whole (so a loaded game
        /// stands right).
        /// </summary>
        public void SetDoor(int door, bool open)
        {
            if (door <= 0 || door >= Doors || _doors[door] == null) return;
            _doorOpen[door] = open;
            _moving = true;
            if (open && door == 1 && !_line.Solved)
            {
                _line = PlaceRimeRules.SolvedLine();
                if (_built) ShowLine();
            }
        }

        /// <summary>Done: the ice light turns calm, the wind is gone, every bowl burns, the ribbon turns to gold, the short cut stands open.</summary>
        public void SetDone(bool done)
        {
            _done = done;
            if (done && !_line.Solved) _line = PlaceRimeRules.SolvedLine();
            Apply(false);
            if (_built) ShowLine();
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
            SetDoor(1, true);
            SetDoor(4, true);
            if (!atOnce) return;
            _doorAt[1] = 1f;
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
                // Ice melts as it sinks.
                if (i == 4) _doors[i].localScale = new Vector3(1f, 1f - 0.9f * t, 1f);
            }
            for (int i = 0; i < _ice.Length; i++)
            {
                if (_ice[i] == null) continue;
                float to = PlaceRimeRules.DoorGone(_line, i) ? 1f : 0f;
                if (Mathf.Approximately(_iceAt[i], to)) continue;
                _iceAt[i] = Mathf.MoveTowards(_iceAt[i], to, dt / DoorTime);
                if (!Mathf.Approximately(_iceAt[i], to)) moving = true;
                bool gone = _iceAt[i] >= 1f;
                if (_ice[i].activeSelf == gone) _ice[i].SetActive(!gone);
                _ice[i].transform.localScale = new Vector3(1f, Mathf.Max(0.02f, 1f - _iceAt[i]), 1f);
            }
            _moving = moving;
        }

        // ------------------------------------------------------------------ what is shown

        private static void Show(List<Renderer> zone, bool on)
        {
            for (int i = 0; i < zone.Count; i++) if (zone[i] != null && zone[i].enabled != on) zone[i].enabled = on;
        }

        private static void Show(Renderer r, bool on) { if (r != null && r.enabled != on) r.enabled = on; }

        /// <summary>
        /// Shows the outside while he is outside or by the hole, and only the rooms he can see while he is inside the
        /// rock: that keeps the draw calls few. From outside the gallery shows too, so the hole glows from within.
        /// </summary>
        private void Zones(bool force)
        {
            Vector3 local = transform.InverseTransformPoint(Game.PlayerPosition);
            bool gallery = PlaceRimePlan.InGallery(local), under = PlaceRimePlan.Under(local), rooms = under && !gallery;
            float z = local.z;
            bool landing = rooms && local.y > PlaceRimePlan.TerraceC - 1f;
            bool low = rooms && !landing;
            // By the hole he looks out; in the hollow he looks out once the short cut is melted.
            bool outside = !under || (gallery && z < PlaceRimePlan.GalleryFrom + 9f) || (low && z < PlaceRimePlan.FallFront + 12f && _doorAt[4] > 0f);
            bool crag = !under;
            bool showGallery = gallery || landing || (!under && z > -20f && z < PlaceRimePlan.FallFront + 2f);
            bool hollow = low && z < PlaceRimePlan.JunctionTo + 1f;
            bool stair = landing || (gallery && z > PlaceRimePlan.GalleryTo - 9f && _doorAt[1] > 0f) || (low && z < PlaceRimePlan.GuardianZ);
            bool guard = low && z > PlaceRimePlan.StairTo - 2f;
            int key = (outside ? 1 : 0) | (crag ? 2 : 0) | (showGallery ? 4 : 0) | (hollow ? 8 : 0) | (stair ? 16 : 0) | (guard ? 32 : 0) | (gallery ? 64 : 0);
            if (!force && key == _zoneKey) return;
            _zoneKey = key;
            Show(_out, outside);
            Show(_crag, crag);
            // The ribbon and the sparks in the ice are seen from outside only; the painted light of the line from inside only.
            Show(_air, crag);
            Show(_liveLook, gallery);
            Show(_inGallery, showGallery);
            Show(_inHollow, hollow);
            Show(_inStair, stair);
            Show(_inGuard, guard);
            Show(_doorLook[1], gallery || landing || stair);
            Show(_doorLook[2], stair || guard);
            Show(_doorLook[3], guard);
            Show(_doorLook[4], outside);
            Show(_doorLook[Doors], hollow);
        }

        private int _zoneKey = -1;

        private void OnDestroy()
        {
            PlaceRime.Gone(this);
            for (int i = 0; i < _owned.Count; i++) if (_owned[i] != null) Destroy(_owned[i]);
            _owned.Clear();
        }
    }
}
