using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The tables and the drawing of the twelve named gauntlets (pure maths, no engine).</summary>
    public class LookArmNamedTests
    {
        [Test]
        public void EveryNamedOneHasAHeadThreeSurfacesAndLivePoints()
        {
            for (int i = 0; i < LookArmNamedRules.Count; i++)
            {
                Assert.IsTrue(LookArmNamedRules.Valid(i));
                Assert.GreaterOrEqual(LookArmNamedRules.Heads(i).Length, 1, "heads " + i);
                Assert.AreEqual("named_" + i, LookArmNamedRules.Heads(i)[0].Part);
                Assert.LessOrEqual(LookArmNamedRules.Slots(i).Length, 3, "at most three materials " + i);
                Assert.GreaterOrEqual(LookArmNamedRules.Hidden(i).Length, 1, "replaces something " + i);
                Assert.GreaterOrEqual(LookArmNamedRules.LivePoints(i).Length, 2, "lives " + i);
                Assert.LessOrEqual(LookArmNamedRules.LivePoints(i).Length, 16);
            }
            Assert.IsFalse(LookArmNamedRules.Valid(-1));
            Assert.IsFalse(LookArmNamedRules.Valid(12));
        }

        [Test]
        public void HeadsGrowWhereTheWeaponOfTheFormGrows()
        {
            for (int i = 0; i < LookArmNamedRules.Count; i++)
            {
                NamedHead h = LookArmNamedRules.Heads(i)[0];
                ArmPiece[] pieces = LookArmRules.Pieces((ArmKind)i);
                bool same = false;
                for (int p = 0; p < pieces.Length; p++)
                    if (pieces[p].Bone == h.Bone && (pieces[p].At - h.At).magnitude < 0.03f) same = true;
                Assert.IsTrue(same, "named " + i + " hangs where a piece of its form hangs");
                Assert.AreEqual(Vector3.zero, LookArmNamedRules.Size(h, 0f));
                Assert.AreEqual(1f, LookArmNamedRules.Size(h, 1f).y, 1e-4f);
            }
        }

        [Test]
        public void FlashesAreShortAndStandingThingsLastAsLongAsAsked()
        {
            for (int i = 0; i < LookArmNamedRules.Count; i++)
            {
                float s = LookArmNamedRules.RuleSeconds(i, 3f);
                if (LookArmNamedRules.Stands(i)) Assert.AreEqual(3f, s, 1e-4f, "standing " + i);
                else Assert.LessOrEqual(s, 0.35f, "flash " + i);
                Assert.Greater(LookArmNamedRules.RuleSeconds(i, 0f), 0f);
            }
            Assert.AreEqual(0f, LookArmNamedRules.RuleSeconds(-1, 2f));
            Assert.IsTrue(LookArmNamedRules.Stands(2) && LookArmNamedRules.Stands(7) && LookArmNamedRules.Stands(8) && LookArmNamedRules.Stands(11));
        }

        [Test]
        public void TheRowOfTwelveIsCentredAndEvenlySpaced()
        {
            Assert.AreEqual(1.4f, (LookArmNamedRules.ShowOffset(5, 12) - LookArmNamedRules.ShowOffset(4, 12)).magnitude, 1e-4f);
            Assert.AreEqual(0f, (LookArmNamedRules.ShowOffset(0, 12) + LookArmNamedRules.ShowOffset(11, 12)).magnitude, 1e-4f);
        }

        [Test]
        public void EveryRuleDrawsLightWithDarkBesideItAndNeverOverfills()
        {
            NamedPen pen = new NamedPen(2600, 1300);
            for (int i = 0; i < LookArmNamedRules.Count; i++)
            {
                float life = LookArmNamedRules.RuleSeconds(i, 0f);
                pen.Begin(new Vector3(0f, 2f, -6f), Vector3.right, Vector3.up);
                LookArmNamedFx.Rule(pen, i, new Vector3(0f, 1f, 0f), Vector3.forward, 4f, life * 0.5f, life, 7 + i);
                Assert.Greater(pen.Ln, 0, "light " + i);
                Assert.Greater(pen.Dn, 0, "dark " + i);
                Assert.AreEqual(0, pen.Dropped, "table too small " + i);
                for (int v = 0; v < pen.Ln; v++) Assert.IsFalse(float.IsNaN(pen.Lv[v].x + pen.Lv[v].y + pen.Lv[v].z), "NaN " + i);
                pen.Begin(Vector3.zero, Vector3.right, Vector3.up);
                LookArmNamedFx.Rule(pen, i, Vector3.zero, Vector3.forward, 4f, life + 0.01f, life, 1);
                Assert.AreEqual(0, pen.Ln + pen.Dn, "gone after its time " + i);
            }
        }

        [Test]
        public void EveryCrystalLives()
        {
            NamedPen pen = new NamedPen(400, 400);
            Vector3[] pts = new Vector3[16];
            for (int i = 0; i < LookArmNamedRules.Count; i++)
            {
                Vector3[] src = LookArmNamedRules.LivePoints(i);
                for (int k = 0; k < src.Length; k++) pts[k] = src[k];
                int drawn = 0;
                for (int f = 0; f < 8; f++)
                {
                    pen.Begin(new Vector3(0f, 0f, -3f), Vector3.right, Vector3.up);
                    LookArmNamedFx.Live(pen, i, pts, src.Length, f * 0.37f, 1f);
                    drawn += pen.Ln + pen.Dn;
                }
                Assert.Greater(drawn, 0, "live " + i);
                Assert.AreEqual(0, pen.Dropped);
            }
        }
    }
}
