using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Look Revamp: the Blender bodies of the hover skiffs (tools/look/blender/kit_hulls.py) and bikes (kit_metal.py). The
    /// numbers of a car (size, seats, doors, pads, collision) still come from VehicleModels; only what is drawn changes.
    /// </summary>
    public static class LookVehicle
    {
        /// <summary>The sizes a model was made with, the same as in the Blender script.</summary>
        private sealed class Model
        {
            public string Part;
            public float L, W, H, C, R, D1, Rise = 0.17f;
        }

        private static readonly Dictionary<string, Mesh> Hulls = new Dictionary<string, Mesh>();
        private static readonly int[] CarSubs = { 0, 1, 2, 3, 4, 5, -1 };

        public static void ResetStatics()
        {
            Hulls.Clear();
            _gliderWarned = false;
            LookFleet.ResetStatics();
        }

        private static Model ModelOf(BodyStyle s)
        {
            switch (s)
            {
                case BodyStyle.Sedan: return new Model { Part = "car_sedan", L = 4.7f, W = 1.86f, H = 1.45f, C = 0.20f, R = 0.34f, D1 = 0.70f };
                case BodyStyle.Hatch: return new Model { Part = "car_hatch", L = 3.9f, W = 1.75f, H = 1.48f, C = 0.20f, R = 0.31f, D1 = 0.46f };
                case BodyStyle.Coupe: return new Model { Part = "car_coupe", L = 4.85f, W = 1.94f, H = 1.33f, C = 0.16f, R = 0.355f, D1 = 0.56f };
                case BodyStyle.Wedge: return new Model { Part = "car_wedge", L = 4.62f, W = 2.0f, H = 1.13f, C = 0.14f, R = 0.36f, D1 = 0.76f, Rise = 0.09f };
                case BodyStyle.SUV: return new Model { Part = "car_suv", L = 4.75f, W = 1.98f, H = 1.82f, C = 0.30f, R = 0.415f, D1 = 0.50f };
                case BodyStyle.Pickup: return new Model { Part = "car_pickup", L = 5.3f, W = 1.98f, H = 1.83f, C = 0.30f, R = 0.425f, D1 = 0.80f };
                case BodyStyle.Van: return new Model { Part = "car_van", L = 5.3f, W = 2.02f, H = 2.20f, C = 0.20f, R = 0.37f, D1 = 0.78f };
                default: return null;
            }
        }

        /// <summary>True when this vehicle has a Blender body.</summary>
        public static bool Has(VehicleDef d)
        {
            if (d.IsBike) return LookGear.Has(BikePart(d));
            Model m = ModelOf(d.Body);
            return m != null && LookGear.Has(m.Part);
        }

        private static int SlotOf(string slot)
        {
            switch (slot)
            {
                case "paint": return 0;
                case "glass": return 1;
                case "chrome": return 2;
                case "dark": return 3;
                case "leather": return 4;
                case "accent": return 5;
                default: return -1;
            }
        }

        private static int[] Subs(GearPart part, bool glow, int glowSub)
        {
            int[] subs = new int[part.Slots.Length];
            for (int i = 0; i < subs.Length; i++) subs[i] = part.Slots[i] == "glow" ? glowSub : glow ? -1 : SlotOf(part.Slots[i]);
            return subs;
        }

        private static Matrix4x4 Fit(VehicleDef d, Model m)
        {
            float ky = (d.Height - d.Clearance) / (m.H - m.C);
            return Matrix4x4.TRS(new Vector3(0f, d.Clearance - m.C * ky, 0f), Quaternion.identity, new Vector3(d.Width / m.W, ky, d.Length / m.L));
        }

        /// <summary>
        /// Puts the hull into the body mesh, moves the lamps into the claws at the stem and the cradle at the stern and
        /// hangs the doors. Brass, keel shoes, ribs and fins are part of the hull itself (slot chrome is the brass).
        /// </summary>
        public static void Car(VehicleDef d, MeshBuilder b, VehicleParts p, Transform root, Color neon)
        {
            Model m = ModelOf(d.Body);
            Matrix4x4 fit = Fit(d, m);
            GearPart hull = LookGear.Get(m.Part, 0);
            p.LookBody = true;
            p.BodyMaterials = new[] { p.Paint, p.BodyMaterials[1], Mats.Chrome, LookGear.Worn("dark", LookGear.Usual("dark")), Mats.CarInterior, Accent(d, p) };
            Vector3 lantern = LookHullRules.Lantern(d.Body), ember = LookHullRules.Ember(d.Body);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                p.HeadlightLocal[i] = fit.MultiplyPoint3x4(new Vector3(side * lantern.x, lantern.y, lantern.z));
                p.TaillightLocal[i] = fit.MultiplyPoint3x4(new Vector3(side * ember.x, ember.y, ember.z));
            }
            if (!Hulls.ContainsKey(d.Name)) b.AddPart(hull.Points, hull.Normals, hull.Uv, hull.Shade, hull.Faces, Subs(hull, false, -1), fit);
            p.DoorL = Door(d, m, p, root, fit, -1f);
            p.DoorR = Door(d, m, p, root, fit, 1f);

            // The crystals light in the colour of the pads.
            MeshBuilder c = new MeshBuilder(1);
            c.AddPart(hull.Points, hull.Normals, hull.Uv, hull.Shade, hull.Faces, Subs(hull, true, 0), fit);
            if (c.VertexCount > 0) Crystal(root, OwnedMeshes.Track(root.gameObject, c.ToMesh("Crystal")), neon);
        }

        private static void Crystal(Transform root, Mesh mesh, Color neon)
        {
            GameObject go = Shapes.MeshObject("Crystal", mesh, new[] { Mats.Emissive(neon, 1.4f) }, root, false);
            go.layer = Layers.Vehicles;
        }

        /// <summary>Two-tone doors carry the livery of the police, the ambulances and the cabs.</summary>
        private static Material Accent(VehicleDef d, VehicleParts p)
        {
            switch (d.Class)
            {
                case VehicleClass.Police:
                case VehicleClass.PoliceSUV: return LookGear.Worn("paint", new Color(0.80f, 0.79f, 0.75f));
                case VehicleClass.Ambulance: return LookGear.Worn("paint", new Color(0.56f, 0.13f, 0.11f));
                case VehicleClass.Taxi: return LookGear.Worn("paint", new Color(0.13f, 0.13f, 0.14f));
                default: return p.Paint;
            }
        }

        private static Transform Door(VehicleDef d, Model m, VehicleParts p, Transform root, Matrix4x4 fit, float side)
        {
            GameObject hinge = new GameObject(side < 0f ? "Door L" : "Door R");
            hinge.layer = Layers.Vehicles;
            hinge.transform.SetParent(root, false);
            Vector3 at = fit.MultiplyPoint3x4(new Vector3(side * (m.W * 0.5f - 0.085f), 0f, m.D1));
            at.y = 0f;
            hinge.transform.localPosition = at;
            string key = d.Name + (side < 0f ? "/L" : "/R");
            Mesh mesh;
            if (!Hulls.TryGetValue(key, out mesh) || mesh == null)
            {
                GearPart part = LookGear.Get(m.Part + "_door", 0);
                MeshBuilder b = new MeshBuilder(5);
                if (part != null)
                    b.AddPart(part.Points, part.Normals, part.Uv, part.Shade, part.Faces, Subs(part, false, -1), Matrix4x4.Translate(-at) * fit * Matrix4x4.Scale(new Vector3(side, 1f, 1f)));
                mesh = b.ToMesh("Door");
                Hulls[key] = mesh;
            }
            Material[] mats = { p.BodyMaterials[5], p.BodyMaterials[1], p.BodyMaterials[2], p.BodyMaterials[3], p.BodyMaterials[4] };
            GameObject go = Shapes.MeshObject("Panel", mesh, mats, hinge.transform, true);
            go.layer = Layers.Vehicles;
            // The same door with a tenth of the triangles for the middle distance (the body's LODGroup picks one of the two).
            Mesh thin;
            if (!Hulls.TryGetValue(key + "/far", out thin) || thin == null)
            {
                GearPart part = LookGear.Get(m.Part + "_door", 1);
                MeshBuilder b = new MeshBuilder(5);
                if (part != null)
                    b.AddPart(part.Points, part.Normals, part.Uv, part.Shade, part.Faces, Subs(part, false, -1), Matrix4x4.Translate(-at) * fit * Matrix4x4.Scale(new Vector3(side, 1f, 1f)));
                thin = b.ToMesh("Door Far");
                Hulls[key + "/far"] = thin;
            }
            Shapes.MeshObject("Panel Far", thin, mats, hinge.transform, true).layer = Layers.Vehicles;
            return hinge.transform;
        }

        /// <summary>The body mesh of this vehicle: built once per model, then copied, since every car dents on its own.</summary>
        public static Mesh Hull(VehicleDef d, MeshBuilder b)
        {
            Mesh mesh;
            if (!Hulls.TryGetValue(d.Name, out mesh) || mesh == null)
            {
                mesh = b.ToMesh(d.Name);
                Hulls[d.Name] = mesh;
            }
            Mesh copy = Object.Instantiate(mesh);
            copy.name = d.Name;
            return copy;
        }

        private static Mesh Level(VehicleDef d, int level)
        {
            Mesh mesh;
            string key = d.Name + (level == 1 ? "/far" : "/thin");
            if (Hulls.TryGetValue(key, out mesh) && mesh != null) return mesh;
            Model m = ModelOf(d.Body);
            GearPart part = LookGear.Get(m.Part, level);
            MeshBuilder b = new MeshBuilder(6);
            b.AddPart(part.Points, part.Normals, part.Uv, part.Shade, part.Faces, Subs(part, false, -1), Fit(d, m));
            mesh = b.ToMesh(d.Name + (level == 1 ? " far" : " thin"));
            Hulls[key] = mesh;
            return mesh;
        }

        /// <summary>
        /// The two thinner bodies: one beyond about twenty metres (with thin doors that still swing), one far away with the
        /// doors drawn into the hull. Neither is dented; both follow paint and fire through FarRenderer and ThinRenderer.
        /// </summary>
        public static void Far(VehicleDef d, VehicleParts p)
        {
            GameObject far = Shapes.MeshObject("Body Far", Level(d, 1), p.BodyMaterials, p.Body.transform, true);
            far.layer = Layers.Vehicles;
            p.FarRenderer = far.GetComponent<MeshRenderer>();
            GameObject thin = Shapes.MeshObject("Body Thin", Level(d, 2), p.BodyMaterials, p.Body.transform, true);
            thin.layer = Layers.Vehicles;
            p.ThinRenderer = thin.GetComponent<MeshRenderer>();
            List<Renderer> near = new List<Renderer> { p.BodyRenderer }, middle = new List<Renderer> { p.FarRenderer };
            foreach (Transform door in new[] { p.DoorL, p.DoorR })
            {
                if (door == null) continue;
                foreach (MeshRenderer panel in door.GetComponentsInChildren<MeshRenderer>())
                    (panel.name == "Panel Far" ? middle : near).Add(panel);
            }
            LODGroup group = p.Body.AddComponent<LODGroup>();
            group.SetLODs(new[]
            {
                new LOD(LookHullRules.MiddleBelow, near.ToArray()), new LOD(LookHullRules.FarBelow, middle.ToArray()),
                new LOD(LookHullRules.GoneBelow, new Renderer[] { p.ThinRenderer })
            });
            group.RecalculateBounds();
        }

        /// <summary>Round lamp glasses.</summary>
        public static MeshRenderer Lamps(Transform root, string name, Vector3[] at, float radius, Material mat)
        {
            MeshBuilder b = new MeshBuilder(1);
            foreach (Vector3 pos in at) b.Sphere(0, pos, new Vector3(radius, radius, radius * 0.28f), 6, 18, Quaternion.identity);
            GameObject go = Shapes.MeshObject(name, OwnedMeshes.Track(root.gameObject, b.ToMesh(name)), new[] { mat }, root, false);
            go.layer = Layers.Vehicles;
            return go.GetComponent<MeshRenderer>();
        }

        // ------------------------------------------------------------------ bikes

        private static bool _gliderWarned;

        /// <summary>The crystal glider of this bike, or the old hover bike body when its file is missing (said once).</summary>
        private static string BikePart(VehicleDef d)
        {
            bool hauler = d.Name == VehicleDb.CruiserBikeName, courier = d.Name == VehicleDb.CourierBikeName;
            string glider = LookGliderRules.Part(hauler, courier, d.PoliceUnit);
            if (LookGear.Has(glider)) return glider;
            if (!_gliderWarned)
            {
                _gliderWarned = true;
                Log.Warn("LookVehicle: the glider part " + glider + " is missing, the old hover bike body is drawn instead");
            }
            return LookGliderRules.Old(hauler, courier);
        }

        /// <summary>True when this bike is drawn as a crystal glider (horn grips, skate crystals, prow and tail crystals).</summary>
        public static bool Glider(VehicleDef d)
        {
            return d != null && d.IsBike && LookGliderRules.IsGlider(BikePart(d));
        }

        /// <summary>A skate crystal in a dark collar: it hovers where a thruster pod was and bobs the same way.</summary>
        public static Mesh Skate(float radius, float length)
        {
            string key = "skate/" + Mathf.RoundToInt(radius * 1000f) + "/" + Mathf.RoundToInt(length * 1000f);
            Mesh mesh;
            if (Hulls.TryGetValue(key, out mesh) && mesh != null) return mesh;
            MeshBuilder b = new MeshBuilder(2);
            b.FixedUV = new Vector2(0.5f, 0.5f);
            float r = radius * LookGliderRules.SkateRadius, half = length * LookGliderRules.SkateHalf;
            for (int way = -1; way <= 1; way += 2)
            {
                Quaternion turn = Quaternion.Euler(90f * way, 0f, 0f);
                b.Cylinder(1, Vector3.zero, r, r * 0.08f, half, 6, turn, false, UVMode.Fixed);
                b.Cylinder(0, Vector3.zero, r * 1.14f, r * 1.14f, 0.03f, 6, turn, true, UVMode.Fixed);
            }
            mesh = b.ToMesh("Skate Crystal");
            Hulls[key] = mesh;
            return mesh;
        }

        /// <summary>
        /// The two thinner bodies of a glider, one for the middle distance and one far away; the horn grips go with the
        /// near and the middle body. Both follow paint and fire through FarRenderer and ThinRenderer, like the skiffs.
        /// </summary>
        public static void BikeFar(VehicleDef d, VehicleParts p, Renderer bars)
        {
            string name = BikePart(d);
            Mesh[] level = new Mesh[2];
            for (int i = 0; i < 2; i++)
            {
                string key = name + (i == 0 ? "/far" : "/thin");
                Mesh mesh;
                if (!Hulls.TryGetValue(key, out mesh) || mesh == null)
                {
                    GearPart part = LookGear.Get(name, i + 1);
                    if (part == null) return;
                    MeshBuilder b = new MeshBuilder(7);
                    b.FixedUV = new Vector2(0.5f, 0.5f);
                    b.AddPart(part.Points, part.Normals, part.Uv, part.Shade, part.Faces, Subs(part, false, 5), Matrix4x4.identity);
                    mesh = b.ToMesh(name + (i == 0 ? " far" : " thin"));
                    Hulls[key] = mesh;
                }
                level[i] = mesh;
            }
            GameObject far = Shapes.MeshObject("Body Far", level[0], p.BodyMaterials, p.Body.transform, true);
            far.layer = Layers.Vehicles;
            p.FarRenderer = far.GetComponent<MeshRenderer>();
            GameObject thin = Shapes.MeshObject("Body Thin", level[1], p.BodyMaterials, p.Body.transform, true);
            thin.layer = Layers.Vehicles;
            p.ThinRenderer = thin.GetComponent<MeshRenderer>();
            LODGroup group = p.Body.AddComponent<LODGroup>();
            group.SetLODs(new[]
            {
                new LOD(LookGliderRules.MiddleBelow, bars != null ? new Renderer[] { p.BodyRenderer, bars } : new Renderer[] { p.BodyRenderer }),
                new LOD(LookGliderRules.FarBelow, bars != null ? new Renderer[] { p.FarRenderer, bars } : new Renderer[] { p.FarRenderer }),
                new LOD(LookGliderRules.GoneBelow, new Renderer[] { p.ThinRenderer })
            });
            group.RecalculateBounds();
        }

        /// <summary>The whole bike without bars and pods; noseZ is where the game's own numbers put the tip of the nose.</summary>
        public static void Bike(VehicleDef d, MeshBuilder b, float noseZ)
        {
            string name = BikePart(d);
            GearPart part = LookGear.Get(name, 0);
            float nose = name == "bike_cruiser" ? 1.20f : name == "bike_courier" ? 0.97f : 1.05f;
            Matrix4x4 fit = LookGliderRules.IsGlider(name) ? Matrix4x4.identity : Matrix4x4.Scale(new Vector3(1f, 1f, noseZ / nose));
            b.AddPart(part.Points, part.Normals, part.Uv, part.Shade, part.Faces, Subs(part, false, 5), fit);
        }
    }
}
