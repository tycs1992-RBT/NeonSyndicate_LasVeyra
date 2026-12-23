using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What each fusion does, step by step: the jumps of Plasma Arc, the pull and blast of Cinder Vortex, the line of Railpull, the chain of Flash Freeze, the crystal of the prison.</summary>
    public sealed partial class MarkFusionSystem
    {
        /// <summary>Seconds between two jumps of the plasma and the frost.</summary>
        private const float PlasmaJump = 0.07f, FrostJump = 0.11f;
        private const float PullStep = 0.1f;
        /// <summary>What a pet's Overtone does to the marked enemy itself, as a share of a burst hit.</summary>
        private const float PetEcho = 0.6f;
        /// <summary>How high the prison lifts a person, and how long it takes.</summary>
        private const float PrisonLift = 1.05f, PrisonRise = 0.4f;

        /// <summary>The first moment: who it is about, how long it lives, the sound and the kick.</summary>
        private void Open(MarkFusionCast c)
        {
            MarkFusionNumbers n = MarkFusionRules.Numbers(c.Kind);
            switch (c.Kind)
            {
                case MarkFusionKind.PlasmaArc:
                    Gather(c, c.At, n.Reach, n.Targets);
                    c.Life = 0.85f;
                    Feel(c.At, 0.34f, 0.25f, 0.9f, 0.18f);
                    MarkFusionSounds.Play(MarkFusionSounds.Clip.PlasmaArc, c.At, 1f, 1f);
                    break;
                case MarkFusionKind.Shatterburst:
                    Gather(c, c.At, n.Reach, n.Targets);
                    c.Life = 0.95f;
                    Feel(c.At, 0.42f, 0.7f, 0.8f, 0.2f);
                    MarkFusionSounds.Play(MarkFusionSounds.Clip.Shatterburst, c.At, 1f, 1f);
                    break;
                case MarkFusionKind.CinderVortex:
                    c.Centre = c.Feet + Vector3.up * 1.1f;
                    c.Life = n.Seconds + 0.75f;
                    Gather(c, c.Centre, n.Reach, n.Targets);
                    Kindle(c);
                    Reel(c.Target, n.Seconds);
                    Feel(c.At, 0.26f, 0.5f, 0.3f, n.Seconds);
                    MarkFusionSounds.Play(MarkFusionSounds.Clip.VortexPull, c.Centre, 1f, 1f);
                    break;
                case MarkFusionKind.Railpull:
                    MeasureRail(c);
                    GatherRail(c, n);
                    c.Life = n.Seconds + 0.75f;
                    Feel(c.At, 0.22f, 0.35f, 0.35f, n.Seconds);
                    MarkFusionSounds.Play(MarkFusionSounds.Clip.RailPull, c.At, 0.95f, 1f);
                    break;
                case MarkFusionKind.FlashFreeze:
                    Gather(c, c.At, n.Reach, n.Targets);
                    c.Life = n.Seconds + 0.35f;
                    Feel(c.At, 0.28f, 0.2f, 0.7f, 0.2f);
                    MarkFusionSounds.Play(MarkFusionSounds.Clip.FlashFreeze, c.At, 1f, 1f);
                    break;
                case MarkFusionKind.CrystalPrison:
                    // It closes on the next frame, when the shot that set it off has done everything it does.
                    c.Centre = c.Feet;
                    c.Life = n.Seconds + 1.2f;
                    Feel(c.At, 0.30f, 0.5f, 0.4f, 0.22f);
                    MarkFusionSounds.Play(MarkFusionSounds.Clip.PrisonClose, c.At, 1f, 1f);
                    break;
                case MarkFusionKind.Overtone:
                    c.Life = 0.8f;
                    Feel(c.At, 0.26f, 0.4f, 0.6f, 0.2f);
                    MarkFusionSounds.Play(MarkFusionSounds.Clip.Overtone, c.At, 0.95f, 0.94f + 0.06f * (int)c.Mark);
                    break;
            }
        }

        private void Step(MarkFusionCast c, float dt)
        {
            for (int i = 0; i < c.Others.Count; i++) if (c.Others[i] != null) c.Spots[i] = c.Others[i].ChestPosition;
            switch (c.Kind)
            {
                case MarkFusionKind.PlasmaArc: StepPlasma(c); break;
                case MarkFusionKind.Shatterburst: StepShatter(c); break;
                case MarkFusionKind.CinderVortex: StepVortex(c, dt); break;
                case MarkFusionKind.Railpull: StepRail(c, dt); break;
                case MarkFusionKind.FlashFreeze: StepFrost(c); break;
                case MarkFusionKind.CrystalPrison: StepPrison(c); break;
                case MarkFusionKind.Overtone:
                    // The shot itself was already a quarter stronger. A pet has no shot, and an Underheart boss scales its
                    // burst in its own fight, so for these two the echo does its damage here.
                    if (c.Phase == 0 && c.Age > 0.05f)
                    {
                        Next(c, 1);
                        if (c.Pet) Hurt(c, c.Target, PetEcho, DamageType.Explosion, c.Feet, 3f, 40f);
                        else if (ResonanceSystem.IsUnderBoss(c.Target)) Hurt(c, c.Target, (MarkFusionRules.OvertoneBonus - 1f) / MarkFusionRules.BossShare, DamageType.Explosion, c.Feet, 0f, 0f);
                    }
                    break;
            }
        }

        private static void Next(MarkFusionCast c, int phase)
        {
            c.Phase = phase;
            c.PhaseAge = 0f;
        }

        // ------------------------------------------------------------------ Ember and Storm

        private void StepPlasma(MarkFusionCast c)
        {
            MarkFusionNumbers n = MarkFusionRules.Numbers(c.Kind);
            if (c.Phase == 0 && c.Age > 0.03f)
            {
                Next(c, 1);
                Hurt(c, c.Target, n.Main, DamageType.Fire, c.Feet, 2f, 20f);
            }
            while (c.Phase == 1 && c.Reached < c.Others.Count && c.PhaseAge > PlasmaJump * c.Reached)
            {
                CharacterBase o = c.Others[c.Reached++];
                Hurt(c, o, n.Others, DamageType.Fire, c.At, 3f, 40f);
                Reel(o, 0.7f);
                if (Game.Fx == null || o == null) continue;
                Game.Fx.Sparks(o.ChestPosition, Vector3.up * 4f, Calm ? 8 : 22);
                Game.Fx.FirePuff(o.ChestPosition, 0.8f);
            }
        }

        // ------------------------------------------------------------------ Ember and Glass

        private void StepShatter(MarkFusionCast c)
        {
            if (c.Phase != 0 || c.Age <= 0.03f) return;
            Next(c, 1);
            MarkFusionNumbers n = MarkFusionRules.Numbers(c.Kind);
            StripArmor(c);
            Hurt(c, c.Target, n.Main, DamageType.Explosion, c.Feet, 5f, 60f);
            for (int i = 0; i < c.Others.Count; i++)
            {
                CharacterBase o = c.Others[i];
                Hurt(c, o, n.Others, DamageType.Explosion, c.At, 4f, 40f);
                if (o != null && Game.Fx != null) Game.Fx.GlassBurst(o.ChestPosition, MarkFusionRules.FamilyColor(WarFamily.Glass), Calm ? 4 : 10);
            }
            c.Reached = c.Others.Count;
            if (Game.Fx == null) return;
            Game.Fx.GlassBurst(c.At, MarkFusionRules.FamilyColor(WarFamily.Glass), Calm ? 12 : 40);
            Game.Fx.CrystalBurst(c.At, MarkFusionRules.FamilyColor(WarFamily.Ember), Calm ? 10 : 30, 3f);
        }

        /// <summary>Every plate comes off through the plates' own break path, so pieces fall and sound as always. Never on a boss.</summary>
        private static void StripArmor(MarkFusionCast c)
        {
            if (c.Boss || !MayHurt(c.Target)) return;
            DamageInfo info = DamageInfo.Make(0f, c.At, Vector3.up, PlayerObject, DamageType.Explosion);
            ArmorPlates plates = c.Target.Health.Plates;
            if (plates != null && plates.Worn) plates.StripAll(info);
            else c.Target.Health.Armor = 0f;
        }

        // ------------------------------------------------------------------ Ember and Void

        private void Kindle(MarkFusionCast c)
        {
            Burn(c.Target);
            for (int i = 0; i < c.Others.Count; i++) Burn(c.Others[i]);
        }

        private static void Burn(CharacterBase who)
        {
            if (MayHurt(who) && !ResonanceSystem.IsUnderBoss(who)) who.Health.Burning = Mathf.Max(who.Health.Burning, 2.5f);
        }

        private void StepVortex(MarkFusionCast c, float dt)
        {
            MarkFusionNumbers n = MarkFusionRules.Numbers(c.Kind);
            if (c.Phase == 0)
            {
                c.Tick -= dt;
                if (c.Tick <= 0f)
                {
                    c.Tick = PullStep;
                    float left = Mathf.Max(0.5f, n.Seconds - c.Age + 0.5f);
                    Pull(c.Target, c.Centre, 5f, 0.35f, left);
                    for (int i = 0; i < c.Others.Count; i++) Pull(c.Others[i], c.Centre, 5f, 0.35f, left);
                }
                if (c.Age < n.Seconds) return;
                Next(c, 1);
                Gather(c, c.Centre, n.Reach * 0.6f, n.Targets);
                Hurt(c, c.Target, n.Main, DamageType.Fire, c.Feet, 6f, 60f);
                for (int i = 0; i < c.Others.Count; i++)
                {
                    CharacterBase o = c.Others[i];
                    Hurt(c, o, n.Others, DamageType.Fire, c.Centre, 6f, 60f);
                    if (MayHurt(o) && !ResonanceSystem.IsBossLike(o)) o.Knockdown((MathUtil.Flat(o.ChestPosition - c.Centre).normalized * 3f + Vector3.up * 4f) * (o.IsRagdolled ? 1.6f : 1f), o.ChestPosition, 1f);
                }
                c.Reached = c.Others.Count;
                if (Game.Fx != null)
                {
                    if (Calm) Game.Fx.Flash(c.Centre, MarkFusionRules.FamilyColor(WarFamily.Ember), 4f, 9f, 0.2f);
                    else Game.Fx.ExplosionFx(c.Centre, 3.4f);
                }
                Feel(c.Centre, 0.5f, 1f, 0.6f, 0.3f);
                CombatDirector.HitStop(0.05f);
                MarkFusionSounds.Play(MarkFusionSounds.Clip.VortexBlast, c.Centre, 1f, 1f);
            }
        }

        // ------------------------------------------------------------------ Storm and Void

        /// <summary>How far the rail runs before and behind the marked enemy until something solid stops it.</summary>
        private static void MeasureRail(MarkFusionCast c)
        {
            RaycastHit hit;
            c.Far = Physics.Raycast(c.At, c.Axis, out hit, 13f, Layers.WorldMask, QueryTriggerInteraction.Ignore) ? Mathf.Max(1.5f, hit.distance) : 13f;
            c.Near = Physics.Raycast(c.At, -c.Axis, out hit, 4f, Layers.WorldMask, QueryTriggerInteraction.Ignore) ? hit.distance : 4f;
            float toPlayer = MathUtil.FlatDistance(c.At, Game.PlayerPosition) - 1.5f;
            c.Near = Mathf.Clamp(c.Near, 0.5f, Mathf.Max(0.5f, toPlayer));
        }

        /// <summary>The nearest point of the rail to a body.</summary>
        private static Vector3 OnRail(MarkFusionCast c, Vector3 p)
        {
            float along = Mathf.Clamp(Vector3.Dot(p - c.At, c.Axis), -c.Near + 0.5f, c.Far - 0.6f);
            return c.At + c.Axis * along;
        }

        private void GatherRail(MarkFusionCast c, MarkFusionNumbers n)
        {
            Vector3 middle = c.At + c.Axis * ((c.Far - c.Near) * 0.5f);
            Gather(c, middle, (c.Far + c.Near) * 0.5f + n.Reach * 0.5f, 8);
            for (int i = c.Others.Count - 1; i >= 0; i--)
                if ((c.Others[i].ChestPosition - OnRail(c, c.Others[i].ChestPosition)).magnitude > n.Reach) c.Others.RemoveAt(i);
            if (c.Others.Count > n.Targets) c.Others.RemoveRange(n.Targets, c.Others.Count - n.Targets);
        }

        private void StepRail(MarkFusionCast c, float dt)
        {
            MarkFusionNumbers n = MarkFusionRules.Numbers(c.Kind);
            if (c.Phase != 0) return;
            c.Tick -= dt;
            if (c.Tick <= 0f)
            {
                c.Tick = PullStep;
                if (c.Target != null) Pull(c.Target, OnRail(c, c.Target.ChestPosition), 9f, 0f, 1f);
                for (int i = 0; i < c.Others.Count; i++) if (c.Others[i] != null) Pull(c.Others[i], OnRail(c, c.Others[i].ChestPosition), 9f, 0f, 1f);
            }
            if (c.Age < n.Seconds) return;
            Next(c, 1);
            Vector3 start = c.At - c.Axis * c.Near;
            Hurt(c, c.Target, n.Main, DamageType.Power, start, 6f, 80f);
            for (int i = 0; i < c.Others.Count; i++)
            {
                CharacterBase o = c.Others[i];
                Hurt(c, o, n.Others, DamageType.Power, start, 6f, 80f);
                Reel(o, 1f);
                if (o != null && Game.Fx != null) Game.Fx.Sparks(o.ChestPosition, c.Axis * 6f, Calm ? 6 : 18);
            }
            c.Reached = c.Others.Count;
            Feel(c.At, 0.5f, 0.6f, 1f, 0.22f);
            CombatDirector.HitStop(0.05f);
            MarkFusionSounds.Play(MarkFusionSounds.Clip.RailBolt, c.At, 1f, 1f);
        }

        // ------------------------------------------------------------------ Storm and Glass

        private void StepFrost(MarkFusionCast c)
        {
            MarkFusionNumbers n = MarkFusionRules.Numbers(c.Kind);
            if (c.Phase == 0 && c.Age > 0.03f)
            {
                Next(c, 1);
                Hurt(c, c.Target, n.Main, DamageType.Power, c.Feet, 0f, 0f);
                Freeze(c.Target);
                Frost(c.At);
            }
            while (c.Phase == 1 && c.Reached < c.Others.Count && c.PhaseAge > FrostJump * (c.Reached + 1))
            {
                CharacterBase o = c.Others[c.Reached++];
                Hurt(c, o, n.Others, DamageType.Power, c.At, 0f, 0f);
                Freeze(o);
                if (o != null) Frost(o.ChestPosition);
            }
        }

        private void Frost(Vector3 at)
        {
            if (Game.Fx != null) Game.Fx.SnowBurst(at, 0.8f, Calm ? 4 : 14);
        }

        // ------------------------------------------------------------------ Void and Glass

        private void Imprison(MarkFusionCast c)
        {
            MarkFusionNumbers n = MarkFusionRules.Numbers(c.Kind);
            Next(c, 1);
            float hold = MarkFusionRules.ControlSeconds(c.Kind, c.Boss, IsElite(c.Target));
            bool alive = MayHurt(c.Target);
            // Nobody to hold (a boss, or the burst already killed it): the crystals close and break at once.
            c.Far = alive && hold > 0f ? hold : 0.42f;
            c.Life = c.Far + 1.2f;
            if (!alive || hold <= 0f) return;
            c.Target.Health.Damaged += c.OnStruck;
            NpcController person = c.Target as NpcController;
            if (person == null || person.IsCreature || person.InVehicle || person.CarriedH8S)
            {
                Reel(c.Target, hold);
                return;
            }
            if (person.IsRagdolled) person.GetUp();
            c.Centre = c.Feet = person.transform.position;
            RaycastHit hit;
            float room = Physics.Raycast(c.Feet + Vector3.up, Vector3.up, out hit, 3.4f, Layers.WorldMask, QueryTriggerInteraction.Ignore) ? hit.distance + 1f : 4.4f;
            c.Near = Mathf.Clamp(room - 2.3f, 0f, PrisonLift);
            c.Tick = person.transform.eulerAngles.y;
            person.BeginCarryH8S();
            // Carrying switches the body's collider off; here it must stay solid, because the next shot has to hit it.
            CapsuleCollider body = person.GetComponent<CapsuleCollider>();
            if (body != null) body.enabled = true;
            c.Held = person;
        }

        private void StepPrison(MarkFusionCast c)
        {
            if (c.Phase == 0) Imprison(c);
            if (c.Phase != 1) return;
            float up = QMath.Smooth01(c.Age / PrisonRise);
            c.Centre = c.Feet + Vector3.up * (c.Held != null ? c.Near * up + 0.06f * Mathf.Sin(c.Age * 2.2f) * up : 0f);
            if (c.Held != null)
            {
                // Killed or blown over inside: the crystal breaks as well.
                if (c.Held.IsDead || c.Held.IsRagdolled) c.Struck = true;
                else
                {
                    c.Held.CarryToH8S(c.Centre, c.Tick + c.Age * 14f);
                    if (c.Age > 0.3f && c.Held.Anim != null) c.Held.Anim.Frozen = true;
                }
            }
            else if (c.Target == null || c.Target.IsDead) c.Struck |= c.Age > 0.42f;
            else if (!c.Boss) c.Centre = c.Target.transform.position;
            bool over = c.Age >= c.Far;
            if (!c.Struck && !over) return;
            // Time ran out on a real prisoner: it only drops. A shot, a boss or an empty crystal shatters.
            bool shatter = c.Struck || c.Boss || c.Target == null || c.Target.IsDead;
            Next(c, shatter ? 2 : 3);
            c.Life = c.Age + 0.75f;
            Vector3 heart = c.Centre + Vector3.up * 1.1f;
            LetGo(c, shatter ? Vector3.up * 3f + c.Axis * 3f : Vector3.zero);
            if (!shatter) return;
            MarkFusionNumbers n = MarkFusionRules.Numbers(c.Kind);
            Gather(c, heart, n.Reach, n.Targets);
            Hurt(c, c.Target, n.Main, DamageType.Explosion, c.Feet, 5f, 80f);
            for (int i = 0; i < c.Others.Count; i++)
            {
                Hurt(c, c.Others[i], n.Others, DamageType.Explosion, heart, 5f, 50f);
                if (c.Others[i] != null && Game.Fx != null) Game.Fx.GlassBurst(c.Others[i].ChestPosition, MarkFusionRules.FamilyColor(WarFamily.Glass), Calm ? 4 : 10);
            }
            c.Reached = c.Others.Count;
            if (Game.Fx != null)
            {
                Game.Fx.GlassBurst(heart, MarkFusionRules.FamilyColor(WarFamily.Glass), Calm ? 14 : 60);
                Game.Fx.CrystalBurst(heart, MarkFusionRules.FamilyColor(WarFamily.Void), Calm ? 10 : 36, 4f);
            }
            Feel(heart, 0.55f, 0.9f, 1f, 0.28f);
            CombatDirector.HitStop(0.06f);
            MarkFusionSounds.Play(MarkFusionSounds.Clip.PrisonShatter, heart, 1f, 1f);
            MoveBook.Used("fusion.prison");
        }

        /// <summary>Puts a prisoner down: the crystal lets go and the body falls (or is thrown).</summary>
        private static void LetGo(MarkFusionCast c, Vector3 velocity)
        {
            NpcController n = c.Held;
            c.Held = null;
            if (n == null) return;
            if (n.Anim != null && !n.IsRagdolled && !n.IsDead) n.Anim.Frozen = false;
            n.EndCarryH8S(velocity, 1f);
        }

        // ------------------------------------------------------------------ feel

        /// <summary>Fewer particles and no flashes when the player asked for reduced effects.</summary>
        public static bool Calm { get { return Game.CrystalCombat != null && Game.CrystalCombat.ReducedEffects; } }

        /// <summary>Camera kick and rumble, only when it happens near Malik.</summary>
        private static void Feel(Vector3 at, float shake, float low, float high, float seconds)
        {
            float far = (at - Game.PlayerPosition).magnitude;
            if (far > 45f) return;
            float near = Mathf.Clamp01(1.25f - far / 45f);
            if (Game.Cam != null) Game.Cam.Shake(shake * near);
            Pad.Rumble(low * near, high * near, seconds);
        }

        /// <summary>The older effects, for the low graphics setting where the new look is off.</summary>
        private void PlainFx(MarkFusionCast c)
        {
            Fx fx = Game.Fx;
            if (fx == null) return;
            Color a = MarkFusionRules.FamilyColor(c.Mark), b = MarkFusionRules.FamilyColor(c.Gun);
            fx.Flash(c.At, a, 6f, 9f, 0.35f);
            fx.Flash(c.At + Vector3.up * 0.5f, b, 5f, 8f, 0.3f);
            fx.CrystalBurst(c.At, a, 30, 2f);
            fx.CrystalBurst(c.At, b, 30, 2f);
            if (c.Kind == MarkFusionKind.Railpull) fx.Tracer(c.At - c.Axis * c.Near, c.At + c.Axis * c.Far);
            else for (int i = 0; i < c.Others.Count; i++) fx.Tracer(c.At, c.Spots[i]);
        }
    }
}
