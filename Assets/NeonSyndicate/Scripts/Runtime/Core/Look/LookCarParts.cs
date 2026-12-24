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

        /// <summary>Starts clean (hub: CrystalArtStatics.ResetStatics).</summary>
        public static void ResetStatics()
        {
            Enabled = true;
            _at = Vector3.zero;
            if (_glass != null) Object.Destroy(_glass);
            _glass = null;
            _warned = false;
            Row.Clear();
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
            foreach (Vector3 pos in at) LookWardens.Shard(b, 0, pos, slim, LookHullRules.LanternHeight, lean);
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
    }
}
