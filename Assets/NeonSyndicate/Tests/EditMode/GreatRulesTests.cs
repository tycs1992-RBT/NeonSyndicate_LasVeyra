using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The five great attacks: who is struck, when, by how much, and which way they are thrown.</summary>
    public class GreatRulesTests
    {
        private static readonly Vector3 Here = new Vector3(100f, 3f, -40f);

        /// <summary>Runs an attack in steps like the game does. How often each blow struck this place.</summary>
        private static int[] Run(int pet, Vector3 dir, Vector3 foe, float step = 0.06f)
        {
            int[] n = new int[2];
            int struck = 0;
            for (float t = 0f; t < GreatRules.Length(pet); t += step)
                for (int b = 0; b < GreatRules.Blows(pet); b++)
                    if ((struck & (1 << b)) == 0 && GreatRules.Strikes(pet, b, t, t + step, Here, dir, foe, 0.4f, 0.5f))
                    {
                        struck |= 1 << b;
                        n[b]++;
                    }
            return n;
        }

        [Test]
        public void WhatStandsInTheFieldIsStruckOncePerBlow()
        {
            for (int pet = 0; pet < 5; pet++)
            {
                if (pet == 3) continue;
                foreach (float far in new[] { 3f, 9f, 16f })
                {
                    int[] n = Run(pet, Vector3.forward, Here + Vector3.forward * far);
                    for (int b = 0; b < GreatRules.Blows(pet); b++) Assert.AreEqual(1, n[b], GreatRules.Name(pet) + " blow " + b + " at " + far);
                }
                Assert.AreEqual(0, Run(pet, Vector3.forward, Here + Vector3.forward * (GreatRules.Reach(pet) + 6f))[0], GreatRules.Name(pet) + " ends");
            }
        }

        [Test]
        public void TheRayGoesFromLeftToRight()
        {
            Vector3 left = Here + GreatRules.Turned(Vector3.forward, -60f) * 14f, right = Here + GreatRules.Turned(Vector3.forward, 60f) * 14f;
            Assert.IsTrue(GreatRules.Strikes(0, 0, 0.95f, 1.02f, Here, Vector3.forward, left, 0.4f, 0f));
            Assert.IsFalse(GreatRules.Strikes(0, 0, 0.95f, 1.02f, Here, Vector3.forward, right, 0.4f, 0f));
            Assert.IsTrue(GreatRules.Strikes(0, 0, 2.8f, 2.87f, Here, Vector3.forward, right, 0.4f, 0f));
            Assert.AreEqual(0, Run(0, Vector3.forward, Here - Vector3.forward * 12f)[0], "behind him it is dark");
        }

        [Test]
        public void TheRiftRunsAndLeavesThoseBesideIt()
        {
            Assert.IsFalse(GreatRules.Strikes(1, 0, 1.4f, 1.46f, Here, Vector3.forward, Here + Vector3.forward * 24f, 0.4f, 0f), "the front is not there yet");
            Assert.AreEqual(1, Run(1, Vector3.forward, Here + Vector3.forward * 28f)[0]);
            Assert.AreEqual(0, Run(1, Vector3.forward, Here + new Vector3(9f, 0f, 20f))[0]);
            Assert.IsTrue(GreatRules.InWall(Here, Vector3.forward, Here + new Vector3(5.5f, 0f, 15f), 0.4f));
            Assert.IsFalse(GreatRules.InWall(Here, Vector3.forward, Here + new Vector3(0f, 0f, 15f), 0.4f), "the middle of the rift is cold");
        }

        [Test]
        public void ItIsThrownWhereTheyStand()
        {
            List<Vector3> foes = new List<Vector3>();
            List<float> weight = new List<float>();
            for (int i = 0; i < 6; i++)
            {
                foes.Add(Here + GreatRules.Turned(Vector3.forward, 90f) * (6f + 3f * i));
                weight.Add(1f);
            }
            Assert.Less(Mathf.Abs(GreatRules.Angle(Vector3.right, GreatRules.Aim(1, foes, weight, Here, Vector3.forward))), 16f, "the kiln turns to the row");
            Assert.AreEqual(0f, GreatRules.Angle(Vector3.forward, GreatRules.Aim(4, foes, weight, Here, Vector3.forward)), 0.01f, "the night goes all round");
            foes.Add(Here - Vector3.forward * 10f);
            weight.Add(GreatRules.Weight(GreatPrey.Boss) * 2f);
            Assert.Greater(Mathf.Abs(GreatRules.Angle(Vector3.forward, GreatRules.Aim(1, foes, weight, Here, Vector3.forward))), 150f, "a boss comes first");
            Assert.AreEqual(0f, GreatRules.Angle(Vector3.forward, GreatRules.Aim(0, new List<Vector3>(), null, Here, Vector3.forward)), 0.01f);
        }

        [Test]
        public void TheHuntFindsAWayThroughAnyNumber()
        {
            Vector3[] path = new Vector3[GreatRules.HuntMost + 1];
            int[] who = new int[GreatRules.HuntMost + 1];
            for (int n = 0; n < 24; n++)
            {
                List<Vector3> foes = new List<Vector3>();
                for (int i = 0; i < n; i++) foes.Add(Here + GreatRules.Turned(Vector3.forward, i * 77f) * (4f + (i * 5) % 11));
                int legs = GreatRules.Hunt(Here, Vector3.forward, foes, path, who);
                Assert.GreaterOrEqual(legs, 4, n + " foes");
                Assert.LessOrEqual(legs, GreatRules.HuntMost, n + " foes");
                bool[] seen = new bool[n];
                for (int i = 0; i < legs; i++)
                {
                    Assert.Less(who[i], n);
                    if (who[i] < 0) continue;
                    seen[who[i]] = true;
                    Assert.AreEqual(foes[who[i]], path[i + 1]);
                }
                int hit = 0;
                for (int i = 0; i < n; i++) if (seen[i]) hit++;
                Assert.GreaterOrEqual(hit, Mathf.Min(n, 4), n + " foes");
                for (int i = 0; i < n; i++) if (seen[i]) Assert.LessOrEqual(GreatRules.Visits(who, legs, i), 4);
            }
        }

        [Test]
        public void ItIsStrongButABossLives()
        {
            Assert.GreaterOrEqual(GreatRules.Share(GreatPrey.Plain, 0) * GreatRules.Worth(0.4f), 1f, "a plain one falls with less than half a bar");
            Assert.GreaterOrEqual(GreatRules.Share(GreatPrey.Crew, 0) * GreatRules.Worth(1f), 1f, "a full bar fells an ordinary crew fighter");
            Assert.Less(GreatRules.Share(GreatPrey.Crew, 0) * GreatRules.Worth(0.5f), 1f, "half a bar does not");
            Assert.Less(GreatRules.Share(GreatPrey.Elite, 0), 1f);
            Assert.Greater(GreatRules.Share(GreatPrey.Elite, 0), GreatRules.Share(GreatPrey.Captain, 0));
            Assert.LessOrEqual(GreatRules.Share(GreatPrey.Boss, 1), 0.1001f);
            Assert.AreEqual(GreatRules.Share(GreatPrey.Boss, 1), GreatRules.Share(GreatPrey.Boss, 2) * 2f, 1e-5f, "two share it");
            for (int pet = 0; pet < 5; pet++)
            {
                float sum = 0f;
                for (int b = 0; b < GreatRules.Blows(pet); b++) sum += GreatRules.Part(pet, b);
                if (pet != 3) Assert.AreEqual(1f, sum, 1e-4f, GreatRules.Name(pet));
            }
        }
    }
}
