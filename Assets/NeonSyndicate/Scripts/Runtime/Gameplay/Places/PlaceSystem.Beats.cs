using System;
using UnityEngine;

namespace NeonSyndicate
{
    // What happens inside a hidden place, beat by beat: he arrives, the gate, the wheel, the breach room, the keeper in his
    // hall, the Artifact, the short cut out. Doors are worked out from the saved bits and the running fight, so every way out
    // of a fight (won, lost, fallen, flown off, a task, a load, a fault) opens them again. How he is set back on his feet and
    // where the camera looks is in PlaceSystem.Care.cs.
    public sealed partial class PlaceSystem
    {
        private const float BeatEvery = 0.12f, StormLineEvery = 60f;

        private Place _here, _fightIn, _keeperOf, _prizeOf;
        private PlaceFight _fight;
        private GuardianBrain _keeper;
        private GameObject _prize;
        private Interactable _take;
        private float _beatIn, _again, _stormLine = -99f, _tookSeen = -99f, _waitLine = -99f, _rise = -1f;
        private bool _mustLeave;

        /// <summary>The place he is in now, or null.</summary>
        public static PlaceSite Here { get { return Instance != null && Instance._here != null ? Instance._here.Site : null; } }
        /// <summary>True while a fight in a place runs (its doors are shut).</summary>
        public static bool Fighting { get { return Instance != null && Instance._fight != PlaceFight.None; } }

        // ================================================================== coming and going

        private void TickHere(PlayerController p, Vector3 me, float dt)
        {
            Place now = Where(me);
            if (now != _here)
            {
                LeavePlace();
                if (now != null) Arrive(now, p);
            }
            Place a = _here;
            if (a == null) return;
            if (PlaceStorm.TookAt > _tookSeen)
            {
                _tookSeen = PlaceStorm.TookAt;
                TellStorm(a, me, true);
            }
            if (_fell)
            {
                HeFell(a, p);
                return;
            }
            if (_move != null || !a.Ready) return;
            Guard(p);
            TickFall(a, p, me, dt);
            TickPrize(dt);
            _beatIn -= dt;
            if (_beatIn > 0f) return;
            _beatIn = BeatEvery;
            Beat(a, me);
            Help(a, p);
        }

        private Place Where(Vector3 me)
        {
            Vector3 way;
            for (int i = 0; i < _places.Length; i++)
            {
                Place a = _places[i];
                if (a != null && PlacePlanner.FromAxis(a.Site, me, out way) < PlacePlanner.StormRadius + (a == _here ? 8f : 0f)) return a;
            }
            return null;
        }

        private void Arrive(Place a, PlayerController p)
        {
            _here = a;
            _hasSafe = false;
            _mustLeave = false;
            _beatIn = 0f;
            bool first = !PlaceRules.Has(Bits(a), PlaceRules.Entered);
            Mark(a, PlaceRules.Entered);
            if (first)
            {
                if (Game.Hud != null) Game.Hud.Banner(a.Site.Name.ToUpperInvariant(), PlacePlanner.Lands[a.Index], CrystalUi.Family(a.Site.Family), 4f);
                if (p.IsGroundedPublic && !p.InVehicle) Look(PlacePlanner.ToWorld(a.Site.Origin, a.Site.Yaw, new Vector3(0f, a.Site.Id == PlaceId.Choir ? 12f : 46f, 30f)), 2.2f);
            }
            if (!a.Site.Done) TellStorm(a, p.transform.position, false);
        }

        /// <summary>One line about the storm: always when it took his wings, else once a minute at the most.</summary>
        private void TellStorm(Place a, Vector3 me, bool took)
        {
            // A storm that knows his beast lets the pair through: then it takes nothing.
            PlayerController him = Game.Player;
            if (!took && him != null && (him.Mounted || (Game.Bonds != null && Game.Bonds.Whole)) && Game.Bonds != null && Game.Bonds.StormKnows(a.Site)) return;
            if (took) PlaceSounds.Beat(a.Site.Id, 0, me);
            if (!took && Time.time - _stormLine < StormLineEvery || Time.time - _stormLine < 4f) return;
            _stormLine = Time.time;
            if (Game.Hud != null) Game.Hud.Notify("The storm grounds you.", 3.5f);
        }

        private void LeavePlace()
        {
            if (_here == null) return;
            EndFight("he left the place");
            Unguard();
            _here = null;
            _hasSafe = false;
        }

        // ================================================================== the beats

