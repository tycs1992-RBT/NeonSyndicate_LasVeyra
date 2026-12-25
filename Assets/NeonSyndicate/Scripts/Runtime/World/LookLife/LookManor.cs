using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Raises the ruined hall of the Crystal Manor (ManorRules) before the low walls of the old plan: drawn by LookField, as
    /// solid as it looks (LookSolid), with ivy on the whole walls and the light of its crystals after dusk.
    /// </summary>
    public static class LookManor
    {
        private const string Family = "glass";

        /// <summary>True when every part is there.</summary>
        public static bool Stands
        {
            get
            {
                foreach (string part in ManorRules.Parts) if (!LookKit.Has(part)) return false;
                return true;
            }
        }

        /// <summary>Builds it round the middle of the court. False when a part is missing: the old ruin is built then.</summary>
        public static bool Build(Vector3 mid)
        {
            if (!Stands) return false;
            for (int i = 0; i < ManorRules.Hall.Length; i++)
            {
                ManorPiece p = ManorRules.Hall[i];
                Vector3 at = mid + new Vector3(p.X, -p.Sunk, p.Z);
                LookField.Add(p.Part, ManorRules.Style + Family, LookStandIn.Frame(at, p.Yaw, new Vector3(p.Wide, 1f, 1f)));
                Ivy(at, p, i);
            }
            Color light = LookFarLightRules.Of(WarFamily.Glass);
            LookNight.Note(mid + new Vector3(0f, 0f, 12.6f), 4.5f, Family);
            LookNight.Note(mid + new Vector3(3f, 0f, 12.6f), 3f, Family);
            LookFarLights.Note(mid + new Vector3(-17.5f, 26.5f, 17.5f), 1.7f, light);
            LookFarLights.Note(mid + new Vector3(-17.5f, 21f, 17.5f), 1.1f, light);
            LookFarLights.Note(mid + new Vector3(0f, 12.6f, 13.2f), 1.5f, light);
            LookFarLights.Note(mid + new Vector3(0f, 3f, 12.6f), 1.2f, light);
            LookFarLights.Note(mid + new Vector3(1.6f, 23f, 14.2f), 0.9f, light);
            return true;
        }

        private static void Ivy(Vector3 at, ManorPiece p, int index)
        {
            if (!LookKit.HasLeaves || !LookKit.Has("ivywall_1") || !LookKit.Has("ivywall_2") || !LookKit.Has("ivyhang_1") || !LookKit.Has("ivyhang_2")) return;
            GRand r = new GRand(index * 6151 + 17);
            Quaternion q = Quaternion.Euler(0f, p.Yaw, 0f);
            switch (p.Part)
            {
                case "manor_bay": case "manor_bay_worn":
                    // From the string course over the arch, and up the piers.
                    for (int k = 0; k < 2; k++) if (r.Chance(0.75f)) Leaf("ivyhang_", at + q * new Vector3(r.Range(-3.2f, 3.2f), 8.95f, -0.80f), p.Yaw, r.Range(1.1f, 1.7f), r);
                    if (r.Chance(0.6f)) Leaf("ivywall_", at + q * new Vector3(r.Chance(0.5f) ? -3.7f : 3.7f, 0.4f, -0.72f), p.Yaw, r.Range(1.1f, 1.8f), r);
                    if (p.Part == "manor_bay") Leaf("ivyhang_", at + q * new Vector3(r.Range(-3f, 3f), 13.5f, -0.86f), p.Yaw, r.Range(0.9f, 1.4f), r);
                    break;
                case "manor_wing":
                    Leaf("ivywall_", at + q * new Vector3(-2.7f, 0.5f, -1.12f), p.Yaw, 1.9f, r);
                    Leaf("ivyhang_", at + q * new Vector3(2.4f, 13.9f, -1.26f), p.Yaw, 1.9f, r);
                    break;
                case "manor_door":
                    Leaf("ivywall_", at + q * new Vector3(-4.6f, 0.5f, -1.10f), p.Yaw, 1.7f, r);
                    Leaf("ivyhang_", at + q * new Vector3(-4.9f, 7.2f, -1.24f), p.Yaw, 1.8f, r);
                    Leaf("ivyhang_", at + q * new Vector3(5.2f, 7.2f, -1.24f), p.Yaw, 1.4f, r);
                    break;
                case "manor_rose":
                    Leaf("ivyhang_", at + q * new Vector3(-3.2f, 17.9f, -1.27f), p.Yaw, 1.5f, r);
                    break;
                case "manor_aisle":
                    // On the side to the court from the torn top, and on the outer wall between the buttresses.
                    Leaf("ivyhang_", at + q * new Vector3(r.Range(-3.4f, 3.4f), 6.1f, -2.72f), p.Yaw, r.Range(1.3f, 1.9f), r);
                    if (r.Chance(0.7f)) Leaf("ivyhang_", at + q * new Vector3(r.Range(-3.4f, 3.4f), 6.1f, -2.72f), p.Yaw, r.Range(0.9f, 1.5f), r);
                    if (r.Chance(0.8f)) Leaf("ivyhang_", at + q * new Vector3((r.Chance(0.5f) ? -1f : 1f) * r.Range(1.2f, 3.8f), 5.2f, 2.98f), p.Yaw + 180f, r.Range(1.2f, 1.8f), r);
                    break;
                case "manor_wing_low":
                    Leaf("ivywall_", at + q * new Vector3(-2.8f, 0.5f, -1.12f), p.Yaw, 1.6f, r);
                    break;
            }
        }

        private static void Leaf(string part, Vector3 at, float yaw, float size, GRand r)
        {
            LookField.Add(part + (r.Chance(0.5f) ? "1" : "2"), "", LookStandIn.Frame(at, yaw + r.Range(-6f, 6f), Vector3.one * size));
        }
    }
}
