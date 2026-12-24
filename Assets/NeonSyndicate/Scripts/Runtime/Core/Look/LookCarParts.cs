using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What the game adds to the skiff hulls of the crystal kingdom (the hulls themselves, with brass, keel, fins and
    /// claws, come from tools/look/blender/kit_hulls.py): two slim lantern crystals in the claws at the stem, one long
    /// ember crystal in the cradle at the stern (it still shows braking), deep earthy lacquer in place of bright paint,
    /// smoked amber glass, the crystal colour of the land. No new draw call, no light, no collider.
    /// </summary>
    public static class LookCarParts
    {
        /// <summary>Set to false to keep the old car look (for a before and after).</summary>
        public static bool Enabled = true;
        private static Vector3 _at;
        private static Material _glass;
        private static bool _warned;
        private static readonly List<Vehicle> Row = new List<Vehicle>();
        private static readonly List<Vehicle> Bikes = new List<Vehicle>();

        /// <summary>Starts clean (hub: CrystalArtStatics.ResetStatics).</summary>
        public static void ResetStatics()
        {
            Enabled = true;
            _at = Vector3.zero;
            if (_glass != null) Object.Destroy(_glass);
            _glass = null;
            _warned = false;
            Row.Clear();
            Bikes.Clear();
        }

        /// <summary>True when cars get their carriage parts.</summary>
        public static bool On { get { return Enabled && LookMats.On; } }

        /// <summary>Called when a vehicle starts to be built: remembers where it stands (its land gives the crystal colour).</summary>
        public static void Begin(Transform root) { if (root != null) _at = root.position; }

        /// <summary>The paint of a car as deep lacquer; wardens, healers and wayfarers keep their colours.</summary>
        public static Color Paint(VehicleDef d, Color paint)
        {
            if (!On || d == null || LookCarPartsRules.KeepsLivery(d.Class) || d.PoliceUnit) return paint;
            return LookCarPartsRules.Lacquer(paint);
        }

        /// <summary>The colour of keel, pads and the light under an ordinary car: the family of the land it was built in.</summary>
        public static Color Glow(Color old)
        {
            return On ? LookRoadStoneRules.Crystal(LandmarkRules.FamilyAt(_at.x, _at.z)) : old;
        }

        /// <summary>Smoked amber glass for the canopies (the ribs are the brass of the hull); the driver shows through it.</summary>
        public static Material Glass(Material old)
        {
            if (!On) return old;
            if (_glass == null)
            {
                _glass = Mats.Standard("Smoked Glass", new Color(0.105f, 0.066f, 0.032f, 0.60f), 0.96f, 0.2f);
                Mats.MakeTransparent(_glass, false);
            }
            return _glass;
        }

        /// <summary>The two front lamps as slim upright lantern crystals (the lamp material and its switching stay).</summary>
        public static MeshRenderer FrontGems(Transform root, Vector3[] at, float radius, Material mat)
        {
            MeshBuilder b = new MeshBuilder(1);
            b.FixedUV = new Vector2(0.5f, 0.5f);
            float slim = radius * (LookHullRules.LanternRadius / 0.091f);
            Quaternion lean = Quaternion.Euler(8f, 0f, 0f);
            for (int i = 0; i < at.Length; i++)
            {
                // One lantern on the foredeck: both lamp points of a skiff are the same place, drawn once.
                if (i > 0 && (at[i] - at[i - 1]).sqrMagnitude < 0.0001f) continue;
                LookWardens.Shard(b, 0, at[i], slim, LookHullRules.LanternHeight, lean);
            }
            return Gem(root, "Headlights", b, mat);
        }

        /// <summary>The brake light as one long ember crystal lying across the stern, from the one tail point to the other.</summary>
        public static MeshRenderer SternGem(Transform root, Vector3[] at, Material mat)
        {
            MeshBuilder b = new MeshBuilder(1);
            b.FixedUV = new Vector2(0.5f, 0.5f);
            Vector3 mid = (at[0] + at[at.Length - 1]) * 0.5f;
            float half = Mathf.Max(0.08f, Mathf.Abs(at[at.Length - 1].x - at[0].x) * 0.5f), r = LookHullRules.EmberRadius;
            b.Cylinder(0, mid, r, r * 0.30f, half, 6, Quaternion.Euler(0f, 0f, -90f), false, UVMode.Fixed);
            b.Cylinder(0, mid, r, r * 0.30f, half, 6, Quaternion.Euler(0f, 0f, 90f), false, UVMode.Fixed);
            return Gem(root, "Taillights", b, mat);
        }

        /// <summary>The lamp of a glider: one crystal held in the beak, leaning forward (the lamp material and its switching stay).</summary>
        public static MeshRenderer ProwGem(Transform root, Vector3 at, Material mat)
        {
            MeshBuilder b = new MeshBuilder(1);
            b.FixedUV = new Vector2(0.5f, 0.5f);
            LookWardens.Shard(b, 0, at, LookGliderRules.ProwRadius, LookGliderRules.ProwHeight, Quaternion.Euler(62f, 0f, 0f));
            return Gem(root, "Headlights", b, mat);
        }

        /// <summary>The brake light of a glider: a small ember crystal lying across the tip of the tail.</summary>
        public static MeshRenderer TailGem(Transform root, Vector3[] at, Material mat)
        {
            MeshBuilder b = new MeshBuilder(1);
            b.FixedUV = new Vector2(0.5f, 0.5f);
            Vector3 mid = (at[0] + at[at.Length - 1]) * 0.5f;
            float r = LookGliderRules.TailRadius;
            b.Cylinder(0, mid, r, r * 0.30f, LookGliderRules.TailHalf, 6, Quaternion.Euler(0f, 0f, -90f), false, UVMode.Fixed);
            b.Cylinder(0, mid, r, r * 0.30f, LookGliderRules.TailHalf, 6, Quaternion.Euler(0f, 0f, 90f), false, UVMode.Fixed);
            return Gem(root, "Taillights", b, mat);
        }

        /// <summary>
        /// The grips of a glider: two brass horns that grow from the neck ahead of the hands and sweep back to a leather
        /// grip each, with a brow crystal between them. Subs: 0 brass, 1 grip, 2 crystal. The hand anchors do not move.
        /// </summary>
        public static void Horns(MeshBuilder b, float half, float sweep)
        {
            const int steps = 9;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 last = LookGliderRules.Horn(0f, side, half, sweep);
                for (int i = 1; i <= steps; i++)
                {
                    Vector3 next = LookGliderRules.Horn(i / (float)steps, side, half, sweep);
                    b.Limb(0, last, next, LookGliderRules.HornRadius((i - 0.5f) / steps), 7);
                    last = next;
                }
                Vector3 tip = new Vector3(side * half, LookGliderRules.GripRise, -sweep);
                b.Limb(1, last, tip, LookGliderRules.GripRadius, 8);
                b.Limb(0, tip, tip + new Vector3(side * 0.018f, 0f, 0f), LookGliderRules.GripRadius + 0.005f, 8);
            }
            LookWardens.Shard(b, 2, new Vector3(0f, -0.10f, 0.16f), 0.020f, 0.10f, Quaternion.Euler(-25f, 0f, 0f));
        }

        private static MeshRenderer Gem(Transform root, string name, MeshBuilder b, Material mat)
        {
            GameObject go = Shapes.MeshObject(name, OwnedMeshes.Track(root.gameObject, b.ToMesh(name)), new[] { mat }, root, false);
            go.layer = Layers.Vehicles;
            return go.GetComponent<MeshRenderer>();
        }

        /// <summary>
        /// Stands all seven skiffs, a wayfarer cab and a warden ride in a row nine metres before the camera, stems turned
        /// a little to it. Calling it again takes the old row away first. Returns how many stand there.
        /// </summary>
        public static int DebugRow()
        {
            foreach (Vehicle old in Row) if (old != null) Object.Destroy(old.gameObject);
            Row.Clear();
            Camera cam = Camera.main;
            if (cam == null) return 0;
            Vector3 ahead = MathUtil.Flat(cam.transform.forward).normalized, right = MathUtil.RightOf(ahead);
            Vector3 mid = cam.transform.position + ahead * 9f;
            float yaw = Mathf.Atan2(-ahead.x, -ahead.z) * Mathf.Rad2Deg + 28f;
            List<VehicleDef> pick = new List<VehicleDef>();
            foreach (BodyStyle style in LookCarPartsRules.RowStyles)
            {
                bool found = false;
                foreach (VehicleDef d in VehicleDb.All)
                    if (!d.IsBike && d.Body == style && !LookCarPartsRules.KeepsLivery(d.Class) && !d.PoliceUnit) { pick.Add(d); found = true; break; }
                if (!found && !_warned)
                {
                    _warned = true;
                    Log.Warn("LookCarParts.DebugRow: no ordinary vehicle has the body " + style);
                }
            }
            foreach (VehicleDef d in VehicleDb.All) if (!d.IsBike && d.Class == VehicleClass.Taxi) { pick.Add(d); break; }
            foreach (VehicleDef d in VehicleDb.All) if (!d.IsBike && d.Class == VehicleClass.Police) { pick.Add(d); break; }
            for (int i = 0; i < pick.Count; i++)
            {
                Vector3 at = mid + right * ((i - (pick.Count - 1) * 0.5f) * 3.1f);
                RaycastHit hit;
                at.y = Physics.Raycast(at + Vector3.up * 30f, Vector3.down, out hit, 80f, Layers.WorldMask, QueryTriggerInteraction.Ignore) ? hit.point.y : cam.transform.position.y - 1.7f;
                Row.Add(Vehicle.Spawn(pick[i], at, yaw, null, true));
            }
            return Row.Count;
        }

        /// <summary>
        /// Stands six gliders in a row seven metres before the camera: the four of the roster, then the courier's and the
        /// wardens' own once more (the roster has four bike kinds). Calling it again takes them away. Returns how many stand.
        /// </summary>
        public static int DebugBikes()
        {
            if (Bikes.Count > 0)
            {
                foreach (Vehicle old in Bikes) if (old != null) Object.Destroy(old.gameObject);
                Bikes.Clear();
                return 0;
            }
            Camera cam = Camera.main;
            if (cam == null) return 0;
            Vector3 ahead = MathUtil.Flat(cam.transform.forward).normalized, right = MathUtil.RightOf(ahead);
            Vector3 mid = cam.transform.position + ahead * 7f;
            float yaw = Mathf.Atan2(-ahead.x, -ahead.z) * Mathf.Rad2Deg + 62f;
            List<VehicleDef> pick = new List<VehicleDef>();
            foreach (VehicleDef d in VehicleDb.All) if (d.IsBike) pick.Add(d);
            pick.Add(VehicleDb.CourierBike);
            pick.Add(VehicleDb.PoliceBike);
            for (int i = 0; i < pick.Count; i++)
            {
                if (pick[i] == null || !pick[i].IsBike) continue;
                Vector3 at = mid + right * ((i - (pick.Count - 1) * 0.5f) * 1.7f);
                RaycastHit hit;
                at.y = Physics.Raycast(at + Vector3.up * 30f, Vector3.down, out hit, 80f, Layers.WorldMask, QueryTriggerInteraction.Ignore) ? hit.point.y : cam.transform.position.y - 1.7f;
                Bikes.Add(Vehicle.Spawn(pick[i], at, yaw, null, true));
            }
            return Bikes.Count;
        }
    }
}
