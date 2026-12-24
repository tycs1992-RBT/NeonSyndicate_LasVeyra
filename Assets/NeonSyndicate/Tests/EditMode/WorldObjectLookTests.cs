using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The plain facts of the 25 kinds of world objects: sizes, triangle budget, solid boxes, far shapes and how each family opens.</summary>
    public class WorldObjectLookTests
    {
        private const int Kinds = 25;

        [Test]
        public void EveryKindHasASizeATriangleBudgetAndAFarShapeOfAtMostSixtyTriangles()
        {
            for (int i = 0; i < Kinds; i++)
            {
                ObjKind k = (ObjKind)i;
                Vector3 s = WorldObjectLook.Size(k);
                Assert.That(s.x, Is.InRange(0.8f, 6f), k + " width");
                Assert.That(s.y, Is.InRange(1f, 8f), k + " height");
                foreach (bool open in new[] { false, true })
                {
                    Assert.That(WorldObjectLook.Triangles(k, open), Is.InRange(300, 2500), k + (open ? " open" : " shut"));
                    Assert.That(WorldObjectLook.FarBoxes(k, open), Is.InRange(1, 5), k + " far boxes");
                }
            }
            Assert.IsTrue(WorldObjectLook.FarBoxLooksOut(), "the game draws one side of a face only");
        }

        [Test]
        public void TheSizesOfTheDesignTableAreKept()
        {
            Bounds slab = Largest(WorldObjectLook.Solid(ObjKind.GlassDoor, false), 2);
            Assert.AreEqual(3f, slab.size.x, 0.01f, "the glass door is 3 m wide");
            Assert.AreEqual(3.6f, slab.size.y, 0.01f, "and 3.6 m high");
            Bounds lift = Largest(WorldObjectLook.Solid(ObjKind.DeadLift, false), 0);
            Assert.AreEqual(4f, lift.size.x, 0.01f);
            Assert.AreEqual(4f, lift.size.z, 0.01f);
            Bounds bridge = Largest(WorldObjectLook.Solid(ObjKind.BridgeSeed, true), 2);
            Assert.AreEqual(12f, bridge.size.z, 0.01f, "the bridge is 12 m long");
            Assert.AreEqual(0f, bridge.max.y, 0.01f, "and its deck is level with the edge it grows from");
            Assert.AreEqual(12f, bridge.max.z, 0.01f, "it grows to the front");
            Assert.That(WorldObjectLook.Size(ObjKind.Node).x, Is.InRange(0.9f, 1.3f), "a crystal node is about 1 m");
            Bounds[] stair = WorldObjectLook.Solid(ObjKind.MirrorStair, true);
            float top = 0f;
            for (int i = 0; i < stair.Length; i++) top = Mathf.Max(top, stair[i].max.y);
            Assert.That(top, Is.InRange(8.7f, 9.1f), "the mirror stair climbs 9 m");
        }

        [Test]
        public void SolidBoxesChangeWhenAThingOpens()
        {
            Assert.Greater(WorldObjectLook.Solid(ObjKind.GlassDoor, false).Length, WorldObjectLook.Solid(ObjKind.GlassDoor, true).Length, "the slab is gone");
            Assert.Greater(WorldObjectLook.Solid(ObjKind.CrackedWall, false).Length, WorldObjectLook.Solid(ObjKind.CrackedWall, true).Length);
            Assert.Greater(WorldObjectLook.Solid(ObjKind.DeadGate, false).Length, WorldObjectLook.Solid(ObjKind.DeadGate, true).Length);
            Assert.AreEqual(0, WorldObjectLook.Solid(ObjKind.ThornHedge, true).Length, "a burnt hedge blocks nobody");
            Assert.Greater(WorldObjectLook.Solid(ObjKind.MirrorStair, true).Length, 20, "one box per step");
            Assert.AreSame(WorldObjectLook.Solid(ObjKind.Stele, false), WorldObjectLook.Solid(ObjKind.Stele, false), "the boxes are made once");
            for (int i = 0; i < Kinds; i++)
                foreach (bool open in new[] { false, true })
                    foreach (Bounds b in WorldObjectLook.Solid((ObjKind)i, open))
                    {
                        Assert.Greater(Mathf.Min(b.size.x, Mathf.Min(b.size.y, b.size.z)), 0.05f, (ObjKind)i + " has a flat box");
                        Assert.Less(Mathf.Max(Mathf.Abs(b.center.x), Mathf.Abs(b.center.z)), 13f, (ObjKind)i + " has a box far from the thing");
                    }
            // Steps a person can take: each stair box rises 0.4 m above the one before.
            Bounds[] stair = WorldObjectLook.Solid(ObjKind.MirrorStair, true);
            List<float> tops = new List<float>();
            for (int i = 0; i < stair.Length; i++) if (stair[i].size.z > 1.4f && stair[i].size.x < 1f) tops.Add(stair[i].max.y);
            tops.Sort();
            for (int i = 1; i < tops.Count; i++) Assert.LessOrEqual(tops[i] - tops[i - 1], 0.401f);
        }

        [Test]
        public void MoversCarryTheNamesTheBuilderMoves()
        {
            Assert.AreEqual(new[] { "Lift" }, WorldObjectLook.Movers(ObjKind.DeadLift));
            Assert.AreEqual(new[] { "Gate" }, WorldObjectLook.Movers(ObjKind.DeadGate));
            Assert.AreEqual(new[] { "Water" }, WorldObjectLook.Movers(ObjKind.DeadPump));
            Assert.AreEqual(new[] { "Slab" }, WorldObjectLook.Movers(ObjKind.PullSlab));
            Assert.AreEqual(new[] { "Keystone" }, WorldObjectLook.Movers(ObjKind.Keystone));
            Assert.AreEqual(new[] { "Ring" }, WorldObjectLook.Movers(ObjKind.AnchorRing));
            Assert.AreEqual(new[] { "Bridge" }, WorldObjectLook.Movers(ObjKind.BridgeSeed));
            Assert.AreEqual(new[] { "Head" }, WorldObjectLook.Movers(ObjKind.Prism));
            Assert.AreEqual(new[] { "Eye", "LidUp", "LidDown" }, WorldObjectLook.Movers(ObjKind.BeamLock));
            Assert.AreEqual(new[] { "Steps" }, WorldObjectLook.Movers(ObjKind.MirrorStair));
            Assert.AreEqual(new[] { "Bars" }, WorldObjectLook.Movers(ObjKind.LightCage));
            Assert.AreEqual(new[] { "Wheel" }, WorldObjectLook.Movers(ObjKind.WheelLock));
            Assert.AreEqual(new[] { "Lid" }, WorldObjectLook.Movers(ObjKind.EchoChest));
            Assert.AreEqual(0, WorldObjectLook.Movers(ObjKind.Stele).Length);
        }

        [Test]
        public void TheFamilyOfEveryKindFollowsTheDesignTable()
        {
            WarFamily f;
            for (int i = 0; i < 20; i++)
            {
                Assert.IsTrue(WorldObjectLook.UsualFamily((ObjKind)i, out f), ((ObjKind)i).ToString());
                Assert.AreEqual((WarFamily)(i / 5), f, ((ObjKind)i).ToString());
            }
            for (int i = 20; i < Kinds; i++) Assert.IsFalse(WorldObjectLook.UsualFamily((ObjKind)i, out f), ((ObjKind)i).ToString());
        }

        [Test]
        public void EveryFamilyOpensInItsOwnWay()
        {
            foreach (WarFamily f in new[] { WarFamily.Ember, WarFamily.Storm, WarFamily.Void, WarFamily.Glass })
            {
                Assert.AreEqual(0f, WorldObjectLook.Ease(f, 0f), 1e-4f, f.ToString());
                Assert.AreEqual(1f, WorldObjectLook.Ease(f, 1f), 1e-4f, f.ToString());
                Assert.AreEqual(1f, WorldObjectLook.Ease(f, 7f), 1e-4f, f + " holds at the end");
                Assert.IsFalse(WorldObjectLook.LitNow(f, 0f, 0), f + " is dark before the strike");
                Assert.IsTrue(WorldObjectLook.LitNow(f, 1f, 9), f + " stays lit");
            }
            // Storm snaps: only five heights in the whole opening.
            HashSet<float> steps = new HashSet<float>();
            for (int i = 0; i <= 100; i++) steps.Add(WorldObjectLook.Ease(WarFamily.Storm, i / 100f));
            Assert.AreEqual(5, steps.Count);
            // Void draws back first, then is gone late.
            Assert.Less(WorldObjectLook.Ease(WarFamily.Void, 0.12f), 0f);
            Assert.Less(WorldObjectLook.Ease(WarFamily.Void, 0.6f), 0.15f);
            // Glass grows fast and settles; Ember runs evenly.
            Assert.Greater(WorldObjectLook.Ease(WarFamily.Glass, 0.3f), 0.6f);
            Assert.AreEqual(0.5f, WorldObjectLook.Ease(WarFamily.Ember, 0.5f), 1e-4f);
            for (int i = 1; i <= 100; i++) Assert.GreaterOrEqual(WorldObjectLook.Ease(WarFamily.Glass, i / 100f), WorldObjectLook.Ease(WarFamily.Glass, (i - 1) / 100f));
            // Ember lights its crystals one after the other, Storm flickers.
            Assert.IsTrue(WorldObjectLook.LitNow(WarFamily.Ember, 0.2f, 0));
            Assert.IsFalse(WorldObjectLook.LitNow(WarFamily.Ember, 0.2f, 2));
            Assert.IsTrue(WorldObjectLook.LitNow(WarFamily.Storm, 0.55f, 0));
            Assert.IsFalse(WorldObjectLook.LitNow(WarFamily.Storm, 0.7f, 0));
            Assert.IsFalse(WorldObjectLook.LitNow(WarFamily.Void, 0.8f, 0));
            Assert.AreEqual(0.6f, WorldObjectLook.OpenSeconds, 1e-4f);
        }

        /// <summary>The box with the largest face across the given axis pair (0: x and z, 2: x and y).</summary>
        private static Bounds Largest(Bounds[] boxes, int plane)
        {
            Bounds best = boxes[0];
            float area = 0f;
            for (int i = 0; i < boxes.Length; i++)
            {
                float a = plane == 0 ? boxes[i].size.x * boxes[i].size.z : boxes[i].size.x * Mathf.Max(boxes[i].size.y, boxes[i].size.z);
                if (a > area) { area = a; best = boxes[i]; }
            }
            return best;
        }
    }
}
