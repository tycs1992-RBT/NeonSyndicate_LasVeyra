using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Makes the hover cars read as carriages of the crystal kingdom without touching their size, seats, colliders or
    /// handling: a brass prow, brass ribs and strakes under the hull, a crystal keel in the colour of the land, cut crystal
    /// lamps (warm in front, the family's colour behind, one small ember gem that still shows braking), deep earthy
    /// lacquer in place of bright paint. Everything is added to the meshes the car already has: no new draw call but the
    /// ones that were there, no light, no collider. Off (and the old car stays) when the look is off.
    /// </summary>
    public static class LookCarParts
    {
        /// <summary>Set to false to keep the old car look (for a before and after).</summary>
        public static bool Enabled = true;
        private static Vector3 _at;
        private static Material _glass;
        private static readonly List<Vehicle> Row = new List<Vehicle>();

        /// <summary>Starts clean (hub: CrystalArtStatics.ResetStatics).</summary>
        public static void ResetStatics()
        {
            Enabled = true;
            _at = Vector3.zero;
            if (_glass != null) Object.Destroy(_glass);
            _glass = null;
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

        /// <summary>Dark smoked glass for car windows (the frames are the brass of the hull).</summary>
        public static Material Glass(Material old)
        {
            if (!On) return old;
            if (_glass == null)
            {
                _glass = Mats.Standard("Smoked Glass", new Color(0.035f, 0.030f, 0.028f, 0.80f), 0.96f, 0.2f);
                Mats.MakeTransparent(_glass, false);
            }
            return _glass;
        }

        /// <summary>A bar from a to b in the car's upright middle plane, w wide and h deep.</summary>
        private static void Limb(MeshBuilder mb, int sub, Vector3 a, Vector3 b, float w, float h)
        {
            Vector3 d = b - a;
            if (d.sqrMagnitude < 1e-8f) return;
            mb.Box(sub, (a + b) * 0.5f, new Vector3(w, h, d.magnitude + 0.02f), Quaternion.LookRotation(d.normalized, Vector3.Cross(d, Vector3.right).normalized), UVMode.Fixed);
        }

        /// <summary>How far ahead of its middle a hull part reaches (the tip of its nose, in the part's own metres).</summary>
        public static float Nose(GearPart hull)
        {
            float z = 0f;
            if (hull != null && hull.Points != null) foreach (Vector3 p in hull.Points) if (p.z > z) z = p.z;
            return z;
        }

        private static void Bake(MeshBuilder from, MeshBuilder into, Matrix4x4 fit)
        {
            Matrix4x4 turn = fit.inverse.transpose;
            for (int i = 0; i < from.Vertices.Count; i++)
            {
                from.Vertices[i] = fit.MultiplyPoint3x4(from.Vertices[i]);
                from.Normals[i] = turn.MultiplyVector(from.Normals[i]).normalized;
            }
            into.Append(from);
        }

        /// <summary>
        /// Brass on the hull (slot brass of the body mesh): the prow blade with its foot and knob, three ribs and two
        /// strakes under the hull, the shoes of the keel and a collar behind each front lamp. Sizes are the model's own
        /// (length, width, clearance, top of the fenders); fit carries them to the car. Call before the hull is added.
        /// </summary>
        public static void Brass(MeshBuilder hull, int brassSub, Matrix4x4 fit, float nose, float length, float width, float clearance, float top, Vector3[] lamps, float lampRadius)
        {
            if (!On || hull == null) return;
            MeshBuilder t = new MeshBuilder(hull.SubmeshCount);
            t.FixedUV = new Vector2(0.5f, 0.5f);
            float keel = LookCarPartsRules.KeelDepth(clearance), rise = top - clearance;
            // The prow: a brass cutwater that leaves the keel, swells ahead of the nose and comes back to the fender line.
            Vector3 p0 = new Vector3(0f, clearance - keel * 0.3f, nose - 0.60f), p1 = new Vector3(0f, clearance + 0.02f, nose - 0.10f);
            Vector3 p2 = new Vector3(0f, clearance + rise * 0.45f, nose + 0.05f), p3 = new Vector3(0f, top + 0.04f, nose - 0.02f);
            Limb(t, brassSub, p0, p1, 0.06f, 0.07f);
            Limb(t, brassSub, p1, p2, 0.05f, 0.10f);
            Limb(t, brassSub, p2, p3, 0.035f, 0.07f);
            t.Cylinder(brassSub, p3 - Vector3.up * 0.01f, 0.045f, 0.03f, 0.05f, 6, Quaternion.identity, true, UVMode.Fixed);
            for (int k = -1; k <= 1; k++)
                t.Box(brassSub, new Vector3(0f, clearance - 0.005f, k * 0.26f * length), new Vector3(width - 0.36f, 0.045f, 0.06f), Quaternion.identity, UVMode.Fixed);
            for (int s = -1; s <= 1; s += 2)
            {
                t.Box(brassSub, new Vector3(s * (width * 0.5f - 0.015f), clearance + 0.05f, 0f), new Vector3(0.03f, 0.045f, 0.46f * length), Quaternion.identity, UVMode.Fixed);
                t.Box(brassSub, new Vector3(0f, clearance - keel * 0.5f, s * 0.36f * length), new Vector3(0.10f, keel + 0.02f, 0.10f), Quaternion.identity, UVMode.Fixed);
            }
            Bake(t, hull, fit);
            // The collars sit where the lamps are (already in the car's own space).
            Quaternion ahead = Quaternion.Euler(90f, 0f, 0f);
            if (lamps != null)
                foreach (Vector3 at in lamps)
                    hull.Cylinder(brassSub, at - Vector3.forward * 0.05f, lampRadius * 1.32f, lampRadius * 1.32f, 0.05f, 8, ahead, true, UVMode.Fixed);
        }

        /// <summary>
        /// Crystal that lights in the family's colour (the car's own crystal mesh): the long keel under the hull, a small
        /// shard on the prow and a tall cut shard at each side of the stern, where the two red lamps were.
        /// </summary>
        public static void Keel(MeshBuilder crystal, Matrix4x4 fit, float nose, float length, float clearance, float top, Vector3[] stern)
        {
            if (!On || crystal == null) return;
            MeshBuilder t = new MeshBuilder(crystal.SubmeshCount);
            t.FixedUV = new Vector2(0.5f, 0.5f);
            float keel = LookCarPartsRules.KeelDepth(clearance), y = clearance - keel * 0.5f, r = keel * 0.5f;
            t.Cylinder(0, new Vector3(0f, y, 0f), r, r * 0.18f, 0.36f * length, 4, Quaternion.Euler(90f, 0f, 0f), false, UVMode.Fixed);
            t.Cylinder(0, new Vector3(0f, y, 0f), r, r * 0.18f, 0.36f * length, 4, Quaternion.Euler(-90f, 0f, 0f), false, UVMode.Fixed);
            LookWardens.Shard(t, 0, new Vector3(0f, top + 0.17f, nose + 0.005f), 0.036f, 0.24f, Quaternion.Euler(14f, 0f, 0f));
            Bake(t, crystal, fit);
            if (stern != null)
                foreach (Vector3 at in stern)
                    LookWardens.Shard(crystal, 0, at + new Vector3(0f, 0.03f, 0.0f), 0.05f, 0.26f, Quaternion.Euler(-24f, 0f, 0f));
        }

        /// <summary>The front lamps as cut crystal: a six sided gem in each collar (the lamp material and its switching stay).</summary>
        public static MeshRenderer FrontGems(Transform root, Vector3[] at, float radius, Material mat)
        {
            MeshBuilder b = new MeshBuilder(1);
            b.FixedUV = new Vector2(0.5f, 0.5f);
            Quaternion ahead = Quaternion.Euler(90f, 0f, 0f);
            foreach (Vector3 pos in at)
            {
                b.Cylinder(0, pos - Vector3.forward * 0.03f, radius * 0.9f, radius, 0.05f, 6, ahead, false, UVMode.Fixed);
                b.Cylinder(0, pos + Vector3.forward * 0.02f, radius, radius * 0.22f, 0.10f, 6, ahead, true, UVMode.Fixed);
            }
            return Gem(root, "Headlights", b, mat);
        }

        /// <summary>The brake light as one small ember gem low in the middle of the stern (it still brightens when the car brakes).</summary>
        public static MeshRenderer SternGem(Transform root, Vector3[] at, Material mat)
        {
            MeshBuilder b = new MeshBuilder(1);
            b.FixedUV = new Vector2(0.5f, 0.5f);
            Vector3 mid = (at[0] + at[at.Length - 1]) * 0.5f + new Vector3(0f, -0.09f, 0.0f);
            Quaternion back = Quaternion.Euler(-90f, 0f, 0f);
            b.Cylinder(0, mid + Vector3.forward * 0.03f, 0.075f, 0.075f, 0.03f, 4, back, false, UVMode.Fixed);
            b.Cylinder(0, mid, 0.075f, 0.02f, 0.04f, 4, back, true, UVMode.Fixed);
            return Gem(root, "Taillights", b, mat);
        }

        private static MeshRenderer Gem(Transform root, string name, MeshBuilder b, Material mat)
        {
            GameObject go = Shapes.MeshObject(name, OwnedMeshes.Track(root.gameObject, b.ToMesh(name)), new[] { mat }, root, false);
            go.layer = Layers.Vehicles;
            return go.GetComponent<MeshRenderer>();
        }

        /// <summary>
        /// Stands the four most common cars (and a warden's cruiser) in a row eight metres before the camera, noses to it.
        /// Calling it again takes the old row away first. Returns how many stand there.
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
            BodyStyle[] want = { BodyStyle.Sedan, BodyStyle.Hatch, BodyStyle.Coupe, BodyStyle.SUV };
            List<VehicleDef> pick = new List<VehicleDef>();
            foreach (BodyStyle style in want)
                foreach (VehicleDef d in VehicleDb.All)
                    if (!d.IsBike && d.Body == style && !LookCarPartsRules.KeepsLivery(d.Class) && !d.PoliceUnit) { pick.Add(d); break; }
            foreach (VehicleDef d in VehicleDb.All) if (!d.IsBike && d.Class == VehicleClass.Police) { pick.Add(d); break; }
            for (int i = 0; i < pick.Count; i++)
            {
                Vector3 at = mid + right * ((i - (pick.Count - 1) * 0.5f) * 3.4f);
                RaycastHit hit;
                at.y = Physics.Raycast(at + Vector3.up * 30f, Vector3.down, out hit, 80f, Layers.WorldMask, QueryTriggerInteraction.Ignore) ? hit.point.y : cam.transform.position.y - 1.7f;
                Row.Add(Vehicle.Spawn(pick[i], at, yaw, null, true));
            }
            return Row.Count;
        }
    }
}
