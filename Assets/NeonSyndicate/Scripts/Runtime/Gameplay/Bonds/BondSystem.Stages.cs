using System;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The pet grows up: baby, junior, senior, master. The numbers stand in PetStageRules, the bodies in PetStageLooks and
    /// Resources/Look/Beasts. Here: which stage a pet has, what a new pet begins as, what one from an old save wakes as, what
    /// it still needs, the place it keeps in a fight, and the change to a new stage (the rite calls GrowTo, the page in Free
    /// Roam calls SetStage).
    /// </summary>
    public sealed partial class BondSystem
    {
        private bool _wakeDone, _readyTold;
        private float _placeAt, _readyAt, _shiftAt;
        private int _placeSide = 1;

        /// <summary>The stage of a pet (0 baby to 3 master). One that is not known yet counts as a junior.</summary>
        public static int StageOf(CompanionRecord r)
        {
            return r == null || r.Stage < PetStageRules.Baby ? PetStageRules.Junior : PetStageRules.Limit(r.Stage);
        }

        /// <summary>
        /// What a pet that joins him now begins as: a baby in the story. A tamed wild one comes to him half grown, and in Free
        /// Roam everybody begins as a junior, so that the pet is seen at once.
        /// </summary>
        public static int NewStage(string source)
        {
            bool free = Game.Root != null && Game.Root.FreeRoam;
            return free || source == "tamed" ? PetStageRules.Junior : PetStageRules.Baby;
        }

        /// <summary>True when it fights as a full partner: bonded, and no baby any more.</summary>
        internal static bool Partner(CompanionRecord r)
        {
            return r != null && BondRules.CanCombatAssist(r.Rank) && PetStageRules.Partner(StageOf(r));
        }

        /// <summary>True when it is too big for doors and narrow lanes and folds into a light there.</summary>
        internal static bool Folds(CompanionRecord r) { return r != null && PetStageRules.Folds(StageOf(r)); }

        /// <summary>Its title in its stage ("Crowned Prism Drake").</summary>
        public static string StageTitle(CompanionRecord r) { return r == null ? "" : PetStageRules.Title(r.Archetype, StageOf(r)); }

        /// <summary>True when it has done enough for its next stage and only the rite is left.</summary>
        public static bool ReadyToGrow(CompanionRecord r)
        {
            return r != null && PetStageRules.Ready(StageOf(r), PetLevelOfKind(r.Archetype), HeartLevelOf(HeartOf(r)), r.Rank, r.Trust, StoryMissions);
        }

        /// <summary>Finished story missions, -1 in Free Roam.</summary>
        internal static int StoryMissions { get { return (Game.Root != null && Game.Root.FreeRoam) || Game.Missions == null ? -1 : Game.Missions.StoryProgress; } }

        /// <summary>What is still missing for the next stage, in plain words.</summary>
        public static string MissingToGrow(CompanionRecord r)
        {
            return r == null ? "" : PetStageRules.Missing(StageOf(r), PetLevelOfKind(r.Archetype), HeartLevelOf(HeartOf(r)), r.Rank, r.Trust, StoryMissions);
        }

        /// <summary>Once per second or so: pets from an old save get their stage, and he hears when one is ready for the rite.</summary>
        private void TickStages(CompanionRecord r)
        {
            if (Time.unscaledTime < _readyAt || Game.State != GameState.Playing) return;
            _readyAt = Time.unscaledTime + 1f;
            if (!_wakeDone)
            {
                _wakeDone = true;
                int n = BondRoster.WakeStages(_data, k => PetLevelOfKind(k));
                if (n > 0) Log.Info("Bonds: " + n + " pet(s) from an older save got their stage.");
            }
            bool ready = r != null && _loan == null && ReadyToGrow(r);
            if (ready && !_readyTold && !CombatDirector.InCombat)
            {
                _readyTold = true;
                if (Game.Hud != null) Game.Hud.Notify(NameOf(r) + " is ready to grow" + Promise(StageOf(r)) + ". Bring it to a Veyari stone (Pause > BONDS marks the nearest one).", 8f);
                if (_body != null) _body.Glow(2f);
                MoveBook.Teach("pet.grow");
            }
            else if (!ready) _readyTold = false;
        }

        /// <summary>What the next stage will bring him, in a few words.</summary>
        private static string Promise(int stage)
        {
            return stage >= PetStageRules.Senior ? ": then you two can become one" : stage == PetStageRules.Junior ? ": then it can carry you" : ": then it fights beside you";
        }

        private static int PetLevelOfKind(string archetype)
        {
            int i = PetBattleRules.Index(archetype);
            BattleSave s = Gauntlets.Save;
            return s != null && s.PetXp != null && i >= 0 && i < s.PetXp.Length ? PetBattleRules.PetLevel(s.PetXp[i]) : 1;
        }

        /// <summary>The rite is over: this pet is one stage older. A stage never goes back.</summary>
        internal void GrowTo(CompanionRecord r, int stage)
        {
            if (r == null) return;
            int was = StageOf(r);
            r.Stage = PetStageRules.Grown(was, stage);
            if (r.Stage == was) return;
            // The rite of a master awakens it, when its bond has carried it this far (in Free Roam the rank stays as it is).
            if (r.Stage >= PetStageRules.Master && (Game.Root == null || !Game.Root.FreeRoam)) BondRules.RaiseRank(r, BondIds.RankAwakened);
            r.Health01 = 1f;
            _readyTold = false;
            _cardRefreshH8S = 0f;
            Log.Info("Bonds: " + NameOf(r) + " is now a " + PetStageRules.Word(r.Stage) + " (" + StageTitle(r) + ").");
            ReportStatus();
        }

        /// <summary>The source of a pet that he called to himself on the page in Free Roam.</summary>
        private const string FreeCall = "free roam";

        /// <summary>Free Roam only: a pet that is not his yet comes to him at once, so that he can see all five of them today.</summary>
        public CompanionRecord CallPet(string archetype, out string message)
        {
            if (Game.Root == null || !Game.Root.FreeRoam || !BondIds.Has(archetype))
            {
                message = "Only in Free Roam.";
                return null;
            }
            CompanionRecord r = Grant(archetype, BondIds.DefaultName(archetype), FreeCall);
            if (r == null)
            {
                message = "It could not come.";
                return null;
            }
            string why;
            // In a fight or in a car it only joins the list; Make active brings it later.
            message = SetActive(r.Uid, out why) ? NameOf(r) + " is with you now. Choose its stage under the pictures." : NameOf(r) + " is yours now. " + why;
            return r;
        }

        /// <summary>Free Roam only: any pet in any stage at once, without a rite.</summary>
        public bool SetStage(int uid, int stage, out string message)
        {
            CompanionRecord r = Find(uid);
            if (r == null || Game.Root == null || !Game.Root.FreeRoam)
            {
                message = "Only in Free Roam.";
                return false;
            }
            r.Stage = PetStageRules.Limit(stage);
            LiftLevels(r);
            r.Health01 = 1f;
            if (r.State == (int)CompanionState.Downed)
            {
                r.State = (int)CompanionState.Following;
                r.RecoverIn = 0f;
            }
            _cardRefreshH8S = 0f;
            EndUnleash(false);
            message = NameOf(r) + " is a " + PetStageRules.Word(r.Stage).ToLowerInvariant() + " now: " + StageTitle(r) + ".";
            if (r.Stage >= PetStageRules.Master && Active == r)
            {
                // So that he can see the greatest thing at once.
                FillBond(1f);
                message += " Hold C (LB + D-pad up) and you become one. Its bond is full: in a fight hold the right mouse button and tap C (hold LT, tap Y) to unleash it.";
            }
            return true;
        }

        /// <summary>A pet that is set to a stage has the levels of one that grew there: a master hits like a master.</summary>
        private static void LiftLevels(CompanionRecord r)
        {
            int i = PetBattleRules.Index(r.Archetype), h = (int)HeartOf(r);
            int[] pets = Gauntlets.Save.PetXp, hearts = Gauntlets.Save.HeartXp;
            if (pets != null && i >= 0 && i < pets.Length) pets[i] = Mathf.Max(pets[i], PetBattleRules.PetXpAt(PetStageRules.PetLevelOf(r.Stage)));
            if (hearts != null && h >= 0 && h < hearts.Length) hearts[h] = Mathf.Max(hearts[h], PetBattleRules.HeartXpAt(PetStageRules.HeartLevelOf(r.Stage)));
        }

        // ------------------------------------------------------------------ the place in a fight

        /// <summary>Keeps the pet where he sees it: beside the enemy he fights, on the side that is free and in the picture.</summary>
        private void TickPlace(CompanionRecord r, PlayerController pl)
        {
            if (_body == null) return;
            if (_lineOn && _lineLeapt && r != null && pl != null)
            {
                LinePlace(r, pl);
                return;
            }
            CharacterBase foe = null;
            if (pl != null && !_body.Hidden && !pl.InVehicle && !pl.Crouched && r != null && r.State != (int)CompanionState.Waiting && CombatDirector.InCombat && Partner(r) && !Spent)
            {
                foe = EngagedTargetH8S(pl);
                if (foe == null || foe.IsDead) foe = NearestFoe(pl, 11f);
            }
            if (foe == null || foe.IsDead || (foe.transform.position - pl.transform.position).sqrMagnitude > 13f * 13f)
            {
                _body.FightSet = false;
                return;
            }
            _body.FightFace = foe.ChestPosition;
            int stage = StageOf(r);
            Vector3 cam = Vector3.zero, look = Vector3.forward;
            bool big = PetFightPlace.Large(stage) && View(out cam, out look);
            if (!_body.FightSet || Time.time >= _placeAt)
            {
                _placeAt = Time.time + 0.3f;
                if (!big || !_body.FightSet || !PetFightPlace.Good(cam, look, pl.transform.position, foe.transform.position, _body.FightAt, stage)) FindPlace(pl, foe, stage, big, look);
            }
            if (big && _body.FightSet) TickShift(r, pl, cam, look);
        }

        private void FindPlace(PlayerController pl, CharacterBase foe, int stage, bool big, Vector3 look)
        {
            Vector3 spot;
            // The side it stands on already goes first, so it does not run round the enemy for nothing.
            for (int k = 0; k < 2; k++)
            {
                int side = k == 0 ? _placeSide : -_placeSide;
                spot = big ? PetFightPlace.Behind(look, pl.transform.position, foe.transform.position, side, stage, foe.BodyRadius) : PetFightPlace.Spot(pl.transform.position, foe.transform.position, side, stage);
                if (!PlaceOk(pl, foe, stage, ref spot)) continue;
                _placeSide = side;
                if (big || !_body.FightSet || (spot - _body.FightAt).magnitude > PetFightPlace.Keep(stage)) _body.FightAt = spot;
                _body.FightSet = true;
                return;
            }
            _body.FightSet = false;
        }

        /// <summary>The eye of the player. False in a scene that has a camera of its own.</summary>
        private static bool View(out Vector3 at, out Vector3 look)
        {
            Camera c = Game.Cam != null && !Game.Cam.InCinematic ? Game.Cam.Cam : null;
            at = c != null ? c.transform.position : Vector3.zero;
            look = c != null ? c.transform.forward : Vector3.forward;
            return c != null;
        }

        /// <summary>A big one never walks through the picture: when it stands in the way or out of sight, it goes to its place as light.</summary>
        private void TickShift(CompanionRecord r, PlayerController pl, Vector3 cam, Vector3 look)
        {
            if (Time.time < _shiftAt || AssistBusy || _bracing || _revealT >= 0f || _body.Hidden || _body.Leaping || _body.ActionPlaying) return;
            Vector3 at = _body.transform.position;
            if ((at - _body.FightAt).magnitude < 2f || PetFightPlace.Seen(cam, look, pl.transform.position, at, _body.BuiltStage)) return;
            Shift(r);
        }

        /// <summary>Before an order: a big one that stands badly goes to its place in the fight at once.</summary>
        private void ShiftFirst(CompanionRecord r, PlayerController pl)
        {
            Vector3 cam, look;
            if (_body == null || _body.Hidden || !_body.FightSet || !PetFightPlace.Large(_body.BuiltStage) || !View(out cam, out look)) return;
            if (!PetFightPlace.Seen(cam, look, pl.transform.position, _body.transform.position, _body.BuiltStage)) Shift(r);
        }

        private void Shift(CompanionRecord r)
        {
            _shiftAt = Time.time + 1.4f;
            WarFamily f = HeartOf(r);
            float tall = PetStageRules.BodyHeight(r.Archetype, StageOf(r));
            Vector3 spot = _body.FightAt, mid = spot + Vector3.up * (tall * 0.5f), face = MathUtil.Flat(_body.FightFace - spot);
            PetFx.Fold(_body.ChestPosition, mid, f, tall, 0.3f);
            BattleSounds.Play(BattleSounds.Clip.Slip, f, spot + Vector3.up, 0.5f, 0.85f);
            _body.Teleport(spot, MathUtil.YawOf(face.sqrMagnitude > 0.01f ? face : Vector3.forward));
            _revealT = 0.18f;
            _body.SetDissolve(0.7f);
            PetFx.Unfold(mid, spot, f, tall, 0.4f);
        }

        private bool PlaceOk(PlayerController pl, CharacterBase foe, int stage, ref Vector3 spot)
        {
            RaycastHit hit;
            if (!Physics.Raycast(spot + Vector3.up * 1.6f, Vector3.down, out hit, 4.2f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return false;
            if (hit.normal.y < 0.65f || !WorldBounds.SameLayer(hit.point, pl.transform.position)) return false;
            spot = hit.point;
            return RoomAt(spot, stage) && LineClear(foe.ChestPosition, spot + Vector3.up * Mathf.Max(0.6f, PetStageRules.Height(stage) * 0.5f));
        }

        private static CharacterBase NearestFoe(PlayerController pl, float reach)
        {
            System.Collections.Generic.List<CharacterBase> foes = LootCombat.FoesAround(pl.ChestPosition, reach, pl.gameObject);
            CharacterBase best = null;
            float least = float.MaxValue;
            for (int i = 0; i < foes.Count; i++)
            {
                float d = (foes[i].transform.position - pl.transform.position).sqrMagnitude;
                if (d >= least || !IsHostileTarget(foes[i]) || foes[i].NeverHarmed) continue;
                least = d;
                best = foes[i];
            }
            return best;
        }

        /// <summary>True when a body of this stage stands free here: no wall, no ceiling, no car in it.</summary>
        internal static bool RoomAt(Vector3 feet, int stage)
        {
            float r = PetStageRules.HalfWidth(stage) * 0.82f, h = Mathf.Max(PetStageRules.Height(stage), r * 2f + 0.3f);
            return !Physics.CheckCapsule(feet + Vector3.up * (r + 0.35f), feet + Vector3.up * (h - r), r, KingdomCombatRules04N.CompanionObstacleMask, QueryTriggerInteraction.Ignore);
        }

        private void ClearStages()
        {
            _wakeDone = _readyTold = false;
            _placeAt = _readyAt = _shiftAt = 0f;
            _placeSide = 1;
        }
    }
}
