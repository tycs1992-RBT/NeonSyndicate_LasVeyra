using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The hands of the 17 crystal powers: one row each, no two alike, and nothing that makes a power late.</summary>
    public class PowerHandLookTests
    {
        [Test]
        public void EveryPowerHasItsOwnRow()
        {
            Assert.AreEqual(CrystalPowerRules.Count, PowerHandLook.Count);
            Assert.AreEqual(17, PowerHandLook.Count);
            for (int i = 0; i < PowerHandLook.Count; i++) Assert.AreEqual(i, PowerHandLook.Of(i).Power, "row " + i + " stands at the wrong place");
        }

        [Test]
        public void NoTwoPowersShareAHand()
        {
            HashSet<string> hands = new HashSet<string>(), pictures = new HashSet<string>();
            for (int i = 0; i < PowerHandLook.Count; i++)
            {
                PowerHandLookRow r = PowerHandLook.Of(i);
                Assert.IsTrue(hands.Add(r.Shape + " " + r.Side + " " + r.Leave), "power " + i + " has the hand of another power");
                Assert.IsFalse(string.IsNullOrEmpty(r.Picture), "power " + i + " has no picture");
                Assert.IsTrue(pictures.Add(r.Picture), "power " + i + " has the echo hand of another power");
                Assert.AreNotEqual(HandShape.Relaxed, r.Shape);
                Assert.AreNotEqual(HandShape.Count, r.Shape);
                Assert.AreNotEqual(HandShape.Count, r.EchoShape);
            }
        }

        [Test]
        public void TheFamilyIsThatOfThePowerRules()
        {
            // The tone of a hand takes its family from CrystalPowerRules; this pins the table the look was chosen for.
            WarFamily[] want =
            {
                WarFamily.Ember, WarFamily.Ember, WarFamily.Void, WarFamily.Storm, WarFamily.Void, WarFamily.Glass,
                WarFamily.Glass, WarFamily.Storm, WarFamily.Void, WarFamily.Storm, WarFamily.Ember, WarFamily.Ember,
                WarFamily.Ember, WarFamily.Storm, WarFamily.Void, WarFamily.Glass, WarFamily.Glass
            };
            for (int i = 0; i < PowerHandLook.Count; i++) Assert.AreEqual(want[i], CrystalPowerRules.FamilyOf(PowerHandLook.Of(i).Power), "power " + i);
            // The pictures the order names.
            Assert.AreEqual(PowerEcho.Chain, PowerHandLook.Of(CrystalPowerRules.EmberChain).Echo);
            Assert.AreEqual(3, PowerHandLook.EchoCount(CrystalPowerRules.EmberChain, false, false));
            Assert.AreEqual(PowerEcho.Closes, PowerHandLook.Of(CrystalPowerRules.GravityWell).Echo);
            Assert.AreEqual(HandShape.Point, PowerHandLook.Of(CrystalPowerRules.NullDart).EchoShape);
            Assert.AreEqual(HandShape.Spread, PowerHandLook.Of(CrystalPowerRules.GlassNeedles).Shape);
            Assert.AreEqual(PowerHandPlace.Ground, PowerHandLook.Of(CrystalPowerRules.ShardfallGarden).Leave);
            Assert.AreEqual(PowerEcho.Pounds, PowerHandLook.Of(CrystalPowerRules.ShardfallGarden).Echo);
            Assert.AreEqual(HandShape.Palm, PowerHandLook.Of(CrystalPowerRules.QuartzWard).Shape);
            Assert.AreEqual(PowerEcho.Stands, PowerHandLook.Of(CrystalPowerRules.QuartzWard).Echo);
            Assert.AreEqual(2, PowerHandLook.EchoCount(CrystalPowerRules.QuartzWard, false, true));
            Assert.AreEqual(3, PowerHandLook.EchoCount(CrystalPowerRules.RocCall, true, false));
            // Self powers are drawn on himself, shots start at a hand in front of him.
            Assert.AreEqual(PowerHandPlace.Chest, PowerHandLook.Of(CrystalPowerRules.CanalMend).Leave);
            Assert.AreEqual(PowerHandPlace.Eyes, PowerHandLook.Of(CrystalPowerRules.GlassSight).Leave);
            Assert.IsTrue(PowerHandLook.Shoots(PowerHandLook.Of(CrystalPowerRules.Sunbolt).Leave));
            Assert.IsTrue(PowerHandLook.Shoots(PowerHandLook.Of(CrystalPowerRules.NullDart).Leave));
            Assert.IsTrue(PowerHandLook.Shoots(PowerHandLook.Of(CrystalPowerRules.StaticLance).Leave));
            Assert.IsFalse(PowerHandLook.Shoots(PowerHandLook.Of(CrystalPowerRules.CanalMend).Leave));
        }

        [Test]
        public void TheGatherNeverMakesAPowerLate()
        {
            for (int i = 0; i < PowerHandLook.Count; i++)
            {
                float g = PowerHandLook.Gather(i, false, false);
                Assert.LessOrEqual(g, 0.12f, "power " + i);
                Assert.IsTrue(g == 0f || g >= 0.10f, "power " + i + " gathers too short to be seen");
                Assert.AreEqual(0f, PowerHandLook.Gather(i, true, false), "no gather in a vehicle");
                Assert.AreEqual(0f, PowerHandLook.Gather(i, false, true), "no gather for a caught attack's free cast");
                PowerKind k = CrystalPowerRules.KindOf(i);
                if (k == PowerKind.Guard || k == PowerKind.Move) Assert.AreEqual(0f, g, "a power that saves his life acts at once: " + i);
            }
            Assert.AreEqual(0f, PowerHandLook.Gather(CrystalPowerRules.ShardGaze, false, false), "the held beam starts at once");
            Assert.AreEqual(0f, PowerHandLook.Gather(-1, false, false));
            Assert.AreEqual(0f, PowerHandLook.Gather(99, false, false));
        }

        [Test]
        public void CrowdPowersGrowInABreach()
        {
            for (int i = 0; i < PowerHandLook.Count; i++)
            {
                float plain = PowerHandLook.EchoSize(i, false, false), breach = PowerHandLook.EchoSize(i, true, false);
                Assert.GreaterOrEqual(plain, 0.4f, "an echo hand reads from four metres: " + i);
                Assert.LessOrEqual(breach, 5f, "power " + i);
                if (PowerHandLook.ForCrowd(i)) Assert.AreEqual(plain * PowerHandLook.BreachSize, breach, 0.0001f);
                else Assert.AreEqual(plain, breach, 0.0001f);
                Assert.Less(PowerHandLook.EchoSize(i, false, true), plain, "reduced effects make it smaller");
                Assert.GreaterOrEqual(PowerHandLook.EchoCount(i, true, true), 1);
            }
            Assert.IsTrue(PowerHandLook.ForCrowd(CrystalPowerRules.Cinderfall));
            Assert.IsTrue(PowerHandLook.ForCrowd(CrystalPowerRules.ShardfallGarden));
            Assert.IsFalse(PowerHandLook.ForCrowd(CrystalPowerRules.NullDart));
            Assert.AreEqual(5, PowerHandLook.EchoCount(CrystalPowerRules.EmberChain, true, false));
            Assert.AreEqual(3, PowerHandLook.EchoCount(CrystalPowerRules.EmberChain, true, true));
        }

        [Test]
        public void ThePowerHandPlacesWhereTheHandIs()
        {
            Vector3 feet = new Vector3(10f, 2f, -4f), chest = feet + Vector3.up * 1.3f, forward = Vector3.forward, right = Vector3.right;
            for (int i = 0; i < PowerHandLook.Count; i++)
            {
                PowerHandLookRow r = PowerHandLook.Of(i);
                Vector3 at = PowerHandLook.LeavePoint(r.Leave, r.Side, feet, chest, forward, right);
                Assert.LessOrEqual((at - chest).magnitude, 1.5f, "an arm is not longer than this: " + i);
                if (PowerHandLook.Shoots(r.Leave))
                {
                    Assert.Greater(at.z - chest.z, 0.5f, "a shot starts in front of him: " + i);
                    Assert.LessOrEqual((at - chest).magnitude, 0.8f, "and within his reach: " + i);
                }
                if (r.Leave == PowerHandPlace.Ground) Assert.Less(at.y, feet.y + 0.2f, "pressed into the ground");
                if (r.Leave == PowerHandPlace.Raised) Assert.Greater(at.y, chest.y + 0.5f, "held up");
                if (r.Side == PowerHandSide.Right && r.Leave == PowerHandPlace.Palm) Assert.Greater(at.x, chest.x);
                if (r.Side == PowerHandSide.Both) Assert.AreEqual(chest.x, at.x, 0.0001f, "both hands: the middle");
            }
        }
    }
}
