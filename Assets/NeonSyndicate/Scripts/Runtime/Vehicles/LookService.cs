using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Look Revamp: carved service parts for the cars: the light bar of police cars and ambulances with two ribbed lenses, the
    /// push bar of the police, the lit roof sign of the cabs, and the police helicopter. The two lights that blink are still
    /// the same two renderers; they only get the shape of a lens. Every call says whether it did its part, so the old boxes
    /// stay when it did not.
    /// </summary>
    public static class LookService
    {
        /// <summary>The light bar without its lenses. False when the part is missing or the look is off.</summary>
        public static bool Bar(Transform root, float roofY, float z)
        {
            if (!LookGear.Has("serv_bar") || !LookGear.Has("serv_lens")) return false;
            Hang(root, "Light Bar", "serv_bar", new Vector3(0f, roofY + 0.012f, z), Vector3.one, new Color(0.56f, 0.40f, 1f));
            return true;
        }

        /// <summary>Gives the red and the blue light the shape of a ribbed lens; the blinking keeps setting their material.</summary>
        public static void Lenses(VehicleParts p, float roofY, float z)
        {
            Lens(p.LightbarRed, new Vector3(-0.3f, roofY + 0.12f, z));
            Lens(p.LightbarBlue, new Vector3(0.3f, roofY + 0.12f, z));
        }

        /// <summary>The push bar in front of the bumper of a police car.</summary>
        public static bool Push(Transform root, VehicleDef d)
        {
            if (!LookGear.Has("serv_push")) return false;
            Hang(root, "Push Bar", "serv_push", new Vector3(0f, d.Clearance + 0.4f, d.Length * 0.5f + 0.17f), new Vector3(d.Width * 0.6f / 1.1f, 1f, 1f), new Color(0.56f, 0.40f, 1f));
            return true;
        }

        /// <summary>The lit sign on the roof of a cab.</summary>
        public static bool Sign(Transform root, float roofY, float z)
        {
            if (!LookGear.Has("serv_taxi")) return false;
            Hang(root, "Taxi Sign", "serv_taxi", new Vector3(0f, roofY + 0.02f, z), Vector3.one, new Color(1f, 0.72f, 0.30f));
            return true;
        }

        /// <summary>
        /// The police helicopter: a carved body in place of the plain one, and carved blades on the same two turning rotors.
        /// The box that catches bullets, the searchlight and the sound are not touched.
        /// </summary>
        public static bool Air(GameObject body, GameObject rotor, GameObject tail)
        {
            if (!LookGear.Has("air_body") || !LookGear.Has("air_rotor") || !LookGear.Has("air_tail")) return false;
            Color crystal = new Color(0.56f, 0.40f, 1f);
            foreach (GameObject go in new[] { body, rotor, tail }) go.GetComponent<MeshRenderer>().enabled = false;
            rotor.transform.localScale = tail.transform.localScale = Vector3.one;
            Hang(body.transform, "Air Body", "air_body", Vector3.zero, Vector3.one, crystal);
            Hang(rotor.transform, "Air Rotor", "air_rotor", Vector3.zero, Vector3.one, crystal);
            Hang(tail.transform, "Air Tail Rotor", "air_tail", Vector3.zero, Vector3.one, crystal);
            return true;
        }

        /// <summary>A wreck keeps its bar, push bar and sign, but black and dark.</summary>
        public static void Burn(Transform root, Material burnt)
        {
            foreach (string name in new[] { "Light Bar", "Push Bar", "Taxi Sign" })
            {
                Transform t = root.Find(name);
                if (t == null) continue;
                foreach (MeshRenderer r in t.GetComponentsInChildren<MeshRenderer>(true))
                {
                    Material[] m = r.sharedMaterials;
                    for (int i = 0; i < m.Length; i++) m[i] = burnt;
                    r.sharedMaterials = m;
                }
            }
        }

        private static Material Surface(string slot, Color glow)
        {
            switch (slot)
            {
                case "glow": return LookMats.GearGlow(glow, 1.8f);
                case "lamp": return Mats.Emissive(new Color(1f, 0.80f, 0.34f), 1.3f);
                // The cabin is hollow, so its panes are black and shiny rather than clear.
                case "glass": return LookGear.Worn("paint", new Color(0.020f, 0.026f, 0.034f));
                case "steel": return LookGear.Worn("steel", new Color(0.24f, 0.245f, 0.26f));
                case "paint": return LookGear.Worn("paint", new Color(0.050f, 0.052f, 0.065f));
                case "cream": return LookGear.Worn("paint", new Color(0.78f, 0.77f, 0.73f));
                default: return LookGear.Worn(slot, LookGear.Usual(slot));
            }
        }

        private static void Lens(MeshRenderer light, Vector3 at)
        {
            MeshFilter shape = light != null ? light.GetComponent<MeshFilter>() : null;
            if (shape == null) return;
            shape.sharedMesh = LookGear.Solid("serv_lens", 0);
            light.transform.localPosition = at;
        }

        private static void Hang(Transform root, string name, string part, Vector3 at, Vector3 scale, Color glow)
        {
            GameObject holder = new GameObject(name);
            holder.layer = Layers.Vehicles;
            holder.transform.SetParent(root, false);
            holder.transform.localPosition = at;
            holder.transform.localScale = scale;
            LOD[] lods = new LOD[2];
            for (int l = 0; l < 2; l++)
            {
                GearPart p = LookGear.Get(part, l);
                Material[] mats = new Material[p.Slots.Length];
                for (int s = 0; s < mats.Length; s++)
                {
                    string slot = p.Slots[s];
                    mats[s] = Surface(slot, glow);
                }
                GameObject go = Shapes.MeshObject(name + " " + l, LookGear.Solid(part, l), mats, holder.transform, l == 0);
                go.layer = Layers.Vehicles;
                lods[l] = new LOD(l == 0 ? 0.035f : 0.004f, new Renderer[] { go.GetComponent<MeshRenderer>() });
            }
            LODGroup group = holder.AddComponent<LODGroup>();
            group.SetLODs(lods);
            group.RecalculateBounds();
        }
    }
}
