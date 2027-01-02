using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Malik and his pet fight as one. When a power of Malik marks an enemy and the pet carries another crystal, the pet
    /// dives at that enemy on its own and both crystals burst together (a Link Strike, every 12 seconds). Marks, bursts and
    /// pet attacks fill the link meter; when it is full, the next press of the assist button near an enemy lets both strike
    /// at the same moment: a burst in both colours, a slow blink, a kick of the camera and damage all around. Only enemies
    /// are ever hurt, and bosses only take the damage.
    /// </summary>
    public sealed partial class BondSystem
    {
        /// <summary>A mark waits this long for the pet. Malik himself comes first (PetBattleRules.HeroFirst), then a busy pet has a moment more.</summary>
        private const float MarkWaits = PetBattleRules.HeroFirst + 1.6f;
        /// <summary>The same mark on the same enemy again fills the meter only after this time (a beam marks every moment).</summary>
        private const float SameMarkRest = 4f;

        private float _linkMeter;
        private float _linkReadyAt;
        private CharacterBase _markTarget, _filledBy;
        private ResonanceState _markState, _lastMark, _linkMark;
        private float _markAt = -99f, _castAt = -99f, _filledAt = -99f;
        private bool _together, _togetherOpen, _linkStruck;
        private float _togetherPose;

        /// <summary>0 to 1: how full the link between Malik and the pet is.</summary>
        public float LinkMeter { get { return _linkMeter; } }

        /// <summary>Seconds until the pet can join a mark again.</summary>
        public float LinkCooldownLeft { get { return Mathf.Max(0f, _linkReadyAt - Time.time); } }

        // ------------------------------------------------------------------ listening

        /// <summary>A power of Malik marked an enemy. Only noted here: the call comes out of a loop over the enemies.</summary>
        private void OnPlayerMarked(CharacterBase c, ResonanceState s)
        {
            if (c == null || s == ResonanceState.None) return;
            _lastMark = s;
            NoteHeroMark(c);
            // One power that marks six enemies fills the meter once, and the first (nearest) enemy is the pet's.
            bool sameCast = Time.time - _castAt < 0.25f;
            if (!sameCast)
            {
                _castAt = Time.time;
                if (c != _filledBy || Time.time - _filledAt > SameMarkRest)
                {
                    _filledBy = c;
                    _filledAt = Time.time;
                    FillLink(PetHeartRules.MarkFill);
                }
            }
            if (sameCast && _markTarget != null && !_markTarget.IsDead) return;
            _markTarget = c;
            _markState = s;
            _markAt = Time.time;
        }

        private void OnBurstForLink(CharacterBase target, ResonanceState mark) { FillLink(PetHeartRules.BurstFill); }

        /// <summary>A mark was set off with a gauntlet, a swap, a power or the pet: that ties the two together as well.</summary>
        private void OnSetOffForLink(CharacterBase target, WarFamily mark, WarFamily by, BattleSource how)
        {
            if (_lineOn) LineBack(0.05f);
            else FillLink(PetHeartRules.BurstFill);
        }

        /// <summary>A good answer in a fight fills the bond fast (AnswerRules.Bond), a plain guard a little.</summary>
        public void AnswerFill(BattleAnswer a, bool good)
        {
            if (!_lineOn)
            {
                FillLink(AnswerRules.Bond(a, good));
                return;
            }
            _linkMeter = BondLineRules.Back(_linkMeter, _lineBegan, AnswerRules.Bond(a, good));
            if (good && a == BattleAnswer.Parry) _mirrorFull = true;
        }

        /// <summary>A hit he takes loosens the bond a little. A full one stays full.</summary>
        public void AnswerDrain(float damage)
        {
            if (damage > 0f && _lineOn) _linkMeter = Mathf.Max(0f, _linkMeter - BondLineRules.HurtCosts);
            if (damage <= 0f || _lineOn || PetHeartRules.Full(_linkMeter)) return;
            _linkMeter = Mathf.Max(0f, _linkMeter - AnswerRules.Drain(damage));
        }

        private void FillLink(float add)
        {
            CompanionRecord r = Active;
            if (r == null || _formOn || _lineOn || Spent || !Partner(r)) return;
            bool was = PetHeartRules.Full(_linkMeter);
            _linkMeter = PetHeartRules.Fill(_linkMeter, add * ResonatorRules.BondRate(HearthCore.Level()) * BarRate);
            if (was || !PetHeartRules.Full(_linkMeter)) return;
            PetSounds.Play2D(PetSounds.Clip.LinkFull, 0.6f, 1f);
            if (_body != null) _body.Glow(1.8f);
            if (_heartLook != null) _heartLook.Flare(1f);
            if (OneMaster)
            {
                bool pad = Pad.Connected && Pad.LastUsed;
                Say("The bond is full: " + (pad ? "hold " + Pad.Tag(PadButton.LT) + " and tap " + Pad.Tag(PadButton.North) : "hold the right mouse button and tap " + (Act.Bare ? AssistKeyName() : "C with bare hands")) + " to UNLEASH " + NameOf(r) + ", or hold " + AssistKeyName() + " and become one.", 6f, false);
                MoveBook.Teach("pet.unleash");
                return;
            }
            Say("The bond is full: hold " + AssistKeyName() + " and you become one, or tap it to strike together.", 6f, false);
            MoveBook.Teach(MoveBook.Known("pet.form") ? "pet.together" : "pet.form");
        }

        private void ClearLink()
        {
            _linkMeter = 0f;
            _linkReadyAt = 0f;
            _markTarget = _filledBy = null;
            _markState = _lastMark = _linkMark = ResonanceState.None;
            _markAt = _castAt = _filledAt = -99f;
            _together = _togetherOpen = _linkStruck = false;
            _togetherPose = 0f;
        }

        // ------------------------------------------------------------------ the Link Strike

        private void TickLink(float dt)
        {
            PlayerController pl = Game.Player;
            TickTogetherPose(pl, dt);
            // A strike together that never landed gives the full meter back.
            if (_togetherOpen && _ak != AssistKind.Link)
            {
                if (!_linkStruck) _linkMeter = 1f;
                _togetherOpen = false;
            }
            if (_markTarget == null) return;
            if (_markTarget.IsDead || Time.time - _markAt > MarkWaits || ResonanceSystem.StateOf(_markTarget) != _markState)
            {
                _markTarget = null;
                return;
            }
            if (dt <= 0f || _formOn || _lineOn || Time.time - _markAt < PetBattleRules.HeroFirst) return;
            CompanionRecord r = Active;
            LinkBlock block = PetHeartRules.Link(LinkNow(r, pl, _markTarget, _markState));
            if (block == LinkBlock.Busy) return;
            CharacterBase target = _markTarget;
            _markTarget = null;
            if (block == LinkBlock.None && Partner(r) && !Spent) StartLink(r, target, _markState);
            else if (block == LinkBlock.SameFamily) MoveBook.Teach("pet.heart");
        }

        /// <summary>Everything the link rule asks about, read from the game.</summary>
        private LinkCheck LinkNow(CompanionRecord r, PlayerController pl, CharacterBase target, ResonanceState mark)
        {
            LinkCheck c = new LinkCheck { HasPet = r != null && pl != null && _body != null && (!_body.Hidden || r.State == (int)CompanionState.Fused) };
            if (r != null) c.State = r.State;
            if (!c.HasPet || target == null) return c;
            c.PlayerBusy = pl.IsDead || pl.InVehicle || pl.IsRagdolled;
            c.PetBusy = _riding || ((AssistBusy || (_body.Leaping && !OnlyShows)) && _ak != AssistKind.Own);
            c.Sneaking = pl.Crouched;
            c.Carrying = pl.HeldPerson != null || pl.HeldVehicle != null;
            c.PetDistance = (_body.transform.position - pl.transform.position).magnitude;
            c.TargetDistance = (_body.transform.position - target.transform.position).magnitude;
            c.Mark = mark;
            c.Heart = HeartOf(r);
            c.Cooldown = LinkCooldownLeft;
            return c;
        }

        private bool StartLink(CompanionRecord r, CharacterBase target, ResonanceState mark)
        {
            IDamageable boss = null;
            Vector3 at = Vector3.zero;
            if (target is UBossLockProxy04E)
            {
                // The mark on an Underheart boss sits on its stand-in: the pet strikes the body itself, from where it is.
                PlayerController pl = Game.Player;
                if (pl == null || Game.UnderBosses == null || !Game.UnderBosses.TryAssistTarget(pl.HeadPosition, target.ChestPosition, BondRules.AssistRange, out at, out boss)) return false;
                target = null;
            }
            else if (!IsHostileTarget(target) || target.NeverHarmed || !WorldBounds.SameLayer(_body.transform.position, target.transform.position)) return false;
            _together = false;
            _linkMark = mark;
            if (!Dive(r, target, boss, at, 1.12f)) return false;
            _linkReadyAt = Time.time + PetHeartRules.LinkCooldown;
            MoveBook.Teach("pet.link");
            return true;
        }

        /// <summary>Sends the pet at a target: a leap, or a strike from where it stands when the way is blocked. False: no way at all.</summary>
        private bool Dive(CompanionRecord r, CharacterBase target, IDamageable boss, Vector3 bossPoint, float pitch)
        {
            Vector3 aim = target != null ? target.ChestPosition : bossPoint;
            if (_ak == AssistKind.Own) StopOwn();
            BeginAssist(r, AssistKind.Link);
            _stage = 1;
            _linkStruck = false;
            _target = target;
            _bossTarget = target == null ? boss : null;
            _bossPoint = bossPoint;
            _leapAimAt = aim;
            _body.SetGoal(_body.transform.position, 0.5f, _body.Flying);
            _body.SetLook(aim);
            _body.Glow(1.8f);
            bool leaps = target != null && LeapAt(OnLinkHit, r.Archetype, pitch);
            if (!leaps)
            {
                if (!LineClear(_body.HeadPosition, aim))
                {
                    EndAssist();
                    return false;
                }
                _body.PlayAction(r.Archetype == BondIds.StormSkimmer ? CreatureAction.Spit : CreatureAction.Breath, 0.7f, 0.35f, 0.55f, OnLinkHit);
            }
            NoteCommandH8S(false);
            BracketTargetH8S(target, boss != null);
            return true;
        }

        private void TickLinkStrike()
        {
            if ((!_body.ActionPlaying && _at > 0.25f) || _at > 4f) EndAssist();
        }

        /// <summary>The pet lands on the marked enemy: Malik's crystal and its own burst together.</summary>
        private void OnLinkHit()
        {
            if (_ak != AssistKind.Link || _body == null) return;
            CompanionRecord r = Find(_assistUid);
            PlayerController pl = Game.Player;
            if (r == null || pl == null) return;
            float power = BondRules.RankPower(r.Rank) * BondRules.TuningPower(r.Tuning);
            bool live = TargetLive();
            if (_together)
            {
                // Both strike the spot even when the enemy fell a moment before: the others around him are still there.
                if (LineClear(_body.HeadPosition, live ? TargetPoint : _leapAimAt)) StrikeTogether(r, pl, live, PetHeartRules.LinkDamage(power, true));
                return;
            }
            if (!live || !LineClear(_body.HeadPosition, TargetPoint))
            {
                // The enemy fell or got behind a wall on the way: the next mark counts again soon.
                _linkReadyAt = Mathf.Min(_linkReadyAt, Time.time + 1.5f);
                return;
            }
            CharacterBase target = _target;
            Vector3 from = _body.MouthPosition, at = TargetPoint;
            WarFamily heart = HeartOf(r);
            float dmg = PetHeartRules.LinkDamage(power, false);
            _linkStruck = true;
            StrikeShow(heart, target != null ? target.transform.position : at, at, 0.8f, false);
            PetSounds.Play(PetSounds.Clip.Link, at, 1f, 1f);
            // Malik's half of the strike: his crystal answers from where he stands.
            WarFamily mine;
            bool known = PetHeartRules.FamilyOf(_linkMark, out mine);
            if (known) Streak(pl.ChestPosition, at, PetHeartRules.Crystal(mine));
            if (!_body.Leaping) Streak(from, at, PetHeartRules.Crystal(heart));
            // The fusion first, while the enemy still stands; then the bite itself.
            CharacterBase marked = target != null ? target : UBossLockProxy04E.Active;
            bool fused = marked != null && LinkFusion.Fire(marked, _linkMark, heart, dmg, _body.gameObject);
            float own = fused ? dmg : dmg * 1.4f;
            if (target != null)
            {
                LinkFusion.Hit(target, from, own, pl.gameObject, 24f, HeartOf(r));
                HeartEffect(heart, r, target, dmg * 0.5f, at);
            }
            else DealDamage(_bossTarget, at, own, from, 24f);
            CombatDirector.HitStop(ReducedEffectsH8S ? 0.012f : 0.03f);
            if (Game.Cam != null) Game.Cam.Shake(0.22f);
            Pad.Rumble(0.4f, 0.6f, 0.14f);
            FillLink(PetHeartRules.LinkFill);
            if (Game.Hud != null && known)
                Game.Hud.CombatText("Link Strike: " + PetHeartRules.Title(mine) + " and " + PetHeartRules.Title(heart), PetHeartRules.Ink(heart));
            MoveBook.Used("pet.link");
        }

        // ------------------------------------------------------------------ together

        /// <summary>The assist button with a full link: both strike. False when it cannot be done now (the normal assist runs).</summary>
        private bool TryTogether()
        {
            CompanionRecord r = Active;
            PlayerController pl = Game.Player;
            if (!PetHeartRules.Full(_linkMeter) || r == null || pl == null || _body == null || !Partner(r) || Spent || !UnfoldNow(r, pl) || _body.Hidden) return false;
            if (pl.InVehicle || pl.IsRagdolled || pl.HeldPerson != null || pl.HeldVehicle != null || r.State == (int)CompanionState.Downed || r.State == (int)CompanionState.Fused) return false;
            // The team chain has its own moment and goes first.
            if (_synergyRunning04N || ResonanceSystem.Chains04N.Available(Time.time)) return false;
            if ((_body.Leaping && !OnlyShows) || (AssistBusy && !_bracing)) return false;
            if ((_body.transform.position - pl.transform.position).magnitude > PetHeartRules.LinkRange) return false;
            CharacterBase target = TogetherTarget(pl);
            IDamageable boss = null;
            Vector3 bossPoint = Vector3.zero;
            if (target == null && !AimedBossTarget(pl, out boss, out bossPoint)) return false;
            if (AssistBusy) EndAssist();
            if (_bracing) EndBrace(false);
            _together = true;
            if (!Dive(r, target, boss, bossPoint, 0.86f))
            {
                _together = false;
                return false;
            }
            _togetherOpen = true;
            _linkMeter = 0f;
            _togetherPose = 1.4f;
            return true;
        }

        /// <summary>The enemy both go for: the locked one, the aimed one, the one Malik is fighting, or the nearest in sight.</summary>
        private static CharacterBase TogetherTarget(PlayerController pl)
        {
            CharacterBase locked = pl.Combat != null ? pl.Combat.LockTarget : null;
            if (InReach(pl, locked)) return locked;
            if (InReach(pl, pl.AimTarget)) return pl.AimTarget;
            CharacterBase engaged = EngagedTargetH8S(pl);
            if (InReach(pl, engaged)) return engaged;
            CharacterBase near = LootCombat.NearestFoe(pl.ChestPosition, PetHeartRules.FinisherReach, pl.gameObject, null, null);
            return InReach(pl, near) ? near : null;
        }

        private static bool InReach(PlayerController pl, CharacterBase c)
        {
            return IsHostileTarget(c) && !c.NeverHarmed && (c.transform.position - pl.transform.position).magnitude <= PetHeartRules.LinkReach && LineClear(pl.HeadPosition, c.ChestPosition);
        }

        private void StrikeTogether(CompanionRecord r, PlayerController pl, bool live, float dmg)
        {
            Vector3 at = live ? TargetPoint : _leapAimAt;
            Vector3 feet = _target != null ? _target.transform.position : at;
            WarFamily heart = HeartOf(r), mine;
            // Malik's half is the crystal he used last; when that is the pet's own, the next one, so two colours always show.
            if (!PetHeartRules.FamilyOf(_lastMark, out mine) || mine == heart) mine = (WarFamily)(((int)heart + 1) % PetHeartRules.Families);
            _linkStruck = true;
            LinkFusion.Show(feet, at, mine, heart, 1.3f);
            StrikeShow(heart, feet, at, 1f, false);
            PetSounds.Play(PetSounds.Clip.Together, at, 1f, 1f);
            Streak(pl.ChestPosition, at, PetHeartRules.Crystal(mine));
            CharacterBase main = _target;
            if (main != null) LinkFusion.Hit(main, pl.ChestPosition, dmg, pl.gameObject, 40f, HeartOf(r));
            else if (live) DealDamage(_bossTarget, at, dmg, pl.ChestPosition, 40f);
            _heartFoes.Clear();
            _heartFoes.AddRange(LootCombat.FoesAround(at, PetHeartRules.FinisherRadius, pl.gameObject));
            for (int i = 0; i < _heartFoes.Count; i++)
            {
                CharacterBase c = _heartFoes[i];
                if (c == null) continue;
                float far = (c.ChestPosition - at).magnitude;
                if (c != main && !LinkFusion.Hit(c, at, dmg * PetHeartRules.FinisherShare(far), pl.gameObject, 26f, HeartOf(r))) continue;
                if (c.IsDead || c.NeverHarmed || ResonanceSystem.IsBossLike(c)) continue;
                ResonanceSystem.Prime(c, PetHeartRules.MarkOf(heart));
                Creature cr = c as Creature;
                NpcController n = c as NpcController;
                if ((cr != null && cr.Elite) || (n != null && n.Elite)) continue;
                Vector3 away = MathUtil.Flat(c.ChestPosition - at);
                away = away.sqrMagnitude > 0.04f ? away.normalized : MathUtil.Flat(at - pl.transform.position).normalized;
                c.Knockdown(away * 4.5f + Vector3.up * 2.6f, c.ChestPosition, 1.3f);
            }
            _heartFoes.Clear();
            CombatDirector.Slow(0.25f, 0.25f);
            if (Game.Cam != null) Game.Cam.Shake(0.5f);
            Pad.Rumble(1f, 0.8f, 0.3f);
            if (Game.Hud != null) Game.Hud.CombatText("Struck together", UIKit.Gold);
            MoveBook.Used("pet.together");
            BattleHooks.RaisePetTagged(main);
        }

        /// <summary>Malik's casting arm while both strike: up fast, held until the blow, then down.</summary>
        private void TickTogetherPose(PlayerController pl, float dt)
        {
            if (_togetherPose <= 0f) return;
            _togetherPose -= dt;
            if (pl == null || pl.Anim == null) return;
            if (_linkStruck) _togetherPose = Mathf.Min(_togetherPose, 0.25f);
            pl.Anim.SynergyCast04N = _togetherPose <= 0f ? 0f : Mathf.Clamp01(_togetherPose / 0.25f);
        }

        // ------------------------------------------------------------------ for pictures and tests in the game

        /// <summary>Debug: marks the nearest enemy with a family the pet does not carry and sends the pet at once.</summary>
        public string DebugLink()
        {
            PlayerController pl = Game.Player;
            CompanionRecord r = Active;
            if (pl == null || r == null || _body == null || _body.Hidden) return "No pet is out.";
            CharacterBase t = LootCombat.NearestFoe(pl.ChestPosition, PetHeartRules.LinkReach, pl.gameObject, null, null);
            if (!IsHostileTarget(t)) return "No enemy within " + PetHeartRules.LinkReach + " m.";
            EndAssist();
            EndBrace(false);
            _body.StopLeap();
            _linkReadyAt = 0f;
            ResonanceState mark = PetHeartRules.MarkOf((WarFamily)(((int)HeartOf(r) + 1) % PetHeartRules.Families));
            ResonanceSystem.Prime(t, mark);
            return StartLink(r, t, mark) ? NameOf(r) + " dives." : "The way to the enemy is blocked.";
        }

        /// <summary>Debug: sends the pet at the nearest enemy with its normal attack, whatever its recharge says.</summary>
        public string DebugAttack()
        {
            PlayerController pl = Game.Player;
            CompanionRecord r = Active;
            if (pl == null || r == null || _body == null || _body.Hidden) return "No pet is out.";
            CharacterBase t = LootCombat.NearestFoe(pl.ChestPosition, PetHeartRules.LeapReach, pl.gameObject, null, null);
            if (!IsHostileTarget(t)) return "No enemy within " + PetHeartRules.LeapReach + " m.";
            EndAssist();
            EndBrace(false);
            _body.StopLeap();
            StartCombat(r, t, null, Vector3.zero);
            return NameOf(r) + " attacks.";
        }

        /// <summary>Debug: fills the link and lets Malik and the pet strike together at once.</summary>
        public string DebugTogether()
        {
            if (Active == null || _body == null || _body.Hidden) return "No pet is out.";
            EndAssist();
            EndBrace(false);
            _body.StopLeap();
            FillLink(1f);
            return TryTogether() ? "Both strike." : "No enemy in sight and in reach.";
        }

        /// <summary>Debug: fills the link meter and melts the pet into the gauntlets.</summary>
        public string DebugForm()
        {
            if (Active == null || _body == null || _body.Hidden) return "No pet is out.";
            CombatDirector.MarkCombat();
            FillLink(1f);
            return TryForm() ? PetBattleRules.FormNames[_formKind] : "Not possible here.";
        }

        /// <summary>Debug: the tag move, whatever its cooldown says.</summary>
        public string DebugTag()
        {
            if (Active == null || _body == null) return "No pet is out.";
            _cooldowns.Remove(Active.Uid);
            return TryTag() ? PetBattleRules.TagName(Active.Archetype) : "No enemy in reach.";
        }

        /// <summary>Debug: fills the link meter.</summary>
        public string DebugFillLink()
        {
            FillLink(1f);
            return Active != null ? "The link is full." : "You have no pet.";
        }

        /// <summary>Debug: wins all four hearts.</summary>
        public string DebugAllHearts()
        {
            for (int i = 0; i < PetHeartRules.Families; i++) GiveHeart((WarFamily)i, "debug");
            return _data.Companions.Count > 0 ? "All four hearts are yours." : "You have no pet yet.";
        }
    }
}
