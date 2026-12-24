using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The quick search grid under the hills gives the same heights as looking at the whole city.</summary>
    public sealed class LookWildGroundTests
    {
        private static CityLayout World()
        {
            CityLayout l = new CityLayout(61724);
            l.Generate();
            List<VenueBinding04C> venues = InhabitedCityBindings04C.Select(l, InhabitedCityBindings04CTests.ReadCatalog());
            Assert.That(l.ApplyProfile04O(CityRevision04O.GothicCivicH5, venues), Is.True);
            return l;
        }

        [Test]
        public void TheGridAnswersLikeTheWholeCity()
        {
            CityLayout l = World();
            System.Random r = new System.Random(7);
            int near = 0;
            for (int i = 0; i < 3000; i++)
            {
                Vector3 p = new Vector3((float)(r.NextDouble() * 3200.0 - 1600.0), 0f, (float)(r.NextDouble() * 3200.0 - 1600.0));
                float all = l.WildClearance04OC(p), quick = l.WildClearanceNear(p);
                if (all < 24f)
                {
                    near++;
                    Assert.AreEqual(all, quick, 1e-3f, p.ToString());
                }
                else Assert.GreaterOrEqual(quick, 23.999f, p.ToString());
            }
            Assert.Greater(near, 200);
        }

        [Test]
        public void HillsKeepTheirHeight()
        {
            CityLayout l = World();
            Assert.Greater(l.WildPatches04OC.Count, 0);
            for (int i = 0; i < l.WildPatches04OC.Count; i += Mathf.Max(1, l.WildPatches04OC.Count / 60))
            {
                WildPatch04OC patch = l.WildPatches04OC[i];
                for (int k = 0; k < 16; k++)
                {
                    float u = (k % 4 + 0.5f) / 4f, v = (k / 4 + 0.5f) / 4f;
                    Vector3 p = new Vector3(Mathf.Lerp(patch.Area.X0, patch.Area.X1, u), 0f, Mathf.Lerp(patch.Area.Z0, patch.Area.Z1, v));
                    float bell = Mathf.Sin(u * Mathf.PI) * Mathf.Sin(v * Mathf.PI);
                    float free = Mathf.Min(patch.Height, Mathf.Min(patch.Area.Width, patch.Area.Depth) * 0.16f) * bell * bell;
                    Assert.AreEqual(Mathf.Min(free, l.WildClearance04OC(p) * 0.22f), l.WildHeight04OC(patch, p), 1e-3f);
                }
            }
        }
    }
}
