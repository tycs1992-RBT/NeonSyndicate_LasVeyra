using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Run 3 look: the law of the city is the Crystal Wardens. This builds what the player sees of them: the two lantern
    /// crystals on a warden ride (in place of a light bar), the lantern construct that hunts from the sky (in place of a
    /// helicopter) with its beam, and the small lantern a warden carries on the belt. Only shapes and materials: the
    /// renderers, colliders, lights and sounds that the game logic holds stay the same objects.
    /// </summary>
    public static class LookWardens
    {
        private static Mesh _belt;

        /// <summary>Called from Mats.ResetStatics, so Enter Play Mode without domain reload starts clean.</summary>
        public static void ResetStatics() { _belt = null; }

        /// <summary>One six-sided crystal standing on its base: a shaft that widens a little, then a point.</summary>
        public static void Crystal(MeshBuilder b, int sub, Vector3 baseCenter, float radius, float height, Quaternion rotation)
        {
            Vector3 up = rotation * Vector3.up;
            b.Cylinder(sub, baseCenter, radius * 0.72f, radius, height * 0.62f, 6, rotation, true, UVMode.Fixed);
            b.Cylinder(sub, baseCenter + up * (height * 0.62f), radius, radius * 0.05f, height * 0.38f, 6, rotation, false, UVMode.Fixed);
        }

        /// <summary>A crystal with a point at both ends, around its middle.</summary>
        public static void Shard(MeshBuilder b, int sub, Vector3 center, float radius, float height, Quaternion rotation)
        {
            Vector3 up = rotation * Vector3.up;
            b.Cylinder(sub, center - up * (height * 0.2f), radius, radius, height * 0.4f, 6, rotation, false, UVMode.Fixed);
            b.Cylinder(sub, center + up * (height * 0.2f), radius, radius * 0.05f, height * 0.3f, 6, rotation, false, UVMode.Fixed);
            b.Cylinder(sub, center - up * (height * 0.5f), radius * 0.05f, radius, height * 0.3f, 6, rotation, false, UVMode.Fixed);
        }

        /// <summary>The lantern crystals of a warden ride as one renderer (the game swaps its material to light it).</summary>
        public static MeshRenderer Lanterns(Transform root, string name, Vector3[] feet, float radius, float height, Material mat)
        {
            MeshBuilder b = new MeshBuilder(1);
            b.FixedUV = new Vector2(0.5f, 0.5f);
            for (int i = 0; i < feet.Length; i++)
            {
                Crystal(b, 0, feet[i], radius, height, Quaternion.identity);
                // Two small crystals lean out of the foot, so it reads as a grown cluster and not as a lamp.
                Crystal(b, 0, feet[i], radius * 0.55f, height * 0.6f, Quaternion.Euler(0f, 0f, 26f));
                Crystal(b, 0, feet[i], radius * 0.5f, height * 0.5f, Quaternion.Euler(18f, 0f, -28f));
            }
            GameObject go = Shapes.MeshObject(name, OwnedMeshes.Track(root.gameObject, b.ToMesh(name)), new[] { mat }, root, false);
            go.layer = Layers.Vehicles;
            return go.GetComponent<MeshRenderer>();
        }

        /// <summary>
        /// Turns the built air unit into a lantern construct: a great gold crystal heart in a stone and brass collar, a
        /// trail of blue crystals behind it, and four vanes that turn slowly on the old rotor. The beam hangs on the
        /// search light and points where it points. The box that takes hits, the light and the sound are not touched.
        /// </summary>
        public static bool Construct(GameObject owner, GameObject body, GameObject rotor, GameObject tail, Transform spot)
        {
            if (owner == null || body == null || rotor == null || tail == null) return false;
            MeshBuilder b = new MeshBuilder(4);
            b.FixedUV = new Vector2(0.5f, 0.5f);
            // 0 heart (gold light), 1 blue crystals, 2 carved stone, 3 brass.
            Shard(b, 0, new Vector3(0f, 1.4f, 0.2f), 0.78f, 2.7f, Quaternion.identity);
            b.Cylinder(2, new Vector3(0f, 1.22f, 0.2f), 1.28f, 1.5f, 0.2f, 8, Quaternion.identity, true, UVMode.Fixed);
            b.Cylinder(3, new Vector3(0f, 1.42f, 0.2f), 1.5f, 1.38f, 0.07f, 8, Quaternion.identity, true, UVMode.Fixed);
            for (int i = 0; i < 4; i++)
            {
                float a = (i * 90f + 45f) * Mathf.Deg2Rad;
                Vector3 at = new Vector3(Mathf.Sin(a) * 1.36f, 1.42f, 0.2f + Mathf.Cos(a) * 1.36f);
                Crystal(b, 1, at, 0.16f, 0.62f, Quaternion.identity);
                Crystal(b, 2, at + Vector3.down * 0.2f, 0.2f, 0.5f, Quaternion.Euler(180f, 0f, 0f));
            }
            // The trail: three blue crystals that grow smaller toward the back, each on a stone link.
            for (int i = 0; i < 3; i++)
            {
                float z = -1.7f - i * 0.95f, r = 0.36f - i * 0.08f;
                Shard(b, 1, new Vector3(0f, 1.45f + i * 0.12f, z), r, r * 3.4f, Quaternion.Euler(72f, 0f, 0f));
                b.Box(2, new Vector3(0f, 1.42f + i * 0.12f, z + 0.5f), new Vector3(0.14f, 0.14f, 0.5f), UVMode.Fixed);
            }
            MeshFilter shape = body.GetComponent<MeshFilter>();
            MeshRenderer skin = body.GetComponent<MeshRenderer>();
            if (shape == null || skin == null) return false;
            shape.sharedMesh = OwnedMeshes.Track(owner, b.ToMesh("Lantern Construct"));
            skin.sharedMaterials = new[] { Mats.PoliceRed, Mats.PoliceBlue, Mats.Solid(new Color(0.20f, 0.20f, 0.23f), 0.25f), Mats.Solid(new Color(0.62f, 0.47f, 0.22f), 0.7f) };

            // Four vanes on the turning part: long blue crystals lying flat, pointing outward.
            MeshBuilder v = new MeshBuilder(1);
            v.FixedUV = new Vector2(0.5f, 0.5f);
            for (int i = 0; i < 4; i++)
                Shard(v, 0, Quaternion.Euler(0f, i * 90f, 0f) * new Vector3(0f, 0f, 2.5f), 0.2f, 1.5f, Quaternion.Euler(90f, i * 90f, 0f));
            MeshFilter vanes = rotor.GetComponent<MeshFilter>();
            MeshRenderer vaneSkin = rotor.GetComponent<MeshRenderer>();
            if (vanes != null && vaneSkin != null)
            {
                vanes.sharedMesh = OwnedMeshes.Track(owner, v.ToMesh("Lantern Vanes"));
                vaneSkin.sharedMaterial = Mats.LanternBlueDim;
                rotor.transform.localScale = Vector3.one;
                rotor.transform.localPosition = new Vector3(0f, 1.5f, 0.2f);
            }
            MeshRenderer tailSkin = tail.GetComponent<MeshRenderer>();
            if (tailSkin != null) tailSkin.enabled = false;

            if (spot != null)
            {
                // The beam: a long faint cone of gold light along the search light (drawn, not a second light).
                MeshBuilder c = new MeshBuilder(1);
                c.FixedUV = new Vector2(0.5f, 0.5f);
                c.Cylinder(0, Vector3.zero, 0.25f, 9.5f, 62f, 14, Quaternion.Euler(90f, 0f, 0f), false, UVMode.Fixed);
                GameObject beam = Shapes.MeshObject("Lantern Beam", OwnedMeshes.Track(owner, c.ToMesh("Lantern Beam")), new[] { Mats.Glow(new Color(0.085f, 0.07f, 0.04f, 1f)) }, spot, false);
                beam.layer = Layers.IgnoreRaycast;
            }
            return true;
        }

        /// <summary>
        /// Hangs a small lit lantern crystal on a warden's belt (once). It is a shape with its own glow, not a light, and
        /// every warden shares one mesh and two materials.
        /// </summary>
        public static void BeltLantern(HumanoidRig rig)
        {
            if (rig == null || rig.Hips == null || rig.Hips.Find("Warden Lantern") != null) return;
            if (_belt == null)
            {
                MeshBuilder b = new MeshBuilder(2);
                b.FixedUV = new Vector2(0.5f, 0.5f);
                b.Box(0, new Vector3(0f, 0.012f, 0f), new Vector3(0.05f, 0.03f, 0.05f), UVMode.Fixed);
                Crystal(b, 1, Vector3.zero, 0.03f, 0.13f, Quaternion.Euler(180f, 0f, 0f));
                _belt = b.ToMesh("Warden Lantern");
            }
            GameObject go = Shapes.MeshObject("Warden Lantern", _belt, new[] { Mats.DarkMetal, Mats.PoliceRed }, rig.Hips, false);
            go.transform.localPosition = new Vector3(0.17f, -0.03f, 0.07f);
        }
    }
}
