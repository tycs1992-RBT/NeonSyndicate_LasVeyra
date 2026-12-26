using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Five more places that play only when "-lookOnly" names them: a master of each pet is unleashed in a full breach, by the
    /// buttons a player presses. Only the frames of the Unleash itself are measured, the most the game ever draws at once.
    /// </summary>
    public sealed partial class LookAutopilot
    {
        /// <summary>Here the family of a place is the number of the pet, in the order of CompanionArchetypes.Every.</summary>
        private static readonly Leg[] UnleashLegs =
        {
            new Leg("unleash_glint", 1157f, 0.3f, -560f, 0f, Kind.Unleash, 0, true), new Leg("unleash_hob", 1157f, 0.3f, -560f, 0f, Kind.Unleash, 1, true),
            new Leg("unleash_skein", 1157f, 0.3f, -560f, 0f, Kind.Unleash, 2, true), new Leg("unleash_jackal", 1157f, 0.3f, -560f, 0f, Kind.Unleash, 3, true),
            new Leg("unleash_wyvern", 1157f, 0.3f, -560f, 0f, Kind.Unleash, 4, true)
        };

        /// <summary>The crystal each of the five is born with: his hands carry the same one.</summary>
        private static readonly int[] OwnHeart = { 3, 0, 1, 1, 2 };

        private bool _bond;
        private float _breachAt, _unleashed;

        /// <summary>First the pet (it is only changed while no fight is on), then the breach, then the two buttons, then his own blows.</summary>
        private void Unleash(Leg leg, float t)
        {
            LetGo();
            BondSystem bonds = Game.Bonds;
            _measure = bonds != null && bonds.UnleashOn;
            if (bonds == null) return;
            if (_breachAt < 0f)
            {
                if (!MasterReady(bonds, CompanionArchetypes.Every[leg.Family].Archetype)) return;
                HordeSystem.DebugCap(60);
                Log.Info("Look autopilot horde: " + HordeSystem.DebugSwarm(400));
                _breachAt = t;
                return;
            }
            if (_measure) _unleashed += Time.unscaledDeltaTime;
            // Four seconds for the swarm to come near, then the buttons, again every two seconds until it stands there.
            float at = t - _breachAt - 4f, press = at < 0f || _unleashed > 0f ? 1f : at % 2f;
            if (press < 0.7f)
            {
                _aim = true;
                _bond = press > 0.2f && press < 0.35f;
                return;
            }
            Hands(leg, t);
        }

        /// <summary>True when this pet walks beside him as a master with a full bond.</summary>
        private static bool MasterReady(BondSystem bonds, string archetype)
        {
            string said;
            CompanionRecord r = bonds.FindArchetype(archetype) ?? bonds.Grant(archetype, BondIds.DefaultName(archetype), "debug");
            return r != null && bonds.SetActive(r.Uid, out said) && bonds.SetStage(r.Uid, PetStageRules.Master, out said);
        }
    }
}
