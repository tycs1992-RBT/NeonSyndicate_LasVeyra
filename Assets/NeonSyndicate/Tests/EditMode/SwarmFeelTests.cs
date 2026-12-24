using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The maths behind the look of a swarm: sorting, culling, the step, the breaking, the packing and the caps.</summary>
    public class SwarmFeelTests
    {
        [Test]
        public void EveryKindAndLevelHasItsOwnDrawCallAndAllFitTheBudget()
        {
            bool[] used = new bool[SwarmFeelRules.Slots];
            for (int k = 0; k < SwarmMesh.Kinds; k++)
                for (int l = 0; l < SwarmMesh.Levels; l++)
                {
                    int s = SwarmFeelRules.Slot(k, l);
                    Assert.IsTrue(s >= 0 && s < SwarmFeelRules.Slots);
                    Assert.IsFalse(used[s], "two share slot " + s);
                    used[s] = true;
                    Assert.AreEqual(l == 0, SwarmFeelRules.CastsShadow(s), "only the near bodies throw shadows");
                }
            Assert.LessOrEqual(SwarmFeelRules.Slots, SwarmFeelRules.MainCallsMost);
            Assert.Less(SwarmFeelRules.SlotMost, SwarmFeelRules.InstancedLimit);
            Assert.GreaterOrEqual(SwarmFeelRules.SlotMost, SwarmMesh.Most);
            Assert.AreEqual(SwarmFeelRules.Slot(0, 0), SwarmFeelRules.Slot(-3, -1), "a wrong kind is still drawn");
            Assert.AreEqual(SwarmFeelRules.Slot(SwarmMesh.Kinds - 1, 1), SwarmFeelRules.Slot(99, 7));
        }

        [Test]
        public void TheSimpleBodyTakesOverBeyondEighteenMetres()
        {
            Assert.AreEqual(0, SwarmFeelRules.Level(0f));
            Assert.AreEqual(0, SwarmFeelRules.Level(17.9f * 17.9f));
            Assert.AreEqual(0, SwarmFeelRules.Level(SwarmMesh.FarFrom * SwarmMesh.FarFrom));
            Assert.AreEqual(1, SwarmFeelRules.Level(18.1f * 18.1f));
            Assert.AreEqual(1, SwarmFeelRules.Level(1e9f));
        }

        [Test]
        public void TheCameraLeavesOutWhatItCannotSeeAndKeepsWhatTouchesItsEdge()
        {
            // A box from -10 to 10 on x and 0 to 30 on z, planes looking inward.
            Vector4[] planes = { new Vector4(1f, 0f, 0f, 10f), new Vector4(-1f, 0f, 0f, 10f), new Vector4(0f, 0f, 1f, 0f), new Vector4(0f, 0f, -1f, 30f) };
            Assert.IsTrue(SwarmFeelRules.Seen(planes, 4, new Vector3(0f, 0f, 15f), 1f));
            Assert.IsTrue(SwarmFeelRules.Seen(planes, 4, new Vector3(10.9f, 0f, 15f), 1f), "its body still reaches in");
            Assert.IsFalse(SwarmFeelRules.Seen(planes, 4, new Vector3(11.1f, 0f, 15f), 1f));
            Assert.IsFalse(SwarmFeelRules.Seen(planes, 4, new Vector3(0f, 0f, -1.5f), 1f), "behind the camera");
            Assert.IsFalse(SwarmFeelRules.Seen(planes, 4, new Vector3(0f, 0f, 32f), 1f));
            Assert.IsTrue(SwarmFeelRules.Seen(null, 0, new Vector3(999f, 0f, 0f), 1f), "without planes everything is seen");
            Assert.Greater(SwarmFeelRules.Reach(1f, 0.5f, 0f), SwarmFeelRules.Reach(1f, 0f, 0f), "flying pieces reach farther");
            Assert.Greater(SwarmFeelRules.Reach(1.2f, 0f, 0f), SwarmFeelRules.Reach(0.85f, 0f, 0f));
        }

        [Test]
        public void OnlyRealLivingSwarmersAreDrawn()
        {
            Assert.IsTrue(SwarmFeelRules.Drawn(1f, 0f, Vector3.one));
            Assert.IsTrue(SwarmFeelRules.Drawn(1f, 0.99f, Vector3.one));
            Assert.IsFalse(SwarmFeelRules.Drawn(1f, 1f, Vector3.one), "it has finished breaking");
            Assert.IsFalse(SwarmFeelRules.Drawn(0f, 0f, Vector3.one), "an empty place in the list");
            Assert.IsFalse(SwarmFeelRules.Drawn(float.NaN, 0f, Vector3.one));
            Assert.IsFalse(SwarmFeelRules.Drawn(1f, float.NaN, Vector3.one));
            Assert.IsFalse(SwarmFeelRules.Drawn(1f, 0f, new Vector3(0f, float.NaN, 0f)));
            Assert.IsFalse(SwarmFeelRules.Drawn(1f, 0f, new Vector3(float.PositiveInfinity, 0f, 0f)));
        }

        [Test]
        public void APlantedFootDoesNotSlideAtTheSpeedAndStrideOfItsKind()
        {
            float[] speed = { 3.2f, 5f, 1.8f, 2.2f };
            for (int k = 0; k < SwarmMesh.Kinds; k++)
                for (int limb = 0; limb < 6; limb++)
                {
                    float moment = limb / 6f, dt = 1f / 60f, phase = 0.123f * (k + 1);
                    float stoodAt = 0f, worst = 0f;
                    bool stood = false;
                    for (int frame = 0; frame < 600; frame++)
                    {
                        phase += speed[k] * dt;
                        float along, up;
                        SwarmFeelRules.Foot(k, phase, moment, 0f, out along, out up);
                        float world = phase + along;
                        if (SwarmFeelRules.Stands(k, phase, moment))
                        {
                            Assert.AreEqual(0f, up, 1e-5f, "a planted foot is on the ground");
                            if (!stood) stoodAt = world;
                            worst = Mathf.Max(worst, Mathf.Abs(world - stoodAt));
                            stood = true;
                        }
                        else
                        {
                            stood = false;
                            Assert.GreaterOrEqual(up, 0f);
                            Assert.LessOrEqual(up, SwarmFeelRules.FootLift[k] + 1e-4f);
                        }
                    }
                    Assert.Less(worst, 0.03f, "kind " + k + " limb " + limb + " slides " + worst + " m");
                }
        }

        [Test]
        public void AStepReachesNoFartherThanTheStrideAndComesBackWhereItBegan()
        {
            for (int k = 0; k < SwarmMesh.Kinds; k++)
            {
                float reach = SwarmFeelRules.Planted[k] * SwarmMesh.Stride[k];
                float a0, u0, a1, u1;
                SwarmFeelRules.Foot(k, 0.2f, 0.3f, 0f, out a0, out u0);
                SwarmFeelRules.Foot(k, 0.2f + SwarmMesh.Stride[k] * 3f, 0.3f, 0f, out a1, out u1);
                Assert.AreEqual(a0, a1, 1e-3f, "one stride later the foot is where it was");
                Assert.AreEqual(u0, u1, 1e-3f);
                float last = float.NaN;
                for (int i = 0; i <= 200; i++)
                {
                    float along, up;
                    SwarmFeelRules.Foot(k, i * SwarmMesh.Stride[k] / 200f, 0f, 0f, out along, out up);
                    Assert.LessOrEqual(Mathf.Abs(along), reach * 0.5f + 1e-4f);
                    if (!float.IsNaN(last)) Assert.Less(Mathf.Abs(along - last), reach * 0.06f + 1e-4f, "the foot never jumps");
                    last = along;
                }
                float tucked, high;
                SwarmFeelRules.Foot(k, 0.4f, 0.1f, 1f, out tucked, out high);
                Assert.Less(tucked, 0f, "in the air the legs are tucked back");
                Assert.Greater(high, 0f);
            }
            Assert.AreEqual(0f, SwarmFeelRules.Air(0f), 1e-6f);
            Assert.AreEqual(1f, SwarmFeelRules.Air(0.5f), 1e-6f);
        }

        [Test]
        public void ThePiecesOfABrokenBodyFlyWithThePushFallAndAreGoneInTime()
        {
            Vector3 push = new Vector3(6f, 0f, 0f);
            for (int i = 0; i < 20; i++)
            {
                float r = i / 19f;
                Assert.AreEqual(0f, SwarmFeelRules.PieceFlight(0f, r, push, Vector3.forward).magnitude, 1e-5f, "nothing moves before it dies");
                Assert.AreEqual(1f, SwarmFeelRules.PieceSize(0f, r), 1e-5f);
                Assert.AreEqual(0f, SwarmFeelRules.PieceSize(1f, r), 1e-5f, "every piece is gone at the end");
                Vector3 end = SwarmFeelRules.PieceFlight(1f, r, push, Vector3.forward);
                Assert.Greater(end.x, 0.5f, "it flies the way of the blow");
                Assert.Less(end.magnitude, SwarmFeelRules.PieceReach, "the cull radius covers the flight");
                float top = 0f;
                for (int s = 0; s <= 20; s++) top = Mathf.Max(top, SwarmFeelRules.PieceFlight(s / 20f, r, push, Vector3.forward).y);
                Assert.Less(end.y, top - 0.05f, "it rises and falls again");
                float before = -1f;
                for (int s = 0; s <= 20; s++)
                {
                    float turn = SwarmFeelRules.PieceTurn(s / 20f, r);
                    Assert.GreaterOrEqual(turn, before);
                    before = turn;
                }
                Assert.Greater(before, 3f, "it turns well over half around");
            }
            Assert.Less(SwarmFeelRules.PieceTime(0.1f, 1f), SwarmFeelRules.PieceTime(0.1f, 0f), "the pieces do not all start together");
            Vector3 wild = SwarmFeelRules.PieceFlight(1f, 0.5f, new Vector3(500f, 0f, 0f), Vector3.up);
            Assert.Less(wild.magnitude, 6f, "a mad push is capped");
        }

        [Test]
        public void AKillThrowsFourToSixLoosePieces()
        {
            for (int k = 0; k < SwarmMesh.Kinds; k++)
                for (int i = 0; i <= 50; i++)
                {
                    int n = SwarmFeelRules.KillShards(k, i / 50f);
                    Assert.IsTrue(n >= 4 && n <= 6, "pieces " + n);
                }
            Assert.AreEqual(4, SwarmFeelRules.KillShards(0, float.NaN));
        }

        [Test]
        public void TheNumbersOfASwarmerSurviveThePacking()
        {
            for (int index = 0; index < SwarmMesh.Most; index += 7)
                for (int h = 0; h <= 10; h++)
                {
                    float packed = SwarmFeelRules.PackHurt(index, h / 10f);
                    Assert.AreEqual(index, (int)Mathf.Floor(packed), "the number of the swarmer");
                    Assert.AreEqual(h / 10f, SwarmFeelRules.UnpackHurt(packed), 2e-3f);
                }
            for (int mark = 0; mark <= 4; mark++)
                for (int r = 0; r <= 10; r++)
                {
                    float packed = SwarmFeelRules.PackMark(mark, r / 10f);
                    Assert.AreEqual(mark, SwarmFeelRules.UnpackMark(packed));
                    Assert.AreEqual(r / 10f, SwarmFeelRules.UnpackRise(packed), 2e-3f);
                }
            Assert.AreEqual(0, SwarmFeelRules.UnpackMark(SwarmFeelRules.PackMark(-2, 0.5f)));
            Assert.AreEqual(4, SwarmFeelRules.UnpackMark(SwarmFeelRules.PackMark(9, 0.5f)));
        }

        [Test]
        public void NothingTurnsIntoANumberThatIsNotOne()
        {
            float[] bad = { float.NaN, float.PositiveInfinity, float.NegativeInfinity, -5f, 0f, 0.5f, 1f, 7f, 1e30f };
            foreach (float v in bad)
            {
                Assert.IsTrue(SwarmFeelRules.Real(SwarmFeelRules.Clean(v, 0f, 1f)));
                Assert.IsTrue(SwarmFeelRules.Real(SwarmFeelRules.PackHurt(3, v)));
                Assert.IsTrue(SwarmFeelRules.Real(SwarmFeelRules.PackMark(2, v)));
                Assert.IsTrue(SwarmFeelRules.Real(SwarmFeelRules.Reach(v, v, v)));
                Assert.IsTrue(SwarmFeelRules.Real(SwarmFeelRules.Air(v)));
                Assert.IsTrue(SwarmFeelRules.Real(SwarmFeelRules.PieceSize(v, v)));
                Assert.IsTrue(SwarmFeelRules.Real(SwarmFeelRules.PieceTurn(v, v)));
                Vector3 push = SwarmFeelRules.CleanPush(new Vector3(v, 1f, v));
                Assert.IsTrue(SwarmFeelRules.Real(push.x) && SwarmFeelRules.Real(push.y) && SwarmFeelRules.Real(push.z));
                Assert.LessOrEqual(push.magnitude, SwarmFeelRules.PushMost + 1e-3f);
                Vector3 fly = SwarmFeelRules.PieceFlight(v, v, new Vector3(v, v, v), new Vector3(v, 0f, 0f) * 0f);
                Assert.IsTrue(SwarmFeelRules.Real(fly.x) && SwarmFeelRules.Real(fly.y) && SwarmFeelRules.Real(fly.z), "flight with " + v);
                for (int k = -1; k <= SwarmMesh.Kinds; k++)
                {
                    float along, up;
                    SwarmFeelRules.Foot(k, v, v, v, out along, out up);
                    Assert.IsTrue(SwarmFeelRules.Real(along) && SwarmFeelRules.Real(up), "foot with " + v);
                }
            }
        }

        [Test]
        public void ASweepThroughThirtyBurstsTenTimesAndSoundsFourTimesInATenthOfASecond()
        {
            SwarmGate bursts = new SwarmGate(SwarmFeelRules.BurstsMost, SwarmFeelRules.CapSeconds);
            SwarmGate sounds = new SwarmGate(SwarmFeelRules.SoundsMost, SwarmFeelRules.CapSeconds);
            int shown = 0, heard = 0;
            for (int i = 0; i < 30; i++)
            {
                if (!bursts.Ask(5f)) continue;
                shown++;
                if (sounds.Ask(5f)) heard++;
            }
            Assert.AreEqual(10, shown);
            Assert.AreEqual(4, heard);
            Assert.AreEqual(20, bursts.Held);
            Assert.IsFalse(bursts.Ask(5.09f), "still inside the tenth of a second");
            Assert.IsTrue(bursts.Ask(5.101f), "the oldest one has passed out of it");
            // Fifty kills in two seconds, spread evenly: nothing is held back.
            SwarmGate even = new SwarmGate(SwarmFeelRules.BurstsMost, SwarmFeelRules.CapSeconds);
            for (int i = 0; i < 50; i++) Assert.IsTrue(even.Ask(10f + i * 0.04f));
            // In any stretch of a tenth of a second there are never more than the cap.
            SwarmGate any = new SwarmGate(4, 0.1f);
            System.Collections.Generic.List<float> passed = new System.Collections.Generic.List<float>();
            for (int i = 0; i < 400; i++)
            {
                float now = i * 0.007f;
                if (any.Ask(now)) passed.Add(now);
            }
            for (int i = 0; i + 4 < passed.Count; i++) Assert.GreaterOrEqual(passed[i + 4] - passed[i], 0.1f - 1e-4f);
            Assert.IsTrue(any.Ask(0f), "a clock that jumped back opens the gate");
            any.Clear();
            Assert.AreEqual(0, any.Passed + any.Held);
        }

        [Test]
        public void AChainGrowsThickerJumpsATwentiethApartAndKnowsWhenItGoesOn()
        {
            float last = 0f;
            for (int hop = 0; hop < 20; hop++)
            {
                float w = SwarmFeelRules.ChainWidth(hop);
                Assert.GreaterOrEqual(w, last);
                Assert.GreaterOrEqual(w, 0.22f - 1e-5f);
                Assert.LessOrEqual(w, 0.28f + 1e-5f);
                last = w;
            }
            Assert.Greater(SwarmFeelRules.ChainWidth(11), SwarmFeelRules.ChainWidth(0), "a late jump is thicker than the first");
            // Twelve jumps asked for in one moment are shown 0.05 s apart.
            float shownAt = -99f, now = 20f;
            for (int hop = 0; hop < 12; hop++)
            {
                shownAt = SwarmFeelRules.ChainShowAt(now, shownAt, hop > 0);
                Assert.AreEqual(now + hop * SwarmFeelRules.HopSeconds, shownAt, 1e-4f);
            }
            Assert.AreEqual(30f, SwarmFeelRules.ChainShowAt(30f, 20f, true), 1e-5f, "a caller that already waits is not slowed down");
            Assert.IsTrue(SwarmFeelRules.ChainGoesOn(new Vector3(1f, 0f, 1f), new Vector3(1.2f, 0.4f, 1f), 0.05f));
            Assert.IsFalse(SwarmFeelRules.ChainGoesOn(new Vector3(9f, 0f, 1f), new Vector3(1f, 0f, 1f), 0.05f), "it starts somewhere else");
            Assert.IsFalse(SwarmFeelRules.ChainGoesOn(Vector3.zero, Vector3.zero, 2f), "too long ago");
            Assert.Less(SwarmFeelRules.HopSeconds, SwarmFeelRules.ChainEndsAfter, "the ring waits longer than one jump takes");
            Assert.AreEqual(1f, SwarmFeelRules.RoarPitch(1), 1e-5f);
            Assert.Greater(SwarmFeelRules.RoarPitch(3), SwarmFeelRules.RoarPitch(2));
            Assert.LessOrEqual(SwarmFeelRules.RoarPitch(40), 1.5f);
        }
    }
}
