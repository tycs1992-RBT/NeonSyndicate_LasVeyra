using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The old crystal viaduct over the Strip: pointed arches of the district's stone with a storm crystal in the eye over every
    /// pier, broken in places where pieces of the deck hang in the air. It stands where a bare beam on bare posts crossed the
    /// sky. The parts are drawn by LookField and are as solid as they look (LookSolid).
    /// </summary>
    public static class LookViaduct
    {
        private const string Family = "storm";

        /// <summary>True when the viaduct takes the place of the old beam and its posts.</summary>
        public static bool Stands
        {
            get
            {
                for (int i = 0; i <= (int)ViaductKind.Drift; i++) if (!LookKit.Has(ViaductRules.Part((ViaductKind)i))) return false;
                return true;
            }
        }

        /// <summary>How tall a palm of the old median grows: low enough to stand under an arch.</summary>
        public static float PalmScale(Vector3 p)
        {
            float across = p.x - CityLayout.StripX;
            if (Mathf.Abs(across) >= 1f) return 1f;
            return Stands && ViaductRules.Under(across, p.z) ? 0.62f : 1.25f;
        }

        /// <summary>Builds it. False when the parts are missing: then the old beam is built as before.</summary>
        public static bool Build(CityLayout layout)
        {
            if (layout == null || !Stands) return false;
            List<ViaductPiece> plan = ViaductRules.Plan(Game.Seed, z => Taken(layout, z));
            for (int i = 0; i < plan.Count; i++)
            {
                ViaductPiece p = plan[i];
                Vector3 at = layout.Stand(new Vector3(CityLayout.StripX, CityLayout.CurbHeight, p.Z));
                // The part lies along its own x; a turn of -90 degrees lays that to the north.
                LookField.Add(ViaductRules.Part(p.Kind), ViaductRules.Style + Family, LookStandIn.Frame(at, p.Turned ? 90f : -90f, Vector3.one));
                switch (p.Kind)
                {
                    case ViaductKind.Stump: LookNight.Note(at, 3.2f, Family); break;
                    case ViaductKind.Drift: LookNight.Note(at, 1.8f, Family); break;
                    default:
                        LookFarLights.Note(at + Vector3.up * ViaductRules.Eye, 0.55f, LookFarLightRules.Of(WarFamily.Storm));
                        Ivy(at, i, p.Kind);
                        break;
                }
            }
            return true;
        }

        /// <summary>Ivy hangs from some parapets and climbs some buttresses.</summary>
        private static void Ivy(Vector3 at, int index, ViaductKind kind)
        {
            if (!LookKit.HasLeaves || !LookKit.Has("ivyhang_1") || !LookKit.Has("ivyhang_2") || !LookKit.Has("ivywall_1") || !LookKit.Has("ivywall_2")) return;
            GRand r = new GRand(index * 7919 + 31);
            for (int side = -1; side <= 1; side += 2)
            {
                float yaw = side > 0 ? 270f : 90f;
                int n = kind == ViaductKind.Worn ? 3 : r.Range(0, 3);
                for (int k = 0; k < n; k++)
                {
                    float z = r.Range(-4.6f, 4.6f);
                    if (kind == ViaductKind.End && Mathf.Abs(z) > 1.4f) continue;
                    LookField.Add(r.Chance(0.5f) ? "ivyhang_1" : "ivyhang_2", "", LookStandIn.Frame(at + new Vector3(side * 1.80f, ViaductRules.Deck + r.Range(-0.25f, 0.15f), z), yaw + r.Range(-8f, 8f), Vector3.one * r.Range(0.9f, 1.55f)));
                }
                if (r.Chance(0.38f)) LookField.Add(r.Chance(0.5f) ? "ivywall_1" : "ivywall_2", "", LookStandIn.Frame(at + new Vector3(side * 1.92f, 0.35f, r.Range(-0.25f, 0.25f)), yaw, new Vector3(0.62f, r.Range(1.0f, 1.9f), 0.9f)));
            }
        }

        /// <summary>True where something already stands on the place of a pier.</summary>
        private static bool Taken(CityLayout layout, float z)
        {
            Vector3 p = new Vector3(CityLayout.StripX, 0f, z);
            float room = ViaductRules.Foot + 0.4f;
            if (layout.NearAnyRoad(p, room) || layout.IsInsideBuilding(p, room) || OpenGroundR2.OnPath(layout, p, room)) return true;
            foreach (WildScenery04OC s in layout.WildScenery04OC) if (MathUtil.FlatDistance(s.Position, p) < room + 0.4f) return true;
            foreach (Vector3 s in layout.SpellStoneSpots) if (MathUtil.FlatDistance(s, p) < room) return true;
            foreach (PropSpot s in layout.Props) if (s.Kind != PropKind.MonorailPillar && MathUtil.FlatDistance(s.Pos, p) < room) return true;
            return false;
        }
    }
}
