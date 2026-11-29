using System.Collections.Generic;
using NUnit.Framework;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// The wave director (OnslaughtDirector, OnslaughtRules): the beats come in order with a 3 to 5 second peak and a 30
    /// to 45 second relax, nothing arrives during the fade or the relax, arrivals never pass the body cap or the cycle's
    /// threat budget, the budget is base times city tier times keep level times party, damage and kills bring the peak
    /// sooner, hitches never skip a beat, and the same seed and inputs give the same waves. Engine-free; Unity NOT RUN.
    /// </summary>
    public sealed class CrystalWarPacingTests
    {
        private static OnslaughtInput Calm(float dt, int alive, float cap)
        {
            return new OnslaughtInput { Dt = dt, PlayerMaxHealth = 100f, AliveBodies = alive, BodyCap = cap };
        }

        private struct Beat
        {
            public OnslaughtPhase Phase;
            public float Seconds;
        }

        /// <summary>Runs a calm fight (nobody dies, nothing hurts) and records each beat and its length.</summary>
        private static List<Beat> Beats(OnslaughtDirector d, float seconds, float dt, List<int> arrivals)
        {
            List<Beat> beats = new List<Beat>();
            OnslaughtPhase phase = d.Phase;
            float length = 0f;
            for (float t = 0f; t < seconds; t += dt)
            {
                int n = d.Tick(Calm(dt, 0, 18f));
                if (arrivals != null) arrivals.Add(n);
                length += dt;
                if (d.Phase != phase)
                {
                    beats.Add(new Beat { Phase = phase, Seconds = length });
                    phase = d.Phase;
                    length = 0f;
                }
            }
            return beats;
        }

        [Test]
        public void TheBeatsComeInOrderWithAShortPeakAndALongRelax()
        {
            OnslaughtDirector d = new OnslaughtDirector(11, OnslaughtRules.CycleBudget(1, 1, 1f));
            List<Beat> beats = Beats(d, 400f, 0.1f, null);
            Assert.That(beats.Count, Is.GreaterThanOrEqualTo(8), "at least two whole cycles");
            OnslaughtPhase[] order = { OnslaughtPhase.BuildUp, OnslaughtPhase.Peak, OnslaughtPhase.Fade, OnslaughtPhase.Relax };
            for (int i = 0; i < beats.Count; i++)
            {
                Assert.That(beats[i].Phase, Is.EqualTo(order[i % 4]), "beat " + i);
                switch (beats[i].Phase)
                {
                    case OnslaughtPhase.BuildUp: Assert.That(beats[i].Seconds, Is.LessThanOrEqualTo(OnslaughtRules.BuildUpMaxSeconds + 0.11f)); break;
                    case OnslaughtPhase.Peak: Assert.That(beats[i].Seconds, Is.InRange(OnslaughtRules.PeakMinSeconds - 0.01f, OnslaughtRules.PeakMaxSeconds + 0.11f)); break;
                    case OnslaughtPhase.Fade: Assert.That(beats[i].Seconds, Is.LessThanOrEqualTo(OnslaughtRules.FadeMaxSeconds + 0.11f)); break;
                    default: Assert.That(beats[i].Seconds, Is.InRange(OnslaughtRules.RelaxMinSeconds - 0.01f, OnslaughtRules.RelaxMaxSeconds + 0.11f)); break;
                }
            }
            Assert.That(d.Cycle, Is.GreaterThanOrEqualTo(2));
        }

        [Test]
        public void NothingArrivesDuringTheFadeOrTheRelax()
        {
            OnslaughtDirector d = new OnslaughtDirector(5, OnslaughtRules.CycleBudget(3, 2, 1f));
            for (int i = 0; i < 4000; i++)
            {
                OnslaughtPhase before = d.Phase;
                int n = d.Tick(Calm(0.1f, 0, 22f));
                if (before == OnslaughtPhase.Fade || before == OnslaughtPhase.Relax)
                    Assert.That(n, Is.EqualTo(0), "tick " + i + " in " + before);
            }
            Assert.That(d.SpawnedTotal, Is.GreaterThan(0));
        }

        [Test]
        public void ArrivalsNeverPassTheBodyCap()
        {
            foreach (float cap in new[] { 8f, 12f, 18f, 22f })
            {
                OnslaughtDirector d = new OnslaughtDirector(3, 60f);
                int alive = 0;
                for (int i = 0; i < 3000; i++)
                {
                    // Nobody dies here: the cap must hold the line on its own.
                    int n = d.Tick(new OnslaughtInput { Dt = 0.1f, PlayerMaxHealth = 100f, DamageTaken = 2f, AliveBodies = alive, BodyCap = cap });
                    Assert.That(n, Is.LessThanOrEqualTo(OnslaughtRules.MaxPerTick));
                    alive += n;
                    Assert.That(alive, Is.LessThanOrEqualTo((int)cap), "cap " + cap);
                }
                Assert.That(alive, Is.EqualTo((int)cap), "the fight fills up to the cap and no further");
            }
            OnslaughtDirector full = new OnslaughtDirector(3, 60f);
            for (int i = 0; i < 100; i++) Assert.That(full.Tick(Calm(0.1f, 8, 8f)), Is.EqualTo(0), "full: nobody arrives");
        }

        [Test]
        public void EachCycleSpendsNoMoreThanItsBudget()
        {
            float budget = OnslaughtRules.CycleBudget(2, 3, 1f);
            OnslaughtDirector d = new OnslaughtDirector(9, budget);
            int cycle = 0, spent = 0;
            for (int i = 0; i < 6000; i++)
            {
                int n = d.Tick(new OnslaughtInput { Dt = 0.1f, PlayerMaxHealth = 100f, DamageTaken = i % 7 == 0 ? 3f : 0f, NearbyKills = i % 25 == 0 ? 1 : 0, BodyCap = 22f });
                if (d.Cycle != cycle) { Assert.That(spent, Is.LessThanOrEqualTo((int)budget)); cycle = d.Cycle; spent = 0; }
                spent += n;
            }
            Assert.That(cycle, Is.GreaterThan(1));
        }

        [Test]
        public void TheBudgetIsBaseTimesTierTimesLevelTimesParty()
        {
            Assert.That(OnslaughtRules.PartyMultiplier, Is.EqualTo(1f), "single player");
            Assert.That(OnslaughtRules.CycleBudget(1, 1, 1f), Is.EqualTo(OnslaughtRules.BaseBudget).Within(1e-4f));
            Assert.That(OnslaughtRules.CycleBudget(3, 1, 1f), Is.EqualTo(OnslaughtRules.BaseBudget * 1.4f).Within(1e-4f));
            Assert.That(OnslaughtRules.CycleBudget(1, 3, 1f), Is.EqualTo(OnslaughtRules.BaseBudget * 1.5f).Within(1e-4f));
            Assert.That(OnslaughtRules.CycleBudget(5, 5, 1f), Is.EqualTo(OnslaughtRules.BaseBudget * 1.8f * 2f).Within(1e-4f));
            Assert.That(OnslaughtRules.CycleBudget(99, -4, 1f), Is.EqualTo(OnslaughtRules.CycleBudget(5, 1, 1f)).Within(1e-4f), "tier and level are clamped");
            Assert.That(OnslaughtRules.CycleBudget(1, 1, 2f), Is.EqualTo(OnslaughtRules.BaseBudget * 2f).Within(1e-4f), "a party multiplier waits for co-op");
            Assert.That(OnslaughtRules.CycleBudget(1, 1, float.NaN), Is.EqualTo(OnslaughtRules.BaseBudget).Within(1e-4f));
            Assert.That(OnslaughtRules.Room(5, 8f), Is.EqualTo(3));
            Assert.That(OnslaughtRules.Room(9, 8f), Is.EqualTo(0));
            Assert.That(OnslaughtRules.Room(0, float.NaN), Is.EqualTo(0));
        }

        [Test]
        public void DamageAndKillsBringThePeakSooner()
        {
            OnslaughtDirector calm = new OnslaughtDirector(21, 12f), hot = new OnslaughtDirector(21, 12f);
            float calmPeak = -1f, hotPeak = -1f;
            for (int i = 0; i < 600; i++)
            {
                float t = i * 0.1f;
                calm.Tick(Calm(0.1f, 0, 18f));
                hot.Tick(new OnslaughtInput { Dt = 0.1f, PlayerMaxHealth = 100f, DamageTaken = 1.5f, NearbyKills = i % 20 == 0 ? 1 : 0, BodyCap = 18f });
                if (calmPeak < 0f && calm.Phase == OnslaughtPhase.Peak) calmPeak = t;
                if (hotPeak < 0f && hot.Phase == OnslaughtPhase.Peak) hotPeak = t;
            }
            Assert.That(hotPeak, Is.GreaterThan(0f));
            Assert.That(calmPeak, Is.GreaterThan(hotPeak), "a hard fight peaks sooner");
            Assert.That(calmPeak, Is.EqualTo(OnslaughtRules.BuildUpMaxSeconds).Within(0.15f), "an easy fight still peaks at the latest after the build up time");
        }

        [Test]
        public void AHitchNeverSkipsABeat()
        {
            OnslaughtDirector d = new OnslaughtDirector(2, 12f);
            for (int i = 0; i < 600 && d.Phase != OnslaughtPhase.Peak; i++) d.Tick(Calm(0.1f, 0, 18f));
            Assert.That(d.Phase, Is.EqualTo(OnslaughtPhase.Peak));
            int ticks = 0;
            while (d.Phase == OnslaughtPhase.Peak && ticks < 100) { d.Tick(Calm(10f, 0, 18f)); ticks++; }
            Assert.That(ticks, Is.GreaterThanOrEqualTo((int)(OnslaughtRules.PeakMinSeconds / OnslaughtRules.MaxTick)), "a ten second frame counts as a quarter second");
        }

        [Test]
        public void TheSameSeedAndInputsGiveTheSameWaves()
        {
            List<int> a = new List<int>(), b = new List<int>(), c = new List<int>();
            Beats(new OnslaughtDirector(61724, 9f), 300f, 0.1f, a);
            Beats(new OnslaughtDirector(61724, 9f), 300f, 0.1f, b);
            List<Beat> other = Beats(new OnslaughtDirector(4242, 9f), 300f, 0.1f, c);
            Assert.That(b, Is.EqualTo(a));
            List<Beat> same = Beats(new OnslaughtDirector(61724, 9f), 300f, 0.1f, null);
            bool differs = false;
            for (int i = 0; i < System.Math.Min(other.Count, same.Count); i++) if (System.Math.Abs(other[i].Seconds - same[i].Seconds) > 0.05f) differs = true;
            Assert.That(differs, Is.True, "another seed gives other peak and relax lengths");
        }

        [Test]
        public void WeightedPicksNeverPickAnEmptyRow()
        {
            WarRandom r = new WarRandom(8);
            int[] seen = new int[3];
            for (int i = 0; i < 3000; i++)
            {
                int k = OnslaughtRules.Pick(r, new[] { 3, 0, 1 });
                Assert.That(k, Is.Not.EqualTo(1));
                seen[k]++;
            }
            Assert.That(seen[0], Is.GreaterThan(seen[2]));
            Assert.That(OnslaughtRules.Pick(r, new int[0]), Is.EqualTo(-1));
            Assert.That(OnslaughtRules.Pick(r, new[] { 0, -2 }), Is.EqualTo(-1));
        }
    }
}