        private void Beat(Place a, Vector3 me)
        {
            int bits = Bits(a);
            PlaceParts s = a.Parts;
            Vector3 local = PlacePlanner.ToLocal(a.Site.Origin, a.Site.Yaw, me);
            // The gate opens for good, so nobody who found the way in is ever locked in or has to climb twice.
            if (!PlaceRules.Has(bits, PlaceRules.Gate) && PlaceRules.GateOpens(a.Site.Id, a.Shell, local, PlaceTide.SlabsIn)) Mark(a, PlaceRules.Gate);
            if (!PlaceRules.Has(bits, PlaceRules.Wheel) && WheelSolved(a))
            {
                Mark(a, PlaceRules.Wheel);
                PlaceSounds.Beat(a.Site.Id, 2, DoorSpot(a, 1));
            }
            if (_mustLeave && !Near(me, s.BreachCentre, s.BreachRadius + 1f) && !Near(me, s.GuardianCentre, s.GuardianRadius + 1f)) _mustLeave = false;
            bits = Bits(a);
            if (_fight == PlaceFight.Breach && !HordeSystem.RoomRunning) EndFight("the breach is gone");
            if (PlaceRules.Has(bits, PlaceRules.Wheel) && !PlaceRules.Has(bits, PlaceRules.Breach))
            {
                if (_fight == PlaceFight.None && !_mustLeave && Time.time > _again && PlaceRules.InRoom(me, s.BreachCentre, s.BreachRadius)) BeginBreach(a);
            }
            else if (PlaceRules.Has(bits, PlaceRules.Breach) && !PlaceRules.Has(bits, PlaceRules.Guardian)) TickKeeper(a, me);
            else if (PlaceRules.Has(bits, PlaceRules.Guardian) && !PlaceRules.Has(bits, PlaceRules.Artifact)) TickShrine(a, me);
        }

        private static bool Near(Vector3 p, Vector3 centre, float radius)
        {
            return Mathf.Abs(p.y - centre.y) < 7f && MathUtil.FlatSqrDistance(p, centre) < radius * radius;
        }

        private static Vector3 DoorSpot(Place a, int door)
        {
            Transform t = a.Parts != null && a.Parts.Doors != null && door < a.Parts.Doors.Length ? a.Parts.Doors[door] : null;
            return t != null ? t.position + Vector3.up * 1.5f : a.Site.Origin;
        }

        /// <summary>Every lock of the wheel is open. The Choir also rings its bells by its own chimes, the Tidegrave wakes its four stones itself.</summary>
        private static bool WheelSolved(Place a)
        {
            if (a.Site.Id == PlaceId.Tide && !a.Shell) return PlaceTide.StonesLit == 15;
            if (a.Site.Id == PlaceId.Choir && !a.Shell && PlaceChoir.Rung == 63) return true;
            if (a.Site.Id == PlaceId.Cage && !a.Shell) return PlaceCage.EnginesLit == 7;
            if (a.Site.Id == PlaceId.Rime && !a.Shell) return PlaceRime.BowlsLit >= PlaceRimePlan.Bowls;
            if (a.Site.Id == PlaceId.Well && !a.Shell) return PlaceWell.SocketsLit == 15;
            WorldObjects all = WorldObjects.Instance;
            if (all == null || a.Needs.Count == 0) return a.Needs.Count == 0;
            for (int i = 0; i < a.Needs.Count; i++) if (!all.IsOpen(a.Needs[i])) return false;
            return true;
        }

        private void OnSwung(ArmKind kind, GauntletHit hit, Vector3 at, float reach)
        {
            PlayerController p = Game.Player;
            if (_here == null || p == null || p.InVehicle) return;
            StrikePlace(GauntletRules.Family(kind), hit == GauntletHit.Far || hit == GauntletHit.Special ? p.ChestPosition : at, at, reach);
        }

        private void OnCast(WarFamily family, Vector3 at, float reach)
        {
            if (_here != null && Game.Player != null) StrikePlace(family, Game.Player.ChestPosition, at, reach);
        }

        /// <summary>
        /// The chimes of the Choir and the knots and stones of the Tidegrave are their makers' own things, not world objects:
        /// every strike and power near them is told to the place. The thing it lands on comes first, then what lies on its way,
        /// from there back to him: a still stone at his elbow must not swallow the blow he aims at a tide stone.
        /// </summary>
        private void StrikePlace(WarFamily family, Vector3 from, Vector3 to, float reach)
        {
            Place a = _here;
            if (!a.Ready || a.Shell || a.Site.Id == PlaceId.Kiln) return;
            RaycastHit wall;
            float far = Vector3.Distance(from, to);
            if (far > 0.5f && Physics.Linecast(from, to, out wall, Layers.WorldMask, QueryTriggerInteraction.Ignore))
            {
                to = wall.point;
                far = wall.distance;
            }
            int steps = Mathf.Clamp(Mathf.CeilToInt(far / Mathf.Max(0.8f, reach)), 0, 48);
            try
            {
                for (int i = 0; i <= steps; i++)
                {
                    Vector3 at = steps == 0 ? to : Vector3.Lerp(to, from, i / (float)steps);
                    if (Told(a.Site.Id, family, at, reach)) return;
                }
            }
            catch (Exception e) { Log.Exception(LogPrefix + "Strike in " + a.Site.Name, e); }
        }

