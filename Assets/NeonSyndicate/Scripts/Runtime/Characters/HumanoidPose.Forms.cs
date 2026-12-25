using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The body of the twelve gauntlet forms: how he stands in a fight with a form on his arm and how he moves through each of
    /// its hits. The rows come from <see cref="FormPoseBook"/>. A form with a row of its own for a move is posed here from that
    /// row alone; a move without a row keeps the shared keys, bent by the style of the form. The crystal weapon rides the
    /// forearm, so the way a row points the weapon is the way the forearm points.
    /// </summary>
    public sealed partial class HumanoidPose
    {
        /// <summary>Seconds after the press at which the body has reached the snap share of the wind-up.</summary>
        public const float FormSnapSeconds = 0.08f;

        // The rows of the move that is being struck now (filled by FormKeys, read by FormStrike in the same frame).
        private FormKey _formWind, _formHit, _formEnd;
        private float _formSnap, _formSeconds;

        /// <summary>The form of the main hand, or false when no gauntlet form is set.</summary>
        private static bool FormOf(ref PoseInput p, out ArmKind form)
        {
            form = (ArmKind)(p.Form1 - 1);
            return p.Form1 > 0 && p.Form1 <= GauntletRules.Forms + 1;
        }

        /// <summary>
        /// A form's own keys replace the shared ones (true), else the shared ones are bent by the style of the form (false).
        /// While a heavy charges (slot Charge) the wind-up is the held pose and the hit and the end are those of the heavy.
        /// </summary>
        private bool FormKeys(ref PoseInput p, MeleeAnim anim, float W, ref Key k1, ref Key k2, ref Key k3)
        {
            ArmKind form;
            if (!FormOf(ref p, out form)) return false;
            FormSlot slot = (FormSlot)p.FormSlot;
            FormMove m = slot > FormSlot.Rest && slot < FormSlot.Count ? FormPoseBook.Get(form, slot) : default(FormMove);
            if (slot == FormSlot.Charge)
            {
                FormMove heavy = FormPoseBook.Get(form, FormSlot.Heavy);
                if (!m.Set) m = heavy;
                else if (heavy.Set)
                {
                    m.Hit = heavy.Hit;
                    m.End = heavy.End;
                }
            }
            if (slot == FormSlot.Heavy && m.Set && p.FormCharge > 0f)
            {
                FormMove held = FormPoseBook.Get(form, FormSlot.Charge);
                if (held.Set) m.Wind = LerpForm(ref m.Wind, ref held.Wind, p.FormCharge, p.FormCharge);
            }
            if (!m.Set)
            {
                FormStyle st = FormPoseBook.Style(form);
                Bend(ref k1, ref st);
                Bend(ref k2, ref st);
                Bend(ref k3, ref st);
                return false;
            }
            _formWind = m.Wind;
            _formHit = m.Hit;
            _formEnd = m.End;
            _formSnap = Mathf.Clamp(m.Snap, 0.35f, 1f);
            _formSeconds = p.FormTime > 0.05f ? p.FormTime : FormSeconds(form, slot);
            k1 = ToKey(ref m.Wind);
            k2 = ToKey(ref m.Hit);
            k3 = ToKey(ref m.End);
            return true;
        }

        private static void Bend(ref Key k, ref FormStyle st)
        {
            k.Drop += st.Crouch;
            k.Pitch += st.Lean;
            k.Yaw += st.HipTurn;
            k.Step *= st.StepScale;
            k.Back *= st.StepScale;
        }

        private static Key ToKey(ref FormKey f)
        {
            Key k = new Key();
            k.Yaw = f.Yaw; k.Twist = f.Twist; k.Pitch = f.Pitch; k.Drop = f.Drop; k.Step = f.Step; k.Back = f.Back;
            k.R = f.R; k.RPole = f.RPole; k.RBlade = f.RBlade; k.REdge = f.REdge; k.L = f.L; k.LPole = f.LPole;
            k.RMid = f.RMid; k.RBladeMid = f.RBladeMid; k.HasL = f.HasL; k.HasMid = f.HasMid;
            return k;
        }

        /// <summary>How long the whole move of a slot lasts in seconds (from the table of the gauntlets), 0.6 when it has no row there.</summary>
        public static float FormSeconds(ArmKind form, FormSlot slot)
        {
            if ((int)form == FormPoseBook.Hands) return FormPoseBook.HandSeconds(slot);
            MeleeClass c = GauntletMoves.ClassOf(form);
            MeleeMove m = null;
            switch (slot)
            {
                case FormSlot.Light1:
                case FormSlot.Light2:
                case FormSlot.Light3:
                case FormSlot.Light4:
                {
                    MeleeMove[] l = GauntletMoves.Lights(c, 1);
                    int i = (int)slot - (int)FormSlot.Light1;
                    if (i < l.Length) m = l[i];
                    break;
                }
                case FormSlot.More:
                {
                    MeleeMove[] l = GauntletMoves.Lights(c, GauntletRules.MasteryLevels);
                    m = l[l.Length - 1];
                    break;
                }
                case FormSlot.Heavy:
                case FormSlot.Charge: m = GauntletMoves.Heavy(c); break;
                case FormSlot.Dash: m = GauntletMoves.Running(c); break;
                case FormSlot.Roll: m = GauntletMoves.RollAttack(c); break;
                case FormSlot.Counter: m = GauntletMoves.Riposte(c); break;
                case FormSlot.Air: m = GauntletMoves.InAir(c, false); break;
                case FormSlot.Plunge: m = GauntletMoves.InAir(c, true); break;
                case FormSlot.Launch: m = GauntletMoves.Enders(c)[1]; break;
                case FormSlot.Finish: m = GauntletMoves.Enders(c)[2]; break;
            }
            return m != null && m.Total > 0.05f ? m.Total : 0.6f;
        }

        /// <summary>
        /// How much of the wind-up pose the body shows at the share u of the wind-up time: it jumps to the snap share within
        /// <see cref="FormSnapSeconds"/> and settles into the rest of it after that. Pure, for the tests.
        /// </summary>
        public static float FormSnapEase(float u, float snap, float windSeconds)
        {
            u = Mathf.Clamp01(u);
            // The filter after the pose lags by about 0.03 s, so the pose itself is there a little sooner.
            float at = windSeconds > 1e-4f ? (FormSnapSeconds - 0.03f) / windSeconds : 1f;
            if (at >= 0.999f) return Mathf.Max(E3(u), snap * EOut(u));
            if (u < at) return snap * EOut(u / at);
            return snap + (1f - snap) * E3((u - at) / (1f - at));
        }

        private static FormKey LerpForm(ref FormKey a, ref FormKey b, float body, float hand)
        {
            FormKey k = new FormKey();
            k.Yaw = Mathf.Lerp(a.Yaw, b.Yaw, body);
            k.Pitch = Mathf.Lerp(a.Pitch, b.Pitch, body);
            k.Drop = Mathf.Lerp(a.Drop, b.Drop, body);
            k.Step = Mathf.Lerp(a.Step, b.Step, body);
            k.Back = Mathf.Lerp(a.Back, b.Back, body);
            k.Wide = Mathf.Lerp(a.Wide, b.Wide, body);
            // The chest and the hand follow the hips.
            k.Twist = Mathf.Lerp(a.Twist, b.Twist, hand);
            k.R = Vector3.Lerp(a.R, b.R, hand);
            k.RPole = Vector3.Lerp(a.RPole, b.RPole, hand);
            k.RBlade = Nrm(Vector3.Lerp(Nrm(a.RBlade), Nrm(b.RBlade), hand));
            if (k.RBlade.sqrMagnitude < 0.5f) k.RBlade = hand < 0.5f ? a.RBlade : b.RBlade;
            k.REdge = Vector3.Lerp(a.REdge, b.REdge, hand);
            k.HasL = a.HasL || b.HasL;
            if (a.HasL && b.HasL)
            {
                k.L = Vector3.Lerp(a.L, b.L, hand);
                k.LPole = Vector3.Lerp(a.LPole, b.LPole, hand);
            }
            else if (a.HasL) { k.L = a.L; k.LPole = a.LPole; k.HasL = hand < 0.5f; }
            else if (b.HasL) { k.L = b.L; k.LPole = b.LPole; k.HasL = hand >= 0.5f; }
            FormPoseBook.CarryHands(ref a, ref b, hand, ref k);
            return k;
        }

        /// <summary>Wind-up to hit: with a point halfway the hand goes through it on a curve and the weapon sweeps through its direction.</summary>
        private static FormKey StrikeForm(ref FormKey a, ref FormKey b, float body, float hand)
        {
            FormKey k = LerpForm(ref a, ref b, body, hand);
            if (!b.HasMid) return k;
            Vector3 c = 2f * b.RMid - 0.5f * (a.R + b.R);
            float it = 1f - hand;
            Vector3 at = it * it * a.R + 2f * it * hand * c + hand * hand * b.R;
            if (k.HasL && a.HasL && b.HasL && (b.L - b.R).sqrMagnitude < 0.09f) k.L += at - k.R; // a hand on the haft stays on it
            k.R = at;
            if (a.RBlade.sqrMagnitude > 0.5f && b.RBlade.sqrMagnitude > 0.5f && b.RBladeMid.sqrMagnitude > 0.5f)
                Sweep(Nrm(a.RBlade), Nrm(b.RBladeMid), Nrm(b.RBlade), a.REdge, b.REdge, hand, out k.RBlade, out k.REdge);
            return k;
        }

        /// <summary>The whole body for one key of a form. With feet false the legs of the given body stay (he is walking).</summary>
        private Body FormBody(ref Body b, ref FormKey k, bool feet, float share)
        {
            Body a = b;
            float s = _s;
            float lean = (k.Step - k.Back) * 0.45f;
            a.Pelvis = feet ? new Vector3(0f, _h0 - (k.Drop + 0.02f) * s, lean * s) : new Vector3(b.Pelvis.x, b.Pelvis.y - k.Drop * s * share, b.Pelvis.z);
            a.Hips = QMath.AY(k.Yaw * share);
            a.Spine = QMath.AX(k.Pitch * 0.55f * share) * QMath.AY(k.Twist * 0.45f * share);
            a.Chest = QMath.AX(k.Pitch * 0.45f * share) * QMath.AY(k.Twist * 0.55f * share);
            float look = -(k.Yaw + k.Twist) * share;
            a.Neck = QMath.AY(look * 0.4f);
            a.Head = QMath.AX(-k.Pitch * 0.6f * share) * QMath.AY(look * 0.5f);
            Vector3 off = feet ? Vector3.zero : new Vector3(b.Pelvis.x, b.Pelvis.y - _h0 + 0.02f * s, b.Pelvis.z - lean * s);
            Vector3 rHand = new Vector3(k.R.x * s, k.R.y * s, k.R.z * s) + off;
            a.AR = IkArm(ref a, 1, rHand, k.RPole);
            // The crystal rides the forearm: the elbow goes where the weapon comes from.
            if (k.RBlade.sqrMagnitude > 0.5f) a.AR.Elbow = rHand - Nrm(k.RBlade) * _lf;
            a.AR.Wrist = QMath.AX(-12f);
            if (k.HasL)
            {
                a.AL = IkArm(ref a, -1, new Vector3(k.L.x * s, k.L.y * s, k.L.z * s) + off, k.LPole);
                a.AL.Wrist = QMath.AX(-12f);
            }
            else
            {
                // The free hand balances the move, away from the body so its own crystal points clear of him.
                Vector3 bal = QMath.AY((k.Yaw + k.Twist) * 0.7f) * S(-0.3f, 1.2f - k.Drop, 0.2f) + off;
                a.AL = IkArm(ref a, -1, bal, new Vector3(-0.3f, -0.6f, -0.8f));
                a.AL.Wrist = QMath.AX(-15f);
            }
            if (k.Shaped)
            {
                HandWish(ref a.AR, 1, k.PalmR, k.FingersR);
                HandWish(ref a.AL, -1, k.PalmL, k.FingersL);
            }
            if (feet)
            {
                Vector3 ankle = new Vector3(0f, _ankleH, 0f);
                float open = Mathf.Clamp(k.Yaw, -70f, 70f);
                a.LL.Ankle = S(-0.12f - k.Wide, 0f, 0.06f + k.Step) + ankle;
                a.LR.Ankle = S(0.12f + k.Wide, 0f, -0.07f - k.Back) + ankle;
                a.LL.Foot = QMath.AY(-10f + Mathf.Min(0f, open) * 0.7f);
                a.LR.Foot = QMath.AY(24f + Mathf.Max(0f, open) * 0.7f);
                a.LL.KneeDir = QMath.AY(-10f + Mathf.Min(0f, open) * 0.6f) * Vector3.forward;
                a.LR.KneeDir = QMath.AY(20f + Mathf.Max(0f, open) * 0.6f) * Vector3.forward;
                a.LL.Lift = a.LR.Lift = 0f;
                a.Plant = 1f;
            }
            return a;
        }

        /// <summary>
        /// Poses a hit from the rows that <see cref="FormKeys"/> has just taken: snap into the wind-up, the hips lead the hit and
        /// the hand follows, the end carries through. Returns true: the shared attack pose is not used for this move.
        /// </summary>
        private bool FormStrike(ref PoseInput p, ref Body b, bool mirror, float t, float W, float A)
        {
            float R0 = W + A;
            float follow = R0 + (1f - R0) * 0.45f;
            FormKey k;
            float w = 1f;
            if (t < W)
            {
                k = _formWind;
                w = (FormSlot)p.FormSlot == FormSlot.Charge ? E3(t / W * 4f) : FormSnapEase(t / W, _formSnap, W * _formSeconds);
            }
            else if (t < R0)
            {
                float u = (t - W) / A;
                k = StrikeForm(ref _formWind, ref _formHit, EOut(u), EOut((u - 0.12f) / 0.88f));
            }
            else if (t < follow)
            {
                float u = E3((t - R0) / (follow - R0));
                k = LerpForm(ref _formHit, ref _formEnd, u, u);
            }
            else
            {
                k = _formEnd;
                w = 1f - E3((t - follow) / (1f - follow));
            }
            if ((FormSlot)p.FormSlot == FormSlot.Beam && k.Shaped) BeamShake(ref k);
            Body a = FormBody(ref b, ref k, true, 1f);
            a.Urgency = 1f;
            if (w > 0.4f) WishShapes(ref k, mirror);
            // A spin is a real one: the whole body turns once around with the crystal held out, on a quick hop (see Attack).
            bool spin = p.AttackAnim == MeleeAnim.SpinSlash;
            float turn = spin ? -360f * SS(W * 0.8f, R0 + (follow - R0) * 0.4f, t) : 0f;
            _spinYaw = mirror ? -turn : turn;
            if (spin)
            {
                float hop = SS(W * 0.75f, W, t) * (1f - SS(R0, R0 + (follow - R0) * 0.45f, t)) * 0.06f * _s;
                a.Pelvis.y += hop;
                a.LL.Ankle.y += hop;
                a.LR.Ankle.y += hop * 1.6f;
                a.LL.Lift = hop;
                a.LR.Lift = hop * 1.6f;
                a.Plant = Mathf.Max(1f - SS(W * 0.8f, W * 0.95f, t), SS(R0 + (follow - R0) * 0.4f, R0 + (follow - R0) * 0.6f, t));
            }
            if (mirror) MirrorBody(ref a);
            Blend(ref b, ref a, w);
            return true;
        }

        /// <summary>
        /// The body of an answer (guard, parry, catch, clash), set from outside by whoever shows the answer (BattleFx): the kind
        /// as (int)AnswerPose, how much of it shows (0 to 1) and which of its two poses (0 to 1). 0 kind or 0 weight: nothing.
        /// </summary>
        public int AnswerKind;
        public float AnswerWeight, AnswerPhase;

        /// <summary>The off hand is open, palm to the enemy, by this share right now (the reach of a Catch); the grip code may read it.</summary>
        public float AnswerOpenPalm { get { return AnswerKind > 0 ? AnswerPoseRules.OpenPalm((AnswerPose)AnswerKind, AnswerPhase) * Mathf.Clamp01(AnswerWeight) : 0f; } }

        /// <summary>
        /// Lays the body of an answer over everything else he does. Standing on the ground it takes the whole body, feet
        /// planted; in the air the legs stay. The loaded arm of a Catch is the off arm alone, so he walks and strikes with it.
        /// </summary>
        private void FormAnswer(ref PoseInput p, ref Body b)
        {
            if (AnswerKind <= 0 || AnswerKind >= (int)AnswerPose.Count || AnswerWeight <= 0.001f) return;
            AnswerPose kind = (AnswerPose)AnswerKind;
            float w = Mathf.Clamp01(AnswerWeight), phase = Mathf.Clamp01(AnswerPhase);
            FormKey k = FormPoseBook.Answer(kind, phase);
            float armOnly = AnswerPoseRules.ArmOnly(kind, phase), whole = w * (1f - armOnly);
            // While he walks (a guard on the move) the legs belong to the gait and the answer only takes the upper body;
            // a clash and its ends always plant him.
            bool planted = p.Grounded && (b.Plant >= 0.999f || kind >= AnswerPose.Clash);
            if (whole > 0.001f)
            {
                Body a = FormBody(ref b, ref k, planted, planted ? 1f : 0.6f);
                a.Urgency = 1f;
                if (!planted) { a.Plant = b.Plant; a.LL = b.LL; a.LR = b.LR; }
                float open = AnswerPoseRules.OpenPalm(kind, phase);
                if (open > 0.01f)
                {
                    // Fingers up, palm to the enemy.
                    a.AL.Blade = Vector3.up;
                    a.AL.Edge = Vector3.right;
                    a.AL.HandW = open;
                }
                Blend(ref b, ref a, whole);
            }
            if (armOnly > 0.001f)
            {
                // The off arm alone, on the body as it stands now.
                float s = _s;
                Vector3 off = new Vector3(b.Pelvis.x, b.Pelvis.y - _h0 + (k.Drop + 0.02f) * s, b.Pelvis.z);
                Body a = b;
                a.AL = IkArm(ref a, -1, new Vector3(k.L.x * s, k.L.y * s, k.L.z * s) + off, k.LPole);
                a.AL.Wrist = QMath.AX(-12f);
                Blend(ref b, ref a, w * armOnly);
            }
        }

        /// <summary>How he stands in a fight with the form of his main hand (the Rest row of the form), by the weight of the stance.</summary>
        private void FormRest(ref PoseInput p, ref Body b, float w)
        {
            ArmKind form;
            if (w <= 0.001f || !FormOf(ref p, out form)) return;
            FormMove m = FormPoseBook.Get(form, FormSlot.Rest);
            if (!m.Set) return;
            // While he walks the legs belong to the gait and the form only colours the upper body.
            bool planted = b.Plant >= 0.999f && p.Grounded;
            FormKey k = m.Wind;
            Body a = FormBody(ref b, ref k, planted, planted ? 1f : 0.45f);
            // A slow breath, so the rest pose is alive.
            float breath = Mathf.Sin(_idleT * 1.9f) * 0.006f * _s;
            a.Pelvis.y += breath;
            a.AR.Hand.y += breath * 1.5f;
            a.AL.Hand.y += breath * 1.5f;
            a.Urgency = Mathf.Max(b.Urgency, 0.6f);
            if (!planted) { a.Plant = b.Plant; a.LL = b.LL; a.LR = b.LR; }
            Blend(ref b, ref a, w);
            if (w > 0.6f && p.AttackT < 0f) WishShapes(ref k, false);
        }
    }
}
