using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What a pet does in the air for him: a bite that lunges at a flyer, a breath along its look, a dive that follows its prey, the
    /// storms round the hidden places that know their own crystal, and the nests whose guardian has been beaten.
    /// </summary>
    public sealed partial class BondSystem
    {
        private const float AirBreathReach = 17f, AirBreathCone = 42f;
        private readonly List<CharacterBase> _airFoes = new List<CharacterBase>(16);
        private PlaceSite _stormAt;
        private float _stormTold = -99f, _stormAsk;

        private static float AirReach(CompanionRecord r) { return StageOf(r) >= PetStageRules.Master ? 7f : 5f; }

        private void TickSky(CompanionRecord r, PlayerController pl)
        {
            if (r == null || pl == null || !pl.InSaddle || _body == null) return;
            if (!GInput.GameplayBlocked && Game.IsPlaying && Act.LockOn && pl.Combat != null) pl.Combat.SaddleLock();
            if (pl.MountAir) TickStormAhead(r, pl);
        }

        // ------------------------------------------------------------------ bite, breath, dive

        /// <summary>Whom the jaws reach: the one he has locked, else the nearest before them.</summary>
        private CharacterBase AirPrey(PlayerController pl, float reach)
        {
            Vector3 mouth = _body.MouthPosition, look = Game.Cam != null ? Game.Cam.transform.forward + Vector3.up * 0.12f : pl.transform.forward;
            CharacterBase locked = pl.Combat != null ? pl.Combat.LockTarget : null;
            if (locked != null && !locked.IsDead && (locked.ChestPosition - mouth).magnitude - locked.BodyRadius < reach && Vector3.Angle(MathUtil.DirFromYaw(pl.MountYaw), locked.ChestPosition - pl.ChestPosition) < 115f) return locked;
            Quaternion turn = Quaternion.Inverse(Quaternion.LookRotation(look));
            List<CharacterBase> near = LootCombat.FoesAround(mouth, reach + 3f, pl.gameObject);
            CharacterBase best = null;
            float least = float.MaxValue;
            for (int i = 0; i < near.Count; i++)
            {
                CharacterBase c = near[i];
                if (!IsHostileTarget(c) || c.NeverHarmed || !SkyFightRules.Bites(turn * (c.ChestPosition - mouth), reach, c.BodyRadius)) continue;
                float d = (c.ChestPosition - mouth).sqrMagnitude;
                if (d >= least) continue;
                least = d;
                best = c;
            }
            return best;
        }

        private void AirBite(CompanionRecord r, PlayerController pl)
        {
            if (Time.time < _biteAt) return;
            CharacterBase prey = AirPrey(pl, AirReach(r) + 3f);
            if (prey == null)
            {
                Bite(r, pl);
                return;
            }
            _biteAt = Time.time + PetRideRules.BitePause;
            _biteOther = !_biteOther;
            Vector3 way = prey.ChestPosition - _body.MouthPosition;
            pl.AirLunge(way.normalized, Mathf.Max(0f, way.magnitude - prey.BodyRadius));
            _body.PlayAction(_biteOther ? CreatureAction.Bite : CreatureAction.Claw, 0.42f, 0.18f, 0.32f, delegate { AirBiteLands(r, prey); });
            BattleSounds.Play(BattleSounds.Clip.Slip, HeartOf(r), _body.MouthPosition, 0.5f, 0.8f);
        }

        private void AirBiteLands(CompanionRecord r, CharacterBase prey)
        {
            PlayerController pl = Game.Player;
            if (pl == null || !pl.InSaddle || _body == null) return;
            WarFamily f = HeartOf(r);
            float dmg = StrongWorth(r) * 1.5f, reach = AirReach(r) + 1.5f;
            Vector3 mouth = _body.MouthPosition;
            _airFoes.Clear();
            if (prey != null && !prey.IsDead && (prey.ChestPosition - mouth).magnitude - prey.BodyRadius < reach + 1f) _airFoes.Add(prey);
            List<CharacterBase> near = LootCombat.FoesAround(mouth + MathUtil.DirFromYaw(pl.MountYaw) * (reach * 0.4f), reach * 0.75f, pl.gameObject);
            for (int i = 0; i < near.Count && _airFoes.Count < 6; i++) if (IsHostileTarget(near[i]) && !near[i].NeverHarmed && !_airFoes.Contains(near[i])) _airFoes.Add(near[i]);
            for (int i = 0; i < _airFoes.Count; i++)
            {
                CharacterBase c = _airFoes[i];
                Creature flyer = c as Creature;
                bool met = flyer != null && flyer.SkyBrain != null && flyer.SkyBrain.Met();
                PetBlow(r, c, (i == 0 ? dmg : dmg * 0.7f) * (met ? 1.6f : 1f), 2f, mouth, 26f, i == 0, BattleSource.Pet);
                BattleFx.Impact(c.ChestPosition, (c.ChestPosition - mouth).normalized * -1f, f, met ? 1.8f : 1.1f);
                if (met && Game.Hud != null) Game.Hud.CombatText("Out of the air", new Color(1f, 0.86f, 0.42f));
            }
            if (_airFoes.Count == 0) return;
            CombatDirector.MarkCombat();
            PetXpAdd(r, PetBattleRules.XpOwnHit);
            if (Game.Cam != null) Game.Cam.Shake(0.14f);
            Pad.Rumble(0.4f, 0.3f, 0.1f);
        }

        /// <summary>The heavy attack in the air: on a flyer far below a dive that follows it, near one a breath, else the dive onto the ground.</summary>
        private void AirHeavy(CompanionRecord r, PlayerController pl)
        {
            CharacterBase t = pl.Combat != null ? pl.Combat.LockTarget : null;
            Creature flyer = t as Creature;
            if (t == null || t.IsDead || flyer == null || (flyer.SkyBrain == null && !flyer.InSky)) t = pl.Combat != null ? pl.Combat.SkyPick(40f) : null;
            if (t != null)
            {
                Vector3 to = t.ChestPosition - SkyHunter.Middle(pl);
                if (to.y < -6f && to.magnitude < 34f && Vector3.Angle(Vector3.down, to) < 65f && pl.BeginSkyDive(t)) return;
                if (to.magnitude < AirBreathReach + 5f)
                {
                    AirBreath(r, pl, t);
                    return;
                }
            }
            pl.BeginDive();
        }

        private void AirBreath(CompanionRecord r, PlayerController pl, CharacterBase t)
        {
            if (Time.time < _breathAt) return;
            _breathAt = Time.time + PetRideRules.BreathPause;
            _biteAt = Time.time + 0.6f;
            _body.Glow(2f);
            _body.PlayAction(CreatureAction.Breath, 0.8f, 0.25f, 0.45f, delegate { AirBreathLands(r, t); });
            BattleSounds.Play(BattleSounds.Clip.WardUp, HeartOf(r), _body.MouthPosition, 0.7f, 0.7f);
        }

        private void AirBreathLands(CompanionRecord r, CharacterBase t)
        {
            PlayerController pl = Game.Player;
            if (pl == null || !pl.InSaddle || _body == null) return;
            WarFamily f = HeartOf(r);
            Vector3 mouth = _body.MouthPosition, dir = t != null && !t.IsDead ? t.ChestPosition - mouth : Game.Cam != null ? Game.Cam.transform.forward : pl.transform.forward;
            dir = dir.sqrMagnitude < 0.01f ? pl.transform.forward : dir.normalized;
            float dmg = StrongWorth(r) * 2.1f;
            for (int i = 1; i <= 4; i++)
            {
                Vector3 at = mouth + dir * (AirBreathReach * i / 4f);
                LookPower.Burst(at - Vector3.up, at, PetHeartRules.MarkOf(f), (ReducedEffectsH8S ? 0.4f : 0.6f) + 0.22f * i);
            }
            BattleFx.Cable(f, mouth, mouth + dir * AirBreathReach, 0.4f);
            BattleSounds.Play(BattleSounds.Clip.Beam, f, mouth, 1f, 0.75f);
            if (Game.Cam != null) Game.Cam.Shake(0.3f);
            Pad.Rumble(0.7f, 0.5f, 0.3f);
            int hits = 0;
            _airFoes.Clear();
            _airFoes.AddRange(LootCombat.FoesAround(mouth, AirBreathReach + 6f, pl.gameObject));
            for (int i = 0; i < _airFoes.Count && hits < 14; i++)
            {
                CharacterBase c = _airFoes[i];
                if (!IsHostileTarget(c) || c.NeverHarmed || !SkyFightRules.InCone(c.ChestPosition - mouth, dir, AirBreathCone, AirBreathReach, c.BodyRadius)) continue;
                Creature flyer = c as Creature;
                if (flyer != null && flyer.SkyBrain != null) flyer.SkyBrain.Met();
                if (!PetBlow(r, c, hits == 0 ? dmg : dmg * 0.8f, 2f, mouth, 45f, hits < 2, BattleSource.Pet)) continue;
                if (hits < 2) HeartEffect(f, r, c, dmg * 0.4f, c.ChestPosition);
                hits++;
            }
            if (hits == 0) return;
            CombatDirector.MarkCombat();
            PetXpAdd(r, PetBattleRules.XpTagHit);
        }

        /// <summary>The dive met its prey in the air.</summary>
        internal void SkyDiveHit(CharacterBase prey)
        {
            CompanionRecord r = Active;
            if (r == null || prey == null || _body == null) return;
            WarFamily f = HeartOf(r);
            Creature flyer = prey as Creature;
            PetBlow(r, prey, StrongWorth(r) * 3.6f, 3f, _body.ChestPosition, 80f, true, BattleSource.Pet);
            if (flyer != null && !flyer.IsDead && flyer.SkyBrain != null) flyer.SkyBrain.Tumble(SkyFightRules.TumbleSeconds);
            LookPower.Burst(prey.ChestPosition - Vector3.up, prey.ChestPosition, PetHeartRules.MarkOf(f), 1.5f);
            BattleFx.Impact(prey.ChestPosition, Vector3.up, f, 2f);
            PetSounds.Play(PetSounds.Clip.Slam, prey.ChestPosition, 1f, 0.85f);
            if (Game.Cam != null) Game.Cam.Shake(0.4f);
            if (Game.Hud != null) Game.Hud.CombatText("Dive strike", new Color(1f, 0.86f, 0.42f));
            Pad.Rumble(0.9f, 0.6f, 0.2f);
            CombatDirector.MarkCombat();
            PetXpAdd(r, PetBattleRules.XpTagHit);
        }

        /// <summary>A hunter of the sky fell: the bond grows.</summary>
        internal void SkyWon(float bar, Creature who)
        {
            FillLink(bar);
            if (Active != null) PetXpAdd(Active, PetBattleRules.XpTagHit * 3);
            MoveBook.Used("sky.fight");
        }

        // ------------------------------------------------------------------ the storms

        /// <summary>Does this storm let the pair through? A senior the crystal its heart wears, a master any.</summary>
        internal bool StormKnows(PlaceSite s)
        {
            CompanionRecord r = Active;
            return s != null && r != null && SkyFightRules.StormOpens(StageOf(r), (int)HeartOf(r), (int)s.Family);
        }

        /// <summary>The storm meets them before they reach it: it parts into an arch, or shuts into a wall.</summary>
        private void TickStormAhead(CompanionRecord r, PlayerController pl)
        {
            if (Time.time < _stormAsk) return;
            _stormAsk = Time.time + 0.2f;
            Vector3 v = MathUtil.Flat(pl.Velocity), from = pl.transform.position;
            if (v.magnitude < 5f || PlaceStorm.At(from) != null) return;
            Vector3 dir = v.normalized;
            for (float d = 10f; d <= 62f; d += 6f)
            {
                PlaceSite s = PlaceStorm.At(from + dir * d);
                if (s == null) continue;
                if (s == _stormAt && Time.time - _stormTold < 15f) return;
                _stormAt = s;
                _stormTold = Time.time;
                bool open = StormKnows(s);
                SkyFightFx.StormGate(from + dir * d + Vector3.up * 2f, dir, s.Family, open, Mathf.Clamp(d / v.magnitude, 0.7f, 2.4f));
                _body.Glow(2f);
                BattleSounds.Play(open ? BattleSounds.Clip.WardUp : BattleSounds.Clip.WardBreak, s.Family, from + dir * 12f, 0.9f, 0.8f);
                string kind = PetHeartRules.Title(s.Family).ToUpperInvariant();
                if (open) Say("THE STORM KNOWS ITS OWN. It opens for " + NameOf(r) + ".", 5f, false);
                else Say("STORM OF " + kind + ". A senior needs the " + PetHeartRules.Title(s.Family) + " heart, a master needs none.", 6f, true);
                return;
            }
        }

        // ------------------------------------------------------------------ the nests

        /// <summary>True when the guardian of this nest was beaten, or its gift is his already.</summary>
        public bool NestOpen(int i) { return AerieRules.Has(Aeries, i) || (_data != null && AerieRules.Has(_data.Guardians, i)); }

        internal void OpenNest(int i, string guardian)
        {
            if (_data != null) _data.Guardians = AerieRules.With(_data.Guardians, i);
            _autosaveWanted = true;
            FillLink(1f);
            PetTitle.Show("THE NEST IS OPEN", guardian + " gives way. Fly down to " + AerieRules.Name(i) + " and lay your pet into it.", PetHeartRules.Ink(AerieRules.Family(i)), 6f, false);
            PetSounds.Play2D(PetSounds.Clip.LinkFull, 0.9f, 0.8f);
            MoveBook.Used("sky.fight");
            Log.Info("Bonds: " + guardian + " is beaten, the nest of " + AerieRules.Name(i) + " is open.");
        }

        /// <summary>A guardian set them down on the land: the pet stands beside him with half its health.</summary>
        internal void SetDown()
        {
            CompanionRecord r = Active;
            PlayerController pl = Game.Player;
            if (r == null || pl == null) return;
            r.Health01 = Mathf.Max(r.Health01, 0.5f);
            if (_body != null && !_body.Hidden) _body.Teleport(pl.transform.position + pl.transform.right * 3.5f, pl.transform.eulerAngles.y);
        }
    }
}
