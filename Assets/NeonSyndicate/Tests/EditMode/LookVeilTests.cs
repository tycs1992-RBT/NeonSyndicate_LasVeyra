using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The rules of the richer Inner World: islands, beat, streams of light, echoes, whispers and the broken moon.</summary>
    public sealed class LookVeilTests
    {
        [Test]
        public void SlowerMachinesGetLess()
        {
            LookVeilRules.Amount last = LookVeilRules.For(0, false);
            Assert.That(last.Islands, Is.GreaterThan(0));
            for (int p = 1; p < 4; p++)
            {
                LookVeilRules.Amount a = LookVeilRules.For(p, false), calm = LookVeilRules.For(p, true);
                Assert.That(a.Islands, Is.GreaterThanOrEqualTo(last.Islands));
                Assert.That(a.WallCrystals, Is.GreaterThanOrEqualTo(last.WallCrystals));
                Assert.That(calm.WallCrystals, Is.LessThan(a.WallCrystals));
                Assert.That(calm.Echoes, Is.LessThanOrEqualTo(1));
                Assert.That(a.Streams, Is.LessThanOrEqualTo(2));
                last = a;
            }
        }

        [Test]
        public void IslandsHangHighAndNeverTouch()
        {
            List<LookVeilRules.Island> all = new List<LookVeilRules.Island>();
            for (int x = -12; x < 12; x++)
                for (int z = -12; z < 12; z++)
                {
                    LookVeilRules.Island i, again;
                    if (!LookVeilRules.IslandAt(x, z, out i)) continue;
                    Assert.That(LookVeilRules.IslandAt(x, z, out again) && again.Home == i.Home, Is.True, "always the same");
                    Assert.That(i.Width, Is.InRange(5f, 14f));
                    Assert.That(i.Kind, Is.InRange(0, 2));
                    all.Add(i);
                }
            Assert.That(all.Count, Is.InRange(250, 450), "of 576 cells");
            for (float t = 0f; t < 900f; t += 90f)
                for (int i = 0; i < all.Count; i++)
                {
                    Vector3 at = LookVeilRules.IslandPlace(all[i], t);
                    Assert.That(at.y - all[i].Width * LookVeilRules.IslandDeep, Is.GreaterThan(13f), "free air above the street");
                    for (int k = i + 1; k < all.Count; k++)
                        Assert.That(MathUtil.FlatDistance(at, LookVeilRules.IslandPlace(all[k], t)), Is.GreaterThan((all[i].Width + all[k].Width) * 0.5f));
                }
        }

        [Test]
        public void IslandsClearTheRoofsOrStayAway()
        {
            LookVeilRules.Island i = new LookVeilRules.Island { Home = new Vector3(0f, 45f, 0f), Width = 10f };
            Assert.That(LookVeilRules.Lift(i, 0f), Is.EqualTo(0f));
            float lift = LookVeilRules.Lift(i, 40f);
            Assert.That(45f + lift - 10f * LookVeilRules.IslandDeep, Is.GreaterThan(43f));
            Assert.That(LookVeilRules.Lift(i, 95f), Is.LessThan(0f), "a tower stands there");
        }

        [Test]
        public void TheBeatKnocksTwiceAndRests()
        {
            Assert.That(LookVeilRules.Beat(0f), Is.LessThan(0.05f));
            Assert.That(LookVeilRules.Beat(0.07f), Is.GreaterThan(0.98f));
            Assert.That(LookVeilRules.Beat(0.30f), Is.InRange(0.5f, 0.7f));
            Assert.That(LookVeilRules.Beat(0.22f), Is.LessThan(LookVeilRules.Beat(0.30f)));
            Assert.That(LookVeilRules.Beat(0.95f), Is.LessThan(0.05f));
            for (float p = 0f; p < 1f; p += 0.001f) Assert.That(Mathf.Abs(LookVeilRules.Beat(p + 0.001f) - LookVeilRules.Beat(p)), Is.LessThan(0.05f), "smooth at " + p);
            Assert.That(LookVeilRules.Beats(4f), Is.GreaterThan(LookVeilRules.Beats(2f)));
            Assert.That(LookVeilRules.Beats(0f), Is.GreaterThan(0.1f));
            Assert.That(LookVeilRules.Beats(50f), Is.LessThan(2f), "never a flicker");
            Assert.That(LookVeilRules.Glow(1f, 0.05f), Is.GreaterThan(LookVeilRules.Glow(1f, 1f)));
        }

        [Test]
        public void StreamsLeadToTheQuestAndTheNearestRifts()
        {
            List<LookVeilRules.Lead> l = new List<LookVeilRules.Lead>();
            List<Vector3> rifts = new List<Vector3> { new Vector3(200f, 0f, 0f), new Vector3(60f, 0f, 0f), new Vector3(900f, 0f, 0f) };
            LookVeilRules.Leads(Vector3.zero, true, new Vector3(0f, 0f, 300f), rifts, 2, l);
            Assert.That(l.Count, Is.EqualTo(2));
            Assert.That(l[0].Kind, Is.EqualTo(LookVeilRules.Goal.Quest));
            Assert.That(l[1].At.x, Is.EqualTo(60f));
            LookVeilRules.Leads(Vector3.zero, true, new Vector3(62f, 0f, 1f), rifts, 2, l);
            Assert.That(l[1].At.x, Is.EqualTo(200f), "no two streams to one place");
            LookVeilRules.Leads(Vector3.zero, false, Vector3.zero, rifts, 3, l);
            Assert.That(l.Count, Is.EqualTo(2), "a rift that is too far has no stream");
            Assert.That(LookVeilRules.LeadFade(3f), Is.EqualTo(0f));
            Assert.That(LookVeilRules.LeadFade(60f), Is.EqualTo(1f));
        }

        [Test]
        public void PointsFollowTheRoadFromThePlayerOn()
        {
            Vector3[] eight = new Vector3[8];
            List<Vector3> room = new List<Vector3>();
            float left;
            List<Vector3> way = new List<Vector3> { new Vector3(-40f, 0f, 0f), new Vector3(30f, 0f, 0f), new Vector3(30f, 0f, 200f) };
            float length = LookVeilRules.Points(new Vector3(0f, 0f, 2f), way, new Vector3(35f, 0f, 200f), room, eight, out left);
            Assert.That(length, Is.EqualTo(LookVeilRules.StreamLong).Within(0.01f));
            Assert.That(length + left, Is.InRange(228f, 240f));
            Assert.That(eight[0], Is.EqualTo(new Vector3(0f, 0f, 2f)));
            for (int i = 1; i < 8; i++)
            {
                Assert.That(eight[i].x, Is.GreaterThanOrEqualTo(eight[i - 1].x - 0.01f), "never back");
                Assert.That(MathUtil.FlatDistance(eight[i], eight[i - 1]), Is.LessThan(length / 7f + 0.1f));
            }
            Assert.That(eight[7].z, Is.GreaterThan(40f), "it turns the corner");
            // Without a road it is a straight line that ends at the goal.
            length = LookVeilRules.Points(Vector3.zero, null, new Vector3(0f, 0f, 40f), room, eight, out left);
            Assert.That(length, Is.EqualTo(40f).Within(0.01f));
            Assert.That(left, Is.EqualTo(0f).Within(0.01f));
            Assert.That(MathUtil.FlatDistance(eight[7], new Vector3(0f, 0f, 40f)), Is.LessThan(0.05f));
            // An old route far away is not used.
            LookVeilRules.Points(new Vector3(0f, 0f, -500f), way, new Vector3(0f, 0f, -400f), room, eight, out left);
            Assert.That(eight[7].x, Is.EqualTo(0f).Within(0.01f));
        }

        [Test]
        public void EchoesFadeInOutAndWhenDisturbed()
        {
            foreach (LookVeilRules.EchoKind k in System.Enum.GetValues(typeof(LookVeilRules.EchoKind)))
            {
                float life = LookVeilRules.EchoLife(k);
                Assert.That(LookVeilRules.EchoFade(0f, life, -1f), Is.EqualTo(0f));
                Assert.That(LookVeilRules.EchoFade(life * 0.5f, life, -1f), Is.EqualTo(1f));
                Assert.That(LookVeilRules.EchoFade(life, life, -1f), Is.EqualTo(0f));
                Assert.That(LookVeilRules.EchoFade(life * 0.5f, life, 0.9f), Is.EqualTo(0f));
            }
        }

        [Test]
        public void WhispersAreShortAndDoNotRepeat()
        {
            int heard = 0;
            for (int i = 0; i < LookVeilRules.Whispers.Length; i++)
            {
                int next = LookVeilRules.NextWhisper(heard, 0.37f * i % 1f);
                Assert.That(heard & (1 << next), Is.EqualTo(0));
                heard |= 1 << next;
            }
            Assert.That(LookVeilRules.NextWhisper(heard, 0.99f), Is.InRange(0, LookVeilRules.Whispers.Length - 1));
            foreach (string s in LookVeilRules.Whispers) Assert.That(s.Length, Is.InRange(10, 48));
            Assert.That(LookVeilRules.WhisperAlpha(0f), Is.EqualTo(0f));
            Assert.That(LookVeilRules.WhisperAlpha(2.5f), Is.EqualTo(1f));
            Assert.That(LookVeilRules.WhisperWait(0, 1f), Is.LessThan(LookVeilRules.WhisperWait(1, 0f)));
        }

        [Test]
        public void TheMoonIsWholeOnOneSideAndBrokenOnTheOther()
        {
            Assert.That(LookVeilMoon.PieceOf(new Vector3(-1f, 0f, 0f)), Is.EqualTo(0));
            Assert.That(LookVeilMoon.PieceOf(new Vector3(0.7f, 0.65f, 0.1f).normalized), Is.Not.EqualTo(0));
            LookVeilMoon.Data moon = LookVeilMoon.Make();
            List<Vector3> v = moon.Points, n = moon.Normals;
            List<int> t = moon.Triangles;
            Assert.That(v.Count, Is.InRange(8000, 65000));
            Assert.That(n.Count == v.Count && moon.Marks.Count == v.Count, Is.True);
            float far = 0f;
            for (int i = 0; i < v.Count; i++)
            {
                Assert.That(float.IsNaN(v[i].x + v[i].y + v[i].z + n[i].x + n[i].y + n[i].z), Is.False);
                far = Mathf.Max(far, v[i].magnitude);
            }
            Assert.That(far, Is.InRange(1.5f, 3f));
            foreach (int i in t) Assert.That(i, Is.InRange(0, v.Count - 1));
        }

        [Test]
        public void TheWhisperIsAClip()
        {
            float[] s = LookVeilSounds.Samples();
            float top = 0f;
            foreach (float x in s) { Assert.That(float.IsNaN(x), Is.False); top = Mathf.Max(top, Mathf.Abs(x)); }
            Assert.That(top, Is.InRange(0.3f, 0.9f));
            Assert.That(Mathf.Abs(s[s.Length - 1]), Is.LessThan(0.01f));
        }

        [Test]
        public void CrystalsGrowOnWallsOnly()
        {
            Assert.That(LookVeilRules.Wall(Vector3.right, 3f, 10f), Is.True);
            Assert.That(LookVeilRules.Wall(Vector3.up, 3f, 10f), Is.False);
            Assert.That(LookVeilRules.Wall(Vector3.right, 0.1f, 10f), Is.False);
            Assert.That(LookVeilRules.Wall(Vector3.right, 3f, 1f), Is.False, "not in the player's face");
        }
    }
}
