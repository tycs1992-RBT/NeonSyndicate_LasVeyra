using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// The bodies of the gauntlet forms, solved with the real pose solver: every form that has rows has the rows it must have,
    /// its weapon reaches the enemy at the hit, the hands stay outside the body, the body snaps into the wind-up, nothing is
    /// NaN, and no two forms stand alike.
    /// </summary>
    public sealed class FormPoseTests
    {
        private const float Dt = 1f / 120f;
        private static readonly ArmKind[] FirstSix = { ArmKind.Ember, ArmKind.Storm, ArmKind.EmberClaws, ArmKind.StormWhip, ArmKind.EmberMaul, ArmKind.StormSpear };

        private sealed class Shot
        {
            public Vector3[] Rest, Wind, Hit, End;
        }

        private static PoseInput Input(ArmKind form)
        {
            PoseInput p = PoseInput.Idle();
            p.Ready = 1f;
            p.Form1 = (int)form + 1;
            return p;
        }

        private static MeleeMove MoveOf(ArmKind form, FormSlot slot)
        {
            MeleeClass c = GauntletMoves.ClassOf(form);
            if (slot >= FormSlot.Light1 && slot <= FormSlot.Light4)
            {
                MeleeMove[] l = GauntletMoves.Lights(c, 1);
                int i = (int)slot - (int)FormSlot.Light1;
                return i < l.Length ? l[i] : null;
            }
            switch (slot)
            {
                case FormSlot.More: { MeleeMove[] l = GauntletMoves.Lights(c, GauntletRules.MasteryLevels); return l[l.Length - 1]; }
                case FormSlot.Heavy: return GauntletMoves.Heavy(c);
                case FormSlot.Dash: return GauntletMoves.Running(c);
                case FormSlot.Roll: return GauntletMoves.RollAttack(c);
                case FormSlot.Counter: return GauntletMoves.Riposte(c);
                case FormSlot.Air: return GauntletMoves.InAir(c, false);
                case FormSlot.Plunge: return GauntletMoves.InAir(c, true);
                case FormSlot.Launch: return GauntletMoves.Enders(c)[1];
                case FormSlot.Finish: return GauntletMoves.Enders(c)[2];
            }
            return null;
        }

        private static Vector3[] World(HumanoidPose pose, string what)
        {
            for (int i = 0; i < pose.Local.Length; i++) Assert.IsTrue(TestData.Finite(pose.Local[i]), what + ": bone " + RigLayout.Names[i] + " is NaN");
            Assert.IsTrue(TestData.Finite(pose.HipsPosition), what + ": hips are NaN");
            Quaternion[] rot;
            return TestData.PoseWorld(pose, Vector3.zero, 0f, out rot);
        }

        /// <summary>Plays one slot of a form from the rest pose in real time and keeps the body at the end of the wind-up, of the hit and of the follow through.</summary>
        private static Shot Play(ArmKind form, FormSlot slot)
        {
            RigLayout L = RigLayout.From(Appearance.Malik());
            HumanoidPose pose = new HumanoidPose(L);
            PoseInput p;
            string what = form + " " + slot;
            for (int i = 0; i < 240; i++) { p = Input(form); pose.Solve(ref p, Dt); }
            Shot s = new Shot();
            s.Rest = World(pose, what);
            if (slot == FormSlot.Rest) return s;
            MeleeMove m = MoveOf(form, slot);
            float wind = m != null ? m.Windup : 0.21f, act = m != null ? m.Active : 0.12f, total = m != null ? m.Total : 0.6f;
            float follow = wind + act + (total - wind - act) * 0.45f;
            int steps = Mathf.CeilToInt(total / Dt);
            for (int i = 1; i <= steps; i++)
            {
                float t = i * Dt;
                p = Input(form);
                p.FormSlot = (int)slot;
                p.AttackT = Mathf.Clamp01(slot == FormSlot.Charge ? Mathf.Min(t, wind * 0.95f) / total : t / total);
                p.AttackWindup = wind / total;
                p.AttackActive = act / total;
                pose.Solve(ref p, Dt);
                Vector3[] w = World(pose, what);
                if (s.Wind == null && t >= wind - 1e-4f) s.Wind = w;
                if (s.Hit == null && t >= wind + act - 1e-4f) s.Hit = w;
                if (s.End == null && t >= follow - 1e-4f) s.End = w;
            }
            return s;
        }

        private static Vector3 Tip(Vector3[] w, ArmKind form, float scale, float most)
        {
            Vector3 fore = (w[RigLayout.HandR] - w[RigLayout.ForearmR]).normalized;
            return w[RigLayout.ForearmR] + fore * Mathf.Min(most, LookArmRules.Tip(form)) * scale;
        }

        private static float ToSegment(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a;
            float u = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
            return (p - (a + ab * u)).magnitude;
        }

        private static List<ArmKind> SetForms()
        {
            List<ArmKind> all = new List<ArmKind>();
            for (int f = 0; f < GauntletRules.Forms; f++) if (FormPoseBook.Get((ArmKind)f, FormSlot.Rest).Set) all.Add((ArmKind)f);
            return all;
        }

        [Test]
        public void TheFirstSixFormsHaveEveryRowTheyMustHave()
        {
            foreach (ArmKind form in FirstSix)
            {
                int lights = GauntletMoves.Lights(GauntletMoves.ClassOf(form), 1).Length;
                Assert.IsTrue(FormPoseBook.Get(form, FormSlot.Rest).Set, form + " rest");
                for (int i = 0; i < lights; i++)
                {
                    // The third hit of the bow is a push kick: a row has no leg, so the shared kick stays.
                    if (form == ArmKind.GlassBow && i == 2) continue;
                    Assert.IsTrue(FormPoseBook.Get(form, (FormSlot)((int)FormSlot.Light1 + i)).Set, form + " light " + (i + 1));
                }
                foreach (FormSlot slot in new[] { FormSlot.More, FormSlot.Heavy, FormSlot.Charge, FormSlot.Launch, FormSlot.Dash, FormSlot.Air, FormSlot.Plunge, FormSlot.Far, FormSlot.Special })
                    Assert.IsTrue(FormPoseBook.Get(form, slot).Set, form + " " + slot);
            }
        }

        [Test]
        public void EveryFormThatStandsHasItsLightsHeavyChargeFarAndSpecial()
        {
            foreach (ArmKind form in SetForms())
            {
                int lights = GauntletMoves.Lights(GauntletMoves.ClassOf(form), 1).Length;
                for (int i = 0; i < lights; i++)
                {
                    // The third hit of the bow is a push kick: a row has no leg, so the shared kick stays.
                    if (form == ArmKind.GlassBow && i == 2) continue;
                    Assert.IsTrue(FormPoseBook.Get(form, (FormSlot)((int)FormSlot.Light1 + i)).Set, form + " light " + (i + 1));
                }
                foreach (FormSlot slot in new[] { FormSlot.Heavy, FormSlot.Charge, FormSlot.Far, FormSlot.Special })
                    Assert.IsTrue(FormPoseBook.Get(form, slot).Set, form + " " + slot);
            }
        }

        [Test]
        public void EveryRowSnapsIntoItsWindUp()
        {
            for (int f = 0; f < GauntletRules.Forms; f++)
                for (int s = 1; s < (int)FormSlot.Count; s++)
                {
                    FormMove m = FormPoseBook.Get((ArmKind)f, (FormSlot)s);
                    if (!m.Set) continue;
                    Assert.GreaterOrEqual(m.Snap, 0.35f, (ArmKind)f + " " + (FormSlot)s);
                    Assert.LessOrEqual(m.Snap, 1f, (ArmKind)f + " " + (FormSlot)s);
                }
            // The ease: at 0.08 s the pose shows at least the snap share, never goes back, and ends whole.
            foreach (float wind in new[] { 0.06f, 0.12f, 0.3f, 0.54f })
                foreach (float snap in new[] { 0.35f, 0.6f, 0.8f })
                {
                    Assert.GreaterOrEqual(HumanoidPose.FormSnapEase(Mathf.Clamp01(0.08f / wind), snap, wind), snap - 1e-4f, "wind " + wind);
                    Assert.AreEqual(1f, HumanoidPose.FormSnapEase(1f, snap, wind), 1e-4f);
                    float was = 0f;
                    for (int i = 0; i <= 50; i++)
                    {
                        float now = HumanoidPose.FormSnapEase(i / 50f, snap, wind);
                        Assert.GreaterOrEqual(now, was - 1e-4f, "the ease never goes back");
                        was = now;
                    }
                }
        }

        [Test]
        public void TheBodyHasMovedByEightHundredthsOfASecond()
        {
            // Slow wind-ups are where the press used to feel late: the weapon hand has travelled at least a third of its way.
            foreach (ArmKind form in FirstSix)
            {
                MeleeMove m = GauntletMoves.Heavy(GauntletMoves.ClassOf(form));
                RigLayout L = RigLayout.From(Appearance.Malik());
                HumanoidPose pose = new HumanoidPose(L);
                PoseInput p;
                for (int i = 0; i < 240; i++) { p = Input(form); pose.Solve(ref p, Dt); }
                Vector3 from = World(pose, form.ToString())[RigLayout.HandR], at = from, to = from;
                for (int i = 1; i * Dt <= m.Windup; i++)
                {
                    p = Input(form);
                    p.FormSlot = (int)FormSlot.Heavy;
                    p.AttackT = i * Dt / m.Total;
                    p.AttackWindup = m.Windup / m.Total;
                    p.AttackActive = m.Active / m.Total;
                    pose.Solve(ref p, Dt);
                    to = World(pose, form.ToString())[RigLayout.HandR];
                    if (Mathf.Abs(i * Dt - 0.08f) < Dt * 0.5f) at = to;
                }
                Assert.GreaterOrEqual((at - from).magnitude, 0.33f * (to - from).magnitude, form + " heavy");
            }
        }

        [Test]
        public void TheWeaponReachesTheEnemyAtTheHit()
        {
            foreach (ArmKind form in FirstSix)
            {
                float scale = RigLayout.From(Appearance.Malik()).Scale;
                for (int s = (int)FormSlot.Light1; s < (int)FormSlot.Count; s++)
                {
                    FormSlot slot = (FormSlot)s;
                    MeleeMove m = MoveOf(form, slot);
                    if (m == null || !FormPoseBook.Get(form, slot).Set) continue;
                    // A hit all around him or out of a fall strikes the ground about him, not a point in front.
                    if (m.Arc >= 300f || slot == FormSlot.Plunge) continue;
                    bool must = slot <= FormSlot.Heavy;
                    float want = m.Range - 0.3f;
                    // The shot of the cannon carries on past the muzzle, the whip lashes out as a rope past the line of the arm,
                    // and the short maul shakes the ground in front of its head.
                    if (form == ArmKind.Storm && slot == FormSlot.Heavy) want -= 0.9f;
                    if (form == ArmKind.StormWhip && (slot == FormSlot.More || slot == FormSlot.Heavy)) want -= 1.0f;
                    if (!must) want -= form == ArmKind.EmberMaul ? 0.9f : 0.1f;
                    float reach = Tip(Play(form, slot).Hit, form, scale, 99f).z + m.Lunge;
                    Assert.GreaterOrEqual(reach, want, form + " " + slot + " (" + m.Name + ") reaches " + reach.ToString("0.00") + " of " + want.ToString("0.00"));
                }
            }
        }

        [Test]
        public void TheHandsStayOutsideTheBody()
        {
            List<string> wrong = new List<string>();
            foreach (ArmKind form in SetForms())
            {
                float scale = RigLayout.From(Appearance.Malik()).Scale;
                for (int s = 0; s < (int)FormSlot.Count; s++)
                {
                    FormSlot slot = (FormSlot)s;
                    if (!FormPoseBook.Get(form, slot).Set) continue;
                    Shot shot = Play(form, slot);
                    Vector3[][] frames = slot == FormSlot.Rest ? new[] { shot.Rest } : slot == FormSlot.Charge ? new[] { shot.Wind } : new[] { shot.Wind, shot.Hit, shot.End };
                    for (int k = 0; k < frames.Length; k++)
                    {
                        Vector3[] w = frames[k];
                        string what = form + " " + slot + " frame " + k;
                        Vector3 low = w[RigLayout.Hips], high = w[RigLayout.Neck], head = w[RigLayout.Head] + new Vector3(0f, 0.1f * scale, 0f);
                        Clear(wrong, ToSegment(w[RigLayout.HandR], low, high), 0.11f * scale, what + ": weapon hand in the body");
                        Clear(wrong, ToSegment(w[RigLayout.HandL], low, high), 0.11f * scale, what + ": other hand in the body");
                        Clear(wrong, (w[RigLayout.HandR] - head).magnitude, 0.12f * scale, what + ": weapon hand in the head");
                        Clear(wrong, (w[RigLayout.HandL] - head).magnitude, 0.12f * scale, what + ": other hand in the head");
                        if (slot != FormSlot.Rest) continue;
                        // At rest the crystal of the other hand (it runs on past the fist along the forearm) points clear of him too.
                        Vector3 fore = (w[RigLayout.HandL] - w[RigLayout.ForearmL]).normalized;
                        for (float d = 0.1f; d <= 0.36f; d += 0.05f)
                        {
                            Vector3 at = w[RigLayout.HandL] + fore * d * scale;
                            Clear(wrong, ToSegment(at, low, high), 0.12f * scale, what + ": the crystal of the other hand stabs his body");
                            Clear(wrong, (at - head).magnitude, 0.13f * scale, what + ": the crystal of the other hand stabs his head");
                            Clear(wrong, at.y, 0.05f, what + ": the crystal of the other hand is in the ground");
                        }
                    }
                }
            }
            Assert.IsEmpty(wrong, string.Join("\n", wrong.ToArray()));
        }

        /// <summary>Notes a distance that is too small, so one run names every pose that is wrong.</summary>
        private static void Clear(List<string> wrong, float got, float least, string what)
        {
            if (!(got > least)) wrong.Add(what + " (" + got.ToString("0.000") + " of " + least.ToString("0.000") + ")");
        }

        [Test]
        public void NoTwoFormsStandAlike()
        {
            List<ArmKind> forms = SetForms();
            float scale = RigLayout.From(Appearance.Malik()).Scale;
            int[] bones = { RigLayout.Hips, RigLayout.Head, RigLayout.HandR, RigLayout.HandL, RigLayout.ForearmR, RigLayout.FootL, RigLayout.FootR };
            List<Vector3[]> shapes = new List<Vector3[]>();
            foreach (ArmKind form in forms)
            {
                Vector3[] w = Play(form, FormSlot.Rest).Rest;
                Vector3[] shape = new Vector3[bones.Length + 1];
                for (int i = 0; i < bones.Length; i++) shape[i] = w[bones[i]];
                // The weapon counts by its first 0.9 m, so the long whip does not drown the rest.
                shape[bones.Length] = Tip(w, form, scale, 0.9f);
                shapes.Add(shape);
            }
            for (int a = 0; a < forms.Count; a++)
                for (int b = a + 1; b < forms.Count; b++)
                {
                    float sum = 0f;
                    for (int i = 0; i < shapes[a].Length; i++) sum += (shapes[a][i] - shapes[b][i]).sqrMagnitude;
                    float apart = Mathf.Sqrt(sum / shapes[a].Length);
                    Assert.Greater(apart, 0.15f * scale, forms[a] + " and " + forms[b] + " stand alike (" + apart.ToString("0.00") + " m apart)");
                }
        }

        [Test]
        public void AFormWithoutRowsKeepsTheSharedMoves()
        {
            Assert.IsFalse(FormPoseBook.Get((ArmKind)99, FormSlot.Rest).Set);
            Assert.AreEqual(1f, FormPoseBook.Style((ArmKind)99).StepScale, 1e-6f);
            Assert.AreEqual(FormSlot.Count, FormPoseBook.SlotOf(MeleeClass.Fists, null));
            MeleeClass c = GauntletMoves.ClassOf(ArmKind.Ember);
            Assert.AreEqual(FormSlot.Light1, FormPoseBook.SlotOf(c, GauntletMoves.Lights(c, 1)[0]));
            Assert.AreEqual(FormSlot.Heavy, FormPoseBook.SlotOf(c, GauntletMoves.Heavy(c)));
            // No form set: the solver is as it was (the slot alone changes nothing).
            RigLayout L = RigLayout.From(Appearance.Malik());
            HumanoidPose one = new HumanoidPose(L), two = new HumanoidPose(L);
            for (int i = 0; i < 90; i++)
            {
                PoseInput p = PoseInput.Idle(), q = PoseInput.Idle();
                p.Ready = q.Ready = 1f;
                p.AttackT = q.AttackT = i < 30 ? -1f : (i - 30) / 60f;
                p.AttackAnim = q.AttackAnim = MeleeAnim.SlashRight;
                q.FormSlot = (int)FormSlot.Light1;
                one.Solve(ref p, Dt);
                two.Solve(ref q, Dt);
            }
            for (int i = 0; i < one.Local.Length; i++) Assert.AreEqual(one.Local[i].w, two.Local[i].w, 1e-6f);
        }
    }
}
