using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The doors of the player's garage: Jax's bay, the curb by the Veyra Lofts, the lot of the motel safehouse and the
    /// ground before Hearthspire, the home base. Each has
    /// a blue ring for the ride and a small post for the player. In the driver's seat the use key (E, or L3 on a controller)
    /// puts the ride away; on foot the post opens the list (Phone, My rides), and beside a ride of your own on the ring the
    /// use key works too. Doors are placed by checking the real ground when the player first comes near.
    /// </summary>
    public sealed class GarageDoors : MonoBehaviour
    {
        private sealed class Door
        {
            public string Name;
            public Vector3 Home, Facing;
            public bool Bay, Base, Placed;
            public Vector3 Pad;
            public float Yaw;
            public int Parking = -1;
            public Transform Root;
            public Blip Blip;
            public float NextTry;
        }

        private static readonly Color Blue = new Color(0.3f, 0.72f, 1f);
        private static GarageDoors _it;
        private readonly List<Door> _doors = new List<Door>();
        private Interactable _beside;
        private Vehicle _besideRide, _seatRide;
        private string _why = "";
        private float _slow, _held;
        private bool _built, _base;
        private readonly List<int> _lanes = new List<int>();

        /// <summary>Forgets the live doors (a new Play session).</summary>
        public static void ResetStatics() { _it = null; }

        /// <summary>Boot step: only remembers itself, the doors are built in the first Update.</summary>
        public void Init()
        {
            _it = this;
            MoveBook.Add("keep_ride", "Driving", "Keep a ride", "E on the blue ring", "L3 on the blue ring",
                "Drive a car or a bike onto the blue ring of a garage (a blue U on the map). It is yours then: Phone, My rides brings it back.");
            HudOverlays.Register("garage door", Draw);
        }

        /// <summary>The ring of the nearest placed door within range (never Jax's bay, which is indoors).</summary>
        public static bool PadNear(Vector3 p, float range, out Vector3 pad, out float yaw)
        {
            pad = p;
            yaw = 0f;
            if (_it == null) return false;
            float best = range;
            foreach (Door d in _it._doors)
            {
                if (!d.Placed || d.Bay) continue;
                float m = MathUtil.FlatDistance(d.Pad, p);
                if (m >= best || Mathf.Abs(d.Pad.y - p.y) > 5f) continue;
                best = m;
                pad = d.Pad;
                yaw = d.Yaw;
            }
            return best < range;
        }

        /// <summary>An empty ride of the player that stands on the ring near him, or null.</summary>
        public static Vehicle RideOnPad()
        {
            if (_it == null || Game.Player == null || Game.Player.InVehicle) return null;
            Door d = _it.DoorAt(Game.PlayerPosition, 9f);
            return d != null ? _it.OwnRideAt(d) : null;
        }

        /// <summary>The nearest door, for the map button and for tests in Play mode.</summary>
        public static bool Nearest(Vector3 p, out Vector3 at, out string name)
        {
            at = p;
            name = "";
            if (_it == null) return false;
            float best = float.MaxValue;
            foreach (Door d in _it._doors)
            {
                float m = MathUtil.FlatDistance(d.Pad, p);
                if (m >= best) continue;
                best = m;
                at = d.Pad;
                name = d.Name;
            }
            return best < float.MaxValue;
        }

        private void Update()
        {
            PlayerController p = Game.Player;
            if (!Game.IsPlaying || p == null || Game.Layout == null) { _seatRide = null; return; }
            if (!_built) Build(Game.Layout);
            _slow -= Time.unscaledDeltaTime;
            if (_slow <= 0f)
            {
                _slow = 0.4f;
                Slow(p);
            }
            Vehicle v = p.InVehicle && p.Seat == 0 ? p.CurrentVehicle : null;
            Door at = v != null ? DoorAt(v.transform.position, RideRules.DoorReach) : null;
            if (at == null || Game.Garage == null)
            {
                _seatRide = null;
                _held = 0f;
                return;
            }
            if (_seatRide != v)
            {
                _seatRide = v;
                _held = 0f;
                MoveBook.Teach("keep_ride");
            }
            _why = Game.Garage.WhyNotKeep(v);
            // The use key is the horn in a vehicle: a short press puts the ride away, a long one is only the horn.
            if (Act.HornHeld) _held += Time.unscaledDeltaTime;
            else if (_held > 0f)
            {
                bool tap = _held < 0.5f;
                _held = 0f;
                if (tap) Store(v);
            }
        }

        private void Store(Vehicle v)
        {
            if (Game.Garage == null) return;
            string line;
            bool done = Game.Garage.PutAway(v, out line);
            if (Game.Hud != null && line.Length > 0) Game.Hud.Notify(line, 4f);
            if (done)
            {
                _seatRide = null;
                _besideRide = null;
                MoveBook.Used("keep_ride");
            }
        }

        private void Slow(PlayerController p)
        {
            if (Game.Traffic != null) Game.Traffic.TickRideMark();
            // The records follow the bodies, so a ride that traffic clears away far behind keeps its last state.
            if (Game.Garage != null) Game.Garage.SyncRides();
            Vector3 pp = Game.PlayerPosition;
            foreach (Door d in _doors)
            {
                if (Game.Traffic != null) Game.Traffic.ReserveParking(d.Parking);
                float far = MathUtil.FlatDistance(d.Pad, pp);
                if (!d.Placed && far < 130f && Time.unscaledTime >= d.NextTry) Place(d);
                Vector3 bay;
                float wide;
                // Jax's hall may be finished after the door was placed: the bay always wins.
                if (d.Placed && d.Bay && far < 60f && Game.Fusion != null && Game.Fusion.TryBay(out bay, out wide)) d.Pad = bay;
            }
            Vector3 core;
            if (!_base && Game.Strongholds != null && Game.Strongholds.CrystalWarHomeCore(out core))
            {
                _base = true;
                AddDoor(new Door { Name = "Hearthspire", Base = true, Home = core, Facing = Vector3.forward, Pad = core });
            }
            _besideRide = null;
            if (p.InVehicle || Game.Garage == null) return;
            Door near = DoorAt(pp, 9f);
            Vehicle v = near != null ? OwnRideAt(near) : null;
            if (v == null) return;
            _besideRide = v;
            _beside.transform.position = v.transform.position;
            _beside.Radius = v.Def.Length * 0.5f + 1.4f;
        }

        private Door DoorAt(Vector3 at, float reach)
        {
            foreach (Door d in _doors)
                if (d.Placed && Mathf.Abs(d.Pad.y - at.y) < 3f && MathUtil.FlatDistance(d.Pad, at) <= reach) return d;
            return null;
        }

        private Vehicle OwnRideAt(Door d)
        {
            Vehicle best = null;
            float near = RideRules.DoorReach;
            for (int i = 0; i < Vehicle.All.Count; i++)
            {
                Vehicle v = Vehicle.All[i];
                if (v == null || v.IsDestroyed || v.OccupantCount() > 0 || Mathf.Abs(v.transform.position.y - d.Pad.y) > 3f) continue;
                bool own = v.StolenByPlayer || (Game.Garage != null && (Game.Garage.IsKept(v) || Game.Garage.IsPersonal(v)));
                float m = MathUtil.FlatDistance(v.transform.position, d.Pad);
                if (!own || m >= near) continue;
                near = m;
                best = v;
            }
            return best;
        }

        // ------------------------------------------------------------------ building

        private void Build(CityLayout L)
        {
            _built = true;
            foreach (Poi poi in L.Pois)
            {
                if (poi.Type != PoiType.Safehouse && poi.Type != PoiType.Garage) continue;
                Vector3 f = poi.Facing.sqrMagnitude > 0.01f ? poi.Facing.normalized : Vector3.forward;
                Door d = new Door { Name = poi.Name, Home = poi.Position, Facing = f, Bay = poi.Type == PoiType.Garage, Pad = poi.Position + f * 9f, Yaw = MathUtil.YawOf(f) + 90f };
                if (!d.Bay)
                {
                    float best = 45f;
                    for (int i = 0; i < L.ParkingSpots.Count; i++)
                    {
                        float m = MathUtil.FlatDistance(L.ParkingSpots[i], poi.Position);
                        if (m >= best) continue;
                        best = m;
                        d.Parking = i;
                        d.Pad = L.ParkingSpots[i];
                        d.Yaw = L.ParkingYaws[i];
                    }
                }
                AddDoor(d);
            }
            GameObject go = new GameObject("Beside a ride");
            go.transform.SetParent(transform, false);
            _beside = go.AddComponent<Interactable>();
            _beside.HeightTolerance = 2f;
            // On a controller the same button gets in, so there the post does this job.
            _beside.Condition = () => _besideRide != null && !(Pad.Connected && Pad.LastUsed) && Game.Garage != null && Game.Garage.WhyNotKeep(_besideRide).Length == 0;
            _beside.DynamicPrompt = () => _besideRide != null ? "Press E to put the " + _besideRide.Def.Name + " into your garage, F to get in" : "";
            _beside.Use = () => { if (_besideRide != null) Store(_besideRide); };
        }

        private void AddDoor(Door d)
        {
            d.Blip = Blip.Add(BlipKind.Service, null, d.Pad, Blue, "U", "Your garage: " + d.Name, false);
            d.Blip.Size = 0.9f;
            _doors.Add(d);
        }

        private void Place(Door d)
        {
            Vector3 center;
            float radius;
            if (d.Bay && Game.Fusion != null && Game.Fusion.TryBay(out center, out radius)) d.Pad = center;
            else if (d.Parking >= 0) d.Pad = TrafficManager.GroundAt(d.Pad);
            else if (!(d.Base ? Outside(d) : Open(d)))
            {
                // No free ground right now (a parked car, a fight): it tries again in a while.
                d.NextTry = Time.unscaledTime + 10f;
                return;
            }
            d.Placed = true;
            d.Blip.Position = d.Pad;
            GameObject root = new GameObject("Garage door " + d.Name);
            root.transform.SetParent(transform, false);
            root.transform.position = d.Pad;
            d.Root = root.transform;
            if (!d.Bay) WorldMarker.Create(d.Pad + Vector3.up * 0.02f, Blue, 2.3f, d.Root, true);
            Vector3 post = PostPlace(d);
            Material dark = Mats.Solid(new Color(0.09f, 0.1f, 0.13f), 0.5f);
            Material light = Mats.Emissive(Blue, 1.4f);
            GameObject stand = new GameObject("Garage post");
            stand.transform.SetParent(d.Root, true);
            stand.transform.position = post;
            Shapes.Cyl("Foot", stand.transform, new Vector3(0f, 0.05f, 0f), new Vector3(0.5f, 0.1f, 0.5f), dark, false);
            Shapes.Cyl("Pole", stand.transform, new Vector3(0f, 0.55f, 0f), new Vector3(0.14f, 1f, 0.14f), dark, false);
            Shapes.Cyl("Ring", stand.transform, new Vector3(0f, 1.06f, 0f), new Vector3(0.24f, 0.05f, 0.24f), light, false);
            Shapes.Ball("Stone", stand.transform, new Vector3(0f, 1.24f, 0f), new Vector3(0.2f, 0.32f, 0.2f), light, false);
            LookProps.RideStone(stand.transform, Blue);
            Interactable use = Interactable.Create("Garage post " + d.Name, post, 1.5f, "", OpenList, d.Root);
            use.HeightTolerance = 1.6f;
            use.Priority = 1;
            use.DynamicPrompt = () => "Press E for your garage (" + (Game.Garage != null ? Game.Garage.Rides.Count : 0) + " of " + RideRules.Places + " rides)";
            Log.Info("Garage door " + d.Name + " at " + d.Pad.ToString("F1"));
        }

        private static void OpenList()
        {
            if (Game.Phone != null) Game.Phone.OpenRides();
        }

        /// <summary>Open ground for the ring near a door without a parking place.</summary>
        private static bool Open(Door d)
        {
            Vector3 f = d.Facing;
            VehicleDef big = VehicleDb.Find("Anvil Ranger") ?? VehicleDb.All[0];
            Vector3 right = Vector3.Cross(Vector3.up, f);
            for (int i = 0; i < 28; i++)
            {
                Vector3 want = d.Home + f * (8f + i / 7 * 3f) + right * ((i % 7 + 1) / 2 * (i % 2 == 0 ? 4f : -4f));
                if (Game.Layout.IsInsideBuilding(want, 2f)) continue;
                RaycastHit hit;
                if (!Physics.Raycast(want + Vector3.up * 4f, Vector3.down, out hit, 9f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) continue;
                if (hit.normal.y < 0.94f || Mathf.Abs(hit.point.y - d.Home.y) > 2f || !TrafficManager.Fits(hit.point, d.Yaw, big)) continue;
                d.Pad = hit.point;
                return true;
            }
            return false;
        }

        /// <summary>Flat open ground just outside the walls of the home base, on the side of the nearest road (that road is about 110 m away).</summary>
        private bool Outside(Door d)
        {
            VehicleDef big = VehicleDb.Find("Anvil Ranger") ?? VehicleDb.All[0];
            Vector3 toward = Vector3.forward;
            float near = float.MaxValue;
            Game.Layout.LanesNear(d.Home, 260f, _lanes);
            foreach (int id in _lanes)
            {
                LanePath lane = Game.Layout.Lanes[id];
                for (float at = 0f; at < lane.Length; at += 8f)
                {
                    Vector3 c = lane.PointAt(at);
                    float m = MathUtil.FlatDistance(c, d.Home);
                    if (m >= near || m < 1f) continue;
                    near = m;
                    toward = new Vector3(c.x - d.Home.x, 0f, c.z - d.Home.z).normalized;
                }
            }
            for (int i = 0; i < 64; i++)
            {
                Vector3 dir = Quaternion.Euler(0f, (i % 16 + 1) / 2 * (i % 2 == 0 ? 22.5f : -22.5f), 0f) * toward;
                Vector3 want = d.Home + dir * (StrongholdPlacement.PlotHalf + 9f + i / 16 * 5f);
                float yaw = MathUtil.YawOf(dir) + 90f;
                Vector3 ground;
                // Outside the square of the walls, and neither on a rock nor in a pit.
                if (Mathf.Max(Mathf.Abs(want.x - d.Home.x), Mathf.Abs(want.z - d.Home.z)) < StrongholdPlacement.PlotHalf + 6f) continue;
                if (!Flat(want, d.Home.y, yaw, out ground) || Mathf.Abs(ground.y - d.Home.y) > 3f) continue;
                if (PromptNear(ground) || !TrafficManager.Fits(ground, yaw, big)) continue;
                d.Pad = ground;
                d.Yaw = yaw;
                return true;
            }
            return false;
        }

        /// <summary>True when the middle and the four corners of a parking place stand on level ground.</summary>
        private static bool Flat(Vector3 want, float height, float yaw, out Vector3 ground)
        {
            ground = want;
            Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
            for (int i = 0; i < 5; i++)
            {
                Vector3 corner = i == 0 ? Vector3.zero : rot * new Vector3(i % 2 == 0 ? 1.3f : -1.3f, 0f, i < 3 ? 2.6f : -2.6f);
                Vector3 from = new Vector3(want.x, height + 12f, want.z) + corner;
                RaycastHit hit;
                if (!Physics.Raycast(from, Vector3.down, out hit, 24f, Layers.WorldMask, QueryTriggerInteraction.Ignore) || hit.normal.y < 0.94f) return false;
                if (i == 0) ground = hit.point;
                else if (Mathf.Abs(hit.point.y - ground.y) > 0.45f) return false;
            }
            return true;
        }

        private static bool PromptNear(Vector3 p)
        {
            for (int i = 0; i < Interactable.All.Count; i++)
            {
                Interactable it = Interactable.All[i];
                if (it != null && MathUtil.FlatDistance(it.transform.position, p) < it.Radius + 5f) return true;
            }
            return false;
        }

        /// <summary>A free spot for the post beside the ring, on the side of the house.</summary>
        private static Vector3 PostPlace(Door d)
        {
            Quaternion rot = Quaternion.Euler(0f, d.Yaw, 0f);
            Vector3 best = d.Pad + rot * new Vector3(2.1f, 0f, 0f);
            float score = float.MaxValue;
            for (int i = 0; i < 8; i++)
            {
                Vector3 want = d.Pad + rot * new Vector3(i % 2 == 0 ? 2.1f : -2.1f, 0f, (i / 2 - 1.5f) * 1.7f);
                RaycastHit hit;
                if (!Physics.Raycast(want + Vector3.up * 2f, Vector3.down, out hit, 4f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) continue;
                if (Mathf.Abs(hit.point.y - d.Pad.y) > 0.6f) continue;
                if (Physics.CheckCapsule(hit.point + Vector3.up * 0.6f, hit.point + Vector3.up * 1.5f, 0.35f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) continue;
                float m = MathUtil.FlatDistance(hit.point, d.Home);
                if (m >= score) continue;
                score = m;
                best = hit.point;
            }
            return best;
        }

        // ------------------------------------------------------------------ the small card in the driver's seat

        private void Draw(float w, float h)
        {
            if (_seatRide == null || !Game.IsPlaying || Game.Garage == null) return;
            bool can = _why.Length == 0;
            Rect r = new Rect(w - 750f, h * 0.5f, 272f, can ? 72f : 88f);
            UIKit.Rect(r, new Color(0f, 0f, 0f, 0.62f));
            UIKit.Rect(new Rect(r.x, r.y, 4f, r.height), Blue);
            string key = Pad.Connected && Pad.LastUsed ? Pad.Tag(PadButton.L3) : "E";
            UIKit.Text(new Rect(r.x + 14f, r.y + 8f, r.width - 22f, 24f), "GARAGE   " + Game.Garage.Rides.Count + "/" + RideRules.Places, 17, Blue, TextAnchor.UpperLeft, FontStyle.Bold);
            UIKit.Text(new Rect(r.x + 14f, r.y + 34f, r.width - 22f, r.height - 38f), can ? key + ": put this ride away" : _why, can ? 19 : 16,
                can ? Color.white : new Color(1f, 0.8f, 0.55f), TextAnchor.UpperLeft, FontStyle.Normal, true, true);
        }

        /// <summary>Play mode check: puts a new vehicle of this model straight into the garage (then Phone, My rides).</summary>
        public static string DebugKeep(string model)
        {
            VehicleDef def = VehicleDb.Find(model);
            Vector3 spot;
            float yaw;
            if (def == null || Game.Garage == null || Game.Traffic == null) return "No model called " + model + ".";
            if (!Game.Traffic.FindRidePlace(Game.PlayerPosition, def, out spot, out yaw)) return "No free place here.";
            Vehicle v = Game.Traffic.SpawnParkedAt(def, spot, yaw, new Color(0.7f, 0.12f, 0.2f));
            string line;
            Game.Garage.PutAway(v, out line);
            return line;
        }

        /// <summary>Play mode check: puts the player beside the nearest garage door.</summary>
        public static string DebugGo()
        {
            Vector3 at;
            string name;
            if (!Nearest(Game.PlayerPosition, out at, out name) || Game.Root == null) return "No garage door.";
            Game.Root.TeleportPlayer(at + Vector3.up * 0.5f + Vector3.forward * 5f);
            return name;
        }
    }
}
