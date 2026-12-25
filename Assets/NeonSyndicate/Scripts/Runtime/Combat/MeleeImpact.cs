using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What a landed blow looks, sounds and feels like, in one place: the body reels the way the weapon went and is
    /// shoved, sparks fly along the swing, the world stops for a few hundredths of a second, the camera is pushed, the
    /// pad rumbles and the sound has a hard start, a body and a tail. Finishers use the same words, louder.
    /// </summary>
    public sealed class MeleeImpact : MonoBehaviour
    {
        private struct Shove
        {
            public NpcController Who;
            public Vector3 Velocity;
            public float Left;
        }

        private static MeleeImpact _live;
        private readonly List<Shove> _shoves = new List<Shove>();
        private MeleeTrail _trail;

        /// <summary>Clears the running shoves and the trail with the playthrough.</summary>
        public static void ResetStatics() { _live = null; }

        /// <summary>Called once by GameExtras.</summary>
        public void Init()
        {
            _live = this;
            _trail = gameObject.AddComponent<MeleeTrail>();
            MeleeHud.Register();
            MoveBook.Add("fight.combo", "Fighting", "End a combo", "Click, click, hold", "RB, RB, RT",
                "One, two or three light hits, then a heavy one: each count has its own ending. The third sweeps everyone around you.");
            MoveBook.Add("fight.counter", "Fighting", "Counter hit", "Right mouse, then click", "LB, then RB",
                "Raise your guard just before a blow lands. The enemy reels: strike at once for a counter hit.");
            MoveBook.Add("fight.finish", "Fighting", "Finisher", "A heavy hit, or E with a blade", "RT, or Y with a blade",
                "When an enemy loses its balance and sways, finish it. Nothing can hurt you while you do. With the gauntlets E (Y) is the Giant Hand.");
            MoveBook.Add("fight.soft", "Fighting", "Pick your target", "Move keys while you strike", "Left stick while you strike",
                "Your blows go to the enemy you push toward and close the gap. Middle mouse or R3 locks on to one.");
        }

        // ------------------------------------------------------------------ hits on bodies

        /// <summary>One of the player's hits on a character, after it resolved (CombatFeedbackH8S calls this first).</summary>
        public static void OnHit(CharacterBase target, DamageInfo info, bool burst)
        {
            PlayerController p = Game.Player;
            if (p == null || target == null || info.Origin != DamageOrigin.Player) return;
            Vector3 away = MathUtil.Flat(target.transform.position - p.transform.position);
            if (info.Type != DamageType.Melee)
            {
                // Shots and powers: a jolt in the direction of the blow, on top of whatever the body does.
                if (target.Anim != null && !target.IsDead)
                {
                    float power = Mathf.Clamp(0.35f + info.Force * 0.06f + (info.Headshot || info.Crit ? 0.3f : 0f) + (burst ? 0.5f : 0f), 0.3f, 1.2f);
                    target.Anim.FlinchFrom(info.Direction, power);
                    target.Anim.ReelFrom(info.Direction, Mathf.Min(1.2f, power + 0.2f));
                }
                NoticeBreak(p, target);
                return;
            }
            PlayerCombat c = p.Combat;
            MeleeMove m = c != null ? c.CurrentMove : null;
            MeleeAnim anim = p.Anim != null ? p.Anim.AttackAnim : MeleeAnim.Jab;
            bool mirror = p.Anim != null && p.Anim.AttackMirror;
            bool heavy = (info.Flags & DamageFlags.Heavy) != 0 || (m != null && m.Kind != MoveKind.Light);
            Vector3 dir = MeleeComboRules.HitDirection(away.sqrMagnitude > 0.01f ? away : p.transform.forward, anim, mirror);
            bool broke = NoticeBreak(p, target);
            if (target.Anim != null) target.Anim.ReelFrom(dir, MeleeComboRules.ReelPower(info.Force, heavy, broke));
            if (c != null) c.CountHit();
            if (c != null && c.GauntletMove && target.Anim != null)
            {
                // Every blow of crystal shows on the body it meets, also when his balance holds.
                HitFeel feel = FeelRules.Of(c.BlowWeight, BattleFx.Calm);
                NpcController firm = target as NpcController;
                if (firm != null && (firm.Elite || firm.IsChampion) && !broke) feel = FeelRules.Firm(feel);
                target.Anim.FlinchFrom(dir, feel);
            }
            Splash(c, target, info.Point, dir, heavy, broke, c != null ? p.Weapons.Current.Id : WeaponId.Fists);
            NpcController n = target as NpcController;
            if (n != null && !n.IsDead && !n.IsRagdolled && !ResonanceSystem.IsBossLike(n) && _live != null)
                _live.Push(n, MathUtil.Flat(dir), MeleeComboRules.Shove(info.Force, broke, n.BodyRadius));
        }

        /// <summary>True when this hit broke the target's balance: it can be finished now.</summary>
        private static bool NoticeBreak(PlayerController p, CharacterBase target)
        {
            if (target.IsDead || p.Combat == null) return false;
            bool broke = false;
            NpcController n = target as NpcController;
            if (n != null) broke = n.IsStaggered && n.Poise >= n.MaxPoise && n.StaggerProgress < 0.12f && !n.CanBeRiposted;
            else
            {
                Creature c = target as Creature;
                if (c != null) broke = c.Ready && c.IsStaggered && c.Poise >= c.MaxPoise && !c.IsBossLike;
            }
            if (!broke) return false;
            p.Combat.OpenFinish(target);
            CombatSounds.Play(CombatSounds.Clip.PartBreak, target.ChestPosition, 0.55f, 0.85f, 1f, 40f);
            return true;
        }

        private static void Splash(PlayerCombat c, CharacterBase target, Vector3 at, Vector3 dir, bool heavy, bool broke, WeaponId weapon)
        {
            if (Game.Fx == null) return;
            if (c != null && c.GauntletMove)
            {
                // Crystal on a body: the burst of its family, not the sparks of a blade.
                BattleFx.Hit(GauntletRules.Family(c.MoveForm), at, -dir, c.Charged >= 0.99f ? 1.6f : heavy ? 1f : 0.5f);
                target.HitCrystal(GauntletRules.Family(c.MoveForm));
                if (heavy || broke) Game.Fx.Dust(target.transform.position + Vector3.up * 0.08f, MathUtil.Flat(dir) * 0.8f + Vector3.up * 0.3f, broke ? 0.9f : 0.6f);
                return;
            }
            bool reduced = Game.CrystalCombat != null && Game.CrystalCombat.ReducedEffects;
            int n = reduced ? 3 : (heavy ? 16 : 8);
            Game.Fx.Sparks(at, dir * (heavy ? 6.5f : 4.2f) + Vector3.up * 0.8f, n);
            if (reduced) return;
            Color light = weapon == WeaponId.Fists && Game.Player != null && Game.Player.Combat != null && Game.Player.Combat.GauntletMove ? LookPower.Light(ArmRules.Family(Game.Player.Combat.MoveForm)) : weapon == WeaponId.ArcGauntlets ? LookPower.Light("storm") : (weapon == WeaponId.CrystalMaul || weapon == WeaponId.VoltKatana ? LookPower.Light("void") : new Color(1f, 0.82f, 0.55f));
            Game.Fx.Flash(at - dir * 0.45f + Vector3.up * 0.3f, light, heavy ? 0.75f : 0.35f, heavy ? 3.4f : 2.4f, 0.09f);
            if (heavy || broke) Game.Fx.Dust(target.transform.position + Vector3.up * 0.08f, MathUtil.Flat(dir) * 0.8f + Vector3.up * 0.3f, broke ? 0.9f : 0.6f);
        }

        // ------------------------------------------------------------------ the swing as a whole

        /// <summary>The first contact of a swing: sound, pause, camera and pad.</summary>
        public static void Landed(PlayerController p, MeleeMove m, bool killed, CharacterBase target, WeaponDef weapon, bool mirror, bool ender)
        {
            bool heavy = m.Kind == MoveKind.Heavy || m.Kind == MoveKind.Riposte;
            bool reduced = Game.CrystalCombat != null && Game.CrystalCombat.ReducedEffects;
            bool broke = p.Combat != null && target != null && p.Combat.FinishTarget == target;
            Vector3 at = target != null ? target.ChestPosition : p.ChestPosition + p.transform.forward;
            // The sound first: a pause that starts before it would play it in slow motion.
            if (!BlowSounds.Hit(target, weapon, m.Anim, heavy, killed, at)) Sound(weapon, m.Anim, heavy, killed, at);
            float pause = MeleeComboRules.Pause(m.Kind, killed, broke, reduced), shake = heavy ? 0.26f : 0.12f, low = heavy ? 0.85f : 0.4f, high = heavy ? 0.6f : 0.35f, hum = heavy ? 0.2f : 0.1f;
            if (p.Combat != null && p.Combat.GauntletMove)
            {
                // The gauntlets have their own table: a light hit is a tap, a charged one stops the world.
                HitFeel feel = FeelRules.Of(p.Combat.BlowWeight, reduced);
                pause = Mathf.Min(0.12f, Mathf.Max(pause, feel.Pause * (reduced ? 0.35f : 1f)));
                shake = Mathf.Max(feel.Shake, killed ? 0.08f : 0f);
                low = feel.Pad;
                high = feel.Pad * 0.7f;
                hum = feel.PadSeconds;
                BattleSounds.FamilyPlay(heavy ? FamilySound.Heavy : FamilySound.Light, GauntletRules.Family(p.Combat.MoveForm), at, 0.9f);
            }
            CombatDirector.HitStop(pause);
            if (Game.Cam != null)
            {
                Game.Cam.Kick(MeleeComboRules.CameraKick(m.Anim, mirror, heavy), heavy ? 0.12f : 0.05f);
                Game.Cam.Shake(shake);
            }
            Pad.Rumble(low, high, hum);
            if (Game.Hud != null)
            {
                Game.Hud.HitMarker(killed);
                if (ender) MeleeHud.Say(m.Name, UIKit.Gold);
                else if (m.Kind == MoveKind.Riposte) MeleeHud.Say("Counter hit", new Color(0.55f, 0.95f, 1f));
            }
            if (ender) MoveBook.Used("fight.combo");
            if (m.Kind == MoveKind.Riposte) MoveBook.Used("fight.counter");
            if (heavy && m.Arc >= 300f && Game.Fx != null && !reduced)
            {
                // A sweep or a ground blow throws up a ring of dust.
                for (int i = 0; i < 6; i++)
                {
                    Vector3 r = Quaternion.Euler(0f, i * 60f, 0f) * p.transform.forward;
                    Game.Fx.Dust(p.transform.position + r * 1.2f + Vector3.up * 0.06f, r * 1.6f + Vector3.up * 0.3f, 0.6f);
                }
            }
        }

        private static void Sound(WeaponDef weapon, MeleeAnim anim, bool heavy, bool killed, Vector3 at)
        {
            if (Game.Audio == null) return;
            bool body = MeleeComboRules.BodyHit(anim) || weapon == null || weapon.Fire != FireKind.Melee || weapon.Id == WeaponId.Fists;
            Game.Audio.PlayVar(body ? SfxId.Punch : weapon.Sound, at, heavy ? 1f : 0.8f, 0.1f, 34f);
            // Body: a low thud under every blow. Tail: a crack for heavy ones.
            Game.Audio.PlayVar(SfxId.Punch, at, heavy ? 0.85f : 0.4f, 0.06f, 30f);
            if (heavy) Game.Audio.PlayAt(SfxId.Punch, at, 0.8f, 0.55f, 40f);
            if (heavy && !body) CombatSounds.Play(CombatSounds.Clip.ArmorCrack, at, killed ? 0.5f : 0.32f, 0.8f, 1f, 34f);
        }

        // ------------------------------------------------------------------ finishers

        /// <summary>The dash begins.</summary>
        public static void FinisherStart(PlayerController p, CharacterBase t)
        {
            // The dash kicks up the ground behind him.
            if (Game.Fx != null)
                for (int i = 0; i < 3; i++)
                    Game.Fx.Dust(p.transform.position + p.transform.right * ((i - 1) * 0.22f) + Vector3.up * 0.06f, -p.transform.forward * (1.6f + 0.5f * i) + Vector3.up * 0.4f, 0.55f);
            if (Game.Audio != null) Game.Audio.PlayAt(SfxId.Swing, p.ChestPosition, 0.6f, 0.7f, 26f);
            if (Game.Cam != null) Game.Cam.LeanIn(1.1f, 1.1f);
            Pad.Rumble(0.2f, 0.5f, 0.12f);
        }

        /// <summary>One beat of a finisher connects.</summary>
        public static void FinisherHit(PlayerController p, CharacterBase t, FinishBeat b, bool last, WeaponDef weapon)
        {
            if (t == null || t.Health == null || t.IsDead) return;
            bool boss = ResonanceSystem.IsBossLike(t);
            NpcController n = t as NpcController;
            Creature c = t as Creature;
            bool elite = (n != null && (n.Elite || n.IsChampion)) || (c != null && c.Elite);
            bool mirror = b.Mirror || b.Anim == MeleeAnim.Cross;
            Vector3 dir = MeleeComboRules.HitDirection(MathUtil.Flat(t.transform.position - p.transform.position), b.Anim, mirror);
            Vector3 at = t.ChestPosition - MathUtil.Flat(dir) * Mathf.Min(0.3f, t.BodyRadius);
            float max = t.Health.MaxHealth;
            float amount = last ? max * MeleeComboRules.FinishShare(boss, elite) + (boss || elite ? 0f : t.Health.Armor) : Mathf.Min(max * 0.06f, Mathf.Max(0f, t.Health.Health - 1f));
            DamageInfo info = DamageInfo.Make(amount, at, dir, p.gameObject, DamageType.Melee);
            info.WeaponId = weapon != null ? (int)weapon.Id : -1;
            info.Force = last ? 12f : 4f;
            info.Poise = last ? 200f : 0f;
            info.Flags = DamageFlags.Unblockable | DamageFlags.Riposte | (last ? DamageFlags.Knockdown | DamageFlags.Heavy : DamageFlags.None);
            t.Health.TakeDamage(info);
            if (!BlowSounds.Finish(t, weapon, b.Anim, last, at)) Sound(weapon, b.Anim, last, last, at);
            bool reduced = Game.CrystalCombat != null && Game.CrystalCombat.ReducedEffects;
            CombatDirector.HitStop(last ? (reduced ? 0.03f : 0.1f) : (reduced ? 0.015f : 0.05f));
            // A finishing hit that kills is a big move: its one short slow moment.
            if (last && !reduced && t.IsDead) CombatDirector.Slow(0.42f, 0.38f);
            if (Game.Cam != null)
            {
                Game.Cam.Kick(MeleeComboRules.CameraKick(b.Anim, mirror, true) * (last ? 1.4f : 0.8f), last ? 0.2f : 0.08f);
                Game.Cam.Shake(last ? 0.4f : 0.15f);
            }
            Pad.Rumble(last ? 1f : 0.5f, last ? 0.8f : 0.4f, last ? 0.3f : 0.12f);
            if (!last) return;
            if (LookMats.On && !reduced)
            {
                // The Third Eye takes its share: a short burst of violet crystal out of the ground.
                LookPower.Burst(t.transform.position, at, ResonanceState.Unmoored, boss ? 0.9f : 0.7f);
            }
            if (Game.Fx != null) Game.Fx.CrystalBurst(at, LookPower.Light("void"), reduced ? 6 : 18, 2.6f);
            CombatSounds.Play(CombatSounds.Clip.KillHeavy, at, 0.65f, 1f, 1f, 60f);
            if (Game.Abilities != null) Game.Abilities.AddEnergy(12f);
            MeleeHud.Say(boss ? "Staggering blow" : "Finisher", UIKit.Gold);
        }

        // ------------------------------------------------------------------ shoves

        private void Push(NpcController n, Vector3 dir, float metres)
        {
            if (metres < 0.02f || dir.sqrMagnitude < 0.01f) return;
            for (int i = 0; i < _shoves.Count; i++)
                if (_shoves[i].Who == n) { _shoves.RemoveAt(i); break; }
            const float seconds = 0.2f;
            _shoves.Add(new Shove { Who = n, Velocity = dir.normalized * (metres / seconds), Left = seconds });
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            for (int i = _shoves.Count - 1; i >= 0; i--)
            {
                Shove s = _shoves[i];
                NpcController n = s.Who;
                if (n == null || n.IsDead || n.IsRagdolled || n.InVehicle || s.Left <= 0f) { _shoves.RemoveAt(i); continue; }
                // Fast at first, then it settles.
                Vector3 step = s.Velocity * (dt * Mathf.Lerp(0.35f, 1.65f, s.Left / 0.2f));
                Vector3 from = n.transform.position + Vector3.up * 0.9f;
                if (step.sqrMagnitude > 1e-8f && !Physics.SphereCast(from, 0.28f, step.normalized, out RaycastHit wall, step.magnitude + 0.12f, Layers.WorldMask, QueryTriggerInteraction.Ignore)
                    && Physics.Raycast(from + step, Vector3.down, 1.6f, Layers.WorldMask | (1 << Layers.Debris), QueryTriggerInteraction.Ignore))
                    n.transform.position += step;
                else s.Left = 0f;
                s.Left -= dt;
                _shoves[i] = s;
            }
        }
    }
}
