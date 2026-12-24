using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The crystal lines of the residential districts: where wooden power poles stood, a slim iron post on a stone foot
    /// carries a lit crystal, and a cord with small crystals hangs from post to post.
    /// </summary>
    public sealed partial class CityBuilder
    {
        private const float PostTall = 7.1f, LineSag = 0.9f;
        private const int LineStones = 9;

        /// <summary>One post. Returns the point its cords hang from.</summary>
        private Vector3 CrystalPost(Vector3 foot)
        {
            Get(foot, Mats.Concrete, 1f).Cylinder(0, foot, 0.34f, 0.24f, 0.6f, 8, Quaternion.identity, true);
            Get(foot, Mats.DarkMetal, 1f).Cylinder(0, foot + Vector3.up * 0.6f, 0.10f, 0.06f, PostTall - 0.6f, 8, Quaternion.identity, false);
            Band(foot + Vector3.up * 0.58f, 0.15f, 0.10f);
            Band(foot + Vector3.up * 3.2f, 0.115f, 0.07f);
            Band(foot + Vector3.up * (PostTall - 0.42f), 0.10f, 0.06f);
            Band(foot + Vector3.up * (PostTall - 0.05f), 0.13f, 0.08f);
            Stone(foot + Vector3.up * (PostTall + 0.02f), 0.16f, 0.72f, 1);
            AddCapsule(foot, 0.2f, PostTall);
            return foot + Vector3.up * (PostTall - 0.38f);
        }

        private void Band(Vector3 at, float radius, float high)
        {
            Get(at, Mats.Chrome, 1f).Cylinder(0, at, radius, radius, high, 8, Quaternion.identity, true);
        }

        /// <summary>A lit six sided crystal, its point up: pale gold (1) or storm teal (2).</summary>
        private void Stone(Vector3 low, float radius, float high, int lamp)
        {
            Material lit = Mats.SignalLamp(lamp, true);
            Get(low, lit, 1f).Cylinder(0, low, 0.01f, radius, high * 0.32f, 6, Quaternion.identity, false);
            Get(low, lit, 1f).Cylinder(0, low + Vector3.up * (high * 0.32f), radius, 0.01f, high * 0.68f, 6, Quaternion.identity, false);
        }

        /// <summary>The cord from post to post with its row of small crystals, every third one teal.</summary>
        private void CrystalLine(Vector3 a, Vector3 b)
        {
            Wire(a, b, LineSag);
            for (int i = 1; i <= LineStones; i++)
            {
                float t = i / (float)(LineStones + 1);
                Vector3 cord = Vector3.Lerp(a, b, t) + Vector3.down * (LineSag * 4f * t * (1f - t));
                bool third = i % 3 == 0;
                Stone(cord + Vector3.down * (third ? 0.46f : 0.34f), third ? 0.08f : 0.055f, third ? 0.46f : 0.34f, third ? 2 : 1);
            }
        }
    }
}
