using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// All sixteen Strains and the full Resonator without the engine: how many sockets each core level opens and what it
    /// costs, that raising the core keeps every Strain, that a save with four sockets comes back whole while an old save
    /// starts at level 1, and the numbers and words of the five Strains that answer a power. The eight Strains that answer
    /// the battle and the core levels 6 to 10 have their own tests in BattleStrainTests. Not run in Unity.
    /// </summary>
    public sealed class LookStrainTests
    {
        private static SiegeBook Book() { return new SiegeBook(CrystalWarSiegeBookTests.ReadCatalog(), 61724); }

        private static SiegeBook OwnerOfAll()
        {
            SiegeBook b = Book();
            foreach (string id in StrainRules.All) Assert.That(b.DebugGrantStrain(id), Is.True, id);
            return b;
        }

        private static int Filled(SiegeBook b)
        {
            int n = 0;
            foreach (string s in b.Sockets) if (s.Length > 0) n++;
            return n;
        }

        [Test]
        public void TheCoreOpensTwoSocketsFirstAndSixAtTheTop()
        {
            int[] sockets = { 2, 2, 3, 3, 4, 4, 5, 5, 5, 6 };
            Assert.That(ResonatorRules.MaxCore, Is.EqualTo(sockets.Length));
            for (int level = 1; level <= ResonatorRules.MaxCore; level++)
            {
                Assert.That(ResonatorRules.SocketsFor(level), Is.EqualTo(sockets[level - 1]), "level " + level);
                if (level > 1) Assert.That(ResonatorRules.StrengthFor(level), Is.GreaterThanOrEqualTo(ResonatorRules.StrengthFor(level - 1)));
            }
            Assert.That(ResonatorRules.SocketsFor(1), Is.EqualTo(StrainRules.SocketCount));
            Assert.That(ResonatorRules.SocketsFor(ResonatorRules.MaxCore), Is.EqualTo(ResonatorRules.MaxSockets));
            Assert.That(ResonatorRules.LevelForSocket(1), Is.EqualTo(1));
            Assert.That(ResonatorRules.LevelForSocket(2), Is.EqualTo(3));
            Assert.That(ResonatorRules.LevelForSocket(3), Is.EqualTo(5));
            Assert.That(ResonatorRules.LevelForSocket(4), Is.EqualTo(7));
            Assert.That(ResonatorRules.LevelForSocket(5), Is.EqualTo(10));
            Assert.That(ResonatorRules.Clamp(-4), Is.EqualTo(1));
            Assert.That(ResonatorRules.Clamp(99), Is.EqualTo(10));
        }

        [Test]
        public void EveryLevelGivesSomethingAndCostsMoreThanTheLast()
        {
            int last = 0;
            for (int level = 1; level < ResonatorRules.MaxCore; level++)
            {
                CoreCost c = ResonatorRules.CostFrom(level);
                Assert.That(c, Is.Not.Null);
                Assert.That(c.Money, Is.GreaterThan(last), "level " + level);
                last = c.Money;
                Assert.That(c.Materials.Count, Is.InRange(1, 5));
                foreach (KeyValuePair<string, int> m in c.Materials)
                {
                    Assert.That(MaterialDb.Get(m.Key), Is.Not.Null, m.Key + " is a real material");
                    Assert.That(m.Value, Is.InRange(1, 20));
                }
                bool more = ResonatorRules.SocketsFor(level + 1) > ResonatorRules.SocketsFor(level) || ResonatorRules.StrengthFor(level + 1) > ResonatorRules.StrengthFor(level)
                            || ResonatorRules.MarkPower(level + 1) > ResonatorRules.MarkPower(level) || ResonatorRules.BondRate(level + 1) > ResonatorRules.BondRate(level)
                            || ResonatorRules.AnswerWindow(level + 1) > ResonatorRules.AnswerWindow(level) || ResonatorRules.PowerEnergy(level + 1) > ResonatorRules.PowerEnergy(level);
                Assert.That(more, Is.True, "level " + (level + 1) + " must be worth its price");
                Words(ResonatorRules.NextGives(level), 5, 70);
            }
            Assert.That(ResonatorRules.CostFrom(ResonatorRules.MaxCore), Is.Null, "nothing to buy at the top");
        }

        [Test]
        public void RaisingTheCoreOpensSocketsAndFillsThemWithRestingStrains()
        {
            SiegeBook b = OwnerOfAll();
            Assert.That(b.CoreLevel, Is.EqualTo(1));
            Assert.That(b.Sockets.Count, Is.EqualTo(2));
            string first = b.Sockets[0], second = b.Sockets[1];
            for (int level = 2; level <= ResonatorRules.MaxCore; level++)
            {
                Assert.That(b.RaiseCore(), Is.True);
                Assert.That(b.CoreLevel, Is.EqualTo(level));
                Assert.That(b.Sockets.Count, Is.EqualTo(ResonatorRules.SocketsFor(level)));
                Assert.That(Filled(b), Is.EqualTo(b.Sockets.Count), "a new socket takes a Strain that rests");
            }
            Assert.That(b.Sockets[0], Is.EqualTo(first), "what sat in a socket stays there");
            Assert.That(b.Sockets[1], Is.EqualTo(second));
            Assert.That(new HashSet<string>(b.Sockets).Count, Is.EqualTo(ResonatorRules.MaxSockets), "no Strain sits twice");
            Assert.That(b.RaiseCore(), Is.False, "ten is the top");
            b.DebugSetCore(1);
            Assert.That(b.Sockets.Count, Is.EqualTo(2));
            Assert.That(b.StrainsOwned.Count, Is.EqualTo(StrainRules.All.Length), "a closed socket never takes a Strain away");
            b.Reset();
            Assert.That(b.CoreLevel, Is.EqualTo(1));
            Assert.That(b.Sockets.Count, Is.EqualTo(2));
        }

        [Test]
        public void ASaveWithFourSocketsComesBackWhole()
        {
            SiegeBook a = OwnerOfAll();
            a.DebugSetCore(5);
            a.Socket(0, StrainRules.Tidemend);
            a.Socket(1, StrainRules.Mirrorskin);
            a.Socket(2, StrainRules.TwinRoc);
            a.Socket(3, StrainRules.Afterimage);
            CrystalWarSave save = a.Capture();
            Assert.That(save.CoreLevel, Is.EqualTo(5));
            SiegeBook b = Book();
            b.Restore(save);
            Assert.That(b.CoreLevel, Is.EqualTo(5));
            Assert.That(b.Sockets, Is.EqualTo(new[] { StrainRules.Tidemend, StrainRules.Mirrorskin, StrainRules.TwinRoc, StrainRules.Afterimage }));
        }

        [Test]
        public void AnOldSaveStartsWithCoreLevelOne()
        {
            Assert.That(new CrystalWarSave().CoreLevel, Is.EqualTo(1), "a save from before the core reads this default");
            CrystalWarSave old = OwnerOfAll().Capture();
            old.CoreLevel = 0;
            old.Sockets = new List<string> { StrainRules.Overclock, StrainRules.Chainflare, StrainRules.TwinRoc, StrainRules.Tidemend };
            SiegeBook b = Book();
            b.Restore(old);
            Assert.That(b.CoreLevel, Is.EqualTo(1));
            Assert.That(b.Sockets, Is.EqualTo(new[] { StrainRules.Overclock, StrainRules.Chainflare }), "sockets the core has not opened stay shut");
            Assert.That(b.StrainsOwned.Count, Is.EqualTo(StrainRules.All.Length));
        }

        [Test]
        public void AllActAndOnlyThreeWaitForAMark()
        {
            int burst = 0;
            foreach (string id in StrainRules.All)
            {
                Assert.That(StrainRules.Implemented(id), Is.True, id);
                bool any = false;
                foreach (WarFamily f in (WarFamily[])Enum.GetValues(typeof(WarFamily)))
                {
                    if (!StrainRules.Triggers(id, f)) continue;
                    any = true;
                    Assert.That(f, Is.EqualTo(StrainRules.FamilyOf(id)), id);
                }
                Assert.That(any, Is.EqualTo(StrainMoreRules.OnBurst(id)), id);
                if (any) burst++;
            }
            Assert.That(burst, Is.EqualTo(3));
            Assert.That(StrainRules.Implemented("nothing"), Is.False);
        }

        [Test]
        public void MirrorskinPassesAFifthAndNothingFromNothing()
        {
            Assert.That(StrainMoreRules.MirrorShare, Is.EqualTo(0.20f).Within(1e-5f));
            Assert.That(StrainMoreRules.MirrorRadius, Is.EqualTo(6f));
            Assert.That(StrainMoreRules.Mirrored(100f, 1f), Is.EqualTo(20f).Within(1e-3f));
            Assert.That(StrainMoreRules.Mirrored(100f, 1.3f), Is.EqualTo(26f).Within(1e-3f));
            Assert.That(StrainMoreRules.Mirrored(0f, 1f), Is.EqualTo(0f));
            Assert.That(StrainMoreRules.Mirrored(-50f, 1f), Is.EqualTo(0f));
            Assert.That(StrainMoreRules.Mirrored(float.NaN, 1f), Is.EqualTo(0f));
        }

        [Test]
        public void TheWardAnswersAtMostTwiceASecond()
        {
            float last = -99f;
            int shards = 0;
            for (int hit = 0; hit < 1000; hit++)
            {
                float now = hit * 0.01f;
                if (!StrainMoreRules.FlareReady(now, last)) continue;
                last = now;
                shards++;
            }
            Assert.That(shards, Is.InRange(18, 21), "a hail of hits for ten seconds");
        }

        [Test]
        public void EveryStrainSaysWhatItDoesInShortPlainWords()
        {
            HashSet<string> letters = new HashSet<string>(StringComparer.Ordinal);
            KeepCatalog c = CrystalWarSiegeBookTests.ReadCatalog();
            for (int i = 0; i < StrainRules.All.Length; i++)
            {
                string id = StrainRules.All[i];
                Words(StrainRules.NameOf(id), 5, 16);
                Words(StrainRules.Describe(id), 20, 115);
                Words(StrainMoreRules.Hint(id), 15, 110);
                Words(StrainMoreRules.PowerOf(id), 5, 20);
                if (i < StrainRules.KeepStrains) Assert.That(StrainMoreRules.PowerOf(id), Is.EqualTo(c.keeps[i].power), id + " changes the power its keep's shard feeds");
                Assert.That(StrainMoreRules.Letters(id).Length, Is.EqualTo(2), id);
                Assert.That(letters.Add(StrainMoreRules.Letters(id)), Is.True, id + " shares its letters");
            }
        }

        [Test]
        public void TheFiveNumbersStayInsideTheFightsLimits()
        {
            Assert.That(StrainMoreRules.DecoySeconds, Is.EqualTo(3f));
            Assert.That(StrainMoreRules.TideRadius, Is.EqualTo(8f));
            Assert.That(StrainMoreRules.TidePetShare, Is.InRange(0.1f, 0.6f));
            Assert.That(StrainMoreRules.TwinReach, Is.InRange(20f, 60f));
            Assert.That(StrainMoreRules.MirrorTargets, Is.InRange(1, 8));
            Assert.That(StrainMoreRules.TideTargets, Is.InRange(1, 12));
            foreach (float damage in new[] { StrainMoreRules.FlareDamage, StrainMoreRules.TwinDamage, StrainMoreRules.DecoyDamage }) Assert.That(damage, Is.InRange(10f, 120f));
        }

        private static void Words(string text, int least, int most)
        {
            Assert.That(text, Is.Not.Null.And.Not.Empty);
            Assert.That(text.Length, Is.InRange(least, most), text);
            foreach (char ch in text) Assert.That(ch < 128 && ch >= ' ', Is.True, "plain letters only: " + text);
        }
    }
}
