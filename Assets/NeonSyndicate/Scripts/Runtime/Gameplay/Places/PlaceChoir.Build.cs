using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// The built Hanging Choir: joins the kit parts into one mesh for each surface (rock, pale stone, gold, glass), sets the
    /// plain solid boxes on the World layer, moves the five doors and keeps the painted light (PlaceChoir.Light.cs).
    /// The work is spread over frames, and the place sleeps while the player is more than 250 m away.
    /// </summary>
    internal sealed partial class PlaceChoirLive : MonoBehaviour
    {
        private const float NearRange = 250f, DoorSeconds = 0.9f;
        private static readonly string[] SlotOrder = { "rock", "stone", "gild", "crystal" };

        private PlaceSite _site;
        private float _rise;
        private bool _ready, _done;
        private readonly Transform[] _door = new Transform[5];
        private readonly BoxCollider[] _doorSolid = new BoxCollider[5];
        private readonly Transform[] _doorLook = new Transform[5];
        private readonly float[] _doorSunk = new float[5], _doorTall = new float[5];
        private readonly bool[] _doorOpen = new bool[5];
        private readonly List<UnityEngine.Object> _own = new List<UnityEngine.Object>();
        private readonly Material[] _surface = new Material[4];
        private int _doorsMoving;

        private T Own<T>(T thing) where T : UnityEngine.Object { if (thing != null) _own.Add(thing); return thing; }

        private Vector3 World(Vector3 local) { return transform.TransformPoint(local); }

        /// <summary>Makes the doors at once (the caller needs them), fills in the parts and starts the rest of the work.</summary>
        internal void Begin(PlaceSite s, PlaceParts p, bool spread)
        {
            _site = s;
            _done = s.Done;
            _rise = FindRise();
            MakeSurfaces();
            MakeDoors();
            p.Doors = _door;
            p.BreachCentre = World(PlaceChoirPlan.BreachCentre);
            p.GuardianCentre = World(PlaceChoirPlan.GuardianCentre);
            p.GuardianSpawn = World(PlaceChoirPlan.GuardianSpawn);
            p.ShrineSpot = World(PlaceChoirPlan.ShrineSpot);
            p.ShortCutEnd = World(PlaceChoirPlan.ShortCutEnd(_rise));
            float[] lamps = PlaceChoirPlan.LampData;
            p.Lamps = new Vector3[lamps.Length / 3];
            for (int i = 0; i < p.Lamps.Length; i++) p.Lamps[i] = World(new Vector3(lamps[i * 3], lamps[i * 3 + 1] + 0.1f, lamps[i * 3 + 2]));
            ObjSpot[] spots = PlaceChoirPlan.Objects();
            for (int i = 0; i < spots.Length; i++)
            {
                ObjSpot o = spots[i];
                // The seed and the stele stand on the quay by the first stone, however high the rock hangs.
                if (i < 2) o.At.y = -_rise;
                o.At = World(o.At);
                o.Yaw = Mathf.Repeat(o.Yaw + s.Yaw, 360f);
                p.Objects.Add(o);
            }
            p.SetDoor = SetDoor;
            p.SetDone = SetDone;
            IEnumerator make = Make();
            if (spread) StartCoroutine(make);
            else while (make.MoveNext()) { }
        }

        /// <summary>How high the gate sill hangs over the quay the first stone stands on.</summary>
        private float FindRise()
        {
            Vector3 foot = World(new Vector3(PlaceChoirPlan.StoneShift - PlaceChoirPlan.StoneRadius, -2f, PlaceChoirPlan.StoneCentreZ));
            float ground = Mathf.Min(CityLayout.CurbHeight, transform.position.y - PlaceChoirPlan.LeastRise);
            RaycastHit hit;
            if (Physics.Raycast(foot, Vector3.down, out hit, PlaceChoirPlan.MostRise + 40f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) ground = hit.point.y;
            return PlaceChoirPlan.ClampRise(transform.position.y - ground);
        }

        private void MakeSurfaces()
        {
            bool look = LookKit.On;
            Material m = look ? LookKit.Surface("place_choir_rock", "rock", "glass") : null;
            _surface[0] = m != null ? m : Mats.Solid(new Color(0.16f, 0.17f, 0.21f), 0.3f);
            _surface[1] = look ? Slate() : Mats.Solid(new Color(0.27f, 0.30f, 0.36f), 0.3f);
            m = look ? LookKit.Surface("place_choir_works", "gild", "") : null;
            _surface[2] = m != null ? m : Mats.Chrome;
            _surface[3] = Glass("Choir glass");
        }

        /// <summary>The built stone of this place: blue slate with a dull sheen. Pale stone made its halls look like bare concrete.</summary>
        private Material Slate()
        {
            LookRow row = new LookRow { Map = "RockDry", Tile = 2.3f, Desat = 1f, Bump = 1.3f, Smooth = 0.9f, SmoothAdd = 0.06f, Grime = 0.3f, Moss = 0.10f, Dust = 0.1f, Snow = 0f, Wet = 0.4f };
            Material m = Own(LookMats.Make("Choir slate", row, LookMats.TintTo(row, new Color(0.27f, 0.31f, 0.40f))));
            if (m.HasProperty("_Kit")) m.SetFloat("_Kit", 1f);
            return m;
        }

        /// <summary>The glass of the bells: a dark clear blue. Pale glass burned out white against the sky.</summary>
        private Material Glass(string name)
        {
            Material from = LookKit.On ? LookMats.FamilyCrystal("glass") : null;
            Material m = Own(new Material(from != null ? from : Mats.Solid(new Color(0.10f, 0.27f, 0.38f), 0.85f)));
            m.name = name;
            if (from != null)
            {
                if (m.HasProperty("_Kit")) m.SetFloat("_Kit", 1f);
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(0.10f, 0.27f, 0.38f));
                if (m.HasProperty("_HeartColor")) m.SetColor("_HeartColor", new Color(0.05f, 0.32f, 0.50f));
                if (m.HasProperty("_HotColor")) m.SetColor("_HotColor", new Color(0.16f, 0.62f, 0.80f));
            }
            return m;
        }

        // ------------------------------------------------------------------ doors

        private void MakeDoors()
        {
            float[] d = PlaceChoirPlan.DoorData;
            LookPart part = LookKit.Get("place_choir_door");
            for (int i = 0; i < 5; i++)
            {
                GameObject go = new GameObject("Choir door " + i);
                go.layer = Layers.World;
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(d[i * 6], d[i * 6 + 1], d[i * 6 + 2]);
                go.transform.localRotation = Quaternion.Euler(0f, d[i * 6 + 3], 0f);
                float wide = d[i * 6 + 4], tall = d[i * 6 + 5];
                BoxCollider box = go.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, tall * 0.5f, 0f);
                box.size = new Vector3(wide + 0.3f, tall, 0.5f);
                _door[i] = go.transform;
                _doorSolid[i] = box;
                _doorTall[i] = tall;
                if (part == null) continue;
                GameObject look = Shapes.MeshObject("Harp", part.Levels[0], new[] { _surface[3] }, go.transform, false);
                look.transform.localScale = new Vector3(wide / 3.4f, tall / 4.5f, 1f);
                _doorLook[i] = look.transform;
            }
        }

        /// <summary>Opens or shuts a door. The way is free at once; the glass rods sink into the sill or rise out of it.</summary>
        private void SetDoor(int door, bool open)
        {
            if (door < 0 || door >= 5 || _door[door] == null) return;
            if (_doorOpen[door] == open) return;
            _doorOpen[door] = open;
            if (_doorSolid[door] != null) _doorSolid[door].enabled = !open;
            if (_doorLook[door] != null) _doorLook[door].gameObject.SetActive(true);
            _doorsMoving |= 1 << door;
            if (!isActiveAndEnabled || !_ready) SettleDoors();
        }

        private void SettleDoors()
        {
            for (int i = 0; i < 5; i++)
            {
                _doorSunk[i] = _doorOpen[i] ? 1f : 0f;
                PoseDoor(i);
            }
            _doorsMoving = 0;
        }

        private void PoseDoor(int i)
        {
            if (_doorLook[i] == null) return;
            float t = _doorSunk[i] * _doorSunk[i] * (3f - 2f * _doorSunk[i]);
            _doorLook[i].localPosition = new Vector3(0f, -(_doorTall[i] + 0.2f) * t, 0f);
            _doorLook[i].gameObject.SetActive(_doorSunk[i] < 0.999f);
        }

        private void MoveDoors(float dt)
        {
            for (int i = 0; i < 5; i++)
            {
                if ((_doorsMoving & (1 << i)) == 0) continue;
                float want = _doorOpen[i] ? 1f : 0f;
                _doorSunk[i] = Mathf.MoveTowards(_doorSunk[i], want, dt / DoorSeconds);
                PoseDoor(i);
                if (Mathf.Approximately(_doorSunk[i], want)) _doorsMoving &= ~(1 << i);
            }
        }

        // ------------------------------------------------------------------ the spread work

        private IEnumerator Make()
        {
            // 1. Solid ground first: nobody may arrive before it stands.
            float[] solids = PlaceChoirPlan.Solids(_rise);
            Transform root = new GameObject("Choir solids").transform;
            root.gameObject.layer = Layers.World;
            root.SetParent(transform, false); PlaceDress.Add(transform, "choir");
            int stride = PlaceChoirPlan.SolidStride;
            for (int i = 0, n = 0; i + stride <= solids.Length; i += stride, n++)
            {
                GameObject go = new GameObject("Solid");
                go.layer = Layers.World;
                go.transform.SetParent(root, false);
                go.transform.localPosition = new Vector3(solids[i], solids[i + 1], solids[i + 2]);
                go.transform.localRotation = Quaternion.Euler(solids[i + 7], solids[i + 6], 0f);
                go.AddComponent<BoxCollider>().size = new Vector3(solids[i + 3], solids[i + 4], solids[i + 5]);
                if (n % 90 == 89) yield return null;
            }
            yield return null;

            // 2. Everything that never moves, gathered by surface.
            Dictionary<string, List<CombineInstance>> by = new Dictionary<string, List<CombineInstance>>(StringComparer.Ordinal);
            bool whole = Gather(by, "place_choir_rock", Matrix4x4.identity);
            yield return null;
            whole &= Gather(by, "place_choir_works", Matrix4x4.identity);
            yield return null;
            whole &= Gather(by, "place_choir_hall", Matrix4x4.identity);
            yield return null;
            for (int i = 0; i < PlaceChoirPlan.Bells; i++)
            {
                float a = PlaceChoirPlan.BellAngle[i];
                whole &= Gather(by, "place_choir_bell", Matrix4x4.TRS(PlaceChoirPlan.Polar(PlaceChoirPlan.BellRadius, a, 0f), Quaternion.Euler(0f, 90f - a, 0f), Vector3.one));
            }
            ChoirStone[] stones = PlaceChoirPlan.Stones(_rise);
            for (int i = 0; i < stones.Length; i++)
                whole &= Gather(by, "place_choir_stone", Matrix4x4.TRS(stones[i].Top, Quaternion.Euler(0f, stones[i].Yaw, 0f), Vector3.one));
            ChoirPiece[] pieces = PlaceChoirPlan.Ribbon(_rise);
            for (int i = 0; i < pieces.Length; i++)
                whole &= Gather(by, "place_choir_slide", Matrix4x4.TRS(pieces[i].At, Quaternion.Euler(pieces[i].Tilt, pieces[i].Yaw, 0f), new Vector3(1f, 1f, pieces[i].Length / PlaceChoirPlan.RibbonPiece)));
            if (!whole) Log.Warn("Hanging Choir: kit parts are missing (Resources/Look/Kit/place_choir_*), the place is solid but partly unseen.");
            yield return null;

            // 3. One mesh for each surface, one a frame.
            long triangles = 0;
            for (int s = 0; s < SlotOrder.Length; s++)
            {
                List<CombineInstance> list;
                if (!by.TryGetValue(SlotOrder[s], out list) || list.Count == 0) continue;
                Mesh mesh = Own(LookJoin.Pieces("Choir " + SlotOrder[s], list));
                triangles += mesh.GetIndexCount(0) / 3;
                // Stone and rock throw shadows; glass and gold leaf do not need to.
                GameObject go = Shapes.MeshObject("Choir " + SlotOrder[s], mesh, new[] { _surface[s] }, transform, s < 2);
                go.isStatic = false;
                yield return null;
            }

            // 4. The light of the place and its two real lamps.
            MakeLight(stones);
            yield return null;
            MakeHalo();
            float[] l = PlaceChoirPlan.LightData;
            if (Settings.Graphics != GraphicsPreset.Low)
                for (int i = 0; i + 4 < l.Length; i += 5)
                    HearthLook.Lamp(transform, new Vector3(l[i], l[i + 1], l[i + 2]), new Color(0.62f, 0.88f, 1f), l[i + 3], l[i + 4]);
            MakeStillStone();
            _ready = true;
            SettleDoors();
            Refresh();
            InvokeRepeating("Watch", 0.2f, 1f);
            Log.Info("Hanging Choir built: rise " + _rise.ToString("0.0") + " m, " + stones.Length + " stones, " + (solids.Length / stride) + " solid boxes, " + triangles + " triangles in " + by.Count + " meshes.");
        }

        private static bool Gather(Dictionary<string, List<CombineInstance>> by, string name, Matrix4x4 at)
        {
            LookPart part = LookKit.Get(name);
            if (part == null || part.Levels == null || part.Levels.Length == 0 || part.Levels[0] == null) return false;
            string[] slots = part.Slots[0];
            for (int s = 0; s < slots.Length && s < part.Levels[0].subMeshCount; s++)
            {
                string slot = Array.IndexOf(SlotOrder, slots[s]) >= 0 ? slots[s] : "stone";
                List<CombineInstance> list;
                if (!by.TryGetValue(slot, out list)) by[slot] = list = new List<CombineInstance>();
                list.Add(new CombineInstance { mesh = part.Levels[0], subMeshIndex = s, transform = at });
            }
            return true;
        }

        /// <summary>The still stone inside the gate: stills the bells he rang himself, so the wheel can always be begun again.</summary>
        private void MakeStillStone()
        {
            Vector3 at = World(new Vector3(3.6f, 1f, 7.4f));
            Interactable.Create("Choir still stone", at, 2.2f, "Still the bells", Still, transform);
        }

        // ------------------------------------------------------------------ waking and sleeping

        /// <summary>Once a second: is the player near? Far away nothing here runs.</summary>
        private void Watch()
        {
            Vector3 middle = World(PlaceChoirPlan.Centre);
            bool near = (Game.PlayerPosition - middle).sqrMagnitude < NearRange * NearRange;
            if (near == enabled) return;
            enabled = near;
            if (_halo != null) { _halo.Sleep(!near); if (near) _halo.enabled = true; }
            if (!near) SettleDoors();
        }

        private void Update()
        {
            if (!_ready) return;
            float dt = Time.deltaTime;
            if (_doorsMoving != 0) MoveDoors(dt);
            TickLight(dt);
        }

        private void OnDestroy()
        {
            PlaceChoir.Gone(this);
            for (int i = 0; i < _own.Count; i++) if (_own[i] != null) Destroy(_own[i]);
            _own.Clear();
        }

        // ------------------------------------------------------------------ debug

        /// <summary>Sets the player at a stage and opens the doors he would have opened by then.</summary>
        internal void Stage(int stage)
        {
            Vector3 at;
            float yaw = 0f;
            switch (stage)
            {
                case 0: at = new Vector3(-19f, -_rise + 0.3f, -270f); break;
                case 1: at = new Vector3(-24f, -_rise + 0.3f, PlaceChoirPlan.StoneCentreZ - 1f); yaw = 90f; break;
                case 2: at = new Vector3(0f, 0.2f, 7f); break;
                case 3: at = new Vector3(0f, 0.2f, 13.5f); break;
                case 4: at = PlaceChoirPlan.Polar(PlaceChoirPlan.StairRadius, 4f, PlaceChoirPlan.HallFloor + 0.2f); yaw = 270f; break;
                default: at = new Vector3(0f, PlaceChoirPlan.HallFloor + 0.2f, 46.2f); break;
            }
            for (int i = 0; i < 5; i++) SetDoor(i, i < Mathf.Clamp(stage - 1, 0, 5));
            if (stage >= 3) for (int b = 0; b < PlaceChoirPlan.Bells; b++) Opened(b);
            if (Game.Player != null) Game.Player.Teleport(World(at), _site.Yaw + yaw);
        }
    }
}
