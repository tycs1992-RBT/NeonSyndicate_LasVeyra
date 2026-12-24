using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The pure plan of the Underheart's stone dressing: spacing, headroom, doorways and the words on the signs.</summary>
    public class UnderheartStoneTests
    {
        private static UhCell Room(float sx, float sz, float height, bool vehicle = false)
        {
            return new UhCell { Index = 3, Id = "t", Region = "service_level", Kind = UhCellKind.Room, Theme = UhTheme.Service, X0 = 0f, Z0 = 0f, X1 = sx, Z1 = sz, FloorLo = -4f, FloorHi = -4f, Height = height, Vehicle = vehicle };
        }

        /// <summary>The lowest point of a rib block over the floor.</summary>
        private static float Underside(UhStonePlace p, float floor)
        {
            float a = Mathf.Abs(p.Pitch) * Mathf.Deg2Rad;
            return p.Pos.y - floor - (p.Scale.z * 0.5f * Mathf.Sin(a) + p.Scale.y * 0.5f * Mathf.Cos(a));
        }

        private static IEnumerable<UhCell> Dressed(UnderheartLayout l)
        {
            foreach (UhCell c in l.Cells)
                if (UnderheartStonePlan.StyleOf(c.Region, c.Theme) != null && c.Kind != UhCellKind.Cut && !c.OpenTop) yield return c;
        }

        [Test]
        public void SevenRegionsHaveSevenStyles()
        {
            string[] ids = { "service_level", "lantern_refuge", "ember_canals", "pyre_gardens", "crucible_workshops", "ash_reliquary", "foundry_crown" };
            HashSet<UhRibShape> shapes = new HashSet<UhRibShape>();
            foreach (string id in ids)
            {
                UhStoneStyle s = UnderheartStonePlan.StyleOf(id, UhTheme.Portal);
                Assert.IsNotNull(s, id);
                Assert.IsTrue(shapes.Add(s.Shape), "rib shape used twice: " + id);
                Assert.That(s.Bay, Is.InRange(5f, 7f));
            }
            Assert.IsNull(UnderheartStonePlan.StyleOf("", UhTheme.Portal));
        }

        [Test]
        public void EveryRoomGetsRibsPillarsBandsAndFloor()
        {
            for (int i = 0; i < UnderheartStonePlan.StyleCount; i++)
            {
                List<UhStonePlace> p = UnderheartStonePlan.Plan(Room(18f, 9f, 5f), new List<UhStoneOpening>(), UnderheartStonePlan.Style(i), null);
                foreach (UhStonePart part in new[] { UhStonePart.Base, UhStonePart.Shaft, UhStonePart.Cap, UhStonePart.Rib, UhStonePart.Plinth, UhStonePart.Cornice, UhStonePart.Border })
                    Assert.IsTrue(p.Exists(x => x.Part == part), part + " missing in style " + i);
            }
        }

        [Test]
        public void RibsKeepHeadroom()
        {
            float[] heights = { 2.4f, 2.8f, 3.2f, 4f, 6f, 14f };
            for (int i = 0; i < UnderheartStonePlan.StyleCount; i++)
                foreach (float h in heights)
                    foreach (bool vehicle in new[] { false, true })
                    {
                        UhCell c = Room(24f, 11f, h, vehicle);
                        float low = vehicle ? Mathf.Min(UnderheartStonePlan.VehicleClear, h - 0.95f) : 2.5f;
                        foreach (UhStonePlace p in UnderheartStonePlan.Plan(c, new List<UhStoneOpening>(), UnderheartStonePlan.Style(i), null))
                        {
                            if (p.Part == UhStonePart.Rib) Assert.GreaterOrEqual(Underside(p, c.FloorLo), low, "style " + i + " height " + h);
                            if (p.Part == UhStonePart.Boss) Assert.GreaterOrEqual(p.Pos.y - c.FloorLo - p.Scale.y * 0.95f, 2.5f);
                            Assert.LessOrEqual(p.Pos.y, c.FloorLo + h + 0.001f);
                        }
                    }
        }

        [Test]
        public void NothingStandsInADoorway()
        {
            UhCell c = Room(20f, 8f, 4.5f);
            List<UhStoneOpening> open = new List<UhStoneOpening>
            {
                new UhStoneOpening { Wall = 0, U0 = 8.5f, U1 = 11.5f, Y0 = -4f, Top = -1.2f },
                new UhStoneOpening { Wall = 3, U0 = 2.5f, U1 = 5.5f, Y0 = -4f, Top = -1f }
            };
            for (int i = 0; i < UnderheartStonePlan.StyleCount; i++)
            {
                List<UhStonePlace> plan = UnderheartStonePlan.Plan(c, open, UnderheartStonePlan.Style(i), null);
                Assert.IsTrue(plan.Exists(x => x.Part == UhStonePart.Jamb) && plan.Exists(x => x.Part == UhStonePart.Lintel) && plan.Exists(x => x.Part == UhStonePart.Key));
                foreach (UhStonePlace p in plan)
                {
                    if (p.Wall < 0) continue;
                    foreach (UhStoneOpening o in open)
                    {
                        if (o.Wall != p.Wall) continue;
                        bool inside = p.U > o.U0 - 0.01f && p.U < o.U1 + 0.01f;
                        if (p.Part == UhStonePart.Lintel || p.Part == UhStonePart.Key) Assert.GreaterOrEqual(p.Pos.y, o.Top - 0.001f);
                        else if (p.Part == UhStonePart.Cornice) Assert.IsFalse(inside && p.Pos.y < o.Top, "cornice in a doorway");
                        else if (p.Part != UhStonePart.Cap) Assert.IsFalse(inside, p.Part + " in a doorway, style " + i);
                    }
                }
            }
        }

        [Test]
        public void NoWallOfTheRealLayoutsIsBareForMoreThanSevenMetres()
        {
            for (int v = 0; v < UnderheartLayout.VariantCount; v++)
            {
                UnderheartLayout l = UnderheartLayout.Create(v);
                foreach (UhCell c in Dressed(l))
                {
                    if (c.Sloped || c.Kind == UhCellKind.Stair || c.Kind == UhCellKind.Ledge || c.Width < 2.4f) continue;
                    UhStoneStyle s = UnderheartStonePlan.StyleOf(c.Region, c.Theme);
                    List<UhStoneOpening> open = UnderheartStonePlan.Openings(c, l.Portals);
                    List<UhStonePlace> plan = UnderheartStonePlan.Plan(c, open, s, null);
                    for (int wall = 0; wall < 4; wall++)
                    {
                        List<float> marks = new List<float> { UnderheartStonePlan.Lo(c, wall), UnderheartStonePlan.Hi(c, wall) };
                        foreach (UhStonePlace p in plan)
                            if (p.Wall == wall && (p.Part == UhStonePart.Shaft || p.Part == UhStonePart.Niche || p.Part == UhStonePart.Vein || p.Part == UhStonePart.Jamb || p.Part == UhStonePart.Lintel)) marks.Add(p.U);
                        foreach (UhStoneOpening o in open) if (o.Wall == wall) { marks.Add(o.U0); marks.Add(o.U1); }
                        marks.Sort();
                        for (int i = 1; i < marks.Count; i++)
                        {
                            // A doorway itself is no bare wall.
                            float mid = (marks[i] + marks[i - 1]) * 0.5f;
                            bool doorway = false;
                            foreach (UhStoneOpening o in open) if (o.Wall == wall && mid > o.U0 && mid < o.U1) doorway = true;
                            if (!doorway) Assert.LessOrEqual(marks[i] - marks[i - 1], 7.0f, "variant " + v + " cell " + c.Id + " wall " + wall);
                        }
                    }
                }
            }
        }

        [Test]
        public void ThePlanIsTheSameEveryTime()
        {
            UnderheartLayout l = UnderheartLayout.Create(0);
            foreach (UhCell c in Dressed(l))
            {
                UhStoneStyle s = UnderheartStonePlan.StyleOf(c.Region, c.Theme);
                List<UhStonePlace> a = UnderheartStonePlan.Plan(c, UnderheartStonePlan.Openings(c, l.Portals), s, null), b = UnderheartStonePlan.Plan(c, UnderheartStonePlan.Openings(c, l.Portals), s, null);
                Assert.AreEqual(a.Count, b.Count);
                for (int i = 0; i < a.Count; i++) { Assert.AreEqual(a[i].Part, b[i].Part); Assert.AreEqual(a[i].Pos, b[i].Pos); }
                foreach (UhStonePlace p in a) Assert.IsTrue(c.ContainsXZ(p.Pos.x, p.Pos.z, 0.4f), c.Id + " " + p.Part + " outside its cell");
            }
        }

        [Test]
        public void LampsHangOnlyWhereThereIsHeadroom()
        {
            UhCell c = Room(12f, 8f, 5f);
            List<UhStonePlace> hung = UnderheartStonePlan.Lamp(c, new Vector3(6f, -0.2f, 4f));
            Assert.AreEqual(UhStonePart.Lamp, hung[0].Part);
            Assert.GreaterOrEqual(hung[0].Pos.y - 0.45f, c.FloorLo + 2.5f);
            Assert.AreEqual(0, UnderheartStonePlan.Lamp(c, new Vector3(6f, -2.5f, 4f)).Count, "a light at head height is no hanging lamp");
            Assert.AreEqual(0, UnderheartStonePlan.Lamp(Room(12f, 8f, 2.8f), new Vector3(6f, -1.4f, 4f)).Count);
        }

        [Test]
        public void SignsKeepTheirMeaningAndUnknownTextsStay()
        {
            Assert.AreEqual("CONTRACT STONE", UnderheartStonePlan.Words("CONTRACT BOARD"));
            Assert.AreEqual("THE FOUNDRY CROWN", UnderheartStonePlan.Words("THE FOUNDRY CROWN"));
            Assert.IsTrue(UnderheartStonePlan.Words("LANTERN REFUGE  SAFE GROUND").StartsWith("LANTERN REFUGE"));
            Assert.AreEqual("", UnderheartStonePlan.Words(null));
        }
    }
}
