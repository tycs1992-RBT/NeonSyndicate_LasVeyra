using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Unleash: with a full Bond bar a master takes the shape of its ancient sire for ten seconds, three times its size and made of
    /// crystal light. It roars, fills the field twice with the attack of its kind, strikes great blows and bursts; then the pet
    /// lies down and rests. Nothing can hurt it while it lasts, and his own hands hit harder in its crystal. The clock and the
    /// numbers are in PetUnleashRules, the body is PetSire, the light PetUnleashFx.
    /// </summary>
    public sealed partial class BondSystem
    {
        /// <summary>Somebody a field attack will strike, and when.</summary>
        private struct FieldHit
        {
            public CharacterBase Who;
            public float At, Times;
        }

        private static readonly CreatureAction[] FieldPose = { CreatureAction.Breath, CreatureAction.Slam, CreatureAction.Roar, CreatureAction.Roar, CreatureAction.Slam };
        private static readonly CreatureAction[] BlowPose = { CreatureAction.Claw, CreatureAction.Slam, CreatureAction.Spit, CreatureAction.Claw, CreatureAction.Bite };
        private static readonly string[] CryOf = { "quartz_drake", "shard_golem", "rime_griffin", "neon_jackal", "violet_wyvern" };

        private bool _unleashOn;
        private int _unleashUid, _unleashPet, _restUid, _blowNext, _setOffs;
        private float _unleashT, _restLeft, _restWhole = 1f, _unleashAsked = -9f, _sireFront, _sireHigh, _sireTall, _sireKeep, _sireLookAt, _sireGround;
        private int _sireSide = 1, _sirePlace;
        private bool _sireWalks, _sireBlocked, _sireFlies;
        private WarFamily _unleashHeart;
        private PetSire _sire;
        private CompanionBodyFactory.Job _sireJob;
        private string _sireFor = "";
        private Vector3 _fieldAt, _fieldWay;
        private CharacterBase _blowWho;
        private readonly List<FieldHit> _fieldHits = new List<FieldHit>(48);
        private readonly List<CharacterBase> _fieldFoes = new List<CharacterBase>(48);
        private CharacterBase _markOnly;
        private readonly List<BossTaken> _bosses = new List<BossTaken>(4);
        private float _sireDropAt = NeverDrops, _emptyT, _emptyLook;
        private bool _emptyNow;
        private string _sireBad = "";
        private const float NeverDrops = 999f;

        /// <summary>What this Unleash took from one boss so far, and how much of a hit reaches it.</summary>
        private sealed class BossTaken
        {
            public CharacterBase Who;
            public float Took, Rate = 1f;
        }

        /// <summary>True while the ancient sire stands in the fight.</summary>
        public bool UnleashOn { get { return _unleashOn; } }

        /// <summary>1 to 0: what is left of the ten seconds.</summary>
        internal float UnleashLeft01 { get { return _unleashOn ? 1f - Mathf.Clamp01(_unleashT / PetStageRules.UnleashSeconds) : 0f; } }

        /// <summary>True while the master rests after an Unleash.</summary>
        public bool UnleashRests { get { return _restLeft > 0f && Active != null && Active.Uid == _restUid; } }

        /// <summary>Seconds until it is rested, and how much of the rest is over (0 to 1).</summary>
        public float RestLeft { get { return UnleashRests ? _restLeft : 0f; } }
        internal float RestDone01 { get { return UnleashRests ? 1f - Mathf.Clamp01(_restLeft / _restWhole) : 1f; } }

        /// <summary>Unleashed or resting: no attacks of its own, no tag move, no stepping in, no Bond Form, and nothing hurts it.</summary>
        internal bool Spent { get { return _unleashOn || UnleashRests; } }

        /// <summary>1 while the camera should make room for the sire.</summary>
        internal float SireView { get { return _unleashOn && _unleashT < PetStageRules.UnleashSeconds - 0.4f ? 1f : 0f; } }

        /// <summary>Where the sire stands, or the pet that is just growing into it. False when neither is out.</summary>
        internal bool SireSpot(out Vector3 at)
        {
            at = Vector3.zero;
            if (!_unleashOn) return false;
            if (_sire != null) at = _sire.Feet;
            else if (_body != null) at = _body.transform.position;
            else return false;
            return true;
        }

        /// <summary>0 to 1: how much room the camera gives a grown pet that stands in the fight.</summary>
        internal float GrownView
        {
            get
            {
                if (_unleashOn || _folded || _body == null || _body.Hidden) return 0f;
                int stage = _body.BuiltStage;
                return stage >= PetStageRules.Master ? 1f : stage == PetStageRules.Senior ? 0.45f : 0f;
            }
        }

        /// <summary>What his blows with this pair are worth because of a master of the same crystal near him (1 = nothing).</summary>
        public static float NearWorth(ArmKind form)
        {
            BondSystem b = Game.Bonds;
            PlayerController pl = Game.Player;
            CompanionRecord r = b != null ? b.Active : null;
            if (r == null || pl == null || b._body == null) return 1f;
            float far = b._folded ? 0f : (b._body.transform.position - pl.transform.position).magnitude;
            return PetUnleashRules.NearWorth(StageOf(r), HeartOf(r) == GauntletRules.Family(form), b._unleashOn, b.UnleashRests || r.State == (int)CompanionState.Downed, far);
        }

        /// <summary>True when his order lets the master loose now: a full Bond bar, a fight, and he stands on his own feet.</summary>
        public bool UnleashReady
        {
            get
            {
                CompanionRecord r = Active;
                PlayerController pl = Game.Player;
                if (r == null || pl == null || Spent || _formOn || RiteOn || !PetStageRules.CanUnleash(StageOf(r), _linkMeter)) return false;
                if (_body == null || (_body.Hidden && !_folded) || _riding || pl.IsDead || pl.InVehicle || pl.IsRagdolled || pl.HeldPerson != null || pl.HeldVehicle != null) return false;
                if (_synergyRunning04N || r.State == (int)CompanionState.Downed || r.State == (int)CompanionState.Resting || r.State == (int)CompanionState.Fused) return false;
                return CombatDirector.InCombat || HordeSystem.InBreach || FoeNear(pl.transform.position, 24f);
            }
        }

        // ------------------------------------------------------------------ the beginning

        /// <summary>He gave the order. True when the press was taken (also when there is no room: then it says so).</summary>
        internal bool TryUnleash()
        {
            if (!UnleashReady) return false;
            CompanionRecord r = Active;
            if (_sire == null)
            {
                // The great body is nearly always made before the bar is full; if not, it begins the moment it is there.
                _unleashAsked = Time.unscaledTime;
                OrderSire(r, true);
                if (_sire == null)
                {
                    Say(NameOf(r) + (_sireBad == r.Archetype ? " cannot take its ancient shape now." : " gathers its light. A moment."), 2f, _sireBad == r.Archetype);
                    return true;
                }
            }
            _unleashAsked = -9f;
            PlayerController pl = Game.Player;
            Vector3 spot, foes = FoeMiddle(pl, 26f, false);
            if (!SirePlace(r, pl, out spot))
            {
                Say(NameOf(r) + " needs open ground and open sky to be unleashed.", 4f, true);
                return true;
            }
            BeginUnleash(r, pl, spot, foes);
            return true;
        }

        private void BeginUnleash(CompanionRecord r, PlayerController pl, Vector3 spot, Vector3 foes)
        {
            WarFamily f = HeartOf(r);
            float tall = PetStageRules.BodyHeight(r.Archetype, PetStageRules.Master);
            pl.DropMount();
            EndAssist();
            EndBrace(false);
            _body.StopLeap();
            _body.ClearAction();
            _body.FightSet = false;
            Vector3 from = _folded ? LanternPoint(pl) : _body.ChestPosition;
            if (_folded) Unfolded();
            _body.SetHidden(true);
            _unleashOn = true;
            _unleashUid = r.Uid;
            _unleashPet = PetBattleRules.Index(r.Archetype);
            _unleashHeart = f;
            _unleashT = _restLeft = _emptyT = _emptyLook = 0f;
            _emptyNow = false;
            _bosses.Clear();
            _sireDropAt = NeverDrops;
            _markOnly = NearestBoss(pl);
            _blowNext = _setOffs = 0;
            _blowWho = null;
            _sireWalks = _sireBlocked = false;
            _sireLookAt = 0f;
            _sireGround = spot.y;
            _fieldHits.Clear();
            _linkMeter = 0f;
            float hover = _sireFlies ? PetStageRules.Hover(PetStageRules.Master) * PetStageRules.UnleashSize * 0.45f : 0f;
            _sire.Rise(spot, MathUtil.YawOf(FlatOr(foes - spot, pl.transform.forward)), f, hover);
            _sire.LookAt(foes + Vector3.up);
            _sire.Do(CreatureAction.Roar, 1.7f, 0.3f, 0.86f, null);
            PetFx.Fold(from, spot + Vector3.up * (tall * 0.6f), f, tall, 0.3f);
            PetUnleashFx.Grow(_sire.transform, _unleashPet, f, tall, tall * PetStageRules.UnleashSize, PetUnleashRules.Grown);
            BattleFx.ScreenVignette(BattleFx.Tint(f), ReducedEffectsH8S ? 0.08f : 0.16f, 0.8f);
            PetSounds.Play2D(PetSounds.Clip.LinkFull, 0.9f, 0.7f);
            BattleSounds.Play(BattleSounds.Clip.ClashWin, f, spot + Vector3.up * 3f, 1f, 0.7f);
            CombatDirector.Slow(0.6f, 0.3f);
            CombatDirector.MarkCombat();
            if (Game.Cam != null) Game.Cam.Shake(0.4f);
            Pad.Rumble(0.9f, 0.9f, 0.6f);
            // "Maelis, the First Gale": the name in great letters, the rest under it.
            string sire = PetStageRules.SireName(r.Archetype);
            int cut = sire.IndexOf(", the ", System.StringComparison.Ordinal);
            PetTitle.Show(cut > 0 ? sire.Substring(0, cut) : sire, (cut > 0 ? "The " + sire.Substring(cut + 6) + ". " : "") + NameOf(r) + " is unleashed.", PetHeartRules.Ink(f), 3f, false);
            PetXpAdd(r, PetBattleRules.XpForm);
            MoveBook.Used("pet.unleash");
            _cardRefreshH8S = 0f;
        }

        private static Vector3 FlatOr(Vector3 v, Vector3 other)
        {
            v = MathUtil.Flat(v);
            if (v.sqrMagnitude < 0.01f) v = MathUtil.Flat(other);
            return v.sqrMagnitude > 0.01f ? v.normalized : Vector3.forward;
        }

        /// <summary>The middle of the enemies round him, or with biggest the boss or the thickest group (his own place ahead when there are none).</summary>
        private Vector3 FoeMiddle(PlayerController pl, float reach, bool biggest)
        {
            _fieldFoes.Clear();
            _fieldFoes.AddRange(LootCombat.FoesAround(pl.ChestPosition, reach, pl.gameObject));
            Vector3 sum = Vector3.zero;
            int n = 0, most = -1;
            CharacterBase best = null;
            for (int i = 0; i < _fieldFoes.Count; i++)
            {
                CharacterBase c = _fieldFoes[i];
                if (!FairGame(c)) continue;
                sum += c.transform.position;
                n++;
                if (!biggest) continue;
                int near = ResonanceSystem.IsBossLike(c) ? 1000 : 0;
                for (int k = 0; k < _fieldFoes.Count; k++)
                    if (FairGame(_fieldFoes[k]) && (_fieldFoes[k].transform.position - c.transform.position).sqrMagnitude < 36f) near++;
                if (near <= most) continue;
                most = near;
                best = c;
            }
            if (n == 0) return pl.transform.position + FlatOr(pl.transform.forward, Vector3.forward) * 6f;
            return best != null ? best.transform.position : sum / n;
        }

        private static bool FairGame(CharacterBase c)
        {
            return c != null && !c.IsDead && c.Health != null && !c.NeverHarmed && !c.InVehicle && IsHostileTarget(c);
        }

        /// <summary>A place with firm ground and open sky for a body of this size. False when there is none (a room, a narrow lane, a cave).</summary>
        private bool SirePlace(CompanionRecord r, PlayerController pl, out Vector3 spot)
        {
            spot = Vector3.zero;
            if (WorldContext.Current == WorldRegion.Interior || WorldContext.Current == WorldRegion.Underworld) return false;
            Vector3 cam, look, hero = pl.transform.position;
            if (!View(out cam, out look)) look = pl.transform.forward;
            PetSize size = PetStageRules.Size(r.Archetype, PetStageRules.Master);
            _sireFront = size.Front * PetStageRules.UnleashSize;
            _sireHigh = size.High * PetStageRules.UnleashSize * 0.8f;
            _sireFlies = ProfileOf(r).Locomotion == CompanionLocomotion.Hover;
            _sireTall = size.High * PetStageRules.UnleashSize + (_sireFlies ? PetUnleashRules.FlyerTop : 0f);
            _sireSide = _placeSide;
            _sireKeep = BossAhead(pl, look);
            return SireChoose(look, hero, out spot);
        }

        private Vector3 SireAt(int place, Vector3 look, Vector3 hero)
        {
            return PetUnleashRules.Place(place, look, hero, _sireFront, _sireTall, _sireKeep, _sireSide);
        }

        /// <summary>The best place in the picture with room for it.</summary>
        private bool SireChoose(Vector3 look, Vector3 hero, out Vector3 spot)
        {
            for (int i = 0; i < PetUnleashRules.Places; i++)
            {
                if (!SireFits(SireAt(i, look, hero), hero.y, out spot)) continue;
                _sirePlace = i;
                return true;
            }
            spot = Vector3.zero;
            return false;
        }

        /// <summary>True when the great body has firm ground and open sky there.</summary>
        private bool SireFits(Vector3 at, float heroY, out Vector3 feet)
        {
            float wide = Mathf.Max(1.6f, _sireHigh * 0.13f);
            feet = at;
            RaycastHit hit;
            if (!Physics.Raycast(new Vector3(at.x, heroY + 7f, at.z), Vector3.down, out hit, 14f, Layers.WorldMask, QueryTriggerInteraction.Ignore) || hit.normal.y < 0.75f) return false;
            if (Mathf.Abs(hit.point.y - heroY) > 5f) return false;
            feet = hit.point;
            // Its crown and its wings go higher than the body: nothing may hang over the place (a bridge, a roof, a cave).
            if (Physics.Raycast(feet + Vector3.up * 1.2f, Vector3.up, _sireTall, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return false;
            return !Physics.CheckCapsule(feet + Vector3.up * (wide + 1.2f), feet + Vector3.up * Mathf.Max(wide + 1.3f, _sireHigh - wide), wide, Layers.WorldMask, QueryTriggerInteraction.Ignore);
        }

        /// <summary>How far ahead of him a boss stands: the sire keeps out of its body. 0 without one.</summary>
        private static float BossAhead(PlayerController pl, Vector3 look)
        {
            List<CharacterBase> near = LootCombat.FoesAround(pl.ChestPosition, 22f, pl.gameObject);
            Vector3 way = FlatOr(look, pl.transform.forward);
            float most = 0f;
            for (int i = 0; i < near.Count; i++)
                if (FairGame(near[i]) && ResonanceSystem.IsBossLike(near[i])) most = Mathf.Max(most, Vector3.Dot(near[i].transform.position - pl.transform.position, way));
            return most;
        }

        /// <summary>
        /// The camera turns all the time in a fight: the sire goes round him, so that it always stands at the back of the picture. It
        /// is made of light, so rocks and crystals do not stop it on its way; it only never comes to a stand inside one.
        /// </summary>
        private void TickSireWalk(PlayerController pl, float dt)
        {
            Vector3 cam, look, hero = pl.transform.position, feet = _sire.Feet;
            if (dt <= 0f) return;
            if (_unleashT < 0.9f || _unleashT > PetStageRules.UnleashSeconds - 0.5f || !View(out cam, out look))
            {
                _sire.Go(feet, Vector3.zero);
                return;
            }
            bool looked = Time.time >= _sireLookAt;
            if (looked)
            {
                _sireLookAt = Time.time + 0.2f;
                _sireKeep = BossAhead(pl, look);
                Vector3 room;
                _sireBlocked = !SireFits(SireAt(_sirePlace, look, hero), hero.y, out room) && !SireChoose(look, hero, out room);
            }
            Vector3 want = SireAt(_sirePlace, look, hero);
            _sireWalks = !_sireBlocked && PetUnleashRules.Walks(_sireWalks, MathUtil.FlatDistance(want, feet));
            if (!_sireWalks)
            {
                _sire.Go(feet, Vector3.zero);
                return;
            }
            if (looked)
            {
                Vector3 step = PetUnleashRules.Step(feet, want, hero, 0.2f);
                RaycastHit hit;
                if (Physics.Raycast(new Vector3(step.x, hero.y + 7f, step.z), Vector3.down, out hit, 14f, Layers.WorldMask, QueryTriggerInteraction.Ignore) && hit.normal.y > 0.7f && Mathf.Abs(hit.point.y - feet.y) < 3f)
                    _sireGround = hit.point.y;
            }
            Vector3 next = PetUnleashRules.Step(feet, want, hero, dt), speed = (next - feet) / dt;
            next.y = Mathf.MoveTowards(feet.y, _sireGround, 9f * dt);
            _sire.Go(next, speed);
        }

        // ------------------------------------------------------------------ the great body

        /// <summary>The body of the sire is ordered while the bar fills and made on a worker thread; it sleeps until it is needed.</summary>
        private void OrderSire(CompanionRecord r, bool now)
        {
            string want = r != null && StageOf(r) >= PetStageRules.Master ? r.Archetype : "";
            if (_sireFor != want && !_unleashOn) DropSire();
            if (want.Length == 0 || _unleashOn) return;
            _sireFor = want;
            if (_sire == null && _sireJob == null && (now || (_linkMeter > 0.35f && _sireBad != want)))
                _sireJob = CompanionBodyFactory.RequestSire(want, r.Seed, CompanionLooks.DetailFor(want, Settings.Graphics));
            if (_sireJob == null || !_sireJob.Finished) return;
            CompanionBodyFactory.Job job = _sireJob;
            _sireJob = null;
            if (job.Failed || job.Body == null)
            {
                _sireBad = want;
                Log.Warn("Bonds: the body of the sire of " + NameOf(r) + " could not be built: " + job.Error);
                return;
            }
            _sire = PetSire.Make(job.Body, want, transform);
            _sireBad = "";
        }

        private void DropSire()
        {
            if (_sireJob != null) _sireJob.Cancelled = true;
            _sireJob = null;
            if (_sire != null) Destroy(_sire.gameObject);
            _sire = null;
            _sireFor = "";
            _bosses.Clear();
        }

        // ------------------------------------------------------------------ the ten seconds

        private void TickUnleash(CompanionRecord r, PlayerController pl, float dt)
        {
            OrderSire(r, false);
            PostGrade.Hush = Mathf.MoveTowards(PostGrade.Hush, _unleashOn || _greatOn ? 1f : 0f, dt * (_greatOn ? 2.4f : _unleashOn ? 1.3f : 0.8f));
            TickRest(r, pl, dt);
            if (!_unleashOn)
            {
                if (_unleashAsked > 0f && _sire != null)
                {
                    bool still = Time.unscaledTime - _unleashAsked < 1.5f;
                    _unleashAsked = -9f;
                    if (still) TryUnleash();
                }
                return;
            }
            if (r == null || pl == null || pl.IsDead || pl.InVehicle || r.Uid != _unleashUid || _sire == null
                || Game.State == GameState.Cutscene || Game.State == GameState.Loading || Game.State == GameState.Title)
            {
                EndUnleash(true);
                return;
            }
            float was = _unleashT;
            _unleashT += dt;
            CombatDirector.MarkCombat();
            if (Passed(was, PetUnleashRules.RoarAt)) SireRoars(pl);
            if (Passed(was, PetUnleashRules.FieldOne)) SireField(r, pl, false);
            if (Passed(was, PetUnleashRules.FieldTwo) && !_emptyNow) SireField(r, pl, true);
            if (Passed(was, PetUnleashRules.LiftAt)) _sire.Do(CreatureAction.Roar, 1.4f, 0.4f, 0.8f, null);
            TickSireWalk(pl, dt);
            TickFieldHits(r, pl);
            TickBlows(r, pl, was);
            // Its work is done: it goes on to its last roar and bursts as always.
            if (NobodyLeft(pl, dt)) _unleashT = Mathf.Max(_unleashT, PetUnleashRules.LiftAt - 0.001f);
            if (_unleashT >= PetStageRules.UnleashSeconds) EndUnleash(true);
        }

        /// <summary>True when its work is done: for a while now nobody has stood against him, and no breach is open that sends more.</summary>
        private bool NobodyLeft(PlayerController pl, float dt)
        {
            _emptyLook -= dt;
            if (_emptyLook <= 0f)
            {
                _emptyLook = 0.25f;
                _emptyNow = !HordeSystem.InBreach && !FoeNear(pl.transform.position, PetUnleashRules.DoneReach);
            }
            float was = _emptyT;
            _emptyT = _emptyNow ? _emptyT + dt : 0f;
            if (was < 0.5f && _emptyT >= 0.5f && _unleashT > PetUnleashRules.DoneFrom - 1f && _unleashT < PetUnleashRules.LiftAt)
            {
                // The last one fell: it roars over the empty field.
                _sire.Do(CreatureAction.Roar, 1.7f, 0.3f, 0.86f, null);
                SireCry(CreatureCry.Roar, 9f);
                if (Game.Cam != null) Game.Cam.Shake(0.3f);
            }
            return PetUnleashRules.Done(_unleashT, _emptyT);
        }

        private bool Passed(float was, float at) { return was < at && _unleashT >= at; }

        private void SireCry(CreatureCry cry, float size) { CreatureAudio.Play(CreatureSpeciesDb.Get(CryOf[_unleashPet]), cry, _sire.Head, size); }

        private void SireRoars(PlayerController pl)
        {
            Vector3 chest = _sire.Chest;
            PetUnleashFx.Roar(chest, _unleashHeart, PetUnleashRules.RoarReach);
            SireCry(CreatureCry.Roar, 9f);
            PetSounds.Play(PetSounds.Clip.Slam, chest, 1f, 0.5f);
            if (Game.Cam != null) Game.Cam.Shake(0.6f);
            Pad.Rumble(1f, 1f, 0.5f);
            _fieldFoes.Clear();
            _fieldFoes.AddRange(LootCombat.FoesAround(pl.ChestPosition, PetUnleashRules.RoarReach, pl.gameObject));
            for (int i = 0; i < _fieldFoes.Count; i++) if (FairGame(_fieldFoes[i])) Pin(_fieldFoes[i], PetUnleashRules.RoarReels);
        }

        /// <summary>The attack of its kind over the whole field: first at the middle of the enemies, the second time at the boss or the thickest group.</summary>
        private void SireField(CompanionRecord r, PlayerController pl, bool biggest)
        {
            Vector3 cam, look, foes = FoeMiddle(pl, 32f, biggest), hero = pl.transform.position;
            if (!View(out cam, out look)) look = pl.transform.forward;
            int pet = _unleashPet;
            float reach = PetUnleashRules.Reach(pet);
            _fieldWay = FlatOr(foes - _sire.Feet, hero - _sire.Feet);
            // The howl begins at its mouth, the others come down on the enemies.
            Vector3 at = pet == 3 ? _sire.Feet + _fieldWay * 3f : PetUnleashRules.Middle(pet, look, hero, foes);
            _fieldAt = new Vector3(at.x, foes.y, at.z);
            _sire.LookAt(foes + Vector3.up);
            _sire.Do(FieldPose[pet], 1.5f, 0.2f, pet == 4 ? 0.38f : 0.4f, null);
            if (pet == 4)
            {
                _sire.Lift(9f, 30f);
                _sireDropAt = _unleashT + PetUnleashRules.HitAt(4, 0f, 0f) - 0.18f;
            }
            PetUnleashFx.Attack(pet, _unleashHeart, _fieldAt, _fieldWay, reach, PetUnleashRules.FieldSeconds);
            SireCry(CreatureCry.Attack, 8f);
            BattleSounds.Play(BattleSounds.Clip.ClashWin, _unleashHeart, _fieldAt + Vector3.up * 2f, 1f, 0.6f);
            if (Game.Cam != null) Game.Cam.Shake(0.35f);
            _setOffs = 0;
            _fieldHits.Clear();
            for (int i = 0; i < _fieldFoes.Count; i++)
            {
                CharacterBase c = _fieldFoes[i];
                if (!FairGame(c) || !PetUnleashRules.Inside(pet, _fieldAt, _fieldWay, c.transform.position)) continue;
                float share = MathUtil.FlatDistance(c.transform.position, _fieldAt) / reach;
                _fieldHits.Add(new FieldHit { Who = c, At = _unleashT + PetUnleashRules.HitAt(pet, share, UnityEngine.Random.value), Times = 1f });
                // The crown sends its lightning round once more.
                if (pet == 2 && _fieldHits.Count < 40) _fieldHits.Add(new FieldHit { Who = c, At = _unleashT + PetUnleashRules.FieldSeconds * 0.9f, Times = 0.4f });
            }
            // The fall draws everybody together before it lands.
            if (pet == 4 && HordeSwarm.Instance != null) HordeSwarm.Instance.PullIn(_fieldAt, reach, 10f, 0.45f);
        }

        private void TickFieldHits(CompanionRecord r, PlayerController pl)
        {
            if (_unleashT >= _sireDropAt)
            {
                _sireDropAt = NeverDrops;
                _sire.Lift(0f, 60f);
            }
            bool struck = false;
            for (int i = _fieldHits.Count - 1; i >= 0; i--)
            {
                FieldHit h = _fieldHits[i];
                if (_unleashT < h.At) continue;
                _fieldHits.RemoveAt(i);
                if (!FairGame(h.Who)) continue;
                struck = true;
                SireHits(r, pl, h.Who, PetUnleashRules.FieldWorth * h.Times, PetUnleashRules.FieldBoss * h.Times, _fieldAt, true);
            }
            if (!struck) return;
            if (Game.Cam != null) Game.Cam.Shake(0.3f);
            Pad.Rumble(0.6f, 0.8f, 0.12f);
            PetSounds.Play(PetSounds.Clip.Slam, _fieldAt + Vector3.up, 0.9f, 0.7f);
        }

        /// <summary>One hit of the sire. It waits for nobody: a mark on the enemy goes off at once, else it leaves its own.</summary>
        private void SireHits(CompanionRecord r, PlayerController pl, CharacterBase c, float times, float bossTimes, Vector3 from, bool field)
        {
            WarFamily f = _unleashHeart;
            float own = OwnWorth(r);
            if (ResonanceSystem.IsBossLike(c))
            {
                BossTaken share = ShareOf(c);
                float had = c.Health.Health, dmg = PetUnleashRules.BossDamage(own * bossTimes, c.Health.MaxHealth, share.Took, share.Rate);
                if (dmg > 0f) LinkFusion.Hit(c, from, dmg, pl.gameObject, 0f, f);
                float lost = Mathf.Max(0f, had - c.Health.Health);
                if (dmg > 1f && lost > 0f) share.Rate = lost / dmg;
                share.Took += lost;
                // The first hit may reach more of it than was sent (a glowing core): what went over its share goes back.
                float over = c.IsDead ? 0f : PetUnleashRules.BossOver(c.Health.MaxHealth, share.Took);
                if (over > 0f)
                {
                    c.Health.Health = Mathf.Min(had, c.Health.Health + over);
                    share.Took -= over;
                }
                _markOnly = c;
                // It leaves its mark on a boss and never sets one off: the burst and what burns on after it would come on top of its share, and that blow is his.
                if (!c.IsDead && ResonanceSystem.StateOf(c) == ResonanceState.None) GauntletMarks.PetMark(c, f, 3f);
                if (!c.IsDead) Pin(c, _unleashPet == 1 ? 2f : 1f);
                return;
            }
            if (!LinkFusion.Hit(c, from, own * times, pl.gameObject, 60f, f) || c.IsDead) return;
            MarkOrSetOff(c, f, own * 1.5f, pl);
            if (c.IsDead || c.Health == null) return;
            if (f == WarFamily.Ember) c.Health.Burning = Mathf.Max(c.Health.Burning, 3f);
            else if (f == WarFamily.Glass) Freeze(c);
            if (!Light(c)) return;
            Vector3 away = FlatOr(c.transform.position - from, _fieldWay), chest = c.ChestPosition;
            if (!field)
            {
                c.Knockdown(away * 5f + Vector3.up * 3f, chest, 0.8f);
                return;
            }
            switch (_unleashPet)
            {
                case 0: Pin(c, 2f); break;
                case 1: c.Knockdown(Vector3.up * 7.5f + away * 2f, chest, 0.9f); break;
                case 2: Pin(c, 1.2f); break;
                case 3: c.Knockdown(_fieldWay * 9f + Vector3.up * 3f, chest, 1f); break;
                default: c.Knockdown(away * 6f + Vector3.up * 2f, chest, 1.5f); break;
            }
        }

        private BossTaken ShareOf(CharacterBase boss)
        {
            for (int i = 0; i < _bosses.Count; i++) if (_bosses[i].Who == boss) return _bosses[i];
            BossTaken made = new BossTaken { Who = boss };
            _bosses.Add(made);
            return made;
        }

        private void MarkOrSetOff(CharacterBase c, WarFamily f, float worth, PlayerController pl)
        {
            if (ResonanceSystem.StateOf(c) == ResonanceState.None) GauntletMarks.PetMark(c, f, 3f);
            else if (!NearBoss(c) && _setOffs++ < PetUnleashRules.MostSetOff) ResonanceSystem.SetOff(c, f, worth, pl.gameObject, BattleSource.Pet);
        }

        /// <summary>A mark that goes off beside a boss would hurt the boss as well: there it is left standing for him.</summary>
        private bool NearBoss(CharacterBase c)
        {
            return _markOnly != null && !_markOnly.IsDead && MathUtil.FlatDistance(c.transform.position, _markOnly.transform.position) < PetUnleashRules.BossQuiet;
        }

        // ------------------------------------------------------------------ great blows

        private void TickBlows(CompanionRecord r, PlayerController pl, float was)
        {
            // It does not strike at empty ground: a blow with nobody near is left out.
            while (_emptyNow && _blowNext < PetUnleashRules.BlowCount && _unleashT >= PetUnleashRules.BlowAt(_blowNext) - PetUnleashRules.BlowLead) _blowNext++;
            if (_blowNext >= PetUnleashRules.BlowCount) return;
            float lands = PetUnleashRules.BlowAt(_blowNext);
            if (Passed(was, lands - PetUnleashRules.BlowLead))
            {
                _blowWho = BlowTarget(pl);
                if (_blowWho != null) _sire.LookAt(_blowWho.ChestPosition);
                bool jaws = (_blowNext & 1) == 1 && _unleashPet != 1;
                float gap = _blowWho != null ? MathUtil.FlatDistance(_blowWho.transform.position, _sire.Feet) - _sireFront * 0.85f : 3f;
                _sire.Do(jaws ? CreatureAction.Bite : BlowPose[_unleashPet], 0.66f, 0.3f, 0.48f, null, Mathf.Clamp(gap, 2f, _sireFlies ? 5f : 9f));
            }
            if (!Passed(was, lands)) return;
            _blowNext++;
            _setOffs = 0;
            if (!FairGame(_blowWho)) _blowWho = BlowTarget(pl);
            Vector3 way = _blowWho != null ? FlatOr(_blowWho.transform.position - _sire.Feet, pl.transform.position - _sire.Feet) : FlatOr(pl.transform.position - _sire.Feet, Vector3.forward);
            Vector3 feet = _blowWho != null ? _blowWho.transform.position : _sire.Feet + way * 8f, at = feet + Vector3.up;
            PetFx.Own(_unleashPet, _unleashHeart, PetStageRules.Master, feet, at, way, 3f);
            PetSounds.Play(PetSounds.Clip.Slam, at, 1f, 0.62f);
            PetSounds.Play(PetSounds.StrikeOf(_unleashHeart), at, 0.7f, 0.7f);
            if (Game.Fx != null) Game.Fx.GroundDust(feet, 2.4f, 14);
            if (Game.Cam != null) Game.Cam.Shake(0.4f);
            Pad.Rumble(0.7f, 0.9f, 0.16f);
            StrikeThings(r, at, PetUnleashRules.BlowWide, OwnWorth(r) * PetUnleashRules.BlowSide, true);
            _fieldFoes.Clear();
            _fieldFoes.AddRange(LootCombat.FoesAround(at, PetUnleashRules.BlowWide, pl.gameObject));
            for (int i = 0; i < _fieldFoes.Count; i++)
            {
                CharacterBase c = _fieldFoes[i];
                if (!FairGame(c)) continue;
                float times = c == _blowWho ? PetUnleashRules.BlowWorth : PetUnleashRules.BlowSide;
                SireHits(r, pl, c, times, times, feet, false);
            }
        }

        /// <summary>The boss of this fight, if one stands near him.</summary>
        private CharacterBase NearestBoss(PlayerController pl)
        {
            List<CharacterBase> all = LootCombat.FoesAround(pl.ChestPosition, 40f, pl.gameObject);
            for (int i = 0; i < all.Count; i++) if (all[i] != null && !all[i].IsDead && ResonanceSystem.IsBossLike(all[i])) return all[i];
            return null;
        }

        /// <summary>The next one for a great blow: a boss, else the nearest to the sire that stands before the hero's eyes.</summary>
        private CharacterBase BlowTarget(PlayerController pl)
        {
            _fieldFoes.Clear();
            _fieldFoes.AddRange(LootCombat.FoesAround(pl.ChestPosition, 24f, pl.gameObject));
            CharacterBase best = null;
            float least = float.MaxValue;
            for (int i = 0; i < _fieldFoes.Count; i++)
            {
                CharacterBase c = _fieldFoes[i];
                if (!FairGame(c)) continue;
                float score = MathUtil.FlatDistance(c.transform.position, _sire.Feet) + 0.4f * MathUtil.FlatDistance(c.transform.position, pl.transform.position);
                if (ResonanceSystem.IsBossLike(c)) score -= 30f;
                if (c == _blowWho) score += 5f;
                if (score >= least) continue;
                least = score;
                best = c;
            }
            return best;
        }

        // ------------------------------------------------------------------ the end and the rest

        /// <summary>The sire bursts and the master lies down where it stood. Without show (another stage, a new game) it is simply gone.</summary>
        private void EndUnleash(bool show)
        {
            _unleashAsked = -9f;
            _fieldHits.Clear();
            _blowWho = null;
            if (!show)
            {
                _unleashOn = false;
                PostGrade.Hush = 0f;
                _restLeft = 0f;
                if (_body != null) _body.Resting = false;
                DropSire();
                return;
            }
            if (!_unleashOn) return;
            _unleashOn = false;
            CompanionRecord r = Active;
            PlayerController pl = Game.Player;
            Vector3 feet = _sire != null ? _sire.Feet : _body != null ? _body.transform.position : Vector3.zero;
            float yaw = _sire != null ? _sire.Yaw : 0f;
            if (_sire != null)
            {
                PetUnleashFx.End(_sire.Chest, _unleashHeart, PetStageRules.BodyHeight(_sire.Archetype, PetStageRules.Master) * PetStageRules.UnleashSize, 1.6f);
                BattleSounds.Play(BattleSounds.Clip.Shatter, _unleashHeart, _sire.Chest, 1f, 0.7f);
                PetSounds.Play(PetSounds.Clip.Slam, feet, 1f, 0.55f);
                if (Game.Cam != null) Game.Cam.Shake(0.5f);
                Pad.Rumble(0.8f, 0.8f, 0.4f);
                _sire.Sleep();
            }
            if (r == null || r.Uid != _unleashUid) return;
            _linkMeter = 0f;
            LieDown(r, pl, feet, yaw, _unleashHeart, PetUnleashRules.Rest(Game.Root != null && Game.Root.FreeRoam));
        }

        /// <summary>The tired master lies down near this place and rests for these seconds.</summary>
        private void LieDown(CompanionRecord r, PlayerController pl, Vector3 feet, float yaw, WarFamily f, float rest)
        {
            _restUid = r.Uid;
            _restLeft = _restWhole = rest;
            _cardRefreshH8S = 0f;
            if (_body == null || pl == null || pl.InVehicle || pl.IsDead) return;
            Vector3 lie;
            if (RestPlace(pl, feet, out lie, ref yaw)) feet = lie;
            else if (!RoomAt(feet, PetStageRules.Master) && !FindRoom(pl, PetStageRules.Master, true, out feet)) return;
            float tall = PetStageRules.BodyHeight(r.Archetype, PetStageRules.Master);
            _body.Teleport(feet, yaw);
            _body.WaitPoint = feet;
            _body.SetHidden(false);
            _body.Resting = true;
            _revealT = 0.18f;
            _body.SetDissolve(0.7f);
            _unfoldLock = Time.time + 2f;
            PetFx.Unfold(feet + Vector3.up * (tall * 0.5f), feet, f, tall, 0.5f);
            Say(NameOf(r) + " rests for " + Mathf.CeilToInt(_restLeft) + " seconds.", 4f, false);
        }

        /// <summary>
        /// Where the tired master lies down: some steps from him toward the place where the sire stood and a little to the side,
        /// across his view, so that he sees it. False when there is no room there.
        /// </summary>
        private bool RestPlace(PlayerController pl, Vector3 sire, out Vector3 spot, ref float yaw)
        {
            spot = sire;
            Vector3 way = FlatOr(sire - pl.transform.position, pl.transform.forward);
            float off = PetStageRules.Beside(PetStageRules.Master) + 1f;
            for (int i = 0; i < 6; i++)
            {
                float a = (i % 2 == 0 ? 1f : -1f) * (32f + 24f * (i / 2));
                if (!Fits(pl, pl.transform.position + Quaternion.Euler(0f, a, 0f) * way * off, PetStageRules.Master, out spot)) continue;
                yaw = MathUtil.YawOf(Quaternion.Euler(0f, a > 0f ? -70f : 70f, 0f) * way);
                return true;
            }
            return false;
        }

        /// <summary>It lies there dim and safe; when he goes far away it comes along as a light.</summary>
        private void TickRest(CompanionRecord r, PlayerController pl, float dt)
        {
            if (_restLeft <= 0f) return;
            _restLeft -= dt;
            bool rests = UnleashRests;
            if (_body != null)
            {
                _body.Resting = rests;
                if (rests && r != null && pl != null && !_folded && !_body.Hidden && (_body.transform.position - pl.transform.position).sqrMagnitude > 22f * 22f && Time.time > _unfoldLock) Fold(r, pl);
            }
            if (_restLeft > 0f || r == null || r.Uid != _restUid) return;
            _cardRefreshH8S = 0f;
            _ownAt = Time.time + 1f;
            if (_body != null && !_body.Hidden)
            {
                _body.Glow(2f);
                CreatureAudio.Play(CreatureSpeciesDb.Get(CryOf[PetBattleRules.Index(r.Archetype)]), CreatureCry.Attack, _body.HeadPosition, 3f);
            }
            Say(NameOf(r) + " is rested.", 3f, false);
        }

        /// <summary>The pet button while it is unleashed or rests: says how long. True when the press was taken.</summary>
        private bool SaySpent()
        {
            CompanionRecord r = Active;
            if (r == null || !Spent) return false;
            if (!_unleashOn) Say(NameOf(r) + " rests: " + Mathf.CeilToInt(_restLeft) + " seconds.", 2f, true);
            return true;
        }

        // ------------------------------------------------------------------ captures and the F2 page

        /// <summary>Debug and Free Roam: fills the Bond bar at once.</summary>
        internal string FillBondNow()
        {
            if (Active == null) return "You have no pet.";
            _restLeft = 0f;
            _linkMeter = 1f;
            OrderSire(Active, true);
            return "The bond is full.";
        }

        /// <summary>What the Unleash is doing, for captures.</summary>
        internal string UnleashState()
        {
            return "on " + _unleashOn + " t " + _unleashT.ToString("0.0") + " rest " + _restLeft.ToString("0.0") + " ready " + UnleashReady + " sire " + (_sire != null) + " bar " + _linkMeter.ToString("0.00") + " boss " + (_bosses.Count > 0 ? _bosses[0].Took : 0f).ToString("0");
        }
    }
}
