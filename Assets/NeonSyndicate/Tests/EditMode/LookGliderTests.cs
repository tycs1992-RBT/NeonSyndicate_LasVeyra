using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// The four crystal gliders: the rules table, every file readable and inside its triangle budget, every glider inside
    /// the size of its bike, and a saddle, two foot blades and two horn grips exactly where the game puts the rider.
    /// </summary>
    public class LookGliderTests
    {
        private static readonly string[] Bikes = { VehicleDb.SportBikeName, VehicleDb.CruiserBikeName, VehicleDb.CourierBikeName, VehicleDb.PoliceBikeName };
        private static readonly Vector3[] Pegs = { new Vector3(0.22f, 0.44f, -0.06f), new Vector3(0.28f, 0.40f, 0.25f), new Vector3(0.21f, 0.44f, -0.05f), new Vector3(0.22f, 0.44f, -0.06f) };

        private static string PartOf(VehicleDef d)
        {
            return LookGliderRules.Part(d.Name == VehicleDb.CruiserBikeName, d.Name == VehicleDb.CourierBikeName, d.PoliceUnit);
        }

        /// <summary>The points of every level of a part (x right, y up, z forward) and its triangle counts.</summary>
        private static List<Vector3[]> Load(string name, List<int> triangles)
        {
            string file = Path.Combine(Application.dataPath, "NeonSyndicate/Resources/Look/Kit/" + name + ".bytes");
            Assert.IsTrue(File.Exists(file), file);
            Assert.Less(new FileInfo(file).Length, 1000000L, name);
            List<Vector3[]> levels = new List<Vector3[]>();
            using (BinaryReader r = new BinaryReader(File.OpenRead(file)))
            {
                r.ReadInt32();
                int count = r.ReadInt32();
                for (int l = 0; l < count; l++)
                {
                    int points = r.ReadInt32(), slots = r.ReadInt32(), indices = 0;
                    for (int s = 0; s < slots; s++)
                    {
                        int length = r.ReadInt32();
                        Assert.IsNotEmpty(Encoding.ASCII.GetString(r.ReadBytes(length)));
                        r.ReadInt32();
                        indices += r.ReadInt32();
                    }
                    Vector3[] p = new Vector3[points];
                    for (int i = 0; i < points; i++)
                    {
                        p[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                        r.ReadBytes(12);
                    }
                    r.ReadBytes(indices * 4);
                    levels.Add(p);
                    triangles.Add(indices / 3);
                }
            }
            return levels;
        }

        private static bool Near(Vector3[] points, Vector3 at, float flat, float below, float above)
        {
            foreach (Vector3 p in points)
                if (Mathf.Abs(p.x - at.x) <= flat && Mathf.Abs(p.z - at.z) <= flat && p.y >= at.y - below && p.y <= at.y + above) return true;
            return false;
        }

        [Test]
        public void TheRulesNameFourGlidersAndTheHornsEndInTheHands()
        {
            Assert.AreEqual(4, LookGliderRules.Parts.Length);
            Assert.AreEqual("glider_racer", LookGliderRules.Part(false, false, false));
            Assert.AreEqual("glider_hauler", LookGliderRules.Part(true, false, false));
            Assert.AreEqual("glider_courier", LookGliderRules.Part(false, true, false));
            Assert.AreEqual("glider_warden", LookGliderRules.Part(false, false, true));
            Assert.AreEqual("bike_cruiser", LookGliderRules.Old(true, false));
            Assert.AreEqual("bike_courier", LookGliderRules.Old(false, true));
            Assert.AreEqual("bike_sport", LookGliderRules.Old(false, false));
            Assert.IsTrue(LookGliderRules.IsGlider("glider_racer"));
            Assert.IsFalse(LookGliderRules.IsGlider("bike_sport"));
            Assert.IsFalse(LookGliderRules.IsGlider(null));
            Assert.Greater(LookGliderRules.Budget(0), LookGliderRules.Budget(1));
            Assert.Greater(LookGliderRules.Budget(1), LookGliderRules.Budget(2));
            Assert.Greater(LookGliderRules.MiddleBelow, LookGliderRules.FarBelow);
            Assert.Greater(LookGliderRules.FarBelow, LookGliderRules.GoneBelow);
            Assert.Greater(LookGliderRules.HornRadius(0f), LookGliderRules.HornRadius(1f));
            foreach (float sweep in new[] { 0f, 0.04f, 0.16f })
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    const float half = 0.36f;
                    Vector3 root = LookGliderRules.Horn(0f, side, half, sweep), end = LookGliderRules.Horn(1f, side, half, sweep);
                    Vector3 hand = new Vector3(side * (half - 0.05f), 0.06f, -sweep);
                    Assert.AreEqual(0f, (end - new Vector3(side * (half - LookGliderRules.GripLength), LookGliderRules.GripRise, -sweep)).magnitude, 0.0005f);
                    Assert.AreEqual(end.y, hand.y, 0.0005f, "the grip runs level through the hand");
                    Assert.Less(Mathf.Abs(end.x), Mathf.Abs(hand.x), "the hand sits on the leather grip, past the end of the horn");
                    Assert.Greater(root.z, hand.z + 0.1f, "the horn grows from the neck ahead of the hand");
                    Assert.Less(root.y, hand.y, "and from below it");
                    for (int i = 0; i <= 20; i++)
                    {
                        Vector3 p = LookGliderRules.Horn(i / 20f, side, half, sweep);
                        Assert.Greater(p.x * side, 0.05f, "a horn stays on its own side");
                        Assert.Less(Mathf.Abs(p.x), half + 0.02f);
                        Assert.Less(p.y, 0.12f);
                    }
                }
            }
        }

        [Test]
        public void EveryGliderIsReadableAndKeepsItsBudget()
        {
            foreach (string name in LookGliderRules.Parts)
            {
                List<int> triangles = new List<int>();
                List<Vector3[]> levels = Load(name, triangles);
                Assert.AreEqual(3, levels.Count, name + " has three levels");
                for (int l = 0; l < 3; l++)
                {
                    Assert.LessOrEqual(triangles[l], LookGliderRules.Budget(l), name + " level " + l);
                    Assert.Greater(triangles[l], l == 0 ? 2500 : l == 1 ? 500 : 100, name + " level " + l + " is not empty");
                    foreach (Vector3 p in levels[l])
                        Assert.IsFalse(float.IsNaN(p.x + p.y + p.z) || float.IsInfinity(p.x + p.y + p.z), name + " level " + l);
                }
            }
        }

        [Test]
        public void EveryGliderFitsItsBikeAndCarriesTheRiderWhereTheGameSeatsHim()
        {
            for (int n = 0; n < Bikes.Length; n++)
            {
                VehicleDef d = VehicleDb.Find(Bikes[n]);
                Assert.IsNotNull(d, Bikes[n]);
                List<Vector3[]> levels = Load(PartOf(d), new List<int>());
                for (int l = 0; l < levels.Count; l++)
                {
                    foreach (Vector3 p in levels[l])
                    {
                        Assert.LessOrEqual(Mathf.Abs(p.x), d.Width * 0.5f + 0.03f, d.Name + " is no wider than the bike");
                        Assert.LessOrEqual(Mathf.Abs(p.z), d.Length * 0.5f + 0.06f, d.Name + " is no longer than the bike");
                        Assert.LessOrEqual(p.y, d.Height, d.Name + " is no taller than the bike with its rider");
                        Assert.GreaterOrEqual(p.y, 0.12f, d.Name + " hovers as high as the bike did");
                    }
                }
                Vector3[] near = levels[0];
                Vector3 seat = BikeModels.RiderSeatLocal(d);
                Assert.IsTrue(Near(near, seat, 0.06f, 0.03f, 0.03f), d.Name + ": the saddle top is at the seat");
                Assert.IsFalse(Near(near, seat + Vector3.up * 0.16f, 0.05f, 0.11f, 0.2f), d.Name + ": nothing stands up through the rider");
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 foot = new Vector3(side * Pegs[n].x, Pegs[n].y, Pegs[n].z);
                    Assert.IsTrue(Near(near, foot, 0.07f, 0.03f, 0.02f), d.Name + ": a blade under the foot");
                    Assert.IsTrue(Near(levels[1], foot, 0.14f, 0.03f, 0.02f), d.Name + ": the blade is still there in the middle distance");
                }
            }
        }
    }
}
