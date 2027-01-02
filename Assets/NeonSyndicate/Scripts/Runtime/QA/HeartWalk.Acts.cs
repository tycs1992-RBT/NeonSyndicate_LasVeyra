using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>Acts 3 and 4 of the battle's test player: the two bonded pairs, and the Titan in its three phases.</summary>
    public sealed partial class HeartWalk
    {
        // ================================================================== act 3

        private void Wardens(PlayerController p, HeartRun r, HeartfallSystem s)
        {
            Vector3 me = p.transform.position, c = r.Site.Centre;
            if (p.Mounted)
            {
                Dismount(p);
                return;
            }
            WardenPair w = s.PairNow;
            int near = r.Swarm != null ? r.Swarm.Nearest(me, 12f) : -1;
            if (w == null || !w.Fights)
            {
                _does = "waits for a pair";
                if (near >= 0) Crowd(p, r, near, null, r.Site.At(180f, 20f));
                else if (MathUtil.FlatDistance(me, c) > 26f) { _go = c - me; _look = c + Vector3.up * 2f; }
                else if (w != null && w.Man != null) _look = w.Man.ChestPosition;
                return;
            }
            bool open = r.Book.PairOpen(w.Number);
            CharacterBase man = w.Man, beast = w.Beast, aim = man;
            if (!w.IsOneBody && beast != null)
            {
                bool manUp = man != null && !w.ManDown, beastUp = !w.BeastDown;
                if (!manUp) aim = beast;
                else if (beastUp)
                {
                    float a = man.Health.Health / Mathf.Max(1f, man.Health.MaxHealth), b = beast.Health.Health / Mathf.Max(1f, beast.Health.MaxHealth);
                    // The third pair has to fall together, so he keeps both even. Of the others he takes the one that is near.
                    aim = w.Number == 2 && _good ? (b > a + 0.06f ? beast : man) : MathUtil.FlatSqrDistance(beast.transform.position, me) < MathUtil.FlatSqrDistance(man.transform.position, me) * 0.6f ? beast : man;
                }
            }
            if (aim == null) return;
            Vector3 x, y;
            if (_good && !open && w.Number == 1 && w.ThreadAt(out x, out y) && Cut(p, x, y)) return;
            Vector3 at = aim.ChestPosition;
            float far = MathUtil.FlatDistance(at, me);
            if (near >= 0 && far > 7f && (r.Swarm.At(near) - me).magnitude < 3.5f)
            {
                _does = "clears the stragglers";
                Crowd(p, r, near, null, me);
                return;
            }
            _does = open ? "strikes the open pair" : "fights a pair";
            _look = at;
            if (_good && Great(open && far < 14f)) return;
            if (_good && open && w.Number != 1 && Link(far < 9f)) { }
            if (far > 2.4f) _go = at - me;
            _run = far > 11f;
            if (at.y - me.y > 3.6f && far < 4f)
            {
                // It hovers over him: palms, from a step back.
                _go = me - at;
                far = 5f;
            }
            Hands(far);
        }

        /// <summary>Stands beside the thread and opens the Link, so that the pet lands on its far side and the line goes through it.</summary>
        private bool Cut(PlayerController p, Vector3 a, Vector3 b)
        {
            BondSystem bond = Game.Bonds;
            if (!bond.LineOn && (!bond.LineReady || bond.LinkMeter < 0.25f)) return false;
            Vector3 me = p.transform.position, mid = (a + b) * 0.5f, along = MathUtil.Flat(b - a);
            if (along.sqrMagnitude < 1f) return false;
            Vector3 across = MathUtil.RightOf(along.normalized);
            if (Vector3.Dot(me - mid, across) < 0f) across = -across;
            Vector3 stand = mid + across * 4.5f;
            _look = mid;
            if (bond.LineOn)
            {
                _does = "draws the line through the thread";
                Transform pet = bond.ActiveBody;
                if (pet != null && Vector3.Dot(pet.position - mid, across) > 0f) stand = mid - across * 3f;
                _go = stand - me;
                if (MathUtil.Flat(_go).magnitude < 0.8f) _go = Vector3.zero;
                return true;
            }
            _does = "goes beside the thread";
            float far = MathUtil.FlatDistance(me, stand);
            if (far > 2.2f)
            {
                _go = stand - me;
                _run = far > 6f;
            }
            else if (_linkAt < _now) Link(true, 0.25f);
            return true;
        }

        // ================================================================== act 4

        private void Titan(PlayerController p, HeartRun r, HeartfallSystem s)
        {
            TitanFight t = s.TitanNow;
            HeartfallBook b = r.Book;
            Vector3 me = p.transform.position, c = r.Site.Centre;
            if (t == null || b.Shift > 0f && b.Phase == 1)
            {
                _does = "waits for the Titan";
                _look = c + Vector3.up * 9f;
                float away = MathUtil.FlatDistance(me, c);
                if (!p.Mounted && _good) { Ride(p); return; }
                if (away < 30f) _go = me - c;
                else if (away > 46f) _go = c - me;
                return;
            }
            if (!_good)
            {
                // The poor plan: to its feet, and swing.
                if (p.Mounted) { Dismount(p); return; }
                CharacterBase knee = t.PartAt(TitanPart.KneeL) ?? t.PartAt(TitanPart.KneeR) ?? t.PartAt(TitanPart.Chest);
                Vector3 to = b.HeartIsOpen ? t.HeartAt : knee != null ? knee.ChestPosition : t.HeartAt;
                _does = "swings at its feet";
                _look = to;
                float d = MathUtil.FlatDistance(to, me);
                if (d > 2.6f) _go = to - me;
                Hands(Mathf.Min(d, 2.5f));
                return;
            }
            if (b.Phase == 1) TitanHigh(p, r, t);
            else if (b.Phase == 2) TitanStrings(p, r, t);
            else TitanRace(p, r, t);
        }

        /// <summary>Phase 1: in the saddle, round its head and shoulders.</summary>
        private void TitanHigh(PlayerController p, HeartRun r, TitanFight t)
        {
            CharacterBase part = t.AimFor(0);
            Vector3 me = p.transform.position, at = part != null ? part.ChestPosition : t.CrownAt;
            if (!p.Mounted)
            {
                _does = "gets on the pet";
                if (Ride(p)) return;
                if (Game.Bonds.WhyNoRide().Length == 0) return;
                // The pet is down: he keeps out of reach, throws light at what he can hit, and waits for it.
                _does = "waits for the pet";
                _look = at;
                float away = MathUtil.FlatDistance(me, t.Feet);
                if (away < 14f) _go = me - t.Feet;
                else if (away > 20f) _go = t.Feet - me;
                Hands(Mathf.Clamp((at - me).magnitude, 4f, 14f));
                return;
            }
            _does = "strikes its crown from the air";
            // On the side where the part is, a little above it.
            Vector3 outward = MathUtil.Flat(at - t.Feet);
            if (outward.sqrMagnitude < 1f) outward = MathUtil.Flat(me - t.Feet);
            outward.Normalize();
            if (Vector3.Dot(MathUtil.Flat(me - t.Feet).normalized, outward) < 0.1f)
            {
                Fly(p, Round(t.Feet, me, at + outward * 13f, 22f), false);
                return;
            }
            Strike(p, at, 9f, false);
        }

        /// <summary>Phase 2: on foot, the Link cuts the strings, then everything into the open heart.</summary>
        private void TitanStrings(PlayerController p, HeartRun r, TitanFight t)
        {
            HeartfallBook b = r.Book;
            BondSystem bond = Game.Bonds;
            Vector3 me = p.transform.position;
            if (b.HeartIsOpen)
            {
                ToHeart(p, t, 5.5f);
                return;
            }
            if (p.Mounted)
            {
                Dismount(p);
                return;
            }
            int k = -1;
            float best = 9999f;
            Vector3 foot, tie = Vector3.zero;
            for (int i = 0; i < 8; i++)
            {
                if (!t.TieAt(i, out foot)) continue;
                float d = MathUtil.FlatDistance(foot, me);
                if (d >= best) continue;
                best = d;
                k = i;
                tie = foot;
            }
            if (k >= 0 && (bond.LineOn || bond.LineReady && bond.LinkMeter >= 0.25f))
            {
                _look = tie + Vector3.up * 1.5f;
                Transform pet = bond.ActiveBody;
                if (bond.LineOn && pet != null)
                {
                    _does = "lays the line over a string";
                    Vector3 way = MathUtil.Flat(tie - pet.position);
                    if (way.sqrMagnitude < 0.5f) way = MathUtil.Flat(tie - t.Feet);
                    Vector3 stand = tie + way.normalized * 3.5f;
                    _go = stand - me;
                    if (MathUtil.Flat(_go).magnitude < 0.6f) _go = Vector3.zero;
                    return;
                }
                _does = "goes to a string";
                Vector3 outside = tie + MathUtil.Flat(tie - t.Feet).normalized * 3.5f;
                float far = MathUtil.FlatDistance(me, outside);
                if (far > 1.8f)
                {
                    _go = outside - me;
                    _run = far > 6f;
                }
                else Link(true, 0.25f);
                return;
            }
            // No Link now: palms at a part that still stands, which also fills the bar.
            CharacterBase part = t.AimFor(0);
            Vector3 at = part != null ? part.ChestPosition : t.HeartAt;
            _does = "fills the bar";
            _look = at;
            float gap = MathUtil.FlatDistance(at, me);
            int near = r.Swarm != null ? r.Swarm.Nearest(me, 9f) : -1;
            if (near >= 0)
            {
                Crowd(p, r, near, null, me);
                return;
            }
            if (gap > 11f) _go = at - me;
            else if (gap < 6f) _go = me - at;
            Hands(Mathf.Clamp(gap, 4f, 14f));
        }

        /// <summary>Phase 3: one being, and everything into the heart before it is called home.</summary>
        private void TitanRace(PlayerController p, HeartRun r, TitanFight t)
        {
            BondSystem bond = Game.Bonds;
            if (!bond.Whole && bond.OneReady && !bond.LineOn && _now >= _oneAt && _now >= _busy)
            {
                if (p.Mounted && p.MountAir) { _sink = true; _does = "comes down to become one"; return; }
                _does = "becomes one";
                _hold[Keys.Shoulder] = _now + 1.1f;
                _oneAt = _now + 2.2f;
                _busy = _now + 1.2f;
                _ones++;
                return;
            }
            if (p.Mounted) { Dismount(p); return; }
            ToHeart(p, t, bond.Whole ? 4.5f : 5.5f);
        }

        /// <summary>Everything he has, into the heart.</summary>
        private void ToHeart(PlayerController p, TitanFight t, float keep)
        {
            Vector3 me = p.transform.position, at = t.HeartAt;
            float far = MathUtil.FlatDistance(at, me);
            if (p.Mounted)
            {
                _does = "bites at the heart";
                Strike(p, at, 8f, false);
                return;
            }
            _does = Game.Bonds.Whole ? "strikes the heart as one" : "strikes the heart";
            _look = at;
            if (far > keep) _go = at - me;
            else if (far < keep - 2f) _go = me - at;
            _run = far > 14f;
            if (Great(far < 15f)) return;
            Hands(at.y - me.y > 3.5f || far > 3f ? Mathf.Clamp(far, 4f, 14f) : far);
        }
    }
}
