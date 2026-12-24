using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// The standing Kiln: owns everything it made (and takes it away with itself), moves the five doors, works the great
    /// bellows every nine seconds, lets the fires live, and turns the place gold and calm when it is done. The same
    /// class carries the far shape, which only stands there. Its surfaces are in PlaceKiln.Look.cs, its lights, flames,
    /// sparks and smoke in PlaceKiln.Fire.cs.
    /// </summary>
    public sealed partial class PlaceKilnRig : MonoBehaviour
    {
        private const float DoorTime = 1.2f, BellowsEvery = 9f, BellowsTakes = 2.4f, NearRange = 170f;

        private readonly List<Object> _owned = new List<Object>();
        private readonly Transform[] _doors = new Transform[5];
        private readonly float[] _doorShut = new float[5], _doorDrop = new float[5], _doorAt = new float[5];
        private readonly bool[] _doorOpen = new bool[5];
        private Transform _bellows, _solids;
        private bool _done, _far, _near = true, _moving, _warned;
        private float _clock, _look;

        /// <summary>True once the place is done: gold, calm, the short cut open.</summary>
        public bool Done { get { return _done; } }

        /// <summary>0 at rest, up to 1 while the bellows press: for whoever wants to hang a sound or a gust on the breath.</summary>
        public float Breath { get; private set; }

        /// <summary>Makes the frame, the spots, the materials and the five doors; the rest follows in Step.</summary>
        internal static PlaceKilnRig Begin(PlaceSite s, Transform root, PlaceParts p)
        {
            GameObject go = new GameObject(string.IsNullOrEmpty(s.Name) ? "Cinderthroat Kiln" : s.Name);
            if (root != null) go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(s.Origin, Quaternion.Euler(0f, s.Yaw, 0f));
            PlaceKilnRig rig = go.AddComponent<PlaceKilnRig>();
            rig._done = s.Done;
            PlaceKiln.FillSpots(s, p);
            rig.MakeMaterials();
            rig.MakeDoors(p);
            p.SetDoor = rig.SetDoor;
            p.SetDone = rig.SetDone;
            return rig;
        }

        /// <summary>
        /// One step of the build (1 to PlaceKiln.StepCount - 1): solid boxes first, then one kit file a step (each surface
        /// of the place is one file and one draw), then light and fire.
        /// </summary>
        internal void Step(int step)
        {
            int half = PlaceKilnPlan.SolidCount / 2;
            switch (step)
            {
                case 1: MakeSolids(0, half); break;
                case 2: MakeSolids(half, PlaceKilnPlan.SolidCount); break;
                case 3: Place("place_kiln_rock", Vector3.zero, false, ShadowCastingMode.On); break;
                case 4:
                    Place("place_kiln_hall", Vector3.zero, true, ShadowCastingMode.On);
                    Place("place_kiln_guard", Vector3.zero, true, ShadowCastingMode.On);
                    break;
                // Only the rock throws shadows: the pipe and the nose of the bellows would lay a black wedge over the back wall.
                case 5: Place("place_kiln_dress", Vector3.zero, true, ShadowCastingMode.Off); PlaceDress.Add(transform, "kiln"); break;
                case 6: Place("place_kiln_ember", Vector3.zero, true, ShadowCastingMode.Off); break;
                case 7:
                    GameObject bellows = Place("place_kiln_bellows", PlaceKilnPlan.BellowsAt, true, ShadowCastingMode.Off);
                    if (bellows != null)
                    {
                        _bellows = bellows.transform;
                        _bellows.localRotation = Quaternion.Euler(-PlaceKilnPlan.BellowsTilt, 0f, 0f);
                    }
                    DressDoors();
                    break;
                case 8: Place("place_kiln_glow", Vector3.zero, false, ShadowCastingMode.Off); break;
                case 9: MakeLights(); break;
                case 10: MakeFlames(); break;
                default:
                    _sparks = Sparks(false);
                    _hearthSparks = HearthSparks();
                    _smoke = Smoke(false);
                    Apply(true);
                    break;
            }
        }

        /// <summary>The far shape: the burnt rock with its broken cone, the fire in its crack and throat, sparks and smoke.</summary>
        internal void MakeFar(bool done)
        {
            _far = true;
            _done = done;
            enabled = false;
            MakeMaterials();
            Place("place_kiln_far", Vector3.zero, false, ShadowCastingMode.Off);
            _sparks = Sparks(true);
            _smoke = Smoke(true);
            Apply(true);
        }

        // ------------------------------------------------------------------ parts

        private T Own<T>(T thing) where T : Object
        {
            if (thing != null) _owned.Add(thing);
            return thing;
        }

        private GameObject Place(string name, Vector3 at, bool inside, ShadowCastingMode shadows)
        {
            LookPart part = LookKit.Get(name);
            if (part == null || part.Levels == null || part.Levels.Length == 0 || part.Levels[0] == null)
            {
                if (!_warned) Log.Warn("Cinderthroat Kiln: the kit part " + name + " is missing; the place stands without it.");
                _warned = true;
                return null;
            }
            string[] slots = part.Slots[0];
            Material[] mats = new Material[slots.Length];
            for (int i = 0; i < mats.Length; i++) mats[i] = Surface(slots[i], inside, name == "place_kiln_bellows");
            GameObject go = Shapes.MeshObject(name, part.Levels[0], mats, transform, shadows != ShadowCastingMode.Off);
            go.transform.localPosition = at;
            MeshRenderer r = go.GetComponent<MeshRenderer>();
            r.shadowCastingMode = shadows;
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] != "vein" && slots[i] != "lava") continue;
                _fired.Add(r);
                _firedSlot.Add(i);
                _firedLava.Add(slots[i] == "lava");
            }
            return go;
        }

        private void MakeSolids(int from, int to)
        {
            if (_solids == null)
            {
                _solids = new GameObject("Kiln solids").transform;
                _solids.SetParent(transform, false);
                _solids.gameObject.layer = Layers.World;
            }
            for (int i = from; i < to; i++)
            {
                KilnSolid s = PlaceKilnPlan.Solid(i);
                GameObject go = new GameObject("Solid");
                go.layer = Layers.World;
                go.transform.SetParent(_solids, false);
                go.transform.localPosition = s.At;
                go.transform.localRotation = Quaternion.Euler(s.Pitch, s.Yaw, 0f);
                go.AddComponent<BoxCollider>().size = s.Size;
            }
        }

        /// <summary>The five doors as bare transforms with their solid plug; they get their slag in DressDoors.</summary>
        private void MakeDoors(PlaceParts p)
        {
            float[] d = PlaceKilnPlan.DoorData;
            for (int i = 0; i < 5; i++)
            {
                int k = i * 6;
                GameObject go = new GameObject("Kiln door " + i);
                go.layer = Layers.World;
                go.transform.SetParent(transform, false);
                float high = d[k + 4];
                // The short cut plug stands across x: it is the same door turned a quarter.
                bool turned = d[k + 3] < d[k + 5];
                go.transform.localPosition = new Vector3(d[k], d[k + 1] - high * 0.5f, d[k + 2]);
                go.transform.localRotation = Quaternion.Euler(0f, turned ? 90f : 0f, 0f);
                BoxCollider box = go.AddComponent<BoxCollider>();
                box.size = new Vector3(turned ? d[k + 5] : d[k + 3], high, turned ? d[k + 3] : d[k + 5]);
                box.center = new Vector3(0f, high * 0.5f, 0f);
                _doors[i] = go.transform;
                _doorShut[i] = go.transform.localPosition.y;
                _doorDrop[i] = high + 0.3f;
                p.Doors[i] = go.transform;
            }
        }

        private void DressDoors()
        {
            LookPart part = LookKit.Get("place_kiln_door");
            if (part == null || part.Levels == null || part.Levels.Length == 0 || part.Levels[0] == null) return;
            float[] d = PlaceKilnPlan.DoorData;
            for (int i = 0; i < 5; i++)
            {
                if (_doors[i] == null) continue;
                GameObject go = Shapes.MeshObject("Slag", part.Levels[0], new[] { _slag }, _doors[i], true);
                go.transform.localScale = new Vector3(1f, d[i * 6 + 4] / 4.5f, 1f);
            }
        }

        // ------------------------------------------------------------------ doors and the done state

        /// <summary>Opens or shuts a door (0 gate, 1 wheel hall, 2 breach, 3 guardian, 4 the short cut): it sinks into the floor in about 1.2 s.</summary>
        public void SetDoor(int door, bool open)
        {
            if (door < 0 || door >= _doors.Length || _doors[door] == null) return;
            _doorOpen[door] = open;
            _moving = true;
        }

        /// <summary>Done: the fire turns gold and calm, the sparks end, the short cut and the gate stand open.</summary>
        public void SetDone(bool done)
        {
            _done = done;
            Apply(false);
        }

        private void Apply(bool atOnce)
        {
            ApplyLook();
            ApplyFire(atOnce);
            if (_done && !_far)
            {
                SetDoor(4, true);
                SetDoor(0, true);
                if (atOnce)
                {
                    _doorAt[4] = 1f;
                    _doorAt[0] = 1f;
                    MoveDoors(0f);
                }
            }
        }

        private void MoveDoors(float dt)
        {
            bool moving = false;
            for (int i = 0; i < _doors.Length; i++)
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

        private void Update()
        {
            if (_far) return;
            float dt = Time.deltaTime;
            if (_moving) MoveDoors(dt);
            _look -= dt;
            if (_look <= 0f)
            {
                _look = 0.5f;
                _near = (Game.PlayerPosition - transform.position).sqrMagnitude < NearRange * NearRange;
                if (_near) Daylight(false);
            }
            if (!_near) return;
            _clock += dt;
            // The bellows: a deep breath every nine seconds; done, they only stir.
            float beat = _clock % BellowsEvery, press = beat < BellowsTakes ? Mathf.Sin(beat / BellowsTakes * Mathf.PI) : 0f;
            press *= press;
            Breath = press;
            if (_bellows != null) _bellows.localScale = new Vector3(1f, 1f - (_done ? 0.12f : 0.42f) * press, 1f);
            Burn(press);
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _owned.Count; i++) if (_owned[i] != null) Destroy(_owned[i]);
            _owned.Clear();
        }
    }
}
