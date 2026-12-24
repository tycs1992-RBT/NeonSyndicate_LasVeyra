using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// A warning sign covers the ground its attack will hit. Lines once came out with no width at all, so nobody ever saw the
    /// sign of a rush, a snare, a beam or a bolt.
    /// </summary>
    [Category("NeedsEngine")]
    public class BattleFxSignTests
    {
        [TearDown]
        public void Clean()
        {
            GameObject go = GameObject.Find("Battle effects");
            if (go != null) Object.DestroyImmediate(go);
            BattleFx.ResetStatics();
        }

        /// <summary>The ground a sign covers that was just laid, measured from its own drawing.</summary>
        private static Bounds Drawn()
        {
            Bounds b = new Bounds();
            bool any = false;
            foreach (MeshFilter f in GameObject.Find("Battle effects").GetComponentsInChildren<MeshFilter>())
            {
                if (f.sharedMesh == null || f.gameObject.name != "Sign") continue;
                foreach (Vector3 v in f.sharedMesh.vertices)
                {
                    if (!any) { b = new Bounds(v, Vector3.zero); any = true; }
                    b.Encapsulate(v);
                }
            }
            Assert.IsTrue(any, "no sign was drawn");
            return b;
        }

        [Test]
        public void ALineIsAsLongAndAsWideAsItsAttack()
        {
            foreach (WarFamily f in new[] { WarFamily.Ember, WarFamily.Storm, WarFamily.Void, WarFamily.Glass })
            {
                BattleFx.Line(Vector3.zero, new Vector3(0f, 0f, 6f), 1.2f, f, 1f);
                Bounds b = Drawn();
                Assert.AreEqual(6f, b.size.z, 0.2f, f + " length");
                Assert.AreEqual(1.2f, b.size.x, 0.2f, f + " width");
                Clean();
            }
        }

        [Test]
        public void ARingAndAConeReachAsFarAsTheirAttacks()
        {
            BattleFx.Ring(Vector3.zero, 3f, WarFamily.Storm, 1f);
            Assert.AreEqual(6f, Drawn().size.x, 0.2f);
            Clean();
            BattleFx.Cone(Vector3.zero, Vector3.forward, 5f, 30f, WarFamily.Glass, 1f);
            Assert.AreEqual(5f, Drawn().max.z, 0.2f);
        }
    }
}
