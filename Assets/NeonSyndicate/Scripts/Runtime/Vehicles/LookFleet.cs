using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// Look Revamp: draws the freight trucks, the armoured truck and the coach from Blender parts (kit_fleet.py), hangs small
    /// parts on vans and gives every hover car the oval pods. Size, seats, pads and collision still come from VehicleModels.
    /// When a part is missing or the look is off, everything falls back to the old shapes.
    /// </summary>
    public static class LookFleet
    {
        private static readonly Dictionary<string, Mesh> Shared = new Dictionary<string, Mesh>();
        private static readonly List<Vehicle> Shown = new List<Vehicle>();
        private static int _route;

        /// <summary>Forgets the shared meshes and the vehicles of the picture row.</summary>
        public static void ResetStatics()
        {
            Shared.Clear();
            Shown.Clear();
            _route = 0;
        }

        /// <summary>True when this large vehicle is drawn from Blender parts.</summary>
        public static bool Has(VehicleDef d)
        {
            if (d == null || !LookFleetRules.Covers(d.Body)) return false;
            if (d.Body == BodyStyle.Bus) return LookGear.Has(LookFleetRules.PartOf(FleetLoad.Coach));
            if (!LookGear.Has(LookFleetRules.Cab) || !LookGear.Has(LookFleetRules.Door)) return false;
            if (d.Class == VehicleClass.Armored) return LookGear.Has(LookFleetRules.PartOf(FleetLoad.Vault));
            return LookGear.Has(LookFleetRules.PartOf(FleetLoad.Box)) && LookGear.Has(LookFleetRules.PartOf(FleetLoad.Tarp));
        }

        /// <summary>The headlight glass of a large vehicle is bigger than that of a car.</summary>
        public static float LampSize(VehicleDef d, float car) { return LookFleetRules.Covers(d.Body) ? car * 1.4f : car; }

        // ------------------------------------------------------------------ building one vehicle

        /// <summary>Chooses the load and the materials, moves the lamps into their houses and hangs the cab doors.</summary>
        public static void Dress(VehicleDef d, VehicleParts p, Transform root, Color paint)
        {
            FleetLoad load = LookFleetRules.LoadOf(d.Body, d.Class, paint);
            p.Load = load;
            p.BodyMaterials = Materials(p, LookGear.Worn("paint", LookFleetRules.Second(load, paint)));
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                p.HeadlightLocal[i] = LookFleetRules.Headlight(load, side, d.Length, d.Width);
                p.TaillightLocal[i] = LookFleetRules.Taillight(load, side, d.Length, d.Width, d.Height, d.Clearance);
            }
            if (load == FleetLoad.Coach) return;
            p.ExhaustLocal = LookFleetRules.Exhaust(d.Length, d.Width, d.Height, d.Clearance);
            p.DoorL = Door(d, p, root, -1f);
            p.DoorR = Door(d, p, root, 1f);
        }

        private static Material[] Materials(VehicleParts p, Material second)
        {
            Material[] m = new Material[LookFleetRules.Places];
            m[LookFleetRules.Paint] = p.Paint;
            m[LookFleetRules.Glass] = VehicleModels.GlassMaterial;
            m[LookFleetRules.Chrome] = Mats.Chrome;
            m[LookFleetRules.Dark] = Worn("dark");
            m[LookFleetRules.Leather] = Worn("leather");
            m[LookFleetRules.Accent] = second;
            m[LookFleetRules.Steel] = Worn("steel");
            m[LookFleetRules.Brass] = Worn("brass");
            m[LookFleetRules.Canvas] = LookGear.Worn("canvas", new Color(0.46f, 0.41f, 0.31f));
            return m;
        }

        private static Material Worn(string slot) { return LookGear.Worn(slot, LookGear.Usual(slot)); }

        private static Transform Door(VehicleDef d, VehicleParts p, Transform root, float side)
        {
            GameObject hinge = new GameObject(side < 0f ? "Door L" : "Door R");
            hinge.layer = Layers.Vehicles;
            hinge.transform.SetParent(root, false);
            Vector3 at = LookFleetRules.Hinge(side, d.Length, d.Width);
            hinge.transform.localPosition = at;
            string key = "door/" + d.Name + side;
            Mesh mesh;
            if (!Shared.TryGetValue(key, out mesh) || mesh == null)
            {
                MeshBuilder b = new MeshBuilder(LookFleetRules.Places);
                Add(b, new FleetPiece(LookFleetRules.Door, new Vector3(0f, 0f, d.Length * 0.5f) - at, new Vector3(side * d.Width / 2.4f, 1f, 1f)), 0, false);
                mesh = b.ToMesh("Door");
                Shared[key] = mesh;
            }
            GameObject go = Shapes.MeshObject("Panel", mesh, p.BodyMaterials, hinge.transform, true);
            go.layer = Layers.Vehicles;
            return hinge.transform;
        }

        /// <summary>Puts one part into a mesh: the solid slots, or only the two that shine (0 engine crystal, 1 warm lamps).</summary>
        private static void Add(MeshBuilder b, FleetPiece piece, int level, bool shine)
        {
            GearPart part = LookGear.Get(piece.Part, level);
            if (part == null) return;
            int[] subs = new int[part.Slots.Length];
            for (int i = 0; i < subs.Length; i++)
                subs[i] = !shine ? LookFleetRules.PlaceOf(part.Slots[i], level) : part.Slots[i] == "glow" ? 0 : part.Slots[i] == "lamp" ? 1 : -1;
            b.AddPart(part.Points, part.Normals, part.Uv, part.Shade, part.Faces, subs, Matrix4x4.TRS(piece.At, Quaternion.Euler(0f, piece.Yaw, 0f), piece.Scale));
        }

        private static Mesh Joined(string key, List<FleetPiece> pieces, int level, bool shine)
        {
            key += "/" + level + (shine ? "/shine" : "");
            Mesh mesh;
            if (Shared.TryGetValue(key, out mesh) && mesh != null) return mesh;
            MeshBuilder b = new MeshBuilder(shine ? 2 : LookFleetRules.Places);
            foreach (FleetPiece piece in pieces) Add(b, piece, level, shine);
            mesh = b.ToMesh(key);
            Shared[key] = mesh;
            return mesh;
        }

        /// <summary>The body mesh of a vehicle with a Blender body. Every vehicle gets its own copy, since each one dents on its own.</summary>
        public static Mesh Hull(VehicleDef d, VehicleParts p, MeshBuilder car)
        {
            if (!LookFleetRules.Covers(d.Body)) return LookVehicle.Hull(d, car);
            Mesh copy = Object.Instantiate(Joined(d.Name + "/" + p.Load, Pieces(d, p), 0, false));
            copy.name = d.Name;
            return copy;
        }

        private static List<FleetPiece> Pieces(VehicleDef d, VehicleParts p) { return LookFleetRules.Pieces(p.Load, d.Length, d.Width, d.Height, d.Clearance); }

        /// <summary>The thinner bodies for the distance, the lights that belong to the body, and the painted words.</summary>
        public static void Far(VehicleDef d, VehicleParts p, Transform root, Color paint, Color neon)
        {
            if (!LookFleetRules.Covers(d.Body))
            {
                LookVehicle.Far(d, p);
                Bolted(d, p, root, neon);
                return;
            }
            string key = d.Name + "/" + p.Load;
            List<FleetPiece> pieces = Pieces(d, p);
            p.FarRenderer = Draw("Body Far", Joined(key, pieces, 1, false), p.BodyMaterials, p.Body.transform, true);
            p.ThinRenderer = Draw("Body Thin", Joined(key, pieces, 2, false), p.BodyMaterials, p.Body.transform, true);

            // A wreck switches the child named Crystal off: engine, small lamps and lit words go dark together.
            GameObject crystal = new GameObject("Crystal");
            crystal.layer = Layers.Vehicles;
            crystal.transform.SetParent(root, false);
            Material[] shine = { Mats.Emissive(neon, 1.4f), Mats.Emissive(new Color(1f, 0.74f, 0.42f), 1.3f) };
            List<Renderer> near = new List<Renderer> { p.BodyRenderer, Draw("Near", Joined(key, pieces, 0, true), shine, crystal.transform, false) };
            List<Renderer> middle = new List<Renderer> { p.FarRenderer, Draw("Middle", Joined(key, pieces, 1, true), shine, crystal.transform, false) };
            foreach (Transform door in new[] { p.DoorL, p.DoorR })
            {
                if (door == null) continue;
                MeshRenderer panel = door.GetComponentInChildren<MeshRenderer>();
                near.Add(panel);
                middle.Add(panel);
            }
            foreach (MeshRenderer words in Words(d, p, crystal.transform, paint))
            {
                near.Add(words);
                middle.Add(words);
            }
            LODGroup group = p.Body.AddComponent<LODGroup>();
            group.SetLODs(new[]
            {
                new LOD(0.24f, near.ToArray()), new LOD(0.075f, middle.ToArray()),
                new LOD(0.006f, new Renderer[] { p.ThinRenderer, Draw("Thin", Joined(key, pieces, 2, true), shine, crystal.transform, false) })
            });
            group.RecalculateBounds();
        }

        private static MeshRenderer Draw(string name, Mesh mesh, Material[] mats, Transform parent, bool shadows)
        {
            GameObject go = Shapes.MeshObject(name, mesh, mats, parent, shadows);
            go.layer = Layers.Vehicles;
            return go.GetComponent<MeshRenderer>();
        }

        // ------------------------------------------------------------------ words

        private static List<MeshRenderer> Words(VehicleDef d, VehicleParts p, Transform parent, Color paint)
        {
            List<MeshRenderer> made = new List<MeshRenderer>(2);
            if (p.Load == FleetLoad.Coach) made.Add(Line(parent, LookFleetRules.Route(_route++), LookFleetRules.RouteBoard(d.Length), 180f, 0.034f, 1.36f, new Color(1f, 0.74f, 0.38f)));
            if (p.Load == FleetLoad.Box)
                for (int s = -1; s <= 1; s += 2)
                    made.Add(Line(parent, LookFleetRules.Company(LookFleetRules.KeyOf(paint)), LookFleetRules.NameBoard(s, d.Length, d.Width, d.Height, d.Clearance), -90f * s, 0.052f, 2.05f, new Color(0.80f, 0.63f, 0.34f)));
            made.RemoveAll(r => r == null);
            return made;
        }

        private static MeshRenderer Line(Transform parent, string words, Vector3 at, float yaw, float size, float width, Color color)
        {
            Font font = Mats.UIFont;
            if (font == null) return null;
            GameObject go = new GameObject("Words");
            go.layer = Layers.Vehicles;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            TextMesh text = go.AddComponent<TextMesh>();
            text.font = font;
            text.fontSize = 64;
            text.fontStyle = FontStyle.Bold;
            text.characterSize = size;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = color;
            // Hard spaces keep the sign fitter from breaking the words into two lines: a board has room for one.
            text.text = words.Replace(' ', (char)160);
            LookMats.Fit(text, width);
            MeshRenderer r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = LookMats.Text(font);
            r.shadowCastingMode = ShadowCastingMode.Off;
            return r;
        }

        // ------------------------------------------------------------------ small parts and pods

        /// <summary>Back doors, lanterns, spare crystal and roof rack on vans, as one extra mesh that is left out far away.</summary>
        private static void Bolted(VehicleDef d, VehicleParts p, Transform root, Color neon)
        {
            List<FleetPiece> pieces = LookFleetRules.AddOns(d.Body, d.Class, d.Length, d.Width, d.Height, d.Clearance);
            if (pieces.Count == 0 || !LookGear.Has(LookFleetRules.BackDoors)) return;
            string key = d.Name + "/bolted";
            Material[] mats = Materials(p, p.Paint);
            MeshRenderer near = Draw("Add-ons", Joined(key, pieces, 0, false), mats, root, true);
            MeshRenderer far = Draw("Far", Joined(key, pieces, 1, false), mats, near.transform, true);
            Transform crystal = root.Find("Crystal");
            Mesh lamps = Joined(key, pieces, 1, true);
            if (crystal != null && lamps.vertexCount > 0) Draw("Lamps", lamps, new[] { Mats.Emissive(neon, 1.4f), Mats.Emissive(new Color(1f, 0.74f, 0.42f), 1.3f) }, crystal, false);
            LODGroup group = near.gameObject.AddComponent<LODGroup>();
            group.SetLODs(new[] { new LOD(0.12f, new Renderer[] { near }), new LOD(0.025f, new Renderer[] { far }) });
            group.RecalculateBounds();
        }

        /// <summary>Takes the bolted parts and their lamps off again, for an old wreck that was robbed long ago.</summary>
        public static void Strip(Transform root)
        {
            Transform extras = root.Find("Add-ons"), lamps = root.Find("Crystal/Lamps");
            if (extras != null) extras.gameObject.SetActive(false);
            if (lamps != null) lamps.gameObject.SetActive(false);
        }

        /// <summary>The oval hover pod for a pad of this size, or the old round pad when the part is missing.</summary>
        public static Mesh PodMesh(float radius, float width, Mesh old)
        {
            if (!LookGear.Has(LookFleetRules.Pod)) return old;
            string key = "pod/" + Mathf.RoundToInt(radius * 1000f) + "/" + Mathf.RoundToInt(width * 1000f);
            Mesh mesh;
            if (Shared.TryGetValue(key, out mesh) && mesh != null) return mesh;
            GearPart part = LookGear.Get(LookFleetRules.Pod, 0);
            MeshBuilder b = new MeshBuilder(2);
            int[] subs = new int[part.Slots.Length];
            for (int i = 0; i < subs.Length; i++) subs[i] = part.Slots[i] == "glow" ? 1 : 0;
            b.AddPart(part.Points, part.Normals, part.Uv, part.Shade, part.Faces, subs, Matrix4x4.Scale(LookFleetRules.PodScale(radius, width)));
            mesh = b.ToMesh("Pod");
            Shared[key] = mesh;
            return mesh;
        }

        // ------------------------------------------------------------------ paint and fire

        /// <summary>A respray also reaches the farthest body and the back doors of a van.</summary>
        public static void Repaint(Transform root, VehicleParts p, Material[] body)
        {
            if (p.ThinRenderer != null) p.ThinRenderer.sharedMaterials = body;
            Transform extras = root.Find("Add-ons");
            if (extras == null) return;
            foreach (MeshRenderer r in extras.GetComponentsInChildren<MeshRenderer>())
            {
                Material[] all = r.sharedMaterials;
                all[LookFleetRules.Paint] = p.Paint;
                r.sharedMaterials = all;
            }
        }

        /// <summary>Burns what Vehicle.Explode does not know about: the farthest body, every part of the doors, and the add-ons.</summary>
        public static void Burn(Transform root, VehicleParts p, Material[] body)
        {
            if (p.ThinRenderer != null) p.ThinRenderer.sharedMaterials = body;
            foreach (Transform part in new[] { p.DoorL, p.DoorR, root.Find("Add-ons") })
            {
                if (part == null) continue;
                foreach (MeshRenderer r in part.GetComponentsInChildren<MeshRenderer>())
                {
                    Material[] all = r.sharedMaterials;
                    for (int i = 0; i < all.Length; i++) all[i] = i == LookFleetRules.Glass && body.Length > 1 ? body[LookFleetRules.Glass] : body[0];
                    r.sharedMaterials = all;
                }
            }
        }

        // ------------------------------------------------------------------ pictures

        /// <summary>
        /// Debug: stands one of each large vehicle in a row eight metres in front of the player, noses turned a little so front
        /// and side both show. A second call takes them away again.
        /// </summary>
        public static string Row()
        {
            if (Shown.Count > 0)
            {
                foreach (Vehicle v in Shown) if (v != null) Object.Destroy(v.gameObject);
                Shown.Clear();
                return "The row is gone again.";
            }
            if (Game.Player == null) return "No player yet.";
            Vector3 ahead = Game.Cam != null ? Game.Cam.FlatForward : Game.Player.transform.forward;
            Vector3 right = new Vector3(ahead.z, 0f, -ahead.x);
            List<VehicleDef> defs = new List<VehicleDef>();
            List<Color> paints = new List<Color>();
            foreach (VehicleDef d in VehicleDb.All)
            {
                if (d.Class == VehicleClass.Police || d.Class == VehicleClass.PoliceSUV || d.Class == VehicleClass.Taxi || d.Body == BodyStyle.Van && (d.Class == VehicleClass.Van || d.Class == VehicleClass.Ambulance)) { defs.Add(d); paints.Add(d.Paints[0]); }
                if (!LookFleetRules.Covers(d.Body)) continue;
                List<FleetLoad> seen = new List<FleetLoad>();
                foreach (Color c in d.Paints)
                {
                    FleetLoad load = LookFleetRules.LoadOf(d.Body, d.Class, c);
                    if (seen.Contains(load)) continue;
                    seen.Add(load);
                    defs.Add(d);
                    paints.Add(c);
                }
            }
            const float turn = 28f;
            float total = 0f, sin = Mathf.Sin(turn * Mathf.Deg2Rad), cos = Mathf.Cos(turn * Mathf.Deg2Rad);
            foreach (VehicleDef d in defs) total += d.Length * sin + d.Width * cos + 0.8f;
            float x = -total * 0.5f, yaw = MathUtil.YawOf(-ahead) + turn;
            for (int i = 0; i < defs.Count; i++)
            {
                float room = defs[i].Length * sin + defs[i].Width * cos + 0.8f;
                Vector3 at = Game.Player.transform.position + ahead * (8f + defs[i].Length * 0.5f * cos) + right * (x + room * 0.5f);
                Shown.Add(Vehicle.Spawn(defs[i], TrafficManager.GroundAt(at), yaw, paints[i], true));
                x += room;
            }
            return Shown.Count + " vehicles stand in front of you. Call it again to remove them.";
        }
    }
}