        private static bool Told(PlaceId id, WarFamily family, Vector3 at, float reach)
        {
            switch (id)
            {
                case PlaceId.Choir: return PlaceChoir.Strike(family, at, reach);
                case PlaceId.Tide: return PlaceTide.Strike(family, at, reach);
                case PlaceId.Cage: return PlaceCage.Strike(family, at, reach);
                case PlaceId.Rime: return PlaceRime.Strike(family, at, reach);
                case PlaceId.Well: return PlaceWell.Strike(family, at, reach);
                default: return false;
            }
        }

        /// <summary>The socket of the Stormcage Spire took Storm: its gate stands open from now on.</summary>
        private void OnWayOpened()
        {
            Place a = _here;
            if (a != null && a.Ready && a.Site.Id == PlaceId.Cage) Mark(a, PlaceRules.Gate);
        }

        /// <summary>A dead coil on the ring of the Cage Warden woke: that is the lesson of his place, his seal breaks.</summary>
        private void OnCoil(int coil)
        {
            Place a = _here;
            if (a != null && a.Ready && a.Site.Id == PlaceId.Cage && _keeper != null && _keeperOf == a && _keeper.Warded) WakeKeeper(a);
        }

        /// <summary>
        /// True while he is in a place whose own bells or stones still wait for a crystal: then a power goes off there also when
        /// no enemy is near. Called by WorldObjects.CastOpens.
        /// </summary>
        internal static bool CastOpens(WarFamily family, Vector3 from, Vector3 to, float reach)
        {
            Place a = Instance != null ? Instance._here : null;
            if (a == null || !a.Ready || a.Shell || a.Site.Id == PlaceId.Kiln) return false;
            // The coils of the Cage Warden wait after the wheel as well.
            return !PlaceRules.Has(Bits(a), a.Site.Id == PlaceId.Cage ? PlaceRules.Guardian : PlaceRules.Wheel);
        }

        // ================================================================== the breach room

        private void BeginBreach(Place a)
        {
            _again = Time.time + 2f;
            // The Veilwell belongs to all four families: its breach takes another one each day.
            WarFamily f = a.Site.Id == PlaceId.Well ? (WarFamily)(Mathf.FloorToInt(Time.time * 0.37f) & 3) : a.Site.Family;
            bool begun = Greater() == null && HordeSystem.BeginRoom(a.Parts.BreachCentre, a.Parts.BreachRadius, PlaceRules.Tier(GearScore.Tier), f, PlaceRules.Waves, false, won => BreachOver(a, won));
            if (!begun)
            {
                if (Time.time - _waitLine > 30f && Game.Hud != null) Game.Hud.Notify("The hall waits. Finish what you began outside first.", 4f);
                _waitLine = Time.time;
                return;
            }
            _fight = PlaceFight.Breach;
            _fightIn = a;
            Doors(a, false);
            PlaceSounds.Beat(a.Site.Id, 8, a.Parts.BreachCentre + Vector3.up);
            Log.Info(LogPrefix + a.Site.Name + ": the breach room begins, tier " + PlaceRules.Tier(GearScore.Tier));
        }

        /// <summary>The breach room is over, however it ended. The horde system calls this once.</summary>
        private void BreachOver(Place a, bool won)
        {
            if (_fight == PlaceFight.Breach && _fightIn == a)
            {
                _fight = PlaceFight.None;
                _fightIn = null;
                _mustLeave = !won;
            }
            if (won) Mark(a, PlaceRules.Breach);
            Doors(a, false);
            Log.Info(LogPrefix + a.Site.Name + ": the breach room is " + (won ? "won" : "over, it begins again when he comes back in"));
        }

