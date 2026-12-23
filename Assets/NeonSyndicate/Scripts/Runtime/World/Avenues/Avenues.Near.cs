using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What follows the player: a few real lamp lights at night, and people at a dozen scenes near home.</summary>
    public sealed partial class Avenues
    {
        private const int MostBulbs = 12;
        private const float LampReach = 70f;

        private sealed class Bulb { public Light Light; public Vector3 At; public float Now; public int Tone; public bool Wanted; }

        private struct Near1 { public Vector3 At; public float D; public int Tone; }

        private readonly List<Bulb> _bulbs = new List<Bulb>();
        private readonly Near1[] _near = new Near1[MostBulbs];
        private int _nearCount;

        /// <summary>How many real lights may burn at once.</summary>
        private static int Bulbs
        {
            get
            {
                int n = Settings.Graphics == GraphicsPreset.Low ? 0 : Settings.Graphics == GraphicsPreset.Medium ? 4 : Settings.Graphics == GraphicsPreset.High ? 8 : MostBulbs;
                return Game.CrystalCombat != null && Game.CrystalCombat.ReducedEffects ? n / 2 : n;
            }
        }

        /// <summary>Looks for the nearest lamps (a few times a second) and gives each one a light from the pool.</summary>
        private void Pick(Vector3 eye, bool high)
        {
            _nearCount = 0;
            int most = high || Game.Atmo == null || Game.Atmo.NightFactor < 0.03f || (Game.Inner != null && Game.Inner.IsInner) ? 0 : Bulbs;
            if (most > 0)
                for (int i = 0; i < _chunks.Count; i++)
                {
                    Chunk c = _chunks[i];
                    if (c.State != State.Ready || Mathf.Abs(c.Middle.x - eye.x) > LampReach + Square * 0.5f || Mathf.Abs(c.Middle.z - eye.z) > LampReach + Square * 0.5f) continue;
                    for (int s = 0; s < c.Scenes.Count; s++)
                    {
                        List<AvenueLamp> lamps = c.Scenes[s].Lamps;
                        for (int k = 0; k < lamps.Count; k++) Offer(lamps[k], (lamps[k].At - eye).sqrMagnitude, most);
                    }
                }
            for (int i = 0; i < _bulbs.Count; i++) _bulbs[i].Wanted = false;
            for (int n = 0; n < _nearCount; n++)
            {
                Bulb free = null, have = null;
                for (int i = 0; i < _bulbs.Count && have == null; i++)
                {
                    if (_bulbs[i].Now > 0f && _bulbs[i].At == _near[n].At) have = _bulbs[i];
                    else if (!_bulbs[i].Wanted && _bulbs[i].Now <= 0f && free == null) free = _bulbs[i];
                }
                if (have == null && free == null && _bulbs.Count < most) { free = new Bulb { Light = LookLifeProps.Lamp(transform, Vector3.zero, Color.white, 8f, 0f) }; free.Light.enabled = false; _bulbs.Add(free); }
                if (have == null && free != null)
                {
                    have = free;
                    have.At = _near[n].At;
                    have.Tone = _near[n].Tone;
                    have.Light.transform.position = have.At;
                    have.Light.color = have.Tone == 0 ? new Color(1f, 0.68f, 0.36f) : have.Tone == 1 ? new Color(0.66f, 0.40f, 1f) : new Color(0.30f, 0.92f, 0.86f);
                    have.Light.range = have.Tone == 0 ? 10f : 7f;
                    have.Now = 0.001f;
                }
                if (have != null) have.Wanted = true;
            }
        }

        private void Offer(AvenueLamp lamp, float d, int most)
        {
            if (d > LampReach * LampReach || (_nearCount == most && d >= _near[most - 1].D)) return;
            int at = _nearCount < most ? _nearCount++ : most - 1;
            while (at > 0 && _near[at - 1].D > d) { _near[at] = _near[at - 1]; at--; }
            _near[at] = new Near1 { At = lamp.At, D = d, Tone = lamp.Tone };
        }

        /// <summary>Fades the lights of the pool in and out, so none of them pops.</summary>
        private void Lamps()
        {
            float night = Game.Atmo != null ? Game.Atmo.NightFactor : 0f, dt = Time.deltaTime;
            for (int i = 0; i < _bulbs.Count; i++)
            {
                Bulb b = _bulbs[i];
                if (b.Now <= 0f) continue;
                b.Now = Mathf.MoveTowards(b.Now, b.Wanted ? 1f : 0f, dt * 1.6f);
                bool lit = b.Now > 0f && night > 0.02f;
                if (b.Light.enabled != lit) b.Light.enabled = lit;
                if (lit) b.Light.intensity = b.Now * night * (b.Tone == 0 ? 1.6f + 0.06f * Mathf.Sin(Time.time * 7f + b.At.x) : 1.25f);
            }
        }

        // ------------------------------------------------------------------ people

        private const int Dozen = 14;
        private const float Come = 46f, Leave = 74f;

        private static readonly string[] Seller = { "Fresh crystal from the east wall. Please do not lick it.", "Two loaves left. The masons took the rest.", "Look around. The city is wide, my table is not." };
        private static readonly string[] Mason = { "This piece goes on the north tower. If the tower lets it.", "Stone remembers every strike. So does my back.", "They build it higher every year. I only make it last." };
        private static readonly string[] Quiet = { "I light one candle for each bell we lost.", "Sit with me. The stones do not mind company.", "It is quiet here. I come before the traffic wakes." };
        private static readonly string[] Bench = { "I saw you fly past yesterday. The birds were not amused.", "I wait here every day. For what? For this.", "The lamps come on soon. That is the best part." };
        private static readonly string[] Sweeps = { "The dust comes back every night. So do I.", "Leaves, sparks, leaves again. It never ends.", "Mind the corner. I just did that one." };
        private static readonly string[] Water = { "The water is cold and clean. Mostly clean.", "My mother drew water here. The rope is newer.", "Drop a coin in. I will not tell anyone." };

        private sealed class Lively { public AvenueScene Scene; public readonly List<LookActor> People = new List<LookActor>(); public int Filled; public float Again; }

        private readonly List<Lively> _lively = new List<Lively>();
        private float _lifeNext;
        private System.Random _rand;

        /// <summary>Chooses about a dozen scenes near home where people sit and work, spread out, the same ones every time.</summary>
        private void Choose()
        {
            _rand = new System.Random(_layout.Seed + 311);
            for (int pass = 0; pass < 2 && _lively.Count < Dozen; pass++)
                for (int i = 0; i < _plan.Scenes.Count && _lively.Count < Dozen; i++)
                {
                    AvenueScene s = _plan.Scenes[i];
                    if (s.Ring != 0 || s.Seats.Count == 0 || s.Pieces.Count < 5 || !s.Standing) continue;
                    bool good = true;
                    for (int k = 0; k < _lively.Count && good; k++)
                    {
                        float d = MathUtil.FlatSqrDistance(_lively[k].Scene.At, s.At);
                        good = d > 45f * 45f && (pass > 0 || _lively[k].Scene.Kind != s.Kind || d > 160f * 160f);
                    }
                    if (!good) continue;
                    s.Lively = true;
                    _lively.Add(new Lively { Scene = s });
                }
        }

        /// <summary>True while a game is running, also behind a menu.</summary>
        internal static bool InGame { get { return Game.State != GameState.Loading && Game.State != GameState.Title; } }

        /// <summary>One small step now and then: at most one person comes or goes.</summary>
        private void Life()
        {
            if (Time.time < _lifeNext) return;
            _lifeNext = Time.time + 0.4f;
            bool may = LookPeople.Allowed && InGame && Settings.Graphics != GraphicsPreset.Low;
            Vector3 player = Game.Player != null ? Game.Player.transform.position : Vector3.zero;
            for (int i = 0; i < _lively.Count; i++)
            {
                Lively l = _lively[i];
                float d = MathUtil.FlatSqrDistance(player, l.Scene.At);
                // Somebody another system took away (a new game, a fight) comes back only after the scene was empty for a while.
                for (int k = l.People.Count - 1; k >= 0; k--) if (l.People[k] == null) { l.People.RemoveAt(k); l.Again = Time.time + 25f; }
                if (l.People.Count == 0 && l.Filled > 0 && Time.time > l.Again) l.Filled = 0;
                if (l.People.Count > 0 && (!may || d > Leave * Leave))
                {
                    for (int k = 0; k < l.People.Count; k++) LookPeople.Remove(l.People[k]);
                    l.People.Clear();
                    l.Filled = 0;
                    return;
                }
                // The court, the Strip and the roads keep room for their own people.
                if (!may || d > Come * Come || Time.time < l.Again || l.Filled >= Mathf.Min(2, l.Scene.Seats.Count) || LookPeople.Room < 4) continue;
                Come1(l);
                return;
            }
        }

        private void Come1(Lively l)
        {
            AvenueSeat seat = l.Scene.Seats[l.Filled];
            Vector3 at = new Vector3(seat.At.x, l.Scene.At.y, seat.At.z);
            string who = "Neighbour";
            string[] lines = Bench;
            bool old = _rand.NextDouble() < 0.3;
            switch (l.Scene.Kind)
            {
                case AvenueKind.Market: who = "Trader"; lines = Seller; break;
                case AvenueKind.MasonYard: who = "Mason"; lines = Mason; break;
                case AvenueKind.Prayer: who = "Candle keeper"; lines = Quiet; old = true; break;
                case AvenueKind.Well: who = "Water carrier"; lines = Water; break;
                default: if (seat.Job == LookJob.Sweep) { who = "Sweeper"; lines = Sweeps; old = true; } break;
            }
            LookActor a = LookPeople.Spawn(seat.Job, at, seat.Yaw, old ? Appearance.Elder(_rand) : BodyFactory.CivilianLook(_rand), who, lines, seat.Tool, seat.Height);
            if (a == null) { l.Again = Time.time + 20f; return; }
            l.People.Add(a);
            l.Filled++;
            if (l.People.Count == 2 && l.People[0] != null)
            {
                LookActor first = l.People[0];
                first.Watches = a.Watches = true;
                first.Watch = a.Spot + Vector3.up * 1.2f;
                a.Watch = first.Spot + Vector3.up * 1.2f;
            }
        }
    }
}
