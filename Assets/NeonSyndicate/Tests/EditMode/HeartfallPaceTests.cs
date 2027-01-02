using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// A Heartfall on paper. Fighters who strike as hard as the test player did in the running game go through the real book of the
    /// battle, for every party and every tier. So nobody can tune one number and turn the twenty minutes into forty.
    /// </summary>
    public class HeartfallPaceTests
    {
        private const float Dt = 0.25f;
        /// <summary>Health a second, as measured in Play: he with hands and pet on small things, from the back of a Master, on foot at the giant's open heart, as one being; an Echo with its pet.</summary>
        private const float Hero = 80f, Ridden = 135f, AtTheHeart = 150f, One = 150f, Echo = 24f * 0.75f;

        private static float Party(int fighters, HeartAct act, float hero = Hero) { return hero + Echo * EchoRules.Worth(act) * (fighters - 1); }

        private static void Wait(HeartfallBook b, float seconds)
        {
            HeartAct act = b.Act;
            for (float t = 0f; t < seconds && b.Running && b.Act == act; t += Dt) b.Tick(Dt);
        }

        private static float[] Play(int fighters, int tier)
        {
            HeartfallBook b = new HeartfallBook(5, tier, fighters, 1, 1f);
            b.Begin();
            // The ride, then from seal to seal, with hunters on the neck.
            Wait(b, 16f);
            for (int i = 0; i < HeartfallRules.Seals && b.Act == HeartAct.Fall; i++)
            {
                Wait(b, 24f);
                while (b.Act == HeartAct.Fall && b.Seals[i] > 0f) { b.SealStruck(i, Party(fighters, HeartAct.Fall, Hero * 0.35f) * Dt); b.Tick(Dt); }
            }
            // The waves: twelve a second fall to him, two to each Echo, and the full enemies take their time.
            while (b.Act == HeartAct.Storm)
            {
                if (b.WaveIs == HeartfallBook.WavePart.Run)
                {
                    float crowd = HeartfallRules.Bodies(b.Wave, fighters) / (12f + 2f * (fighters - 1)), full = HeartfallRules.Foes(b.Wave, fighters, tier) * 9f / (1f + 0.4f * (fighters - 1));
                    if (b.WaveTime >= crowd * 0.9f + full * 0.6f) b.WaveBeaten();
                }
                b.Tick(Dt);
            }
            // The pairs: half of the time they stand open.
            float worth = 0.5f * (HeartfallRules.Closed + HeartfallRules.OpenWorth), strikes = Party(fighters, HeartAct.Wardens, 90f);
            for (int i = 0; i < b.Pairs && b.Act == HeartAct.Wardens; i++)
            {
                float w = HeartfallBook.AnswerOf(i) == WardenAnswer.BothDown ? 1f : worth;
                Wait(b, 9f);
                Wait(b, (HeartfallRules.Warden(tier, fighters, 1f) + HeartfallRules.Beast(tier, fighters, 1f)) / (strikes * w));
                b.PairDown(i, 0);
                b.PairDown(i, 1);
                // The one body mends, shuts and turns away: a third of what is thrown at it is lost.
                Wait(b, 4f + HeartfallRules.OneBody(tier, fighters, 1f) / (strikes * w * 0.7f));
                b.OneFell(i);
            }
            // The Titan: from the air at its horns, then string by string, then the race as one being.
            int cut = 0;
            float next = 0f;
            while (b.Act == HeartAct.Titan)
            {
                TitanPart aim = TitanPart.Heart;
                if (b.Phase == 1)
                {
                    // Half of what falls from the air meets what is broken already.
                    aim = TitanPart.KneeR;
                    if (cut % 2 == 0 || !b.Broken(aim)) for (int p = (int)TitanPart.KneeR; p >= 0; p--) if (p != (int)TitanPart.Chest && !b.Broken((TitanPart)p)) aim = (TitanPart)p;
                }
                bool open = b.Phase != 2 || b.HeartIsOpen;
                if (b.Phase == 2 && !open && b.Shift <= 0f && b.Clock >= next)
                {
                    for (int i = 0; i < 8; i++) if (b.CutString(i, 0)) break;
                    cut++;
                    next = b.Clock + 8.5f;
                }
                if (open) b.TitanStruck(aim, Party(fighters, HeartAct.Titan, b.Phase == 3 ? One : b.Phase == 2 ? AtTheHeart : Ridden) * Dt, cut % fighters, false, b.Phase == 3);
                cut++;
                b.Tick(Dt);
            }
            Assert.AreEqual(HeartAct.Won, b.Act, "fighters " + fighters + " tier " + tier);
            float[] took = new float[5];
            for (int a = 1; a <= 4; a++) { took[a] = b.Took[a]; took[0] += b.Took[a]; }
            return took;
        }

        [Test]
        public void TwentyMinutesStayTwentyMinutesForEveryPartyAndTier()
        {
            string bad = "", all = "";
            for (int tier = 1; tier <= HeartfallRules.Tiers; tier++)
                for (int n = 1; n <= HeartfallRules.MostFighters; n++)
                {
                    float[] t = Play(n, tier);
                    string line = " | tier " + tier + " fighters " + n + ": " + Mathf.RoundToInt(t[1]) + " " + Mathf.RoundToInt(t[2]) + " " + Mathf.RoundToInt(t[3]) + " " + Mathf.RoundToInt(t[4]) + " = " + (t[0] / 60f).ToString("0.0");
                    all += line;
                    if (t[0] / 60f < 15f || t[0] / 60f > 26f) bad += line;
                }
            Assert.AreEqual("", bad, "seconds of the four acts, and minutes in all");
            Assert.Greater(all.Length, 100);
        }
    }
}
