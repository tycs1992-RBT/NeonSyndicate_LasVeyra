using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>Somebody or something a swarm may hunt in a great battle: a fighter, or an anchor in the ground.</summary>
    public sealed class SwarmPrey
    {
        public CharacterBase Body;
        /// <summary>A thing that stands still; the small enemies come for it on purpose and turn to fighters near them.</summary>
        public bool Thing;
        /// <summary>How wide it is, and how many bite at once.</summary>
        public float Wide;
        public int Bites = 3;
        /// <summary>False while nobody may hunt it (a fighter who is down, an anchor that broke).</summary>
        public bool Stands = true;
        internal float NextBite;
        internal bool Open { get { return Stands && Body != null && !Body.IsDead; } }
    }

    // Whom each of them hunts. In a breach there is only him; a great battle fills Preys with its fighters and its anchors before Begin.
    public sealed partial class HordeSwarm
    {
        private const float TurnsNear = 7f, LosesAt = 13f;

        /// <summary>What may be hunted. Empty: only he. Fill it before Begin and clear it after Clear.</summary>
        public readonly List<SwarmPrey> Preys = new List<SwarmPrey>(8);

        /// <summary>Who struck the last one that fell by a blow (the events of Fallen come right after it is set).</summary>
        public GameObject FelledBy { get; private set; }

        /// <summary>How wide the prey of the one that thinks now is.</summary>
        private float _wide;

        private CharacterBase PreyOf(int i, PlayerController hero)
        {
            _wide = 0f;
            if (Preys.Count == 0) return hero;
            int k = _mind[i].Prey;
            bool lost = k < 0 || k >= Preys.Count || !Preys[k].Open;
            if (lost || Time.time >= _mind[i].ThinkAt)
            {
                _mind[i].ThinkAt = Time.time + 0.8f + 0.05f * (i & 7);
                k = Choose(i, lost ? -1 : k);
                _mind[i].Prey = k;
            }
            if (k < 0) return hero;
            _wide = Preys[k].Wide;
            return Preys[k].Body;
        }

        /// <summary>
        /// One that came for an anchor keeps to it, but two of five turn to a fighter who stands close, until he is far again.
        /// Who has nobody takes the nearest fighter, then the nearest thing.
        /// </summary>
        private int Choose(int i, int now)
        {
            Vector3 at = Agents[i].Pos;
            int man = -1, thing = -1;
            float manFar = float.MaxValue, thingFar = float.MaxValue;
            for (int k = 0; k < Preys.Count; k++)
            {
                if (!Preys[k].Open) continue;
                Vector3 d = Preys[k].Body.transform.position - at;
                if (Preys[k].Thing)
                {
                    d.y = 0f;
                    float far = d.sqrMagnitude;
                    if (far < thingFar) { thingFar = far; thing = k; }
                }
                else
                {
                    // Nobody on the ground reaches a fighter in the air.
                    float far = d.x * d.x + d.z * d.z + Mathf.Max(0f, Mathf.Abs(d.y) - 2f) * 60f;
                    if (far < manFar) { manFar = far; man = k; }
                }
            }
            if (now >= 0 && Preys[now].Thing) return man >= 0 && (i * 7 + _tier) % 5 < 2 && manFar < TurnsNear * TurnsNear ? man : now;
            if (now >= 0 && now != man && (Preys[now].Body.transform.position - at).sqrMagnitude < LosesAt * LosesAt) return now;
            if (now >= 0 && thing >= 0 && manFar > LosesAt * LosesAt) return thing;
            return man >= 0 ? man : thing;
        }

        /// <summary>Who strikes one of them has it on his neck.</summary>
        private void TurnTo(int i, GameObject by)
        {
            if (Preys.Count == 0 || by == null) return;
            for (int k = 0; k < Preys.Count; k++)
                if (!Preys[k].Thing && Preys[k].Open && Preys[k].Body.gameObject == by)
                {
                    _mind[i].Prey = k;
                    _mind[i].ThinkAt = Time.time + 2.5f;
                    return;
                }
        }

        private Vector3 RingAt(Vector3 him, int i, int kind)
        {
            Vector3 at = SwarmRules.RingPoint(him, i, kind, _clock);
            return _wide > 0f ? at + (at - him).normalized * _wide : at;
        }

        private bool MayBite(int i, float now)
        {
            if (Preys.Count == 0) return now >= _nextBite && Attacking(false) < SwarmRules.BitesAtOnce(_tier);
            int k = _mind[i].Prey;
            if (k < 0 || k >= Preys.Count) return false;
            if (now < Preys[k].NextBite) return false;
            int n = 0;
            for (int j = 0; j < Most; j++) if (_alive[j] && _mind[j].Prey == k && (_mind[j].Deed == SwarmDeed.Wind || _mind[j].Deed == SwarmDeed.Leap)) n++;
            return n < Preys[k].Bites;
        }

        private void TakesBite(int i, float now)
        {
            _nextBite = now + SwarmRules.BetweenBites(_tier);
            int k = _mind[i].Prey;
            if (Preys.Count > 0 && k >= 0 && k < Preys.Count) Preys[k].NextBite = now + SwarmRules.BetweenBites(_tier) * (Preys[k].Thing ? 0.7f : 1f);
        }

        /// <summary>Everybody within a ring breaks at once, from the middle outward. How many.</summary>
        internal int BreakWithin(Vector3 at, float reach, float wave)
        {
            int n = 0;
            for (int i = 0; i < Most; i++)
            {
                if (!_alive[i]) continue;
                Vector3 d = Agents[i].Pos - at;
                d.y = 0f;
                float far = d.magnitude;
                if (far > reach || far > wave) continue;
                Harm(i, 99999f, (WarFamily)Agents[i].Kind, d, 5f, true);
                n++;
            }
            return n;
        }

        /// <summary>How many live within a reach of a point.</summary>
        internal int Near(Vector3 at, float reach)
        {
            int n = 0;
            for (int i = 0; i < Most; i++) if (_alive[i] && MathUtil.FlatDistance(Agents[i].Pos, at) < reach) n++;
            return n;
        }

        /// <summary>The middle of one that lives.</summary>
        internal Vector3 At(int i) { return Middle(i); }
        internal bool Lives(int i) { return i >= 0 && i < Most && _alive[i]; }
        internal Creature BodyOf(int i) { return _body[i]; }
    }
}
