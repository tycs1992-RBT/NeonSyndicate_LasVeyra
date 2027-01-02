using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Becoming one with a Master. Holding the pet button melts the two into one being, whenever he likes: his whole body changes
    /// (LookOneBody), he runs and leaps like the pet, wings carry him where the pet has wings, and the pet strikes out of him. Outside a
    /// fight it holds without an end; a fight burns the Bond bar, a beaten enemy gives a little back, and an empty bar parts them.
    /// A last blow does not kill him, it throws them apart. The numbers and names stand in OneRules, the change itself in Form.
    /// </summary>
    public sealed partial class BondSystem
    {
        private bool _whole, _oneFought;
        private string _wholeKind = "";
        private LookOneBody _oneLook;
        private WarFamily _oneHeart;
        private float _oneRestAt, _oneStrikeAt, _onePullAt, _oneDragAt, _oneTold = -999f, _oneMadeAt, _oneSafeUntil, _oneLandAt, _oneXpAt;
        private Vector3 _onePullTo;
        private readonly List<CharacterBase> _oneFoes = new List<CharacterBase>(16);

        /// <summary>True while his whole body is the one of him and his Master.</summary>
        public bool Whole { get { return _formOn && _whole; } }

        /// <summary>Which pet he is one with ("" while he is himself).</summary>
        public string WholeKind { get { return Whole ? _wholeKind : ""; } }

        /// <summary>True for a moment after they were thrown apart: nothing hurts him then.</summary>
        public bool PartedSafe { get { return Time.time < _oneSafeUntil; } }

        /// <summary>True when holding the pet button makes them one now.</summary>
        public bool OneReady { get { return OneMaster && !_formOn && WhyNotOne().Length == 0; } }

        /// <summary>True when the held button does something with the two of them: the Bond Form, becoming one, or parting.</summary>
        public bool HoldMakesOne { get { return FormReady || Whole || OneReady; } }

        private bool OneMaster { get { CompanionRecord r = Active; return r != null && OneRules.AtWill(StageOf(r)); } }

        /// <summary>Why the two cannot become one now ("" when they can).</summary>
        public string WhyNotOne()
        {
            CompanionRecord r = Active;
            PlayerController pl = Game.Player;
            if (r == null || pl == null) return "You have no pet.";
            if (!OneRules.AtWill(StageOf(r))) return "Only a master can become one with you.";
            if (r.State == (int)CompanionState.Downed) return NameOf(r) + " is down.";
            if (UnleashRests) return NameOf(r) + " rests: " + Mathf.CeilToInt(RestLeft) + " s.";
            if (Time.time < _oneRestAt) return "You both need rest: " + Mathf.CeilToInt(_oneRestAt - Time.time) + " s.";
            if (_unleashOn || RiteOn || _synergyRunning04N || r.State == (int)CompanionState.Fused || r.State == (int)CompanionState.Resting) return NameOf(r) + " is busy.";
            if (_body == null || _riding || (_body.Hidden && !_folded)) return "Hold N to call " + NameOf(r) + " first.";
            if (pl.IsDead || pl.InVehicle || pl.IsRagdolled || pl.Climbing || pl.Entering || pl.HeldPerson != null || pl.HeldVehicle != null) return "Not now.";
            if (!OneRules.Enough(_linkMeter, CombatDirector.InCombat)) return "In a fight the bond has to be a quarter full first.";
            return "";
        }

        /// <summary>
        /// The held pet button. With a master it makes the two one, or two again; with a junior or a senior it is the Bond Form (full bar, in a
        /// fight). False when it should open the wheel of hearts instead: with a master that is what U does, or LB with D-pad up in a fight.
        /// </summary>
        private bool HoldOne(bool contextButton)
        {
            if (!OneMaster) return TryForm();
            return (contextButton || Act.PetOneHeld || (_whole && !Act.Bare)) && ToggleOne();
        }

        /// <summary>The held pet button with a master: one, or two again. True when it was used (then no wheel opens).</summary>
        private bool ToggleOne()
        {
            if (_greatOn) return true;
            if (Whole)
            {
                PartNow();
                return true;
            }
            if (!OneMaster || _formOn) return false;
            string why = WhyNotOne();
            if (why.Length == 0) return StartForm(true);
            PlayRefuse(true);
            Say(why, 3f, true);
            return true;
        }

        /// <summary>He and his master become one, or part. Also the one door for tests and pictures.</summary>
        public bool OneNow(bool on)
        {
            if (on == Whole) return true;
            if (on) return OneMaster && WhyNotOne().Length == 0 && StartForm(true);
            PartNow();
            return true;
        }

        /// <summary>Two again: the pet steps out of him and he has his own body back. The bar keeps what is left.</summary>
        private void PartNow()
        {
            float left = _linkMeter;
            PlayerController pl = Game.Player;
            CompanionRecord r = Active;
            if (pl != null && r != null) LookPower.Burst(pl.transform.position, pl.ChestPosition, PetHeartRules.MarkOf(HeartOf(r)), ReducedEffectsH8S ? 0.5f : 0.9f);
            EndForm();
            _linkMeter = left;
            _oneRestAt = Mathf.Max(_oneRestAt, Time.time + (CombatDirector.InCombat ? 4f : 1f));
        }

        /// <summary>The one being opens its jaw and calls.</summary>
        private void RoarAsOne(float seconds)
        {
            if (_oneLook != null) _oneLook.Roar(seconds);
        }

        /// <summary>The buttons of the one being, in one line.</summary>
        private string OneKeys()
        {
            bool pad = Pad.Connected && Pad.LastUsed;
            string fly = OneRules.Flies(_wholeKind) ? (pad ? "A in the air: wings. " : "Space in the air: wings. ") : "";
            return fly + (pad ? "Tap " + Pad.Tag(PadButton.LB) + " + D-pad up: it strikes, hold: you part." : "Tap C: it strikes, hold C: you part.");
        }

        /// <summary>What the pet block says while they are one.</summary>
        private string OneHint()
        {
            float left = _oneStrikeAt - Time.time;
            int pet = PetBattleRules.Index(_wholeKind);
            if (_greatOn) return GreatRules.Name(pet);
            bool pad = Pad.Connected && Pad.LastUsed;
            string key = !pad ? (Act.Bare ? "C" : "U") : Act.BareFight ? Pad.Tag(PadButton.North) : Pad.Tag(PadButton.LB) + "+up";
            string strike = key + ": strike" + (left > 0f ? " " + Mathf.CeilToInt(left) + "s" : "");
            if (_linkMeter < GreatRules.Needs || !Act.Bare) return strike;
            return strike + "   " + (pad ? Pad.Tag(PadButton.LT) + "+" + Pad.Tag(PadButton.North) : "RMB+C") + ": " + GreatRules.Name(pet);
        }

        /// <summary>Makes the body of a grown pet ahead of time, a moment after the pet came out, so that the change itself never stops the game.</summary>
        private void WarmOne(CompanionRecord r, PlayerController pl)
        {
            if (r == null || pl == null || _body == null || Time.unscaledTime < _oneMadeAt) return;
            _oneMadeAt = Time.unscaledTime + 1.5f;
            int depth = OneRules.Depth(StageOf(r));
            if (depth >= 2 && _body.BuiltStage == StageOf(r)) LookOneBody.Ready(pl, _body, depth);
            if (depth == 3 && !_formOn && Game.IsPlaying && !CombatDirector.InCombat && !MoveBook.Known("pet.one") && WhyNotOne().Length == 0) MoveBook.Teach("pet.one");
        }

        /// <summary>One frame as one being.</summary>
        private void TickOne(CompanionRecord r, PlayerController pl, float dt)
        {
            bool fight = CombatDirector.InCombat;
            if (fight && !_oneFought) _linkMeter = OneRules.Begins(_linkMeter);
            _oneFought = fight;
            if (fight && _linkMeter >= GreatRules.Needs && !_greatOn) MoveBook.Teach("pet.great");
            if (!_greatOn) _linkMeter = OneRules.Drain(_linkMeter, dt / OneLasts, fight);
            if (fight && _linkMeter <= 0f && !_greatOn)
            {
                EndForm();
                _oneRestAt = Time.time + OneRules.RestDry;
                Say("The bond is burnt down. You part.", 3f, true);
                return;
            }
            if (_oneLook != null)
            {
                WarFamily f = HeartOf(r);
                if (f != _oneHeart)
                {
                    _oneHeart = f;
                    _oneLook.Heart(f);
                    _oneLook.Burn(0.6f);
                }
                if (_wholeKind != BondIds.QuartzGuide) _oneLook.Spread = Mathf.MoveTowards(_oneLook.Spread, 0f, dt * 0.8f);
            }
            TickSaddlePack(r);
            if (_onePullAt > 0f && Time.time >= _onePullAt)
            {
                _onePullAt = 0f;
                Ring(r, _onePullTo, 5f, StrongWorth(r) * 1.7f, 5.5f, BattleSource.BondForm);
            }
        }

        // ------------------------------------------------------------------ the pet strikes out of him

        /// <summary>The tapped pet button while they are one. True when they are (the button does nothing else then).</summary>
        private bool OneStrike()
        {
            if (!Whole) return false;
            CompanionRecord r = Active;
            PlayerController pl = Game.Player;
            if (r == null || pl == null || pl.IsDead || _greatOn) return true;
            float left = _oneStrikeAt - Time.time;
            if (left > 0f)
            {
                if (Game.Hud != null) Game.Hud.CombatText(OneRules.Name(_wholeKind) + ": " + Mathf.CeilToInt(left) + " s", ProfileOf(r).Accent);
                return true;
            }
            WarFamily f = HeartOf(r);
            Vector3 chest = pl.ChestPosition;
            CharacterBase first = TogetherTarget(pl);
            _oneFoes.Clear();
            if (first != null && IsHostileTarget(first) && !first.NeverHarmed) _oneFoes.Add(first);
            List<CharacterBase> near = LootCombat.FoesAround(chest, 15f, pl.gameObject);
            for (int i = 0; i < near.Count && _oneFoes.Count < 10; i++)
                if (near[i] != first && IsHostileTarget(near[i]) && !near[i].NeverHarmed && LineClear(pl.HeadPosition, near[i].ChestPosition)) _oneFoes.Add(near[i]);
            if (_oneFoes.Count == 0 && _wholeKind != BondIds.AshWarden)
            {
                if (Game.Hud != null) Game.Hud.CombatText("Nobody in reach", ProfileOf(r).Accent);
                return true;
            }
            _oneStrikeAt = Time.time + OneRules.StrikeRest;
            if (_oneFoes.Count > 0) CombatDirector.MarkCombat();
            float dmg = StrongWorth(r) * 1.5f;
            if (_oneLook != null)
            {
                _oneLook.Roar(0.7f);
                _oneLook.Burn(0.45f);
                _oneLook.Spread = 1f;
            }
            ShowTagName(r);
            BattleSounds.Play(BattleSounds.Clip.WardUp, f, chest, 0.8f, 0.8f);
            if (Game.Cam != null) Game.Cam.Shake(0.25f);
            Pad.Rumble(0.6f, 0.6f, 0.25f);
            switch (_wholeKind)
            {
                case BondIds.AshWarden: KilnRing(r, pl, dmg); break;
                case BondIds.StormSkimmer: SkyChain(r, pl, dmg); break;
                case BondIds.NeonJackal: LightPack(r, pl); break;
                case BondIds.VioletWyvern: DarkPull(r, pl, pl.transform.position + pl.transform.forward * 3.4f, 13f, 0.6f); break;
                default: LanceStorm(r, pl, dmg); break;
            }
            return true;
        }

        /// <summary>Prism Lord: a crown of lances stands round him for a blink and flies at everybody he sees.</summary>
        private void LanceStorm(CompanionRecord r, PlayerController pl, float dmg)
        {
            pl.Anim.CastPower(1);
            WarFamily f = HeartOf(r);
            int count = Mathf.Max(8, _oneFoes.Count * 2);
            for (int i = 0; i < count; i++)
            {
                float a = i * 360f / count;
                Vector3 from = pl.ChestPosition + Quaternion.Euler(0f, pl.Yaw + a, 0f) * new Vector3(0f, 0f, 1.7f) + Vector3.up * (1.2f + 0.35f * (i & 1));
                Lance(from, _oneFoes[i % _oneFoes.Count], f, 1.3f, 32f, 0.16f + 0.04f * i, dmg * 0.55f, 1.5f, i < _oneFoes.Count, BattleSource.BondForm);
            }
        }

        /// <summary>Kiln Colossus: both fists into the ground, and the ground breaks open in a ring round him.</summary>
        private void KilnRing(CompanionRecord r, PlayerController pl, float dmg)
        {
            pl.Anim.CastPower(12);
            WarFamily f = HeartOf(r);
            Vector3 feet = pl.transform.position;
            for (int i = 0; i < 6; i++)
            {
                Vector3 at = PedManager.Ground(feet + Quaternion.Euler(0f, pl.Yaw + 30f + i * 60f, 0f) * new Vector3(0f, 0f, 4.2f) + Vector3.up * 1.2f);
                LookPower.Burst(at, at + Vector3.up, PetHeartRules.MarkOf(f), ReducedEffectsH8S ? 0.6f : 1.05f);
            }
            Ring(r, feet, 7.5f, dmg * 1.2f, 7f, BattleSource.BondForm);
        }

        /// <summary>Tempest Herald: lightning jumps from him through up to eight of them.</summary>
        private void SkyChain(CompanionRecord r, PlayerController pl, float dmg)
        {
            pl.Anim.CastPower(3);
            WarFamily f = HeartOf(r);
            Vector3 from = pl.ChestPosition + Vector3.up * 0.4f;
            CharacterBase now = _oneFoes[0];
            _tagList.Clear();
            for (int hop = 0; hop < 8 && now != null; hop++)
            {
                Vector3 to = now.ChestPosition;
                PetFx.TagLink(2, f, from, to, 1.4f, 0.8f);
                _tagList.Add(now);
                PetBlow(r, now, dmg * Mathf.Pow(0.92f, hop), 2f, from, 40f, true, BattleSource.BondForm);
                if (hop == 0) HeartEffect(f == WarFamily.Storm ? WarFamily.Glass : f, r, now, dmg * 0.4f, to);
                if (!now.IsDead) Pin(now, 0.7f);
                from = to;
                now = NextInChain(from, pl);
            }
            _tagList.Clear();
        }

        /// <summary>Stormfang: a pack of light breaks out of him and bites its way from one to the next.</summary>
        private void LightPack(CompanionRecord r, PlayerController pl)
        {
            pl.Anim.CastPower(13);
            _target = _oneFoes[0];
            _bossTarget = null;
            _tagList.Clear();
            if (_body == null) return;
            _body.Teleport(pl.transform.position, pl.Yaw);
            PetPack.Begin(_body.Rig != null ? _body.Rig.Renderer : null, _body.transform, HeartOf(r), StageOf(r), PetStageRules.BodyHeight(r.Archetype, StageOf(r)), _target.transform.position);
            _saddlePack = PetBattleRules.PackBites(PetBattleRules.PetLevel(PetXp(r))) + 2;
            _saddlePackAt = Time.time + 0.18f;
        }

        /// <summary>Dusk Reaver: everybody round a place is dragged to it, and a moment later it bursts.</summary>
        private void DarkPull(CompanionRecord r, PlayerController pl, Vector3 to, float reach, float burstIn)
        {
            if (burstIn > 0f) pl.Anim.CastPower(4);
            WarFamily f = HeartOf(r);
            Vector3 at = PedManager.Ground(to + Vector3.up * 1.2f);
            PetFx.TagLink(4, f, at + Vector3.up * 2.6f, at, burstIn > 0f ? 1.8f : 1f, 0.7f);
            LookPower.Burst(at, at + Vector3.up * 1.2f, PetHeartRules.MarkOf(f), ReducedEffectsH8S ? 0.5f : 0.8f);
            _oneFoes.Clear();
            _oneFoes.AddRange(LootCombat.FoesAround(at + Vector3.up, reach, pl.gameObject));
            for (int i = 0; i < _oneFoes.Count && i < 12; i++)
            {
                CharacterBase c = _oneFoes[i];
                if (c == null || c.IsDead || !IsHostileTarget(c) || c.NeverHarmed) continue;
                Vector3 way = MathUtil.Flat(at - c.transform.position);
                BattleFx.Cable(f, c.ChestPosition, at + Vector3.up * 1.2f, 0.3f);
                PetBlow(r, c, StrongWorth(r) * 0.4f, 1f, at, 20f, i < 2, BattleSource.BondForm);
                if (c.IsDead) continue;
                if (Light(c) && !c.IsRagdolled) c.Knockdown(way * 1.9f + Vector3.up * 3.4f, c.ChestPosition, 0.8f);
                else Pin(c, 0.8f);
            }
            BattleSounds.Play(BattleSounds.Clip.Beam, f, at, 0.8f, 0.6f);
            if (burstIn <= 0f) return;
            _onePullTo = at;
            _onePullAt = Time.time + burstIn;
        }

        /// <summary>A ring of the pet's crystal runs over the ground from a place: whoever stands in it is struck and thrown.</summary>
        private void Ring(CompanionRecord r, Vector3 at, float reach, float dmg, float up, BattleSource source)
        {
            PlayerController pl = Game.Player;
            if (r == null || pl == null) return;
            WarFamily f = HeartOf(r);
            LookPower.Burst(at, at + Vector3.up, PetHeartRules.MarkOf(f), ReducedEffectsH8S ? 0.8f : 1.4f);
            PetSounds.Play(PetSounds.Clip.Slam, at, 1f, 0.75f);
            if (Game.Fx != null) Game.Fx.GroundDust(at, 2f, 16);
            if (Game.Cam != null) Game.Cam.Shake(0.4f);
            Pad.Rumble(0.9f, 0.5f, 0.25f);
            StrikeThings(r, at + Vector3.up * 0.8f, reach, dmg, true);
            _oneFoes.Clear();
            _oneFoes.AddRange(LootCombat.FoesAround(at + Vector3.up, reach, pl.gameObject));
            int struck = 0;
            for (int i = 0; i < _oneFoes.Count && i < 14; i++)
            {
                CharacterBase c = _oneFoes[i];
                if (!IsHostileTarget(c) || c.NeverHarmed || !PetBlow(r, c, dmg, 2f, at, 60f, struck < 2, source)) continue;
                struck++;
                if (c.IsDead) continue;
                if (Light(c) && !c.IsRagdolled) c.Knockdown(MathUtil.Flat(c.transform.position - at).normalized * 4f + Vector3.up * up, c.ChestPosition, 0.9f);
                else Pin(c, 0.8f);
            }
            if (struck > 0) CombatDirector.MarkCombat();
        }

        // ------------------------------------------------------------------ blows, landings and the last blow

        /// <summary>A gauntlet hit of the one being: what the pet adds to it.</summary>
        private void OnOneHit(CompanionRecord r, PlayerController pl, CharacterBase c, bool heavy, bool air, bool killed)
        {
            if (killed) _linkMeter = Mathf.Min(1f, _linkMeter + OneRules.KillGives * (Creature.InSwarm(c) ? CrowdGives : 1f));
            switch (_wholeKind)
            {
                case BondIds.AshWarden:
                    if ((heavy || air) && Time.time >= _eruptAt) Eruption(r, pl, c);
                    break;
                case BondIds.StormSkimmer:
                case BondIds.NeonJackal:
                    if (_formHits % 3 == 0) StormHit(r, pl, c);
                    break;
                case BondIds.VioletWyvern:
                    if (!heavy || Time.time < _oneDragAt) break;
                    _oneDragAt = Time.time + 1.6f;
                    DarkPull(r, pl, c.transform.position, 6.5f, 0f);
                    break;
                default:
                    if (Time.time >= _volleyAt || (heavy && Time.time >= _volleyAt - PetBattleRules.VolleyGap * 0.6f)) Volley(r, pl, c, heavy ? 6 : 4);
                    break;
            }
        }

        /// <summary>He comes down as the one being: nothing hurts him, and a hard landing throws up a ring.</summary>
        internal void OneLands(float fall)
        {
            CompanionRecord r = Active;
            PlayerController pl = Game.Player;
            if (!Whole || r == null || pl == null) return;
            Vector3 feet = pl.transform.position;
            if (fall < OneRules.LandsHard(_wholeKind) || Time.time < _oneLandAt)
            {
                if (Game.Audio != null && fall > 4f) Game.Audio.PlayVar(SfxId.Land, feet, 0.5f, 0.1f, 20f);
                return;
            }
            _oneLandAt = Time.time + 0.6f;
            Ring(r, feet, 5f, StrongWorth(r) * OneRules.LandWorth(_wholeKind, fall), 5.5f, BattleSource.BondForm);
        }

        /// <summary>A blow that would kill him throws the two apart instead (called when a hit would be the last). True when it did.</summary>
        internal bool BreaksInstead(DamageInfo info)
        {
            if (!Whole || info.Type == DamageType.Vehicle) return false;
            _oneSafeUntil = Time.time + 1.4f;
            _oneBreaks = true;
            return true;
        }

        private bool _oneBreaks;

        /// <summary>The frame after the last blow: two again, a quarter of his health back, and a long rest.</summary>
        private void TickBroken(PlayerController pl)
        {
            if (!_oneBreaks) return;
            _oneBreaks = false;
            if (pl == null || pl.IsDead) return;
            CompanionRecord r = Active;
            EndForm();
            _oneRestAt = Time.time + OneRules.RestBroken;
            pl.Health.Health = Mathf.Max(pl.Health.Health, pl.Health.MaxHealth * OneRules.BrokenHealth);
            CombatDirector.Slow(0.7f, 0.3f);
            if (r != null) LookPower.Burst(pl.transform.position, pl.ChestPosition, PetHeartRules.MarkOf(HeartOf(r)), 1.4f);
            if (Game.Hud != null) Game.Hud.CombatText("TORN APART", new Color(1f, 0.45f, 0.35f));
            if (r != null) Say("The last blow tears you apart. " + NameOf(r) + " took it for you.", 4f, true);
            Pad.Rumble(1f, 0.8f, 0.5f);
        }

        /// <summary>He is about to fall as a loose body: his own bones have to be back first.</summary>
        internal void DropOneBody()
        {
            if (Whole) PartNow();
        }

        /// <summary>For the debug page and tests: what they are now.</summary>
        public string DebugOne()
        {
            if (Whole) return OneRules.Name(_wholeKind) + ", bar " + _linkMeter.ToString("0.00") + (_oneLook != null ? ", own body" : ", no body file");
            string why = WhyNotOne();
            return why.Length == 0 ? "ready" : why;
        }
    }
}
