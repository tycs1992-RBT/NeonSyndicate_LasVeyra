using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// A senior or a master is too big for doors, rooms, narrow lanes and vehicles. Where it has no room it folds into a light
    /// the size of a lantern at his shoulder, and it unfolds again where there is room, in a fight at once, and when he calls it.
    /// Folded it still fights: it throws its bolts from his shoulder. It has no body then, so it never blocks a door or the
    /// camera. The times stand in PetStageRules.
    /// </summary>
    public sealed partial class BondSystem
    {
        private bool _folded, _lanternOn;
        private float _roomFor, _noRoomFor, _foldCheck, _foldCalled, _foldedShotAt, _unfoldLock;
        private Vector3 _unfoldAt, _unfoldWas;
        private WarFamily _lanternHeart;

        /// <summary>True while a big pet is a light at his shoulder.</summary>
        public bool Folded { get { return _folded; } }

        /// <summary>The point of the lantern: above his right shoulder and a little outward (where PetFx.Lantern hangs it).</summary>
        private static Vector3 LanternPoint(PlayerController pl)
        {
            Vector3 at = pl.Rig != null && pl.Rig.UpperArmR != null ? pl.Rig.UpperArmR.position : pl.ChestPosition + pl.transform.right * 0.22f;
            return at + Vector3.up * 0.37f - pl.transform.forward * 0.10f + pl.transform.right * 0.13f;
        }

        /// <summary>
        /// One frame of a big pet: looks for room, folds or unfolds. True while it is folded (its body stays hidden and the caller
        /// leaves it alone).
        /// </summary>
        private bool TickFold(CompanionRecord r, PlayerController pl, float dt)
        {
            if (!Folds(r) || _body == null)
            {
                if (_folded) Unfolded();
                return false;
            }
            if (UnleashOn) return false;
            // Hidden by a ride, a scene or the Bond Form: it comes back out of its light.
            if (!_folded && _body.Hidden) Fold(r, pl);
            bool carried = pl.InVehicle || pl.TravelState != TravelMode.None || pl.Climbing;
            // Told to wait, it stands where it was told to, however far he goes.
            bool waits = r.State == (int)CompanionState.Waiting;
            _foldCheck -= dt;
            if (_foldCheck <= 0f)
            {
                _foldCheck = 0.12f;
                int stage = StageOf(r);
                if (_folded)
                {
                    // The lane that folded it does not let it out again; a fight and his call do.
                    bool room = !carried && (_foldCalled > 0f || CombatDirector.InCombat || !NarrowFor(pl, stage)) && FindRoom(pl, stage, _foldCalled > 0f, out _unfoldAt);
                    _roomFor = room ? _roomFor + 0.12f : 0f;
                }
                else
                {
                    // Its own place decides, and the way he goes: a lane too narrow for it is no place either, and it does not wait
                    // outside until he is far away.
                    float far = (pl.transform.position - _body.transform.position).magnitude;
                    bool room = waits || !carried && (_body.Leaping || _body.ActionPlaying || AssistBusy || _body.Resting || RoomAt(_body.transform.position + Vector3.up * (_body.Flying ? 0.2f : 0f), stage) && HeadRoom(_body.transform.position, CrownHeight(stage) * 0.85f))
                        && far < 24f;
                    if (room && !CombatDirector.InCombat && !_body.Resting && !waits && pl.IsGroundedPublic)
                        room = !NarrowFor(pl, stage)
                            && (far <= PetStageRules.Beside(stage) + 1.5f || FindRoom(pl, stage, false, out _unfoldWas));
                    _noRoomFor = room ? 0f : _noRoomFor + 0.12f;
                }
            }
            if (_foldCalled > 0f) _foldCalled -= dt;
            if (!_folded)
            {
                if (!waits && _noRoomFor >= (carried ? 0f : PetStageRules.FoldAfter) && _noRoomFor > 0f && Time.time > _unfoldLock) Fold(r, pl);
                return _folded;
            }
            Lantern(r, pl);
            bool now = _foldCalled > 0f || CombatDirector.InCombat;
            // A tired one stays a light until it is rested.
            if (!UnleashRests && _roomFor >= (now ? 0.1f : PetStageRules.UnfoldAfter)) Unfold(r, pl, _unfoldAt);
            return _folded;
        }

        /// <summary>True where he stands in a lane, a gate or a doorway that is too narrow for a body of this size.</summary>
        private static bool NarrowFor(PlayerController pl, int stage)
        {
            return Lane(pl.transform.position + Vector3.up * 1.1f, PetStageRules.HalfWidth(stage) * 2f + 0.3f);
        }

        /// <summary>True between two walls that stand closer together than this, whichever way the lane runs.</summary>
        private static bool Lane(Vector3 at, float wide)
        {
            for (int i = 0; i < 4; i++)
            {
                Vector3 d = Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward;
                RaycastHit a, b;
                if (Physics.Raycast(at, d, out a, wide, KingdomCombatRules04N.CompanionObstacleMask, QueryTriggerInteraction.Ignore)
                    && Physics.Raycast(at, -d, out b, wide - a.distance, KingdomCombatRules04N.CompanionObstacleMask, QueryTriggerInteraction.Ignore)) return true;
            }
            return false;
        }

        /// <summary>A free place near him for a body of this size: beside, behind and before him, further out when he called it.</summary>
        private bool FindRoom(PlayerController pl, int stage, bool wide, out Vector3 spot)
        {
            spot = Vector3.zero;
            if (!pl.IsGroundedPublic) return false;
            Vector3 feet = pl.transform.position, f = MathUtil.Flat(pl.transform.forward).normalized;
            if (f.sqrMagnitude < 0.5f) f = Vector3.forward;
            float off = PetStageRules.Beside(stage);
            for (int ring = 0; ring < (wide ? 3 : 1); ring++)
                for (int i = 0; i < (wide ? 8 : 6); i++)
                {
                    // Right behind, left behind, right, left, before him to both sides; called in a gate also straight behind and before him.
                    float a = i == 0 ? 125f : i == 1 ? -125f : i == 2 ? 80f : i == 3 ? -80f : i == 4 ? 45f : i == 5 ? -45f : i == 6 ? 180f : 0f;
                    if (Fits(pl, feet + Quaternion.Euler(0f, a, 0f) * f * (off * (1f + 0.45f * ring)), stage, out spot)) return true;
                }
            return false;
        }

        /// <summary>True when a body of this size has room on the ground at this place and nothing stands between it and him.</summary>
        private bool Fits(PlayerController pl, Vector3 c, int stage, out Vector3 spot)
        {
            spot = Vector3.zero;
            Vector3 feet = pl.transform.position;
            RaycastHit hit;
            if (!Physics.Raycast(c + Vector3.up * 1.6f, Vector3.down, out hit, 3.4f, Layers.WorldMask, QueryTriggerInteraction.Ignore) || hit.normal.y < 0.7f) return false;
            if (Mathf.Abs(hit.point.y - feet.y) > 1.3f || !RoomAt(hit.point, stage) || !HeadRoom(hit.point, CrownHeight(stage) + (_body != null && _body.Flying ? PetStageRules.Hover(stage) : 0f))) return false;
            if (Physics.Linecast(feet + Vector3.up * 1.1f, hit.point + Vector3.up * 1.1f, KingdomCombatRules04N.CompanionObstacleMask, QueryTriggerInteraction.Ignore)) return false;
            spot = hit.point;
            return true;
        }

        /// <summary>How high the pet at his side really is in this stage, with its crown.</summary>
        private float CrownHeight(int stage)
        {
            CompanionRecord r = Active;
            return r == null ? PetStageRules.Height(stage) : PetStageRules.Size(r.Archetype, stage).High;
        }

        /// <summary>True when the place is this high: no ceiling, no roof and no bridge for its crown to stand in.</summary>
        private static bool HeadRoom(Vector3 feet, float high)
        {
            return !Physics.Raycast(feet + Vector3.up * 0.6f, Vector3.up, Mathf.Max(0.1f, high - 0.5f), Layers.WorldMask, QueryTriggerInteraction.Ignore);
        }

        private void Fold(CompanionRecord r, PlayerController pl)
        {
            _folded = true;
            _roomFor = 0f;
            _noRoomFor = 0f;
            EndAssist();
            EndBrace(false);
            _body.StopLeap();
            _body.ClearAction();
            _body.FightSet = false;
            if (!_body.Hidden)
            {
                PetFx.Fold(_body.ChestPosition, LanternPoint(pl), HeartOf(r), PetStageRules.BodyHeight(r.Archetype, StageOf(r)), 0.5f);
                BattleSounds.Play(BattleSounds.Clip.Slip, HeartOf(r), _body.ChestPosition, 0.5f, 0.9f);
            }
            _body.SetHidden(true);
            Lantern(r, pl);
            MoveBook.Teach("pet.fold");
        }

        private void Unfold(CompanionRecord r, PlayerController pl, Vector3 spot)
        {
            Vector3 face = CombatDirector.InCombat ? pl.transform.forward : pl.transform.position - spot;
            _body.Teleport(spot, MathUtil.YawOf(MathUtil.Flat(face).sqrMagnitude > 0.01f ? MathUtil.Flat(face) : Vector3.forward));
            _body.SetHidden(false);
            _revealT = 0.18f;
            _body.SetDissolve(0.7f);
            PetFx.Unfold(LanternPoint(pl), spot, HeartOf(r), PetStageRules.BodyHeight(r.Archetype, StageOf(r)), 0.6f);
            BattleSounds.Play(BattleSounds.Clip.WardUp, HeartOf(r), spot + Vector3.up, 0.6f, 0.8f);
            // It stays out for a moment at least, whatever the lane says, and longer when he called it by name.
            _unfoldLock = Time.time + (_foldCalled > 0f ? 6f : 1.6f);
            Unfolded();
            _ownAt = Mathf.Max(_ownAt, Time.time + 0.5f);
        }

        /// <summary>Unfolds at once when there is room near him (an order, the tag move, Unleash). False when there is none.</summary>
        private bool UnfoldNow(CompanionRecord r, PlayerController pl)
        {
            if (!_folded) return true;
            Vector3 spot;
            if (_body == null || pl.InVehicle || pl.TravelState != TravelMode.None || !FindRoom(pl, StageOf(r), true, out spot)) return false;
            Unfold(r, pl, spot);
            return true;
        }

        private void Unfolded()
        {
            _folded = false;
            if (_body != null) _body.Carried = false;
            _roomFor = _noRoomFor = _foldCalled = 0f;
            if (_lanternOn) PetFx.Lantern(null, _lanternHeart, false);
            _lanternOn = false;
        }

        /// <summary>Puts the light out for a scene; the next frame of play lights it again.</summary>
        private void LanternOut()
        {
            if (!_lanternOn) return;
            PetFx.Lantern(null, _lanternHeart, false);
            _lanternOn = false;
        }

        private void Lantern(CompanionRecord r, PlayerController pl)
        {
            bool show = Game.State == GameState.Playing && !_formOn && pl.Rig != null && pl.Rig.UpperArmR != null;
            WarFamily f = HeartOf(r);
            // The hidden body goes where he goes, unless it does a piece of work.
            _body.Carried = !AssistBusy;
            _body.CarryAt = pl.transform.position - pl.transform.forward * 0.4f;
            if (show == _lanternOn && (!show || f == _lanternHeart)) return;
            if (_lanternOn) PetFx.Lantern(null, _lanternHeart, false);
            _lanternOn = show;
            _lanternHeart = f;
            if (show) PetFx.Lantern(pl.Rig.UpperArmR, f, true);
        }

        // ------------------------------------------------------------------ fighting as a light

        /// <summary>No room for its body: it throws its bolts from his shoulder.</summary>
        private void TickFoldedFight(CompanionRecord r, PlayerController pl)
        {
            if (!_folded || r == null || pl == null || pl.IsDead || pl.InVehicle || pl.Crouched || !CombatDirector.InCombat || !Partner(r) || Spent || r.State == (int)CompanionState.Downed || Time.time < _foldedShotAt) return;
            int level = PetBattleRules.PetLevel(PetXp(r));
            _foldedShotAt = Time.time + PetBattleRules.Pause(level, 1);
            CharacterBase foe = EngagedTargetH8S(pl);
            if (foe == null || foe.IsDead || !IsHostileTarget(foe)) foe = NearestFoe(pl, 16f);
            if (foe == null || !LineClear(LanternPoint(pl), foe.ChestPosition)) return;
            FarShot(r, LanternPoint(pl), foe, OwnWorth(r) * 0.9f, true);
            PetXpAdd(r, PetBattleRules.XpOwnHit);
        }

        /// <summary>The tag move without room: three bolts one after the other.</summary>
        private bool FoldedTag(CompanionRecord r, PlayerController pl, CharacterBase target)
        {
            SetCooldown(r.Uid, true, TagWait(r, PetBattleRules.PetLevel(PetXp(r))));
            for (int i = 0; i < 3; i++) FarShot(r, LanternPoint(pl) + Vector3.up * (0.12f * i), target, OwnWorth(r) * 0.8f, i == 2, 0.14f * i);
            TagDone(r, target);
            return true;
        }

        private void ClearFold()
        {
            Unfolded();
            _foldCheck = _unfoldLock = _foldedShotAt = 0f;
        }
    }
}
