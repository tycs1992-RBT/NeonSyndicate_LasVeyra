using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Riding a grown pet and fighting from its back. A Senior or a Master that stands beside him offers its back (E, or Y on a
    /// controller). From the saddle his hands keep their powers (palm, volley and beam need no ground), and the attack buttons
    /// belong to the pet: a bite, its breath, its tag move, a ram at a gallop and a dive out of the air. Movement stands in
    /// PlayerController.Mount, the numbers in PetRideRules.
    /// </summary>
    public sealed partial class BondSystem
    {
        private Interactable _ridePrompt;
        private bool _biteOther, _lightDown;
        private float _biteAt, _breathAt, _lightFrom, _rideTold = -99f, _saddlePackAt;
        private int _saddlePack;
        private readonly Dictionary<CharacterBase, float> _rammed = new Dictionary<CharacterBase, float>();
        private readonly List<CharacterBase> _saddleFoes = new List<CharacterBase>(16);
        private readonly HashSet<IDamageable> _saddleThings = new HashSet<IDamageable>();
        private readonly Collider[] _saddleNear = new Collider[48];

        /// <summary>True while he is on the pet's back.</summary>
        public bool Mounted { get { PlayerController pl = Game.Player; return pl != null && pl.Mounted; } }

        /// <summary>Why he cannot ride it now ("" when he can).</summary>
        public string WhyNoRide()
        {
            CompanionRecord r = Active;
            PlayerController pl = Game.Player;
            if (r == null || pl == null) return "You have no pet.";
            if (!PetStageRules.Carries(StageOf(r))) return NameOf(r) + " is not big enough yet. A Senior can carry you.";
            if (r.State == (int)CompanionState.Downed) return NameOf(r) + " is down.";
            if (_body == null || _body.Hidden || _folded) return "Hold N to call it out first.";
            if (_formOn || _unleashOn || Spent || RiteOn || _synergyRunning04N) return NameOf(r) + " is busy.";
            if (pl.InVehicle || pl.IsDead || pl.IsRagdolled || pl.Climbing || pl.Entering || pl.HeldPerson != null || pl.HeldVehicle != null || pl.TravelState != TravelMode.None) return "Not now.";
            return "";
        }

        private bool CanRide { get { return !Mounted && WhyNoRide().Length == 0; } }

        /// <summary>He gets on. Also the one door for tests and pictures.</summary>
        public bool RideNow()
        {
            string why = WhyNoRide();
            PlayerController pl = Game.Player;
            if (Mounted) return true;
            if (why.Length > 0)
            {
                Say(why, 3f, true);
                return false;
            }
            EndAssist();
            EndBrace(false);
            return pl.BeginMount(_body);
        }

        /// <summary>The prompt on its flank. It exists as long as a body does that could carry him.</summary>
        private void TickRidePrompt(CompanionRecord r)
        {
            bool want = r != null && _body != null && !_body.Hidden && PetStageRules.Carries(StageOf(r));
            if (!want)
            {
                if (_ridePrompt != null) Destroy(_ridePrompt.gameObject);
                _ridePrompt = null;
                return;
            }
            if (_ridePrompt != null && _ridePrompt.transform.parent == _body.transform) return;
            if (_ridePrompt != null) Destroy(_ridePrompt.gameObject);
            _ridePrompt = Interactable.Create("Ride the pet", _body.transform.position, PetRideRules.MountReach + PetRideRules.Radius(StageOf(r)), "", delegate { RideNow(); }, _body.transform);
            _ridePrompt.HeightTolerance = 3f;
            _ridePrompt.Priority = -5;
            _ridePrompt.FirstInFight = true;
            _ridePrompt.Condition = RideOffered;
            _ridePrompt.DynamicPrompt = delegate { return "Press E to ride " + NameOf(Active); };
        }

        /// <summary>It offers its back when nothing else beside him wants the same button (a car door shares it on a controller).</summary>
        private bool RideOffered()
        {
            PlayerController pl = Game.Player;
            if (pl == null || pl.Kneels || _body == null || !CanRide) return false;
            if (pl.EnterCandidate != null && Pad.LastUsed) return false;
            // In a fight the held context button of a controller makes them one: that goes first, but for the hours a Heartfall wants him in the air.
            if (Act.BareFight && Pad.LastUsed && HoldMakesOne && !HeartfallSystem.WantsHimUp) return false;
            return !CombatDirector.InCombat || (pl.transform.position - _body.transform.position).sqrMagnitude < 9f;
        }

        /// <summary>One frame with him in the saddle: the pet has no will of its own now.</summary>
        private void RideBody(CompanionRecord r, PlayerController pl)
        {
            if (_body == null || !_body.Ridden || _body.Uid != r.Uid || _body.BuiltStage != StageOf(r) || r.State == (int)CompanionState.Downed || r.State == (int)CompanionState.Resting)
            {
                pl.DropMount();
                return;
            }
            _riding = false;
            _revealT = -1f;
            if (_lanternOn) LanternOut();
            if (r.State != (int)CompanionState.Following) r.State = (int)CompanionState.Following;
        }

        /// <summary>He sits: the pet greets him, and the first time a card names the buttons.</summary>
        internal void SaddleTaken()
        {
            CompanionRecord r = Active;
            PlayerController pl = Game.Player;
            if (r == null || pl == null || _body == null) return;
            _body.Glow(1.4f);
            BattleSounds.Play(BattleSounds.Clip.WardUp, HeartOf(r), _body.ChestPosition, 0.5f, 0.75f);
            MoveBook.Used("pet.ride");
            MoveBook.Teach("pet.ride");
            if (PetRideRules.Flies(r.Archetype)) MoveBook.Teach("pet.fly");
            _biteAt = Time.time + 0.2f;
            _lightDown = false;
            if (Time.unscaledTime - _rideTold < 240f) return;
            _rideTold = Time.unscaledTime;
            bool pad = Pad.LastUsed;
            string up = PetRideRules.Flies(r.Archetype) ? (pad ? "A take off" : "Space take off") : (pad ? "A leap" : "Space leap");
            Say((pad ? "B gallop, " : "Shift gallop, ") + up + ", " + (pad ? "RB bite, RT breath, Y get off." : "left mouse bite, hold it for its breath, F get off."), 6f, false);
        }

        /// <summary>He is off: the pet finds its place beside him again.</summary>
        internal void SaddleLeft()
        {
            _saddlePack = 0;
            _rammed.Clear();
            _trail.Clear();
            _placeRetry = 0f;
            _unfoldLock = Time.time + 1.2f;
            _ownAt = Mathf.Max(_ownAt, Time.time + 0.8f);
        }

        // ================================================================== the fight from its back

        /// <summary>The attack buttons in the saddle. While his palms are up or a gun is in his hand they belong to his hands.</summary>
        private void TickSaddle(CompanionRecord r, PlayerController pl)
        {
            if (r == null || pl == null || !pl.InSaddle || _body == null) return;
            TickSaddlePack(r);
            if (GInput.GameplayBlocked || !Game.IsPlaying || Act.FarAimHeld || !Act.Bare || pl.MountDives)
            {
                _lightDown = false;
                return;
            }
            bool heavy = Act.PadHeavy;
            if (GInput.GameMouseDown(0) || Act.PadLight)
            {
                _lightDown = GInput.GameMouseDown(0);
                _lightFrom = Time.time;
                if (pl.MountAir) AirBite(r, pl);
                else Bite(r, pl);
            }
            if (_lightDown)
            {
                if (!GInput.GameMouse(0)) _lightDown = false;
                else if (Time.time - _lightFrom > 0.32f)
                {
                    heavy = true;
                    _lightDown = false;
                }
            }
            if (!heavy) return;
            if (pl.MountAir) AirHeavy(r, pl);
            else Breath(r, pl);
        }

        /// <summary>The way the pet strikes: where the camera looks, but never behind its own head.</summary>
        private Vector3 SaddleWay(PlayerController pl)
        {
            float cam = Game.Cam != null ? Game.Cam.Yaw : pl.MountYaw;
            return MathUtil.DirFromYaw(pl.MountYaw + Mathf.Clamp(Mathf.DeltaAngle(pl.MountYaw, cam), -70f, 70f));
        }

        /// <summary>Hostile bodies in a cone before the pet, the nearest first.</summary>
        private List<CharacterBase> Before(PlayerController pl, Vector3 way, float reach, float cone)
        {
            _saddleFoes.Clear();
            Vector3 from = _body.transform.position + Vector3.up * 1.2f;
            List<CharacterBase> near = LootCombat.FoesAround(from, reach + 1.5f, pl.gameObject);
            for (int i = 0; i < near.Count; i++)
            {
                CharacterBase c = near[i];
                if (!IsHostileTarget(c) || c.NeverHarmed) continue;
                Vector3 to = MathUtil.Flat(c.transform.position - from);
                float far = to.magnitude - Mathf.Max(0f, c.BodyRadius);
                if (far > reach || (far > 1.6f && Vector3.Dot(to.normalized, way) < cone)) continue;
                _saddleFoes.Add(c);
            }
            _saddleFoes.Sort((a, b) => (a.transform.position - from).sqrMagnitude.CompareTo((b.transform.position - from).sqrMagnitude));
            return _saddleFoes;
        }

        /// <summary>A bite or a claw at whoever stands before it. Nobody there: a bolt of its crystal flies at the one he looks at.</summary>
        private void Bite(CompanionRecord r, PlayerController pl)
        {
            if (Time.time < _biteAt) return;
            _biteAt = Time.time + PetRideRules.BitePause;
            _biteOther = !_biteOther;
            Vector3 way = SaddleWay(pl);
            float reach = PetRideRules.BiteReach(r.Archetype, StageOf(r));
            bool close = !pl.MountAir && Before(pl, way, reach + 1f, 0.35f).Count > 0;
            _body.PlayAction(close ? (_biteOther ? CreatureAction.Bite : CreatureAction.Claw) : CreatureAction.Spit, 0.42f, 0.18f, 0.32f, delegate { BiteLands(r, way, close); });
            BattleSounds.Play(BattleSounds.Clip.Slip, HeartOf(r), _body.MouthPosition, 0.45f, close ? 0.8f : 1.1f);
        }

        /// <summary>What a blow is worth that leaves the pet while he rides it or is one with it (the gift of Cinderperch).</summary>
        private float StrongWorth(CompanionRecord r) { return OwnWorth(r) * RideMight; }

        private void BiteLands(CompanionRecord r, Vector3 way, bool close)
        {
            PlayerController pl = Game.Player;
            if (pl == null || !pl.InSaddle || _body == null) return;
            float dmg = StrongWorth(r);
            WarFamily f = HeartOf(r);
            float reach = PetRideRules.BiteReach(r.Archetype, StageOf(r));
            if (!pl.MountAir) StrikeThings(r, _body.transform.position + way * (reach - 0.6f) + Vector3.up * 1.1f, StageOf(r) >= PetStageRules.Master ? 2f : 1.5f, dmg * 1.15f, true);
            if (close)
            {
                List<CharacterBase> foes = Before(pl, way, reach + 1f, 0.35f);
                for (int i = 0; i < foes.Count && i < 4; i++)
                {
                    PetBlow(r, foes[i], i == 0 ? dmg * 1.15f : dmg * 0.7f, 1.5f, _body.MouthPosition, 26f, i == 0, BattleSource.Pet);
                    BattleFx.Impact(foes[i].ChestPosition, -way, f, 0.9f);
                }
                if (foes.Count > 0)
                {
                    CombatDirector.MarkCombat();
                    PetXpAdd(r, PetBattleRules.XpOwnHit);
                    if (Game.Cam != null) Game.Cam.Shake(0.1f);
                    return;
                }
            }
            CharacterBase far = SaddleTarget(pl, 34f);
            if (far == null) return;
            CombatDirector.MarkCombat();
            FarShot(r, _body.MouthPosition, far, dmg * 0.8f, true);
        }

        /// <summary>Whom he means from the saddle: the one the camera looks at, else the nearest before the pet.</summary>
        private CharacterBase SaddleTarget(PlayerController pl, float reach)
        {
            Transform cam = Game.Cam != null ? Game.Cam.transform : pl.transform;
            CharacterBase best = null;
            float least = float.MaxValue;
            List<CharacterBase> foes = LootCombat.FoesAround(pl.ChestPosition, reach, pl.gameObject);
            for (int i = 0; i < foes.Count; i++)
            {
                CharacterBase c = foes[i];
                if (!IsHostileTarget(c) || c.NeverHarmed) continue;
                Vector3 to = c.ChestPosition - cam.position;
                float off = Vector3.Angle(cam.forward, to);
                if (off > 40f) continue;
                float score = off * 0.8f + (c.transform.position - pl.transform.position).magnitude;
                if (score >= least || !LineClear(_body.HeadPosition, c.ChestPosition)) continue;
                least = score;
                best = c;
            }
            return best;
        }

        /// <summary>Its breath: three bursts of its crystal one behind the other, and everybody in the cone is struck.</summary>
        private void Breath(CompanionRecord r, PlayerController pl)
        {
            if (Time.time < _breathAt) return;
            _breathAt = Time.time + PetRideRules.BreathPause;
            _biteAt = Time.time + 0.7f;
            Vector3 way = SaddleWay(pl);
            _body.Glow(2f);
            _body.PlayAction(CreatureAction.Breath, 0.8f, 0.3f, 0.45f, delegate { BreathLands(r, way); });
            BattleSounds.Play(BattleSounds.Clip.WardUp, HeartOf(r), _body.MouthPosition, 0.7f, 0.7f);
        }

        private void BreathLands(CompanionRecord r, Vector3 way)
        {
            PlayerController pl = Game.Player;
            if (pl == null || !pl.InSaddle || _body == null) return;
            WarFamily f = HeartOf(r);
            int stage = StageOf(r);
            float reach = PetRideRules.BreathReach(stage), dmg = StrongWorth(r) * 1.9f, front = PetStageRules.Size(r.Archetype, stage).Front;
            Vector3 mouth = _body.MouthPosition, feet = _body.transform.position;
            for (int i = 1; i <= 3; i++)
            {
                Vector3 at = PedManager.Ground(feet + way * (front * 0.6f + (reach - front * 0.6f) * i / 3f) + Vector3.up * 1.5f);
                LookPower.Burst(at, at + Vector3.up * 0.8f, PetHeartRules.MarkOf(f), (ReducedEffectsH8S ? 0.5f : 0.75f) + 0.18f * i);
                StrikeThings(r, at + Vector3.up, 1.5f + 0.25f * i, dmg * 0.8f, i == 1);
            }
            BattleFx.Cable(f, mouth, mouth + way * reach, 0.35f);
            BattleSounds.Play(BattleSounds.Clip.Beam, f, mouth, 1f, 0.75f);
            if (Game.Cam != null) Game.Cam.Shake(0.3f);
            Pad.Rumble(0.7f, 0.5f, 0.3f);
            List<CharacterBase> foes = Before(pl, way, reach, 0.62f);
            for (int i = 0; i < foes.Count && i < 9; i++)
            {
                CharacterBase c = foes[i];
                if (!PetBlow(r, c, i == 0 ? dmg : dmg * 0.8f, 2f, mouth, 45f, i < 2, BattleSource.Pet)) continue;
                if (i < 2) HeartEffect(f, r, c, dmg * 0.4f, c.ChestPosition);
                if (!c.IsDead && Light(c) && !c.IsRagdolled) c.Knockdown(way * 7f + Vector3.up * 3.5f, c.ChestPosition, 0.8f);
                else if (!c.IsDead) Pin(c, 0.6f);
            }
            if (foes.Count == 0) return;
            CombatDirector.MarkCombat();
            PetXpAdd(r, PetBattleRules.XpTagHit);
        }

        /// <summary>At a gallop its shoulder throws whoever stands in its way.</summary>
        internal void SaddleRam(Vector3 way, float speed)
        {
            CompanionRecord r = Active;
            PlayerController pl = Game.Player;
            if (r == null || pl == null || _body == null) return;
            int stage = StageOf(r);
            float worth = StrongWorth(r) * PetRideRules.Ram(r.Archetype, speed, PetRideRules.Run(r.Archetype, stage, true));
            ScatterProps(way, speed, PetStageRules.Size(r.Archetype, stage).Front * 0.8f + 0.5f);
            List<CharacterBase> foes = Before(pl, way, PetStageRules.Size(r.Archetype, stage).Front * 0.8f + 0.8f, 0.45f);
            for (int i = 0; i < foes.Count && i < 6; i++)
            {
                CharacterBase c = foes[i];
                float last;
                if (_rammed.TryGetValue(c, out last) && Time.time - last < 1.1f) continue;
                _rammed[c] = Time.time;
                CombatDirector.MarkCombat();
                PetBlow(r, c, worth, 2f, _body.ChestPosition, 60f, true, BattleSource.Pet);
                BattleFx.Impact(c.ChestPosition, -way, HeartOf(r), 1.2f);
                if (!c.IsDead && Light(c) && !c.IsRagdolled) c.Knockdown(way * Mathf.Min(14f, speed * 0.6f) + Vector3.up * 4f, c.ChestPosition, 1f);
                if (Game.Cam != null) Game.Cam.Shake(0.2f);
                Pad.Rumble(0.6f, 0.3f, 0.12f);
            }
            if (_rammed.Count > 40) _rammed.Clear();
        }

        /// <summary>It lands hard: a ring of its crystal runs over the ground, largest after a dive.</summary>
        internal void SaddleLanding(float fall)
        {
            CompanionRecord r = Active;
            PlayerController pl = Game.Player;
            if (r == null || pl == null || _body == null) return;
            WarFamily f = HeartOf(r);
            int stage = StageOf(r);
            float reach = PetRideRules.DiveReach(stage), dmg = StrongWorth(r) * PetRideRules.DiveWorth(fall);
            Vector3 at = pl.transform.position;
            LookPower.Burst(at, at + Vector3.up, PetHeartRules.MarkOf(f), ReducedEffectsH8S ? 0.9f : 1.5f);
            PetSounds.Play(PetSounds.Clip.Slam, at, 1f, 0.75f);
            _body.PlayAction(CreatureAction.Slam, 0.6f, 0.05f, 0.1f, null);
            _saddleFoes.Clear();
            _saddleFoes.AddRange(LootCombat.FoesAround(at + Vector3.up, reach, pl.gameObject));
            for (int i = 0; i < _saddleFoes.Count && i < 12; i++)
            {
                CharacterBase c = _saddleFoes[i];
                if (!IsHostileTarget(c) || c.NeverHarmed || !PetBlow(r, c, dmg, 2f, at, 60f, i < 2, BattleSource.Pet)) continue;
                if (!c.IsDead && Light(c) && !c.IsRagdolled) c.Knockdown(MathUtil.Flat(c.transform.position - at).normalized * 6f + Vector3.up * 6f, c.ChestPosition, 0.9f);
                else if (!c.IsDead) Pin(c, 0.8f);
            }
            if (_saddleFoes.Count > 0) CombatDirector.MarkCombat();
            StrikeThings(r, at + Vector3.up * 0.8f, reach, dmg, true);
        }

        /// <summary>What is no living being takes the blows of the pet like his own: wards, turrets, targets, braziers, crates, hostile cars.</summary>
        private void StrikeThings(CompanionRecord r, Vector3 at, float reach, float worth, bool first)
        {
            if (first) _saddleThings.Clear();
            if (Game.Abilities == null || Game.Abilities.HurtThings(at, reach, worth, _saddleThings, (int)HeartOf(r)) == 0) return;
            BattleFx.Impact(at, Vector3.up, HeartOf(r), 0.9f);
            if (Game.Cam != null) Game.Cam.Shake(0.12f);
        }

        /// <summary>At a gallop what stands in the street flies out of its way. A barrel that would burst under him is left standing.</summary>
        private void ScatterProps(Vector3 way, float speed, float ahead)
        {
            Vector3 at = _body.transform.position + way * ahead + Vector3.up * 0.9f;
            int n = Physics.OverlapSphereNonAlloc(at, 1.5f, _saddleNear, Layers.ShootMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                BreakableProp prop = _saddleNear[i] != null ? _saddleNear[i].GetComponentInParent<BreakableProp>() : null;
                _saddleNear[i] = null;
                if (prop == null || prop.Broken || prop.Explosive) continue;
                prop.Knock(way * Mathf.Min(18f, speed) + Vector3.up * Mathf.Min(6f, speed * 0.35f), at);
                if (Game.Audio != null) Game.Audio.PlayAt(prop.Kind == PropKind.Hydrant || prop.Kind == PropKind.ParkingMeter ? SfxId.MetalHit : SfxId.Crash, prop.transform.position, 0.7f, 1f, 45f);
                Pad.Rumble(0.3f, 0.2f, 0.08f);
            }
        }

        /// <summary>The pet button in the saddle: its tag move, done from where it runs or flies. True when it was asked in the saddle.</summary>
        private bool SaddleTag()
        {
            PlayerController pl = Game.Player;
            CompanionRecord r = Active;
            if (r == null || pl == null || !pl.Mounted || _body == null) return false;
            if (!pl.InSaddle || Spent) return true;
            float left = CombatCooldownLeft(r.Uid);
            CharacterBase target = SaddleTarget(pl, 30f);
            if (left > 0f || target == null)
            {
                if (Game.Hud != null) Game.Hud.CombatText(left > 0f ? NameOf(r) + ": " + Mathf.CeilToInt(left) + " s" : "Nobody in sight", ProfileOf(r).Accent);
                return true;
            }
            _target = target;
            _bossTarget = null;
            _tagList.Clear();
            _tagFrom = _body.ChestPosition;
            SetCooldown(r.Uid, true, TagWait(r, PetBattleRules.PetLevel(PetXp(r))));
            CombatDirector.MarkCombat();
            _body.Glow(1.8f);
            _body.PlayAction(r.Archetype == BondIds.StormSkimmer ? CreatureAction.Spit : CreatureAction.Roar, 0.6f, 0.2f, 0.4f, delegate { SaddleTagLands(r); });
            BattleSounds.Play(BattleSounds.Clip.WardUp, HeartOf(r), _body.ChestPosition, 0.6f, 1.25f);
            TagDone(r, target);
            return true;
        }

        private void SaddleTagLands(CompanionRecord r)
        {
            PlayerController pl = Game.Player;
            if (pl == null || !pl.InSaddle || _body == null || !TargetLive()) return;
            switch (r.Archetype)
            {
                case BondIds.StormSkimmer: StormChain(r, pl); break;
                case BondIds.VioletWyvern: TalonLift(r, pl); break;
                case BondIds.AshWarden:
                    Eruption(r, pl, _target);
                    Taunt(r, pl, _body.transform.position);
                    break;
                case BondIds.NeonJackal:
                    // Its pack of light runs from one to the next while it goes on carrying him.
                    PetPack.Begin(_body.Rig != null ? _body.Rig.Renderer : null, _body.transform, HeartOf(r), StageOf(r), PetStageRules.BodyHeight(r.Archetype, StageOf(r)), _target.transform.position);
                    _saddlePack = PetBattleRules.PackBites(PetBattleRules.PetLevel(PetXp(r)));
                    _saddlePackAt = 0f;
                    break;
                default: LanceDance(r, pl); break;
            }
        }

        private void TickSaddlePack(CompanionRecord r)
        {
            if (_saddlePack <= 0 || Time.time < _saddlePackAt) return;
            if (_tagList.Count > 0)
            {
                CharacterBase next = NextPrey();
                if (next == null)
                {
                    _saddlePack = 0;
                    return;
                }
                PetPack.Next(_target != null ? _target.transform.position : _body.transform.position, next.transform.position);
                _target = next;
            }
            _packLeft = 1;
            PackBite(r);
            _packAt = 0f;
            _saddlePack--;
            _saddlePackAt = Time.time + 0.26f;
        }

        /// <summary>In the saddle nothing throws him down, and the pet's body takes a part of every hit (a player damage hook).</summary>
        private bool SaddleShield(ref DamageInfo info)
        {
            PlayerController pl = Game.Player;
            if (pl == null || !pl.Mounted) return true;
            if (info.Type == DamageType.Fall) return false;
            info.Amount *= PetRideRules.Shelter(pl.MountStage);
            info.Flags &= ~DamageFlags.Knockdown;
            info.Force = 0f;
            if (_body != null) _body.Flinch(0.35f, info.Direction);
            return true;
        }
    }
}
