using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Real bodies for the two machines of the old kingdom (the Extraction Sentinel, a walking kiln in riveted brass and worn yellow
    /// enamel, and the Repair Construct, a hunched brass beetle with a glass belly) and plates, crystal and eyes for three plain beasts
    /// (Ash Burrower, Glasswing Ambusher, Furnace Caster). Bones, size, colliders, hit parts and names of every body stay as they are:
    /// only what is drawn changes. When a part or a shader is missing the old look stays and one warning is written.
    /// </summary>
    public static class LookMachines
    {
        private static readonly Dictionary<string, Material> Surfaces = new Dictionary<string, Material>(System.StringComparer.Ordinal);
        private static readonly HashSet<string> Warned = new HashSet<string>(System.StringComparer.Ordinal);
        private static readonly List<GameObject> Row = new List<GameObject>();

        /// <summary>Forgets the surfaces and the debug row (Enter Play Mode without domain reload starts clean).</summary>
        public static void ResetStatics()
        {
            Surfaces.Clear();
            Warned.Clear();
            Row.Clear();
        }

        /// <summary>Dresses a creature that walks on its own skeleton (construct, burrower, glasswing, caster). Others are left alone.</summary>
        public static void Dress(Creature c)
        {
            if (c == null || c.Species == null) return;
            Put(c, c.Species.Id);
        }

        /// <summary>Dresses a creature that walks like a person (the Extraction Sentinel). Others are left alone.</summary>
        public static void Dress(NpcController n)
        {
            if (n == null || n.CreatureSpecies == null) return;
            Put(n, n.CreatureSpecies.Id);
        }

        private static void Put(CharacterBase owner, string species)
        {
            MachineBody spec = LookMachineRules.Of(species);
            if (spec == null || owner.GetComponent<LookMachineSuit>() != null) return;
            try
            {
                if (!LookKit.On || LookKit.Get(spec.File) == null)
                {
                    if (Warned.Add(spec.File)) Log.Warn("Look machine " + spec.File + " is missing or the look is off; the old body stays.");
                    return;
                }
                owner.gameObject.AddComponent<LookMachineSuit>().Begin(spec, owner);
            }
            catch (System.Exception e) { Log.Exception("Look machine " + species, e); }
        }

        /// <summary>The surface of a body: 0 painted metal and stone (the paint is in the corners), 1 light, 2 crystal or glass.</summary>
        public static Material Surface(MachineBody spec, int kind)
        {
            string key = kind == 0 ? "solid" : kind + " " + spec.File;
            Material m;
            if (Surfaces.TryGetValue(key, out m) && m != null) return m;
            if (kind == 0)
            {
                // One scratched plate for everything; uv is metres on the piece, so nothing swims when the limb moves.
                LookRow row = new LookRow
                {
                    Map = "MetalPlate", Tile = 1f, Desat = 1f, Bump = 1.1f, Smooth = 0.55f, Metal = 0.35f, Macro = 0f, Grime = 0.25f, Moss = 0f, Dust = 0.3f,
                    Snow = 0.5f, Wet = 0.7f, Uv = true, UvScale = new Vector2(1.7f, 1.7f)
                };
                m = LookMats.Make("Look machine paint", row, LookMats.TintTo(row, new Color(0.95f, 0.95f, 0.95f)));
                if (m != null) m.SetFloat("_VColor", 1f);
            }
            else if (kind == 1) m = LookMats.GearGlow(spec.Light, spec.Power);
            else if (spec.Clear == "pane")
            {
                Shader s = Resources.Load<Shader>("Look/Shaders/LookGlass");
                if (s != null)
                {
                    m = new Material(s) { name = "Look machine belly glass" };
                    m.SetColor("_BaseColor", new Color(0.80f, 0.95f, 0.95f, 0.16f));
                    m.SetFloat("_Cells", 0f);
                }
            }
            else m = LookMats.FamilyCrystal(spec.Clear);
            if (m != null) Surfaces[key] = m;
            return m;
        }

        /// <summary>
        /// Debug: stands all five bodies in a row before the camera (calm, without rewards) and writes their triangles to the log a moment
        /// later through DebugCount. A second call takes the old row away first.
        /// </summary>
        public static void DebugRow()
        {
            for (int i = 0; i < Row.Count; i++) if (Row[i] != null) Object.Destroy(Row[i]);
            Row.Clear();
            Camera cam = Camera.main;
            if (cam == null || Game.Creatures == null) { Log.Warn("Look machines: no camera or no creature director for the row."); return; }
            Vector3 forward = cam.transform.forward, right = cam.transform.right;
            forward.y = 0f;
            right.y = 0f;
            forward = forward.sqrMagnitude > 0.001f ? forward.normalized : Vector3.forward;
            right = right.sqrMagnitude > 0.001f ? right.normalized : Vector3.right;
            float yaw = Mathf.Atan2(-forward.x, -forward.z) * Mathf.Rad2Deg;
            for (int i = 0; i < LookMachineRules.Count; i++)
            {
                MachineBody spec = LookMachineRules.At(i);
                Vector3 at = cam.transform.position + forward * 9f + right * ((i - (LookMachineRules.Count - 1) * 0.5f) * 3.2f);
                RaycastHit hit;
                if (Physics.Raycast(at + Vector3.up * 30f, Vector3.down, out hit, 80f, ~0, QueryTriggerInteraction.Ignore)) at = hit.point;
                CharacterBase b = null;
                try { b = Game.Creatures.Spawn(spec.Species, at, yaw, new CreatureSpawnOptions { NoRewards = true }); }
                catch (System.Exception e) { Log.Exception("Look machines row " + spec.Species, e); }
                if (b == null) continue;
                Row.Add(b.gameObject);
                // The wiring lines dress them already; without the lines the row dresses them itself.
                Creature c = b as Creature;
                if (c != null) Dress(c);
                else Dress(b as NpcController);
            }
            Log.Info("Look machines: " + Row.Count + " bodies stand in a row 9 m before the camera. Call LookMachines.DebugCount() after a second.");
        }

        /// <summary>Debug: writes the triangles each body of the row draws right now.</summary>
        public static void DebugCount()
        {
            for (int i = 0; i < Row.Count; i++)
            {
                LookMachineSuit suit = Row[i] != null ? Row[i].GetComponent<LookMachineSuit>() : null;
                Log.Info("Look machines: " + (Row[i] != null ? Row[i].name : "gone") + (suit != null ? " draws " + suit.Triangles + " triangles" : " wears no suit"));
            }
        }
    }
}
