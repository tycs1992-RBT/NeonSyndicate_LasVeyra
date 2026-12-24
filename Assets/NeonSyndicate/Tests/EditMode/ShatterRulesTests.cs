using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The rules of breaking crystal bodies: the tiers, the budgets, the four ways to break, stumps and sounds.</summary>
    public class ShatterRulesTests
    {
        private static readonly WarFamily[] All = { WarFamily.Ember, WarFamily.Storm, WarFamily.Void, WarFamily.Glass };

        [Test]
        public void ALoneFallAndEveryEliteGetTheFullShowWhileACopyIsFree()
        {
            Assert.AreEqual(ShatterTier.Full, ShatterRules.Tier(0, 5f, 0, 0, false), "a duel, or the last one standing");
            Assert.AreEqual(ShatterTier.Quick, ShatterRules.Tier(0, 5f, 0, 3, false), "one of a crowd");
            Assert.AreEqual(ShatterTier.Full, ShatterRules.Tier(1, 5f, 2, 8, false), "an elite in a crowd");
            Assert.AreEqual(ShatterTier.Full, ShatterRules.Tier(2, 5f, ShatterRules.FullCap - 1, 8, false));
            Assert.AreEqual(ShatterTier.Quick, ShatterRules.Tier(2, 5f, ShatterRules.FullCap, 8, false), "every copy is taken");
            Assert.AreEqual(ShatterTier.Quick, ShatterRules.Tier(0, 5f, ShatterRules.FullCap, 0, false));
        }

        [Test]
        public void FarAwayOrInARushItOnlyPops()
        {
            Assert.AreEqual(ShatterTier.Pop, ShatterRules.Tier(2, ShatterRules.PopMetres + 0.1f, 0, 0, false));
            Assert.AreNotEqual(ShatterTier.Pop, ShatterRules.Tier(0, ShatterRules.PopMetres, 0, 0, false));
            Assert.AreEqual(ShatterTier.Pop, ShatterRules.Tier(2, 3f, 0, ShatterRules.PopCrowd + 1, false));
            Assert.AreNotEqual(ShatterTier.Pop, ShatterRules.Tier(0, 3f, 0, ShatterRules.PopCrowd, false));
        }

        [Test]
        public void CalmerEffectsGiveWayEarlierAndThrowHalfThePieces()
        {
            Assert.AreEqual(ShatterTier.Pop, ShatterRules.Tier(0, 3f, 0, ShatterRules.PopCrowdCalm + 1, true));
            Assert.AreEqual(ShatterTier.Quick, ShatterRules.Tier(2, 3f, ShatterRules.FullCapCalm, 2, true));
            Assert.AreEqual(ShatterTier.Full, ShatterRules.Tier(2, 3f, ShatterRules.FullCapCalm, 2, false));
            ShatterTier[] tiers = { ShatterTier.Full, ShatterTier.Quick, ShatterTier.Pop };
            for (int i = 0; i < tiers.Length; i++) Assert.AreEqual(ShatterRules.Shards(tiers[i], false) / 2, ShatterRules.Shards(tiers[i], true));
            Assert.AreEqual(12, ShatterRules.Shards(ShatterTier.Quick, false));
            Assert.AreEqual(6, ShatterRules.Shards(ShatterTier.Pop, false));
        }

        [Test]
        public void FiftyFallsInTwoSecondsStayInsideThePool()
        {
            // Fifty fighters, eight of them elites, fall evenly within two seconds; a piece lives 1.1 s at most 1.4 s.
            float[] broke = new float[32];
            for (int i = 0; i < broke.Length; i++) broke[i] = -100f;
            float[] born = new float[4000];
            int pieces = 0, next = 0, worst = 0, full = 0;
            float[] fullUntil = new float[50];
            for (int k = 0; k < 50; k++)
            {
                float now = 10f + k * 0.04f;
                int busy = 0;
                for (int i = 0; i < full; i++) if (fullUntil[i] > now) busy++;
                ShatterTier tier = ShatterRules.Tier(k % 6 == 0 ? 1 : 0, 8f, busy, ShatterRules.Recent(broke, now, 1f), false);
                broke[next] = now;
                next = (next + 1) % broke.Length;
                if (tier == ShatterTier.Full) fullUntil[full++] = now + 0.47f;
                Assert.LessOrEqual(busy, ShatterRules.FullCap);
                float flies = now + (tier == ShatterTier.Full ? 0.47f : tier == ShatterTier.Quick ? ShatterRules.QuickStoneSeconds : 0f);
                for (int i = 0; i < ShatterRules.Shards(tier, false); i++) born[pieces++] = flies;
                int alive = 0;
                for (int i = 0; i < pieces; i++) if (born[i] <= now && now - born[i] < 1.4f) alive++;
                if (alive > worst) worst = alive;
            }
            Assert.LessOrEqual(worst, ShatterRules.ShardCap, "loose pieces alive at once");
            Assert.LessOrEqual(pieces, 50 * 30);
            Assert.AreEqual(7200, ShatterRules.ShardCap * ShatterRules.ShardTriangles, "the most triangles of loose pieces");
        }

        [Test]
        public void TheRankComesFromTheSizeTheCrewsUse()
        {
            Assert.AreEqual(0, ShatterRules.RankOf(1f));
            Assert.AreEqual(0, ShatterRules.RankOf(0.8f));
            Assert.AreEqual(1, ShatterRules.RankOf(1.2f));
            Assert.AreEqual(2, ShatterRules.RankOf(1.5f));
        }

        [Test]
        public void EveryFamilyBreaksAwayFromTheBlow()
        {
            Vector3 blow = new Vector3(1f, 0f, 0f);
            for (int f = 0; f < All.Length; f++)
            {
                Vector3 sum = Vector3.zero;
                for (int i = 0; i < 64; i++)
                {
                    float turn = i * 0.37f;
                    Vector3 away = new Vector3(Mathf.Cos(turn), Mathf.Sin(i * 1.3f) * 0.8f, Mathf.Sin(turn));
                    sum += ShatterRules.Launch(All[f], away, blow, 1f, ShatterRules.Roll(i, 1), ShatterRules.Roll(i, 2));
                }
                Assert.Greater(sum.x / 64f, 0.3f, All[f] + " moves with the blow");
                Assert.Less(Mathf.Abs(sum.z / 64f), 0.5f, All[f] + " does not drift sideways");
            }
        }

        [Test]
        public void EmberGoesUpStormStaysFlatVoidDropsAndGlassSlides()
        {
            Vector3 blow = new Vector3(0f, 0f, 1f), away = new Vector3(0.6f, 0.2f, 0.3f);
            float[] top = new float[4], far = new float[4], landed = new float[4], slid = new float[4];
            for (int f = 0; f < All.Length; f++)
            {
                Vector3 pos = new Vector3(0f, 1.2f, 0f), vel = ShatterRules.Launch(All[f], away, blow, 1f, 0.5f, 0.5f), at = pos;
                landed[f] = -1f;
                for (int i = 0; i < 140; i++)
                {
                    bool down = ShatterRules.Fly(All[f], ref pos, ref vel, 0f, 0.01f);
                    if (pos.y > top[f]) top[f] = pos.y;
                    if (down && landed[f] < 0f) { landed[f] = i * 0.01f; at = pos; }
                    Assert.GreaterOrEqual(pos.y, 0f, "nothing falls through the ground");
                }
                far[f] = Mathf.Sqrt(pos.x * pos.x + pos.z * pos.z);
                slid[f] = landed[f] < 0f ? 0f : (pos - at).magnitude;
            }
            Assert.Greater(top[0], 1.9f, "Ember rises above the body");
            Assert.Less(top[1], 1.35f, "Storm stays flat");
            Assert.Greater(far[1], 2f, "Storm flies far out");
            Assert.Less(top[2], 1.21f, "Void never rises");
            Assert.Less(far[2], 0.4f, "Void falls where it stood");
            Assert.Less(landed[2], 0.35f, "Void is down first");
            Assert.Greater(landed[2], 0f);
            Assert.Less(landed[2], landed[3]);
            Assert.Less(landed[3], landed[0], "Ember is in the air longest of the three that fall");
            Assert.Greater(slid[3], 0.5f, "a Glass pane slides on after it lands");
            Assert.Less(slid[2], 0.001f, "a Void block stays where it drops");
        }

        [Test]
        public void APieceComesToRest()
        {
            for (int f = 0; f < All.Length; f++)
            {
                Vector3 pos = new Vector3(0f, 1.2f, 0f), vel = ShatterRules.Launch(All[f], Vector3.right, Vector3.forward, 1.5f, 1f, 1f);
                for (int i = 0; i < 600; i++) ShatterRules.Fly(All[f], ref pos, ref vel, 0f, 0.0166f);
                Assert.Less(vel.magnitude, 0.6f, All[f].ToString());
                Assert.IsFalse(float.IsNaN(pos.x) || float.IsNaN(pos.y) || float.IsNaN(pos.z));
            }
            Vector3 p = Vector3.up, v = Vector3.zero;
            ShatterRules.Fly(WarFamily.Ember, ref p, ref v, 0f, 0f);
            Assert.AreEqual(1f, p.y, 1e-6f, "a paused game moves nothing");
            Assert.AreNotEqual(Vector3.zero, ShatterRules.Launch(WarFamily.Storm, Vector3.zero, Vector3.zero, 1f, 0f, 0f), "no blow and no side still gives a way");
        }

        [Test]
        public void AtMostFourVoicesStartInATenthOfASecond()
        {
            float[] last = new float[ShatterRules.VoiceCap];
            for (int i = 0; i < last.Length; i++) last[i] = -100f;
            int started = 0;
            for (int i = 0; i < 50; i++) if (ShatterRules.Allow(last, 5f + i * 0.002f, ShatterRules.VoiceWindow)) started++;
            Assert.AreEqual(4, started);
            Assert.IsTrue(ShatterRules.Allow(last, 5.11f, ShatterRules.VoiceWindow), "the window has passed for the first");
            // Fifty falls within two seconds: never more than four in any tenth.
            for (int i = 0; i < last.Length; i++) last[i] = -100f;
            float[] when = new float[200];
            int n = 0;
            for (int i = 0; i < 200; i++)
            {
                float now = 20f + i * 0.01f;
                if (ShatterRules.Allow(last, now, ShatterRules.VoiceWindow)) when[n++] = now;
            }
            for (int i = 0; i + 4 < n; i++) Assert.GreaterOrEqual(when[i + 4] - when[i], ShatterRules.VoiceWindow - 1e-4f);
            Assert.Greater(n, 60, "and the limit does not swallow more than it must");
            // A clock that starts again (a reload) must not lock the sounds out.
            for (int i = 0; i < last.Length; i++) last[i] = 900f;
            Assert.IsTrue(ShatterRules.Allow(last, 1f, ShatterRules.VoiceWindow));
        }

        [Test]
        public void RecentCountsOnlyWhatLiesInTheWindow()
        {
            float[] t = { 1f, 1.5f, 1.95f, 2.4f, -100f };
            Assert.AreEqual(2, ShatterRules.Recent(t, 2.42f, 0.5f));
            Assert.AreEqual(0, ShatterRules.Recent(t, 9f, 1f));
            Assert.AreEqual(0, ShatterRules.Recent(null, 9f, 1f));
        }

        [Test]
        public void AStumpHasThreeToSixBladesRisesStandsEightSecondsAndSinks()
        {
            for (int i = 0; i <= 10; i++)
            {
                float roll = i / 10f;
                Assert.That(ShatterRules.StumpCount(1f, roll), Is.InRange(3, 5));
                Assert.That(ShatterRules.StumpCount(WarFamily.Storm, 1f, roll), Is.InRange(5, 6), "Storm grows a bush");
                Assert.That(ShatterRules.StumpCount(1.5f, roll), Is.InRange(4, ShatterRules.StumpCrystals));
                Assert.That(ShatterRules.StumpHeight(0.8f + roll, roll), Is.InRange(0.3f, 0.5f));
            }
            Assert.AreEqual(1f, ShatterRules.StumpBuried(0f), 1e-5f);
            Assert.AreEqual(0f, ShatterRules.StumpBuried(ShatterRules.StumpRiseSeconds), 1e-5f);
            Assert.AreEqual(0f, ShatterRules.StumpBuried(7.9f), 1e-5f);
            Assert.AreEqual(0.5f, ShatterRules.StumpBuried(8.5f), 1e-4f);
            Assert.IsFalse(ShatterRules.StumpGone(8.9f));
            Assert.IsTrue(ShatterRules.StumpGone(9f));
            Assert.LessOrEqual(ShatterRules.StumpCap * ShatterRules.StumpCrystals + ShatterRules.ShardCap + ShatterRules.GemCap, 1023, "all of one family fit one instanced call even in the worst case");
        }

        [Test]
        public void ACrystalArcsOutWaitsAndFliesIntoTheHand()
        {
            Vector3 from = new Vector3(0f, 1.2f, 0f), rest = new Vector3(1f, 1f, 0f), hand = new Vector3(-3f, 1.1f, 2f), at;
            Assert.IsTrue(ShatterRules.Gem(0f, from, rest, hand, out at));
            Assert.Less((at - from).magnitude, 0.01f);
            Assert.IsTrue(ShatterRules.Gem(ShatterRules.GemOutSeconds * 0.5f, from, rest, hand, out at));
            Assert.Greater(at.y, 1.3f, "it arcs");
            float wait = ShatterRules.GemOutSeconds + ShatterRules.GemWaitSeconds;
            Assert.IsTrue(ShatterRules.Gem(wait - 0.01f, from, rest, hand, out at));
            Assert.Less((at - rest).magnitude, 0.08f, "it waits where it came to rest");
            float last = 0f;
            for (int i = 1; i <= 9; i++)
            {
                Assert.IsTrue(ShatterRules.Gem(wait + ShatterRules.GemHomeSeconds * i / 10f, from, rest, hand, out at));
                float gone = (new Vector3(at.x, 0f, at.z) - new Vector3(rest.x, 0f, rest.z)).magnitude;
                Assert.Greater(gone, last);
                last = gone;
            }
            Assert.IsFalse(ShatterRules.Gem(wait + ShatterRules.GemHomeSeconds + 0.001f, from, rest, hand, out at));
            Assert.AreEqual(hand, at);
            Assert.AreEqual(1f, ShatterRules.GemSize(0.3f), 1e-5f);
            Assert.Less(ShatterRules.GemSize(wait + ShatterRules.GemHomeSeconds), 0.5f);
            Assert.Greater(ShatterRules.ChimePitch(2), ShatterRules.ChimePitch(1));
            Assert.Greater(ShatterRules.ChimePitch(1), ShatterRules.ChimePitch(0));
            Assert.AreEqual(1, ShatterRules.Gems(ShatterTier.Pop, 0.9f));
            Assert.That(ShatterRules.Gems(ShatterTier.Quick, 0.2f), Is.InRange(1, 3));
            Assert.AreEqual(3, ShatterRules.Gems(ShatterTier.Full, 0.9f));
        }

        [Test]
        public void TheTimeLineOfTheDesignHolds()
        {
            Assert.That(ShatterRules.TurnSeconds, Is.InRange(0.18f, 0.25f));
            Assert.AreEqual(0.12f, ShatterRules.HoldSeconds, 1e-5f);
            Assert.AreEqual(ShatterRules.TurnSeconds + ShatterRules.HoldSeconds, ShatterRules.BreakSeconds(ShatterTier.Full), 1e-5f);
            Assert.AreEqual(0.4f, ShatterRules.GemWaitSeconds, 1e-5f);
            Assert.AreEqual(0.08f, ShatterRules.VoidShrinkSeconds, 1e-5f);
            Assert.AreEqual(0.7f, ShatterRules.VoidShrink, 1e-5f);
            Assert.AreEqual(0.15f, ShatterRules.QuickStoneSeconds, 1e-5f);
            Assert.AreEqual(8f, ShatterRules.StumpSeconds, 1e-5f);
            Assert.AreEqual(1f, ShatterRules.StumpSinkSeconds, 1e-5f);
        }

        [Test]
        public void ARollIsSteadyAndSpread()
        {
            float sum = 0f;
            for (int i = 0; i < 400; i++)
            {
                float r = ShatterRules.Roll(i, 7);
                Assert.AreEqual(r, ShatterRules.Roll(i, 7));
                Assert.That(r, Is.InRange(0f, 1f));
                sum += r;
            }
            Assert.That(sum / 400f, Is.InRange(0.4f, 0.6f));
        }
    }
}
