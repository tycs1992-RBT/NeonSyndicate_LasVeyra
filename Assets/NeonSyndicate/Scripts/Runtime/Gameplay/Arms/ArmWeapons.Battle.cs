using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The close combat of the gauntlets as seen from here: the sound and light of every swing, what a well known form adds to
    /// its big hits, the flare of a swap, the four quick powers and the news about earned and grown forms.
    /// </summary>
    public sealed partial class ArmWeapons
    {
        private const float EruptionDamage = 16f, TrailWave = 26f;

        /// <summary>The clap begins and the pairs change places: both hands flare in the new family. Its wave comes when they meet (ClapWave).</summary>
        internal void Swapped(PlayerController p)
        {
            LookArms look = LookArms.Of(p);
            if (look != null)
            {
                look.Kick(1f);
                look.Kick(1f, true);
            }
            ArmSounds.Play(ArmSounds.Clip.Grow, p.ChestPosition, 0.6f, 1.25f);
        }

        /// <summary>
        /// A close blow reaches its hit: sound and light of its family. A blow of the bare hands goes to HandStrike, a clap to
        /// ClapWave; what stays here is the blow of the style with its weapon out of the fist. From mastery level 3 a big hit
        /// erupts, at level 5 a charged one sends a wave ahead.
        /// </summary>
        internal void Strikes(PlayerController p, ArmKind form, MeleeMove m, GauntletHit hit, bool burst, bool ender)
        {
            WarFamily f = GauntletRules.Family(form);
            string family = ArmRules.Family(form);
            bool plunge = m.Kind == MoveKind.Air && m.Area, big = plunge || ender || hit == GauntletHit.Heavy || hit == GauntletHit.Charged || hit == GauntletHit.Launcher || hit == GauntletHit.Riposte;
            Vector3 ahead = Quaternion.Euler(0f, p.Combat.Facing, 0f) * Vector3.forward, chest = p.ChestPosition;
            // The family speaks with every swing (PlayerCombat); the eight newer forms add a quieter sound of their own.
            if ((int)form >= 4) ArmSounds.Form(form, big ? 1 : 0, chest + ahead * 0.6f, big ? 0.55f : 0.4f);
            LookArms look = LookArms.Of(p);
            if (look != null) look.Kick(big ? 0.9f : 0.35f);
            if (burst)
            {
                ClapWave(p, form, ahead);
                return;
            }
            ShellSwing(p, form, m, hit, ahead);
            int level = Gauntlets.Level(form);
            if (!p.Combat.StyleBlow)
            {
                HandStrike(p, form, m, hit, ahead, level);
                return;
            }
            // A linked pet repeats a blow with the crystal weapon as well as one of the bare fist.
            if (Game.Bonds != null) Game.Bonds.MirrorHand(MirrorRules.Styled(m.Kind == MoveKind.Light, plunge, hit == GauntletHit.Launcher), form);
            Vector3 spot = PedManager.Ground(p.transform.position + ahead * (plunge ? 0.2f : Mathf.Max(1.3f, m.Range * 0.75f)) + Vector3.up * 0.6f);
            if (plunge || hit == GauntletHit.Charged || (big && level >= 3))
            {
                float size = plunge ? 1f : hit == GauntletHit.Charged ? 0.95f : 0.7f;
                LookPower.Burst(spot, spot + Vector3.up * 0.9f, ArmRules.Mark(form), size * (Calm ? 0.6f : 0.9f));
                int n = plunge ? 7 : 4;
                for (int i = 0; i < n; i++)
                {
                    Vector3 way = Quaternion.Euler(0f, i * 360f / n + Random.Range(-14f, 14f), 0f) * Vector3.forward;
                    LookArmFx.Rise(PedManager.Ground(spot + way * Random.Range(0.6f, 1.3f) + Vector3.up * 0.5f), way * 0.5f, family, Random.Range(0.45f, 0.85f) * size, 0.55f);
                }
                Jolt(plunge ? 0.5f : 0.3f, 0.8f, 0.4f, 0.16f);
                if (level >= 3) Erupt(p, form, spot);
            }
            else if (big && f == WarFamily.Storm) LookArmFx.Strike(look != null ? look.Fist(false) : chest, spot + Vector3.up * 0.8f, 0.10f, 0.18f);
            if (hit == GauntletHit.Charged && level >= 5) ThrowFire(p, form, spot, ahead, TrailWave, 9f);
        }

        /// <summary>The ground breaks open under a big hit of a well known form.</summary>
        private void Erupt(PlayerController p, ArmKind form, Vector3 spot)
        {
            Foes(p, spot + Vector3.up * 0.9f, 2.4f);
            _fan.Clear();
            _fan.AddRange(_near);
            float was = _weak;
            _weak = 1f;
            for (int i = 0; i < _fan.Count; i++) Hit(p, _fan[i], form, EruptionDamage, Flat(_fan[i].ChestPosition - spot) + Vector3.up * 0.2f, DamageType.Power, 25f, GauntletHit.Light);
            _weak = was;
        }

        // ------------------------------------------------------------------ the four quick powers

        /// <summary>The power a quick button casts now, or -1.</summary>
        public static int QuickPower(int slot)
        {
            Abilities a = Game.Abilities;
            return a != null ? QuickPowerRules.Resolve(Gauntlets.Save.Quick, slot, a.Unlocked) : -1;
        }

        private static void ReadQuickPowers(PlayerController p)
        {
            if (Game.Abilities == null || p.Combat == null || p.Combat.Finishing) return;
            for (int i = 0; i < QuickPowerRules.Slots; i++)
            {
                if (!Act.QuickPower(i)) continue;
                int power = QuickPower(i);
                if (power < 0)
                {
                    if (Game.Hud != null) Game.Hud.Notify("No power on this button yet. Your story and the shrines wake them.", 2.5f);
                    return;
                }
                if (Game.Abilities.Cast(power)) MoveBook.Used("battle.quick");
                return;
            }
        }

        // ------------------------------------------------------------------ news

        private static void OnLevelUp(ArmKind form, int level)
        {
            if (Game.Hud == null) return;
            string[] news =
            {
                "", "", "Its light chain is one hit longer.", "Its big hits break the ground open.", "As your second pair its special is ready a quarter sooner.",
                "A fully charged hit sends a wave ahead."
            };
            string head = GauntletRules.Names[(int)form].ToUpperInvariant() + "  LEVEL " + level, what = news[Mathf.Clamp(level, 0, 5)] + " The crystal on your hands grows.";
            if (RingSystem.BoutRunning || HeartfallSystem.Running) Game.Hud.Notify(head + ". " + what, 5f);
            else Game.Hud.Banner(head, what, LookPower.Light(ArmRules.Family(form)), 5f);
            PlayerController p = Game.Player;
            if (p == null) return;
            ArmSounds.Play(ArmSounds.Clip.Grow, p.ChestPosition, 1f, 0.8f, 90f);
            LookPower.Burst(p.transform.position, p.ChestPosition, ArmRules.Mark(form), 0.8f);
        }

        private static void OnGranted(ArmKind form)
        {
            if (Game.Hud == null) return;
            string key = Pad.Connected && Pad.LastUsed ? "Hold " + Pad.Tag(PadButton.LB) + " + D-pad right" : "Hold Y";
            Game.Hud.Banner("NEW STYLE: " + GauntletRules.Names[(int)form].ToUpperInvariant(), GauntletRules.Blurbs[(int)form] + " " + key + " to put it on.", LookPower.Light(ArmRules.Family(form)), 6.5f);
            PlayerController p = Game.Player;
            if (p != null) ArmSounds.Play(ArmSounds.Clip.Grow, p.ChestPosition, 1f, 0.7f, 90f);
        }
    }
}