        /// <summary>
        /// Ends a running fight kindly: the foes go, the keeper stands in his seal again, every door that was open before stands
        /// open. That beat starts again when he comes back in.
        /// </summary>
        private void EndFight(string why)
        {
            if (_fight == PlaceFight.None) return;
            PlaceFight was = _fight;
            Place a = _fightIn;
            _fight = PlaceFight.None;
            _fightIn = null;
            _mustLeave = true;
            _again = Time.time + 2f;
            try
            {
                if (was == PlaceFight.Breach && HordeSystem.RoomRunning) HordeSystem.AbortRoom();
                if (was == PlaceFight.Guardian && _keeper != null && !_keeper.Fallen)
                {
                    _keeper.Reset();
                    ShutLessons(a);
                }
            }
            catch (Exception e) { Log.Exception(LogPrefix + "Ending a fight", e); }
            if (a != null) Doors(a, false);
            Log.Info(LogPrefix + "The fight ends (" + why + ").");
        }

        // ================================================================== the keeper

        private void TickKeeper(Place a, Vector3 me)
        {
            PlaceParts s = a.Parts;
            if (_keeper == null)
            {
                if (_fight == PlaceFight.Guardian) EndFight("the keeper is gone");
                if (Time.time > _again && MathUtil.FlatDistance(me, s.GuardianSpawn) < 60f) CallKeeper(a);
                return;
            }
            bool inHall = Near(me, s.GuardianCentre, s.GuardianRadius + 0.5f);
            if (_fight == PlaceFight.None)
            {
                if (_keeper.Fighting && inHall)
                {
                    _fight = PlaceFight.Guardian;
                    _fightIn = a;
                    Doors(a, false);
                }
                else if (_keeper.Warded && a.Lessons.Count == 0 && !_mustLeave && PlaceRules.InRoom(me, s.GuardianCentre, s.GuardianRadius)) WakeKeeper(a);
            }
            else if (_fight == PlaceFight.Guardian && _keeper.Warded) EndFight("the keeper went back into his seal");
        }

        private void CallKeeper(Place a)
        {
            _again = Time.time + 5f;
            PlaceParts s = a.Parts;
            PlaceMore.Stage(a.Root, a.Site, s);
            NpcController n = GuardianBrain.Spawn(a.Site, s.GuardianSpawn, MathUtil.YawOf(MathUtil.Flat(s.GuardianCentre - s.GuardianSpawn)));
            GuardianBrain g = n != null ? n.GetComponent<GuardianBrain>() : null;
            if (g == null)
            {
                if (n != null) Destroy(n.gameObject);
                Log.Warn(LogPrefix + a.Site.Name + ": its keeper cannot stand up now, tried again in a moment");
                return;
            }
            g.SetHall(s.GuardianCentre, s.GuardianRadius, s.ShrineSpot);
            g.Fell += () => KeeperFell(a);
            _keeper = g;
            _keeperOf = a;
            ShutLessons(a);
        }

        private void WakeKeeper(Place a)
        {
            _keeper.Unward();
            PlaceSounds.Beat(a.Site.Id, 3, a.Parts.GuardianSpawn + Vector3.up * 1.5f);
        }

        /// <summary>A lock of the wheel was answered right.</summary>
        private static void OnOpened(ObjSpot s)
        {
            int place = PlaceRules.PlaceOf(s.Id);
            if (place >= 0 && s.Kind == ObjKind.WheelLock) PlaceSounds.Beat((PlaceId)place, 6, s.At + Vector3.up * 1.8f);
        }

        /// <summary>The lesson of the place, used in the hall, breaks his seal.</summary>
        private void OnStruck(ObjSpot s)
        {
            Place a = _here;
            if (a == null || !a.Ready || _keeper == null || _keeperOf != a || !_keeper.Warded || !a.Lessons.Contains(s.Id)) return;
            WakeKeeper(a);
        }

        /// <summary>The objects of the lesson in the hall go back to how they were, so the seal can be broken again.</summary>
        private static void ShutLessons(Place a)
        {
            if (a == null || WorldObjects.Instance == null) return;
            for (int i = 0; i < a.Lessons.Count; i++) WorldObjects.Instance.SetOpen(a.Lessons[i], false);
        }

        private void KeeperFell(Place a)
        {
            if (_fightIn == a)
            {
                _fight = PlaceFight.None;
                _fightIn = null;
            }
            _keeper = null;
            _keeperOf = null;
            Mark(a, PlaceRules.Guardian);
            if (a.Parts != null) PlaceSounds.Beat(a.Site.Id, 4, a.Parts.GuardianCentre + Vector3.up);
        }

        private void DropKeeper(Place a)
        {
            if (_keeperOf != a) return;
            if (_keeper != null) Destroy(_keeper.gameObject);
            _keeper = null;
            _keeperOf = null;
        }

        // ================================================================== the Artifact

