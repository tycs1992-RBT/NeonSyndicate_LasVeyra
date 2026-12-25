using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What grows and lies in the snow land, drawn with the kit. Collision stays with the caller; false: build the old shape.</summary>
    public static partial class LookBuild
    {
        /// <summary>A snowy pine as tall as asked.</summary>
        public static bool Pine(Vector3 p, int seed, float height)
        {
            if (!LookKit.On || !LookKit.HasLeaves) return false;
            return Grow(Pick(Pines, Hash(p)), "", LookStandIn.Frame(p - Vector3.up * 0.05f, seed % 360, Vector3.one * height), null);
        }

        /// <summary>A rock under snow, as wide and as high as the old boulder.</summary>
        public static bool SnowRock(Vector3 p, Vector3 radii, float yaw)
        {
            if (!LookKit.On || !LookKit.Has(Rocks[0])) return false;
            return LookField.Add(Pick(Rocks, Hash(p)), Rock(p), LookStandIn.Frame(p - Vector3.up * 0.06f, yaw, new Vector3(radii.x * 2f, radii.y * 1.45f, radii.z * 2f)));
        }

        /// <summary>A cluster of ice crystals as tall as asked.</summary>
        public static bool IceCluster(Vector3 p, int seed, float height)
        {
            if (!LookKit.On || !LookKit.Has(Clusters[0])) return false;
            return LookField.Add(Pick(Clusters, Hash(p)), "ice", LookStandIn.Frame(p - Vector3.up * (height * 0.05f), seed % 360, new Vector3(height * 0.85f, height, height * 0.85f)));
        }

        /// <summary>A great pillar of ice that leans as asked, broken crystals round its foot.</summary>
        public static bool IcePillar(Vector3 foot, Quaternion turn, float radius, float height)
        {
            if (!LookKit.On || !LookKit.Has(Solos[0])) return false;
            return LookField.Add(Pick(Solos, Hash(foot)), "ice", LookStandIn.Frame(foot, turn, new Vector3(radius * 1.35f, height * 1.03f, radius * 1.35f)));
        }
    }
}
