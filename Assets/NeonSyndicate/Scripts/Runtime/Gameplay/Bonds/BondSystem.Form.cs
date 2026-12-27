using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The Bond Form: with a full bond bar, holding the pet button in a fight melts the pet into Malik's gauntlets for about 15
    /// seconds. Glint gives him quartz wings, air dashes and volleys of lances. Hob gives him kiln armour: nothing shakes him
    /// and every heavy blow erupts. Skein gives him a storm coil: he blinks to whomever he strikes at and lightning runs on.
    /// The look is LookBondForm; the pet comes back beside him when it ends.
    /// </summary>
    public sealed partial class BondSystem
    {
        private bool _formOn;
        private int _formKind, _formUid, _formHits;
        private float _formLeft, _formWhole = PetBattleRules.FormSeconds, _volleyAt, _eruptAt, _blinkAt, _dashAt, _dashLeft;
        private Vector3 _dashWay;
        private MeleeMove _formMove;
        private LookBondForm _formLook;
        private readonly List<CharacterBase> _formFoes = new List<CharacterBase>(8);

        /// <summary>True while Malik and his pet are one.</summary>
        public bool FormOn { get { return _formOn; } }

        /// <summary>0 Glint's wings, 1 Hob's kiln armour, 2 Skein's storm coil, -1 while he is alone.</summary>
        public int FormKind { get { return _formOn ? _formKind : -1; } }

        /// <summary>1 to 0: what is left of the Bond Form.</summary>
        public float FormLeft01 { get { return !_formOn ? 0f : _whole ? Mathf.Clamp01(_linkMeter) : Mathf.Clamp01(_formLeft / _formWhole); } }

        /// <summary>What the Bond Form makes of his gauntlets (1 without it).</summary>
        public static float FormWorth { get { return Game.Bonds != null && Game.Bonds._formOn ? OneRules.Power(StageOf(Game.Bonds.Active)) : 1f; } }

        /// <summary>True while the moment of an air dash protects him, or the light that threw him and his master apart.</summary>
        public bool AirSafe { get { return _dashLeft > 0f || PartedSafe || _greatOn || (Game.Player != null && Game.Player.MountRolls); } }

        /// <summary>True when holding the pet button starts the Bond Form now (else it opens the wheel of hearts).</summary>
        public bool FormReady
        {
            get
            {
                CompanionRecord r = Active;
                PlayerController pl = Game.Player;
                if (r == null || pl == null || _formOn || !PetHeartRules.Full(_linkMeter) || !Partner(r) || Spent) return false;
                if (_body == null || (_body.Hidden && !_folded) || _riding || pl.IsDead || pl.InVehicle || pl.IsRagdolled || pl.HeldPerson != null || pl.HeldVehicle != null) return false;
                if (_synergyRunning04N || r.State == (int)CompanionState.Downed || r.State == (int)CompanionState.Resting || r.State == (int)CompanionState.Fused) return false;
                return CombatDirector.InCombat || FoeNear(pl.transform.position, 22f);
            }
        }

        private bool TryForm() { return FormReady && StartForm(OneMaster); }

        /// <summary>The two become one: the Bond Form of a junior or a senior, or the whole body with a master (then also outside a fight).</summary>
        private bool StartForm(bool whole)
        {
            CompanionRecord r = Active;
            PlayerController pl = Game.Player;
            WarFamily f = HeartOf(r);
            bool fight = !whole || CombatDirector.InCombat, onWings = pl.MountAir;
            Vector3 speed = pl.Velocity;
            EndLine(null);
            EndAssist();
            EndBrace(false);
            pl.DropMount();
            _body.StopLeap();
            Vector3 from = _folded ? LanternPoint(pl) : _body.ChestPosition, chest = pl.ChestPosition;
            if (_folded) Unfolded();
            Color light = PetHeartRules.Crystal(f);
            Streak(from, chest, light);
            LookArmFx.Strike(from, chest, 0.16f, 0.35f);
            if (Game.Fx != null) Game.Fx.CrystalBurst(from, light, 18, 0.5f);
            _body.SetHidden(true);
            _formOn = true;
            _formKind = PetBattleRules.FormOf(r.Archetype);
            _formUid = r.Uid;
            _formLeft = _formWhole = PetBattleRules.FormSeconds + LootGauntlets.FormLonger;
            _formHits = 0;
            _formMove = null;
            _volleyAt = Time.time + 0.7f;
            _eruptAt = _blinkAt = _dashAt = 0f;
            _dashLeft = 0f;
            _whole = whole;
            _wholeKind = whole ? r.Archetype : "";
            _oneHeart = f;
            _oneFought = CombatDirector.InCombat;
            _onePullAt = 0f;
            _saddlePack = 0;
            // A grown pet gives him a body made for the two of them; without that file the pieces of the Bond Form stand in for it.
            _oneLook = LookOneBody.Show(pl, _body, OneRules.Depth(StageOf(r)), f);
            if (_oneLook != null) _oneLook.Roar(whole ? 0.9f : 0f);
            _formLook = _oneLook == null ? LookBondForm.Show(pl, _formKind) : null;
            if (onWings) pl.OneFliesOn(speed);
            // No ring on the ground here: rings and lines belong to the signs of an enemy's attack.
            LookPower.Burst(pl.transform.position, chest, PetHeartRules.MarkOf(f), (ReducedEffectsH8S ? 0.6f : 0.85f) * (whole ? 1.6f : 1f));
            PetSounds.Play2D(PetSounds.Clip.LinkFull, 0.8f, whole ? 0.65f : 0.8f);
            BattleSounds.Play(BattleSounds.Clip.ClashWin, f, chest, 1f, whole ? 0.72f : 0.9f);
            CombatDirector.Slow(whole ? 0.5f : 0.4f, 0.3f);
            if (fight) CombatDirector.MarkCombat();
            if (Game.Cam != null) Game.Cam.Shake(0.35f);
            Pad.Rumble(0.8f, 0.9f, 0.35f);
            // Whoever stood close is thrown back by the light.
            _formFoes.Clear();
            if (fight) _formFoes.AddRange(LootCombat.FoesAround(chest, whole ? 6f : 4.5f, pl.gameObject));
            for (int i = 0; i < _formFoes.Count; i++)
            {
                CharacterBase c = _formFoes[i];
                if (!IsHostileTarget(c) || c.NeverHarmed) continue;
                PetBlow(r, c, OwnWorth(r), 2f, chest, 60f, true, BattleSource.BondForm);
                if (!c.IsDead && Light(c)) c.Knockdown(MathUtil.Flat(c.transform.position - pl.transform.position).normalized * 5f + Vector3.up * 3f, c.ChestPosition, 0.6f);
                else if (!c.IsDead) Pin(c, 0.7f);
            }
            _formFoes.Clear();
            if (Game.Hud != null) Game.Hud.CombatText(whole ? OneRules.Name(r.Archetype) : PetBattleRules.FormNames[_formKind], PetHeartRules.Ink(f));
            if (!whole) Say(PetBattleRules.FormTexts[_formKind], 5f, false);
            else if (Time.unscaledTime - _oneTold > 420f)
            {
                _oneTold = Time.unscaledTime;
                Say(OneRules.Text(r.Archetype) + " " + OneKeys(), 7f, false);
            }
            // He may change whenever he likes: only a change in a fight teaches the pet something, and not every few seconds.
            if (!whole || (fight && Time.time > _oneXpAt)) PetXpAdd(r, PetBattleRules.XpForm);
            if (whole && fight) _oneXpAt = Time.time + 60f;
            MoveBook.Used(whole ? "pet.one" : "pet.form");
            _cardRefreshH8S = 0f;
            BattleHooks.RaiseBondForm(true);
            return true;
        }

        private void TickForm(CompanionRecord r, PlayerController pl, float dt)
        {
            TickBroken(pl);
            WarmOne(r, pl);
            if (!_formOn) return;
            bool over = r == null || pl == null || pl.IsDead || pl.InVehicle || r.Uid != _formUid || (_formLook == null && _oneLook == null)
                || r.State == (int)CompanionState.Resting || r.State == (int)CompanionState.Fused
                || Game.State == GameState.Cutscene || Game.State == GameState.Loading || Game.State == GameState.Title;
            if (_whole)
            {
                if (over || pl.Entering || QaTools.Busy || !OneRules.AtWill(StageOf(r)))
                {
                    PartNow();
                    return;
                }
                if (dt > 0f) TickOne(r, pl, dt);
                if (!_formOn) return;
            }
            else if (!over && dt > 0f)
            {
                _formLeft -= dt;
                _linkMeter = Mathf.Clamp01(_formLeft / _formWhole) * 0.99f;
                over = _formLeft <= 0f;
            }
            if (over)
            {
                EndForm();
                return;
            }
            if (dt <= 0f) return;
            MeleeMove move = pl.Combat != null && pl.Combat.GauntletMove ? pl.Combat.CurrentMove : null;
            bool started = move != null && move != _formMove;
            _formMove = move;
            bool air = !pl.IsGroundedPublic && pl.TravelState == TravelMode.None;
            if (_formKind == 0) TickWings(r, pl, dt, move, air);
            else if (_formKind == 2 && started) Blink(r, pl, move);
        }

        private void EndForm()
        {
            if (!_formOn) return;
            PlayerController pl = Game.Player;
            CompanionRecord r = Active;
            ClearForm();
            _linkMeter = 0f;
            _placeRetry = 0f;
            _ownAt = Time.time + 1.2f;
            if (pl != null && r != null) BattleSounds.Play(BattleSounds.Clip.WardBreak, HeartOf(r), pl.ChestPosition, 0.6f, 0.9f);
            BattleHooks.RaiseBondForm(false);
        }

        private void ClearForm()
        {
            if (_formLook != null) _formLook.End();
            if (_oneLook != null) _oneLook.End();
            _formLook = null;
            _oneLook = null;
            _whole = false;
            _wholeKind = "";
            _onePullAt = 0f;
            _formOn = false;
            _formLeft = 0f;
            _dashLeft = 0f;
            _formMove = null;
        }

        /// <summary>A gauntlet hit landed while they are one (BattleHooks.Hit).</summary>
        private void OnFormHit(CharacterBase c, ArmKind form, GauntletHit hit, bool killed)
        {
            if (!_formOn || c == null) return;
            CompanionRecord r = Active;
            PlayerController pl = Game.Player;
            if (r == null || pl == null) return;
            bool heavy = hit == GauntletHit.Heavy || hit == GauntletHit.Charged || hit == GauntletHit.Launcher || hit == GauntletHit.Special || hit == GauntletHit.Riposte;
            _formHits++;
            if (_whole) OnOneHit(r, pl, c, heavy, hit == GauntletHit.Air, killed);
            else if (_formKind == 0)
            {
                if (Time.time >= _volleyAt || (heavy && Time.time >= _volleyAt - PetBattleRules.VolleyGap * 0.6f)) Volley(r, pl, c, heavy ? 6 : 4);
            }
            else if (_formKind == 1)
            {
                if ((heavy || hit == GauntletHit.Air) && Time.time >= _eruptAt) Eruption(r, pl, c);
            }
            else if (_formHits % 3 == 0) StormHit(r, pl, c);
        }

        // ------------------------------------------------------------------ Glint's wings

        private void TickWings(CompanionRecord r, PlayerController pl, float dt, MeleeMove move, bool air)
        {
            if (_dashLeft > 0f)
            {
                _dashLeft -= dt;
                pl.HangAt(0f);
                pl.Controller.Move(_dashWay * (PetBattleRules.DashSpeed * dt));
            }
            else if (air && move == null && !_whole) pl.HangAt(-3.4f);
            float want = _dashLeft > 0f ? 1f : air ? 0.9f : move != null ? 0.75f : 0.35f;
            if (_oneLook != null) _oneLook.Spread = Mathf.MoveTowards(_oneLook.Spread, want, dt * 5f);
            else if (_formLook != null) _formLook.Spread = Mathf.MoveTowards(_formLook.Spread, want, dt * 5f);
            if (_whole && _wholeKind != BondIds.QuartzGuide) return;
            // Without a blow the wings still find somebody in front of him now and then.
            if (Time.time < _volleyAt + 1.1f || !CombatDirector.InCombat) return;
            CharacterBase c = TogetherTarget(pl);
            if (c != null && IsHostileTarget(c) && (c.transform.position - pl.transform.position).magnitude < 17f && LineClear(pl.HeadPosition, c.ChestPosition)) Volley(r, pl, c, 4);
        }

        private void Volley(CompanionRecord r, PlayerController pl, CharacterBase first, int count)
        {
            _volleyAt = Time.time + PetBattleRules.VolleyGap;
            WarFamily f = HeartOf(r);
            _formFoes.Clear();
            if (!first.IsDead) _formFoes.Add(first);
            List<CharacterBase> foes = LootCombat.FoesAround(pl.ChestPosition, 15f, pl.gameObject);
            for (int i = 0; i < foes.Count && _formFoes.Count < 4; i++)
                if (foes[i] != first && IsHostileTarget(foes[i]) && !foes[i].NeverHarmed && LineClear(pl.HeadPosition, foes[i].ChestPosition)) _formFoes.Add(foes[i]);
            if (_formFoes.Count == 0) return;
            Transform t = pl.transform;
            float dmg = OwnWorth(r) * 0.5f;
            for (int i = 0; i < count; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f, out_ = 0.5f + 0.32f * (i / 2);
                Vector3 from = pl.ChestPosition + t.right * (side * out_) + Vector3.up * (0.55f + 0.18f * (i / 2)) - t.forward * 0.35f;
                Lance(from, _formFoes[i % _formFoes.Count], f, 1f, 30f, 0.05f * i, dmg, 1f, i == 0, BattleSource.BondForm);
            }
            BattleSounds.Play(BattleSounds.Clip.Bolt, f, pl.ChestPosition, 0.7f, 1.15f);
            if (_formLook != null) _formLook.Spread = 1f;
            if (_oneLook != null) _oneLook.Spread = 1f;
            _formFoes.Clear();
        }

        /// <summary>The dodge button in the air while he wears Glint's wings: a dash. True when it was one.</summary>
        internal bool AirDash(PlayerController pl, Vector3 wish)
        {
            if (!_formOn || _formKind != 0 || pl == null || pl.TravelState != TravelMode.None || Time.time < _dashAt) return false;
            _dashAt = Time.time + PetBattleRules.DashGap;
            _dashLeft = PetBattleRules.DashSeconds;
            _dashWay = MathUtil.Flat(wish.sqrMagnitude > 0.04f ? wish : pl.transform.forward).normalized;
            WarFamily f = HeartOf(Active);
            Vector3 chest = pl.ChestPosition;
            BattleFx.Impact(chest - _dashWay * 0.4f, -_dashWay, f, 0.9f);
            LookArmFx.Strike(chest - _dashWay * 0.8f, chest + _dashWay * 1.6f, 0.08f, 0.22f);
            BattleSounds.Play(BattleSounds.Clip.Slip, f, chest, 0.6f, 1.2f);
            Pad.Rumble(0.2f, 0.3f, 0.1f);
            return true;
        }

        // ------------------------------------------------------------------ Hob's kiln armour

        /// <summary>His armour takes most of every hit, and nothing throws him down (called from StepIn, a player damage hook).</summary>
        private bool FormShell(ref DamageInfo info)
        {
            if (_dashLeft > 0f && info.Type != DamageType.Fall) return false;
            if (_whole)
            {
                // The body of a master: no fall hurts it, no blow throws it down, and it takes a part of every hit.
                if (info.Type == DamageType.Fall) return false;
                if (info.Type == DamageType.Vehicle) return true;
                info.Amount *= OneRules.Takes(_wholeKind);
                info.Flags &= ~DamageFlags.Knockdown;
                info.Force = 0f;
                if (_oneLook != null && info.Amount > 1f) _oneLook.Burn(0.25f);
                return true;
            }
            if (_formKind != 1 || info.Type == DamageType.Fall || info.Type == DamageType.Vehicle) return true;
            info.Amount *= PetBattleRules.KilnTakes;
            info.Flags &= ~DamageFlags.Knockdown;
            info.Force = 0f;
            PlayerController pl = Game.Player;
            if (pl != null && info.Amount > 1f) BattleFx.Impact(pl.ChestPosition - info.Direction * 0.35f, -info.Direction, HeartOf(Active), 0.7f);
            return true;
        }

        private void Eruption(CompanionRecord r, PlayerController pl, CharacterBase c)
        {
            _eruptAt = Time.time + PetBattleRules.EruptGap;
            WarFamily f = HeartOf(r);
            Vector3 at = PedManager.Ground(c.ChestPosition);
            LookPower.Burst(at, at + Vector3.up, PetHeartRules.MarkOf(f), ReducedEffectsH8S ? 0.7f : 1.1f);
            PetSounds.Play(PetSounds.Clip.Slam, at, 0.9f, 0.9f);
            if (Game.Fx != null) Game.Fx.GroundDust(at, 1.4f, 12);
            if (Game.Cam != null) Game.Cam.Shake(0.22f);
            float dmg = OwnWorth(r) * 1.1f;
            _formFoes.Clear();
            _formFoes.AddRange(LootCombat.FoesAround(at + Vector3.up, 3.4f, pl.gameObject));
            for (int i = 0; i < _formFoes.Count && i < 6; i++)
            {
                CharacterBase o = _formFoes[i];
                if (!IsHostileTarget(o) || o.NeverHarmed || !PetBlow(r, o, o == c ? dmg : dmg * 0.75f, 2f, at, 45f, o == c, BattleSource.BondForm)) continue;
                if (o.IsDead || o.Health == null) continue;
                if (f == WarFamily.Ember) o.Health.Burning = Mathf.Max(o.Health.Burning, 2f);
                if (Light(o) && !o.IsRagdolled) o.Knockdown(Vector3.up * 6f + MathUtil.Flat(o.transform.position - pl.transform.position).normalized * 1.5f, o.ChestPosition, 0.7f);
            }
            _formFoes.Clear();
        }

        // ------------------------------------------------------------------ Skein's storm coil

        /// <summary>He strikes at somebody out of reach: he is there in a blink, on the ground and never through a wall.</summary>
        private void Blink(CompanionRecord r, PlayerController pl, MeleeMove move)
        {
            if (Time.time < _blinkAt) return;
            CharacterBase c = TogetherTarget(pl);
            if (c == null || c.IsDead || !IsHostileTarget(c)) return;
            Vector3 to = MathUtil.Flat(c.transform.position - pl.transform.position);
            float far = to.magnitude - Mathf.Max(0f, c.BodyRadius);
            if (far < PetBattleRules.BlinkFrom || far > PetBattleRules.BlinkTo || Mathf.Abs(c.transform.position.y - pl.transform.position.y) > 3f) return;
            Vector3 way = to.normalized, end = c.transform.position - way * (1.45f + Mathf.Max(0f, c.BodyRadius));
            RaycastHit floor;
            if (!LineClear(pl.ChestPosition, c.ChestPosition) || Physics.CheckSphere(end + Vector3.up * 1.1f, 0.35f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return;
            if (!Physics.Raycast(end + Vector3.up * 1.4f, Vector3.down, out floor, 3.6f, Layers.GroundMask, QueryTriggerInteraction.Ignore)) return;
            _blinkAt = Time.time + PetBattleRules.BlinkGap;
            WarFamily f = HeartOf(r);
            Vector3 was = pl.ChestPosition;
            BattleFx.Impact(was, Vector3.up, f, 1.1f);
            pl.Teleport(floor.point + Vector3.up * 0.03f, MathUtil.YawOf(way));
            LookArmFx.Strike(was, pl.ChestPosition, 0.18f, 0.3f);
            Arc(was, pl.ChestPosition, PetHeartRules.Crystal(f));
            BattleSounds.Play(BattleSounds.Clip.Slip, f, pl.ChestPosition, 0.7f, 1.3f);
            Pad.Rumble(0.3f, 0.4f, 0.1f);
        }

        /// <summary>Every third blow sends lightning on to three more enemies.</summary>
        private void StormHit(CompanionRecord r, PlayerController pl, CharacterBase c)
        {
            WarFamily f = HeartOf(r);
            Vector3 from = c.ChestPosition;
            float dmg = OwnWorth(r) * 0.9f;
            _tagList.Clear();
            _tagList.Add(c);
            for (int i = 0; i < 3; i++)
            {
                CharacterBase next = NextInChain(from, pl);
                if (next == null) break;
                Vector3 to = next.ChestPosition;
                _tagList.Add(next);
                Arc(from, to, PetHeartRules.Crystal(f));
                LookArmFx.Strike(from, to, 0.1f, 0.22f);
                PetBlow(r, next, dmg, 1.5f, from, 20f, true, BattleSource.BondForm);
                from = to;
            }
            if (_tagList.Count == 1 && !c.IsDead) PetBlow(r, c, dmg * 0.7f, 1f, pl.ChestPosition, 16f, false, BattleSource.BondForm);
            _tagList.Clear();
            BattleSounds.Play(BattleSounds.Clip.Beam, f, c.ChestPosition, 0.5f, 1.5f);
        }
    }
}
