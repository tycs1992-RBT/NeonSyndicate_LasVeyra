using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What two fighters of one battle do together: a mark of one that another sets off (a shared Fusion), one line of light
    /// held between two gauntlets, and two great attacks that join into one greater attack. It asks for fighters only, so it is
    /// the same for an Echo and for a friend.
    /// </summary>
    internal sealed class HeartTeam
    {
        private struct Sign
        {
            public int Fighter;
            public WarFamily Family;
            public float At;
        }

        private readonly HeartRun _run;
        private readonly HeartTally _tally;
        private readonly Dictionary<int, Sign> _signs = new Dictionary<int, Sign>(64);
        private readonly Dictionary<int, float> _cutAt = new Dictionary<int, float>(64);
        private readonly float[] _setAt = new float[HeartfallRules.MostFighters];
        private readonly float[] _greatAt = new float[HeartfallRules.MostFighters];
        private readonly float[] _charge = new float[HeartfallRules.MostFighters];
        private readonly List<CharacterBase> _near = new List<CharacterBase>(32);
        private bool _ownHand, _heroGreat, _toldJoin;
        private int _partner = -1;
        private float _lineT, _lineTick, _joinAt = -1f, _answerAt = -1f;
        private int _joinA, _joinB, _answerBy;
        private Vector3 _joinSpot;
        private CharacterBase _joinAim;

        public int Shared { get; private set; }
        public int Joined { get; private set; }
        /// <summary>How often a friend took his other hand, and how many the line between the two cut.</summary>
        public int Hands { get; private set; }
        public int HandCuts { get; private set; }

        public HeartTeam(HeartRun run, HeartTally tally)
        {
            _run = run;
            _tally = tally;
            for (int i = 0; i < _greatAt.Length; i++) { _greatAt[i] = -99f; _charge[i] = i == 0 ? 0f : 0.35f; }
            BattleHooks.SetOff += OnSetOff;
        }

        public void Leave() { BattleHooks.SetOff -= OnSetOff; }

        /// <summary>How ready an Echo is for a great attack (0 to 1).</summary>
        public float Charge(int fighter) { return fighter > 0 && fighter < _charge.Length ? _charge[fighter] : 0f; }

        // ------------------------------------------------------------------ a mark of one, set off by another

        /// <summary>A fighter of the PC put his mark on somebody.</summary>
        public void Marks(BattleFighter f, CharacterBase who)
        {
            if (who == null) return;
            if (_signs.Count > 240) _signs.Clear();
            _signs[who.GetInstanceID()] = new Sign { Fighter = f.Index, Family = f.Family, At = Time.time };
        }

        private int OwnerOf(CharacterBase who, WarFamily family)
        {
            Sign s;
            BattleFighter me = _run.Party.Mine;
            return _signs.TryGetValue(who.GetInstanceID(), out s) && s.Family == family && Time.time - s.At < 12f ? s.Fighter : me != null ? me.Index : 0;
        }

        /// <summary>A blow of a fighter the PC plays is about to land: a mark that somebody else left goes off with it.</summary>
        public void Blow(BattleFighter f, CharacterBase who, WarFamily family, float amount, GameObject source)
        {
            if (f.Index > 0 && f.Index < _charge.Length) _charge[f.Index] = Mathf.Min(1f, _charge[f.Index] + amount * HeartfallRules.EchoCharge);
            if (who == null || who.IsDead || Time.time < _setAt[f.Index]) return;
            WarFamily mark;
            if (!MarkFusionRules.FamilyOf(ResonanceSystem.StateOf(who), out mark)) return;
            int owner = OwnerOf(who, mark);
            if (owner == f.Index) return;
            _setAt[f.Index] = Time.time + HeartfallRules.SharedRest;
            _ownHand = true;
            bool went;
            try { went = ResonanceSystem.SetOff(who, family, Mathf.Max(30f, amount) * HeartfallRules.SharedFusion, source, BattleSource.Pet); }
            finally { _ownHand = false; }
            if (went) Together(owner, f.Index, who, mark != family);
        }

        /// <summary>He set a mark off: when an Echo had left it, that is a Fusion of two.</summary>
        private void OnSetOff(CharacterBase who, WarFamily mark, WarFamily by, BattleSource how)
        {
            BattleFighter me = _run.Party.Mine;
            if (_ownHand || who == null || me == null) return;
            int owner = OwnerOf(who, mark);
            if (owner == me.Index || owner >= _run.Party.Count) return;
            if (!who.IsDead)
            {
                DamageInfo more = DamageInfo.Make(60f * (HeartfallRules.SharedFusion - 1f) * 2f, who.ChestPosition, who.transform.position - me.Feet, me.Body.gameObject, DamageType.Power);
                more.HasFamily = true;
                more.Family = by;
                who.Health.TakeDamage(more);
            }
            Together(owner, me.Index, who, mark != by);
        }

        private void Together(int owner, int by, CharacterBase who, bool fusion)
        {
            Shared++;
            BattleFighter a = _run.Party[owner], b = _run.Party[by];
            a.FillBar(HeartfallRules.SharedBar);
            b.FillBar(HeartfallRules.SharedBar);
            HeartFx.Joined(a.Middle, b.Middle, a.Family, b.Family);
            _signs.Remove(who.GetInstanceID());
            if (!a.Mine && !b.Mine) return;
            _tally.Best((a.Mine ? a : b).Index, 12f, "a Fusion together with " + (a.Mine ? b : a).Name);
            if (Game.Hud != null) Game.Hud.CombatText((fusion ? "SHARED FUSION WITH " : "SHARED OVERTONE WITH ") + (a.Mine ? b : a).Name.ToUpperInvariant(), CrystalUi.Family((a.Mine ? b : a).Family));
            MoveBook.Teach("heart.fusion");
        }

        // ------------------------------------------------------------------ one line between two gauntlets

        /// <summary>The line between two fighters while it is held.</summary>
        public bool Line(out Vector3 a, out Vector3 b)
        {
            BattleFighter me = _run.Party.Mine;
            a = b = Vector3.zero;
            if (me == null || _partner < 0 || _lineT < 0.3f) return false;
            a = Palm(me);
            b = Palm(_run.Party[_partner]);
            return true;
        }

        /// <summary>Who holds the other end, or -1.</summary>
        public int Partner { get { return _partner; } }

        private static Vector3 Palm(BattleFighter f)
        {
            HumanoidRig r = f.Body != null ? f.Body.Rig : null;
            return r != null && r.HandL != null ? r.HandL.position : f.Middle;
        }

        /// <summary>He holds his Link and a friend stands near: the friend takes his other hand, and the line has a second half.</summary>
        private void TickLine(float dt)
        {
            BattleFighter me = _run.Party.Mine;
            Vector3 a, b;
            bool holds = me != null && me.Here && _run.Book.IsUp(me.Index) && me.Line(out a, out b);
            if (!holds)
            {
                if (_partner >= 0) EndLine();
                return;
            }
            if (_partner < 0)
            {
                float best = HeartfallRules.JoinFrom * HeartfallRules.JoinFrom;
                for (int i = 0; i < _run.Party.Count; i++)
                {
                    BattleFighter f = _run.Party[i];
                    if (f.Mine || !f.Here || !_run.Book.IsUp(i)) continue;
                    float d = (f.Middle - me.Middle).sqrMagnitude;
                    if (d < best) { best = d; _partner = i; }
                }
                if (_partner < 0) return;
                _lineT = 0f;
                _lineTick = 0f;
                _cutAt.Clear();
                Hands++;
                BattleFighter p = _run.Party[_partner];
                BondLineFx.Begin(Palm(me), Palm(p), me.Family, p.Family, 0.3f);
                BattleSounds.Play(BattleSounds.Clip.Beam, p.Family, p.Middle, 0.7f, 1.2f);
                if (Game.Hud != null) Game.Hud.CombatText(p.Name.ToUpperInvariant() + " TAKES YOUR HAND", CrystalUi.Family(p.Family));
                MoveBook.Teach("heart.hands");
            }
            BattleFighter with = _run.Party[_partner];
            if (!with.Here || !_run.Book.IsUp(_partner) || (with.Middle - me.Middle).sqrMagnitude > HeartfallRules.JoinTo * HeartfallRules.JoinTo) { EndLine(); return; }
            _lineT += dt;
            Vector3 from = Palm(me), to = Palm(with);
            BondLineFx.Draw(5, from, to, me.Family, with.Family, Mathf.Clamp01(_lineT / 0.3f), 0f);
            _lineTick -= dt;
            if (_lineTick > 0f || _lineT < 0.3f) return;
            _lineTick = 0.1f;
            CutAlong(me, from, to);
        }

        private void EndLine()
        {
            BattleFighter me = _run.Party.Mine;
            if (_partner >= 0 && _partner < _run.Party.Count && me != null && me.Body != null && _run.Party[_partner].Body != null) BondLineFx.End(Palm(me), Palm(_run.Party[_partner]), _run.Party[_partner].Family, 0.4f);
            _partner = -1;
            _lineT = 0f;
        }

        private void CutAlong(BattleFighter me, Vector3 a, Vector3 b)
        {
            Vector3 dir = b - a;
            float len = dir.magnitude;
            if (len < 1f) return;
            dir /= len;
            _near.Clear();
            _near.AddRange(LootCombat.FoesAround((a + b) * 0.5f, len * 0.5f + 1.5f, me.Body.gameObject));
            int shown = 0;
            for (int i = 0; i < _near.Count; i++)
            {
                CharacterBase c = _near[i];
                if (c == null || c.IsDead || c.NeverHarmed || _run.Party.Of(c.gameObject) != null) continue;
                Vector3 p = c.ChestPosition;
                float along = Mathf.Clamp(Vector3.Dot(p - a, dir), 0f, len), wide = Mathf.Max(0.7f, c.BodyRadius) + 0.35f;
                if ((a + dir * along - p).sqrMagnitude > wide * wide) continue;
                float last;
                int id = c.GetInstanceID();
                if (_cutAt.TryGetValue(id, out last) && Time.time - last < 0.8f) continue;
                _cutAt[id] = Time.time;
                DamageInfo cut = DamageInfo.Make(HeartfallRules.JoinCut, p - dir * 0.2f, Vector3.Cross(dir, Vector3.up), me.Body.gameObject, DamageType.Power);
                cut.HasFamily = true;
                cut.Family = _run.Party[_partner].Family;
                cut.Force = 2f;
                c.Health.TakeDamage(cut);
                HandCuts++;
                if (shown++ < 4) BondLineFx.Cut(a + dir * along, dir, _run.Party[_partner].Family, 0.8f);
            }
        }

        // ------------------------------------------------------------------ two great attacks that join

        /// <summary>A fighter let the great attack go. A second one within three seconds joins it.</summary>
        public void Unleashed(int fighter, Vector3 at, CharacterBase aim)
        {
            _greatAt[fighter] = Time.time;
            for (int i = 0; i < _run.Party.Count; i++)
            {
                if (i == fighter || !HeartfallRules.Joins(_greatAt[i], _greatAt[fighter])) continue;
                _joinA = i;
                _joinB = fighter;
                _joinSpot = at;
                _joinAim = aim;
                _joinAt = Time.time + 0.9f;
                _greatAt[i] = _greatAt[fighter] = -99f;
                Call(i, fighter);
                return;
            }
        }

        private void Call(int a, int b)
        {
            BattleFighter x = _run.Party[a], y = _run.Party[b];
            if (x.Mine || y.Mine) PetTitle.Show("TWO AS ONE", x.Name.ToUpperInvariant() + " AND " + y.Name.ToUpperInvariant(), CrystalUi.Family((x.Mine ? y : x).Family), 1.9f, false);
            BattleSounds.Play(BattleSounds.Clip.Charge, y.Family, y.Middle, 1f, 0.8f);
            CombatDirector.Slow(0.45f, 0.5f);
            HeartFx.AnchorSong(x.Feet, 8f);
            HeartFx.AnchorSong(y.Feet, 8f);
        }

        private void TickGreat(float dt)
        {
            BattleFighter me = _run.Party.Mine;
            if (me == null) return;
            bool now = Game.Bonds != null && (Game.Bonds.UnleashOn || Game.Bonds.GreatHolds);
            if (now && !_heroGreat)
            {
                CharacterBase aim = AimOf(me);
                Unleashed(me.Index, aim != null ? aim.ChestPosition : me.Middle + me.Body.transform.forward * 10f, aim);
                // An Echo that has gathered enough waits for exactly this.
                _answerBy = -1;
                float best = 60f * 60f;
                for (int i = 0; i < _run.Party.Count; i++)
                {
                    BattleFighter f = _run.Party[i];
                    if (f.Mine || _charge[i] < 1f || !f.Here || !_run.Book.IsUp(i)) continue;
                    float d = (f.Middle - me.Middle).sqrMagnitude;
                    if (d < best) { best = d; _answerBy = i; }
                }
                _answerAt = _answerBy >= 0 ? Time.time + 0.8f : -1f;
            }
            _heroGreat = now;
            if (_answerAt > 0f && Time.time >= _answerAt)
            {
                _answerAt = -1f;
                _charge[_answerBy] = 0f;
                CharacterBase aim = AimOf(me);
                Unleashed(_answerBy, aim != null ? aim.ChestPosition : me.Middle + me.Body.transform.forward * 10f, aim);
            }
            if (_joinAt > 0f && Time.time >= _joinAt)
            {
                _joinAt = -1f;
                Strike();
            }
        }

        private static CharacterBase AimOf(BattleFighter me)
        {
            PlayerController p = me.Body as PlayerController;
            CharacterBase lockOn = p != null && p.Combat != null ? p.Combat.LockTarget : null;
            return lockOn != null && !lockOn.IsDead ? lockOn : null;
        }

        /// <summary>Both lights meet where the first one aimed: one wave through everything there.</summary>
        private void Strike()
        {
            Joined++;
            BattleFighter a = _run.Party[_joinA], b = _run.Party[_joinB];
            if (a.Body == null || b.Body == null) return;
            CharacterBase aim = _joinAim != null && !_joinAim.IsDead ? _joinAim : null;
            if (aim == null && _run.Aim != null) aim = _run.Aim(b.Index);
            Vector3 at = aim != null ? aim.ChestPosition : _joinSpot, floor = _run.Site.Floor(at);
            HeartFx.Joined(a.Middle, at, a.Family, b.Family);
            HeartFx.Joined(b.Middle, at, b.Family, a.Family);
            HeartFx.AnchorSong(floor, HeartfallRules.TwinReach);
            HeartFx.Stomp(floor, HeartfallRules.TwinReach * 0.6f);
            BattleFx.Glint(at, a.Family, 18f, 80f, 0.5f);
            BattleFx.Glint(at, b.Family, 18f, 80f, 0.5f);
            BattleFx.Impact(at, Vector3.up, a.Family, 3f);
            BattleFx.Impact(at, Vector3.up, b.Family, 3f);
            BattleSounds.Play(BattleSounds.Clip.Shatter, a.Family, at, 1f, 0.6f);
            BattleSounds.Play(BattleSounds.Clip.Special, b.Family, at, 1f, 0.7f);
            if (Game.Cam != null) Game.Cam.Shake(1f);
            Pad.Rumble(1f, 1f, 0.5f);
            if (_run.Swarm != null) _run.Swarm.BreakWithin(floor, HeartfallRules.TwinReach, 22f);
            _near.Clear();
            _near.AddRange(LootCombat.FoesAround(at, HeartfallRules.TwinReach, b.Body.gameObject));
            if (aim != null && !_near.Contains(aim)) _near.Add(aim);
            _run.Twin = true;
            try
            {
                for (int i = 0; i < _near.Count; i++)
                {
                    CharacterBase c = _near[i];
                    Creature part = c as Creature;
                    if (c == null || c.IsDead || c.NeverHarmed || _run.Party.Of(c.gameObject) != null) continue;
                    // Of a giant only the part that was meant is struck.
                    if (part != null && part.IsTarget && c != aim) continue;
                    DamageInfo great = DamageInfo.Make(HeartfallRules.TwinBlow * _run.Might, c.ChestPosition, c.transform.position - b.Feet, (c == aim ? a : b).Body.gameObject, DamageType.Power);
                    great.HasFamily = true;
                    great.Family = b.Family;
                    great.Force = 12f;
                    great.Poise = 200f;
                    great.Flags |= DamageFlags.Heavy;
                    c.Health.TakeDamage(great);
                }
            }
            finally { _run.Twin = false; }
            if (a.Mine || b.Mine) _tally.Best((a.Mine ? a : b).Index, 46f, "the joined attack with " + (a.Mine ? b : a).Name);
        }

        // ------------------------------------------------------------------ every frame

        public void Tick(float dt)
        {
            for (int i = 1; i < _run.Party.Count; i++) if (_run.Book.IsUp(i)) _charge[i] = Mathf.Min(1f, _charge[i] + dt / HeartfallRules.EchoChargeSeconds);
            TickLine(dt);
            TickGreat(dt);
            if (!_toldJoin && SomeoneReady && Game.Bonds != null && Game.Bonds.UnleashReady)
            {
                _toldJoin = true;
                MoveBook.Teach("heart.join");
            }
        }

        private bool SomeoneReady { get { for (int i = 1; i < _run.Party.Count; i++) if (_run.Book.IsUp(i) && _charge[i] >= 1f) return true; return false; } }
    }
}
