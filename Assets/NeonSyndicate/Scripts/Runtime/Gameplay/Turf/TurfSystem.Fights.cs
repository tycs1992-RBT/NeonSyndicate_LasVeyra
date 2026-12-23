using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Starts turf fights: one at a time, at least six real minutes apart, 75 to 235 m from the player, at a free street
    /// corner in a land that somebody can push now. The result goes into the book.
    /// </summary>
    public sealed partial class TurfSystem
    {
        private const float FirstFight = TurfFightRules.First, TryAgain = 11f;

        private readonly List<Vector3> _corners = new List<Vector3>();
        private readonly System.Random _dice = new System.Random();
        private TurfFight _fight;
        private float _fightWait = FirstFight;

        /// <summary>True while a turf fight is announced or runs.</summary>
        public static bool FightOn { get { return Instance != null && Instance._fight != null; } }

        /// <summary>WantedSystem: this shot or this victim belongs to a running turf fight, so it is no crime.</summary>
        public static bool GangWar(Vector3 at, GameObject victim)
        {
            return FightOn && Instance._fight.Covers(at, victim);
        }

        private void TickFight(float dt, bool waits)
        {
            if (_fight != null)
            {
                _fight.Tick(dt, waits);
                if (!_fight.Over) return;
                _fight = null;
                _fightWait = TurfFightRules.Gap;
                return;
            }
            if (waits) return;
            _fightWait -= dt;
            if (_fightWait > 0f) return;
            _fightWait = TryAgain;
            StartFight(false, false);
        }

        /// <summary>Tries to start one near the player. Null when it began, or else why not.</summary>
        private string StartFight(bool forced, bool mine)
        {
            Vector3 here = Game.PlayerPosition;
            if (_fight != null) return "A turf fight is on already.";
            if (NoStreet(here)) return "Not in the street.";
            if (TurfPlaces.OtherFight()) return "The war has something on in the streets.";
            if (!forced && (CombatDirector.InCombat || (Game.Wanted != null && Game.Wanted.Stars > 1))) return "The player is busy.";
            TurfPlaces.Find(_dice, here, forced ? 45f : TurfFightRules.Near, TurfFightRules.Far, 6, _corners);
            // The player's own land comes first when somebody is there. While one of his lands is in danger no other fight
            // starts, so that one is free for him.
            bool danger = !forced && OwnLandInDanger();
            for (int pass = 0; pass < (danger ? 1 : 2); pass++)
                for (int i = 0; i < _corners.Count; i++)
                {
                    int land = TurfMap.LandAt(_corners[i]), pusher, defender;
                    if (forced && mine) { Book.Give(land, TurfRules.Player, 60f); Book.Rush(land, null); }
                    if ((Book.Owner(land) == TurfRules.Player) != (pass == 0)) continue;
                    if (!Book.Stage(land, out pusher, out defender, _events)) continue;
                    // The fight says it itself.
                    _events.Clear();
                    _fight = new TurfFight(this, land, _corners[i], pusher, defender);
                    return null;
                }
            return _corners.Count == 0 ? "No free street corner in reach." : "Nobody can push here now.";
        }

        private bool OwnLandInDanger()
        {
            for (int i = 0; i < Book.Count; i++) if (Book.State(i).Owner == TurfRules.Player && Book.State(i).Phase != TurfPhase.Quiet) return true;
            return false;
        }

        /// <summary>A turf fight ended: the winner gets the land, or the push is broken.</summary>
        public void FightDone(int land, int winner, bool byPlayer)
        {
            Book.Hour = CrystalWarSystem.NowHours;
            Book.Settle(land, winner, byPlayer, _events);
            Announce();
        }

        private void EndFight()
        {
            if (_fight != null) _fight.End(false);
            _fight = null;
        }
    }
}
