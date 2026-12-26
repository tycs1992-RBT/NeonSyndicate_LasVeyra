using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Four more places that play only when "-lookOnly" names them, all in a full breach: he rides a master through it, on the
    /// ground and in the air, and he is one with a master and fights with his hands. Only the frames in the saddle or as one
    /// are measured.
    /// </summary>
    public sealed partial class LookAutopilot
    {
        /// <summary>Here too the family of a place is the number of the pet.</summary>
        private static readonly Leg[] PetLegs =
        {
            new Leg("ride_hob", 1157f, 0.3f, -560f, 0f, Kind.Ride, 1, false), new Leg("ride_wyvern", 1157f, 0.3f, -560f, 0f, Kind.Ride, 4, false),
            new Leg("one_glint", 1157f, 0.3f, -560f, 0f, Kind.One, 0, true), new Leg("one_jackal", 1157f, 0.3f, -560f, 0f, Kind.One, 3, true)
        };

        /// <summary>First the pet (it is only changed while no fight is on), then the breach. True as soon as both are there.</summary>
        private bool PetAndBreach(Leg leg, float t)
        {
            BondSystem bonds = Game.Bonds;
            if (bonds == null) return false;
            if (_breachAt >= 0f) return t - _breachAt > 1.5f;
            if (!MasterReady(bonds, CompanionArchetypes.Every[leg.Family].Archetype)) return false;
            HordeSystem.DebugCap(60);
            Log.Info("Look autopilot horde: " + HordeSystem.DebugSwarm(400));
            _breachAt = t;
            return false;
        }

        /// <summary>Nine seconds that come again: a gallop in a wide ring with bites, its breath, then up into the air and down in a dive.</summary>
        private void Ride(Leg leg, float t)
        {
            LetGo();
            PlayerController pl = Game.Player;
            _measure = pl.InSaddle;
            if (!PetAndBreach(leg, t)) return;
            if (!pl.Mounted)
            {
                if (Time.frameCount % 20 == 0) Game.Bonds.RideNow();
                return;
            }
            if (!pl.InSaddle) return;
            CountSwarm();
            _unleashed += Time.unscaledDeltaTime;
            float at = _unleashed % 9f;
            _move = Vector2.up;
            _turn = new Vector2(0.3f, 0f);
            _run = at < 3.5f;
            if (at < 3.5f) _light = at % 0.6f < 0.1f;
            else if (at < 5f) _fire = 1f;
            else if (at < 6.6f) _jump = true;
            else if (at > 7f && at < 8f) _fire = 1f;
        }

        /// <summary>He is one with his pet: clap, pound and beam as in any breach, and every seven seconds the pet strikes out of him.</summary>
        private void AsOne(Leg leg, float t)
        {
            LetGo();
            BondSystem bonds = Game.Bonds;
            _measure = bonds != null && bonds.Whole;
            if (!PetAndBreach(leg, t)) return;
            if (!bonds.Whole)
            {
                if (Time.frameCount % 20 == 0) bonds.OneNow(true);
                return;
            }
            _unleashed += Time.unscaledDeltaTime;
            Hands(leg, t);
            // The palms held together with that button would call the Unleash instead.
            float at = _unleashed % 7f;
            if (at > 0.8f && at < 1.5f) _aim = false;
            _bond = at > 1f && at < 1.1f;
        }

        private void CountSwarm()
        {
            HordeSwarm swarm = HordeSwarm.Instance;
            if (swarm == null) return;
            _alive += swarm.Alive;
            _aliveFrames++;
        }

        /// <summary>After such a place he stands on his own feet again, in his own body.</summary>
        private static void ApartAgain()
        {
            if (Game.Player != null) Game.Player.DropMount();
            if (Game.Bonds != null) Game.Bonds.DropOneBody();
        }
    }
}