        /// <summary>It waits on its pedestal, rises when he comes, and is taken with the use button.</summary>
        private void TickShrine(Place a, Vector3 me)
        {
            if (_prizeOf != a) MakePrize(a);
            if (_rise >= 0f || !Near(me, a.Parts.ShrineSpot, 9f)) return;
            _rise = 0f;
            if (_prize != null) _prize.SetActive(true);
            PlaceSounds.Beat(a.Site.Id, 5, a.Parts.ShrineSpot);
            if (a.Site.Id == PlaceId.Choir) PlaceChoir.ArtifactMoment();
            else if (a.Site.Id == PlaceId.Tide) PlaceTide.ArtifactMoment();
            else if (a.Site.Id == PlaceId.Cage) PlaceCage.ArtifactMoment();
            else if (a.Site.Id == PlaceId.Rime) PlaceRime.ArtifactMoment();
            else if (a.Site.Id == PlaceId.Well) PlaceWell.ArtifactMoment();
            Look(a.Parts.ShrineSpot + Vector3.up * 1.1f, 3f);
        }

        private void MakePrize(Place a)
        {
            DropPrize(_prizeOf);
            _prizeOf = a;
            _rise = -1f;
            Try("Artifact", () =>
            {
                _prize = ArtifactLook.Model(a.Index, PlaceMoreRules.PrizeSize(0.55f));
                if (_prize == null) return;
                _prize.transform.SetParent(a.Root, true);
                _prize.transform.position = a.Parts.ShrineSpot; PlaceMore.Beam(_prize.transform, a.Site);
                _prize.SetActive(false);
            });
        }

        /// <summary>Every frame while it rises and turns.</summary>
        private void TickPrize(float dt)
        {
            if (_prizeOf == null || _prizeOf != _here || _rise < 0f || _prizeOf.Parts == null) return;
            float before = _rise;
            _rise = Mathf.Min(1f, _rise + dt / 2.6f);
            float t = _rise * _rise * (3f - 2f * _rise);
            if (_prize != null)
            {
                _prize.transform.position = _prizeOf.Parts.ShrineSpot + Vector3.up * (PlaceMoreRules.PrizeLift(t) + 0.05f * Mathf.Sin(Time.time * 1.7f) * t);
                _prize.transform.rotation = Quaternion.Euler(0f, Time.time * PlaceMoreRules.PrizeTurn, 0f);
            }
            if (before < 1f && _rise >= 1f)
            {
                Place a = _prizeOf;
                _take = Interactable.Create("Artifact of " + a.Site.Name, a.Parts.ShrineSpot, 3f, "Press E to take the " + ArtifactLook.Name(a.Index), () => Take(a), a.Root);
                _take.OnFoot = true;
                _take.Priority = 40;
                _take.HeightTolerance = 4f;
            }
        }

        /// <summary>He takes it: the short cut opens, the storm dies, the landmark changes for good.</summary>
        private void Take(Place a)
        {
            if (PlaceRules.Has(Bits(a), PlaceRules.Artifact)) return;
            Vector3 at = a.Parts != null ? a.Parts.ShrineSpot + Vector3.up : a.Site.Origin;
            // Its name, what it does and where it is worn are said on the screen by the Artifacts themselves.
            Artifacts.Grant(a.Index);
            Mark(a, PlaceRules.Artifact | PlaceRules.ShortCut);
            DropPrize(a);
            Finish(a);
            PlaceSounds.Beat(a.Site.Id, 10, at);
            BattleFx.Ring(a.Site.Family, at, Vector3.up, 0.6f, 9f, 0.5f, 0.9f, true);
            BattleFx.Glint(at, a.Site.Family, 5f, 14f, 0.5f);
            Pad.Rumble(0.5f, 0.6f, 0.4f);
        }

        /// <summary>The done look of a place: no storm, the light of the landmark stays.</summary>
        private void Finish(Place a)
        {
            a.Site.Done = true;
            PlaceStorm.Set(a.Site, false, false);
            Try("done look", () => { if (a.Parts != null && a.Parts.SetDone != null) a.Parts.SetDone(true); });
            Try("sound", () => { if (a.Root != null) PlaceSounds.Bed(a.Site.Id, a.Root, true); });
            Dress(a);
            Doors(a, false);
        }

        private void DropPrize(Place a)
        {
            if (a == null || _prizeOf != a) return;
            if (_prize != null) Destroy(_prize);
            if (_take != null) Destroy(_take.gameObject);
            _prize = null;
            _take = null;
            _prizeOf = null;
            _rise = -1f;
        }
    }
}
