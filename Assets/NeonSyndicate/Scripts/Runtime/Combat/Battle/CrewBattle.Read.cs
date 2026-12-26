using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Enemies that learn. The crew remembers which hand move it was hit with; after the second same one in a row a plate with the
    /// picture of that move grows on the forearm of everybody near him. The third one is blocked or dodged, any other move breaks
    /// the plate and its owner stands open. The numbers and the memory are ReadRules and ReadMemory, the plate is BattleFx.Read.
    /// </summary>
    public sealed partial class CrewBattle
    {
        private sealed class ReadPlate
        {
            public CharacterBase Who;
            /// <summary>The same one as a crystal fighter, or null for a boss.</summary>
            public NpcController Man;
            public int Move;
            /// <summary>When it falls because it does not count any more; endless while it counts.</summary>
            public float Until;
            /// <summary>When it rang last: a beam bites ten times a second.</summary>
            public float Rang;
            public ReadSign Look;
        }

        private static readonly ReadMemory _memory = new ReadMemory();
        private static readonly List<ReadPlate> _plates = new List<ReadPlate>(ReadRules.MostPlates);
        private static readonly List<NpcController> _sliding = new List<NpcController>(8);
        private static CharacterBase _boss;
        private static float _bossUntil;
        private static bool _said, _saidOpens;
        private static int _saidMove, _saidSerial, _gaveFrame = -1;
        private static float _readAt, _grewAt, _brokeAt;

        /// <summary>The hand move they know now (the number of the HandMove, 0 to 9), or -1. Another move breaks them open.</summary>
        public static int ReadMove { get { return _memory.Knows(Time.time); } }

        /// <summary>The move that counted last and how often in a row it came (1 = once).</summary>
        public static int ReadLast { get { return _memory.Move; } }
        public static int ReadRow { get { return _memory.Count; } }

        /// <summary>Since the game started: moves blocked, moves dodged, plates broken open.</summary>
        public static int BlockedCount { get; private set; }
        public static int DodgedCount { get; private set; }
        public static int BrokenCount { get; private set; }

        /// <summary>How many plates stand now.</summary>
        public static int Plates { get { return _plates.Count; } }

        /// <summary>True when this one blocked or dodged a hit of the player in this frame: nothing of that hit goes on.</summary>
        internal static bool KnewIt(CharacterBase c)
        {
            NpcController n = c as NpcController;
            return n != null && n.RefusedFrame == Time.frameCount;
        }

        private static void ResetRead()
        {
            _memory.Clear();
            _plates.Clear();
            _sliding.Clear();
            _boss = null;
            _bossUntil = 0f;
            _said = _saidOpens = false;
            _gaveFrame = -1;
            _readAt = _grewAt = _brokeAt = 0f;
            BlockedCount = 0;
            DodgedCount = 0;
            BrokenCount = 0;
        }

        /// <summary>The next hit belongs to this hand move (ReadRules.Counted) with this number; opens: a palm blast that may still become a beam. Hush ends it.</summary>
        internal static void Say(int move, int serial, bool opens = false)
        {
            _said = true;
            _saidOpens = opens;
            _saidMove = move;
            _saidSerial = serial;
        }

        /// <summary>As Say, but a move that was already named stays. For far moves and specials of a style: they are always something else.</summary>
        internal static bool SayOther()
        {
            if (_said) return false;
            Say(ReadRules.Other, 0);
            return true;
        }

        internal static void Hush() { _said = false; }

        /// <summary>
        /// A hit of the player reaches a crystal fighter. The move is remembered; True when he knew it, so nothing of it lands. A
        /// fighter who stands open after a broken plate takes more.
        /// </summary>
        internal static bool Learn(NpcController n, bool warded, bool finisher, ref DamageInfo info)
        {
            int move = _saidMove, serial = _saidSerial;
            PlayerController p = Game.Player;
            bool hand = _said || (info.Type == DamageType.Melee && p != null && p.Combat != null && p.Combat.BlowOf(out move, out serial));
            if (hand && !finisher && n.Learns)
            {
                float now = Time.time;
                // From him to the enemy: a hook pushes sideways, but it still comes from the front.
                Vector3 way = p != null ? MathUtil.Flat(n.transform.position - p.transform.position).normalized : info.Direction;
                ReadPlate plate = PlateOf(n);
                bool counts = _memory.Note(move, serial, now, _said && _saidOpens);
                ReadVerdict v = !counts ? ReadVerdict.Lands : _memory.On(plate != null ? plate.Move : ReadRules.Other, move, !warded && n.CanRefuse(way), now, ReadRules.Holds((int)Settings.Difficulty));
                if (v == ReadVerdict.Refused)
                {
                    Refuse(p, n, plate, way);
                    return true;
                }
                if (v == ReadVerdict.Breaks) BreakPlate(n, plate, way);
            }
            if (n.ReadOpen) info.Amount *= ReadRules.OpenWorth;
            return false;
        }

        /// <summary>A hand move landed on a boss: he learns it like the others, but he only shows the plate, he neither blocks nor breaks.</summary>
        internal static void Told(CharacterBase boss)
        {
            int move = _saidMove, serial = _saidSerial;
            PlayerController p = Game.Player;
            if (!_said && (p == null || p.Combat == null || !p.Combat.BlowOf(out move, out serial))) return;
            _memory.Note(move, serial, Time.time, _said && _saidOpens);
            _boss = boss;
            _bossUntil = Time.time + ReadRules.Forget;
        }

        /// <summary>True when everybody a blow reached from this place in the list on knew it: then nothing of it feels like a hit.</summary>
        internal static bool AllKnewIt(List<CharacterBase> hits, int from)
        {
            for (int i = from; i < hits.Count; i++) if (!KnewIt(hits[i])) return false;
            return hits.Count > from;
        }

        private static ReadPlate PlateOf(CharacterBase n)
        {
            for (int i = 0; i < _plates.Count; i++) if (_plates[i].Who == n) return _plates[i];
            return null;
        }

        private static void Refuse(PlayerController p, NpcController n, ReadPlate plate, Vector3 way)
        {
            n.RefusedFrame = Time.frameCount;
            bool first = _memory.WasRefused(Time.time), blocks = ReadRules.Blocks(n.CrewKind, n.CrewRank);
            int hard = (int)Settings.Difficulty;
            bool rings = first || Time.time - plate.Rang > 0.22f;
            if (rings)
            {
                // The clear crystal sound of "we know this one": full on a block, thin and high when he is gone already.
                plate.Rang = Time.time;
                BattleSounds.Play(BattleSounds.Clip.WardHit, GauntletRules.Family(Gauntlets.Main), n.ChestPosition, (first ? 1f : 0.6f) * (blocks ? 1f : 0.7f), blocks ? first ? 1.3f : 1.45f : 1.7f);
            }
            if (blocks)
            {
                if (first) BlockedCount++;
                if (rings) n.ReadBlocks(p, first && ReadRules.StrikesBack(hard));
                if (rings && plate.Look != null) plate.Look.Block(-way);
                if (first) BattleSounds.Play(BattleSounds.Clip.Parry, n.CrewFamily, n.ChestPosition, 0.6f, 1.15f);
            }
            else
            {
                if (first) DodgedCount++;
                if (n.ReadSlides(p) && !_sliding.Contains(n)) _sliding.Add(n);
                if (first && ReadRules.StrikesBack(hard)) n.ReadAnswers();
                if (rings && plate.Look != null) plate.Look.Flash();
            }
            // On Story it cost him nothing. A beam is paid for bite by bite, however many of them refuse it.
            if (hard <= 0 && p != null && p.Combat != null && (first || (plate.Move == (int)HandMove.Beam && _gaveFrame != Time.frameCount)))
            {
                _gaveFrame = Time.frameCount;
                if (first) p.Combat.GiveBack();
                if (Game.Abilities != null) Game.Abilities.AddEnergy(ReadRules.GivesBack(plate.Move));
            }
            if (!first) return;
            CombatDirector.HitStop(BattleFx.Calm ? 0.02f : 0.05f);
            Pad.Rumble(0.2f, 0.6f, 0.09f);
            MoveBook.Teach("answer.lazy");
        }

        private static void BreakPlate(NpcController n, ReadPlate plate, Vector3 way)
        {
            _plates.Remove(plate);
            if (plate.Look != null) plate.Look.Break(way);
            BrokenCount++;
            n.ReadOpens(ReadRules.OpenSeconds);
            BattleFx.ChestLight(n, GauntletRules.Family(Gauntlets.Main), ReadRules.OpenSeconds);
            // One move can open a whole crew: the first one is loud, the others only add to it.
            bool alone = Time.time > _brokeAt + 0.15f;
            _brokeAt = Time.time;
            BattleSounds.Play(BattleSounds.Clip.WardBreak, GauntletRules.Family(Gauntlets.Main), n.ChestPosition, alone ? 0.95f : 0.35f, alone ? 1.2f : 1.35f);
            if (!alone) return;
            CombatDirector.HitStop(BattleFx.Calm ? 0.03f : 0.08f);
            if (Game.Cam != null) Game.Cam.Shake(BattleFx.Calm ? 0.08f : 0.2f);
            Pad.Rumble(0.5f, 0.8f, 0.14f);
            MoveBook.Used("answer.lazy");
        }

        /// <summary>Plates grow on everybody near him while the crew knows a move, and fall when it does not count any more.</summary>
        private void TickRead(float dt)
        {
            for (int i = _sliding.Count - 1; i >= 0; i--) if (_sliding[i] == null || !_sliding[i].TickSlide(dt)) _sliding.RemoveAt(i);
            float now = Time.time;
            int known = _memory.Knows(now);
            PlayerController p = Game.Player;
            for (int i = _plates.Count - 1; i >= 0; i--)
            {
                ReadPlate s = _plates[i];
                bool gone = p == null || s.Who == null || s.Who.IsDead || (s.Man != null ? !s.Man.Learns : s.Who != _boss || now > _bossUntil);
                if (s.Move == known) s.Until = float.MaxValue;
                else if (s.Until > now + ReadRules.Lingers) s.Until = now + ReadRules.Lingers;
                if (s.Look != null) s.Look.Ready = s.Move != known || _memory.Ready(now);
                if (!gone && now < s.Until && (s.Who.transform.position - p.transform.position).sqrMagnitude < 4f * ReadRules.Near * ReadRules.Near) continue;
                if (s.Look != null) s.Look.Drop();
                _plates.RemoveAt(i);
            }
            if (known < 0 || p == null || now < _readAt) return;
            _readAt = now + 0.1f;
            WarFamily mine = GauntletRules.Family(Gauntlets.Main);
            for (int i = 0; i < NpcController.All.Count && _plates.Count < ReadRules.MostPlates; i++)
            {
                NpcController n = NpcController.All[i];
                if (n == null || !n.Learns || !n.FightsHim || (n.transform.position - p.transform.position).sqrMagnitude > ReadRules.Near * ReadRules.Near || PlateOf(n) != null) continue;
                // The warder wears a pane on his left arm, the others hold theirs up in front.
                Grow(n, n, n.CrewKind == CrewKind.Warder, known, mine);
                MoveBook.Teach("answer.lazy");
            }
            if (_boss != null && !_boss.IsDead && now < _bossUntil && _plates.Count < ReadRules.MostPlates && PlateOf(_boss) == null) Grow(_boss, null, false, known, mine);
        }

        private static void Grow(CharacterBase who, NpcController man, bool right, int move, WarFamily mine)
        {
            _plates.Add(new ReadPlate { Who = who, Man = man, Move = move, Until = float.MaxValue, Look = BattleFx.Read(who, right, ReadRules.Shape(move), mine) });
            // They all grow at once: one sound for all of them.
            if (Time.time < _grewAt + 0.2f) return;
            _grewAt = Time.time;
            BattleSounds.Play(BattleSounds.Clip.WardUp, mine, who.ChestPosition, 0.6f, 1.5f);
        }

        private static void ClearRead()
        {
            for (int i = 0; i < _plates.Count; i++) if (_plates[i].Look != null) _plates[i].Look.Drop();
            _plates.Clear();
            _sliding.Clear();
            _memory.Clear();
            _boss = null;
        }

        // ------------------------------------------------------------------ for a look at it

        /// <summary>
        /// Makes the crews near him know a hand move at once (0 to 9, the order of HandMove), as if they had been hit twice with it:
        /// the plates grow. -1 lets them forget it.
        /// </summary>
        public static void DebugKnow(int move)
        {
            _memory.Clear();
            int counted = move < 0 ? ReadRules.Other : ReadRules.Counted((HandMove)move);
            if (counted < 0) return;
            for (int k = 0; k < ReadRules.Known; k++) _memory.Note(counted, -1 - k, Time.time);
        }

        /// <summary>For a picture: the nearest fighter with a plate blocks or dodges now (0), or his plate breaks (1). False when nobody wears one.</summary>
        public static bool DebugRead(int what)
        {
            PlayerController p = Game.Player;
            ReadPlate best = null;
            float least = float.MaxValue;
            for (int i = 0; i < _plates.Count && p != null; i++)
            {
                if (_plates[i].Man == null) continue;
                float far = (_plates[i].Who.transform.position - p.transform.position).sqrMagnitude;
                // The one that stands well in the picture comes first, so that it can be photographed.
                Vector3 seen = Camera.main != null ? Camera.main.WorldToViewportPoint(_plates[i].Who.ChestPosition) : new Vector3(0.5f, 0.5f, 1f);
                if (seen.z < 1f || seen.x < 0.2f || seen.x > 0.8f || seen.y < 0.2f || seen.y > 0.85f) far += 10000f;
                if (far >= least) continue;
                least = far;
                best = _plates[i];
            }
            if (best == null) return false;
            Vector3 way = MathUtil.Flat(best.Who.transform.position - p.transform.position).normalized;
            if (what > 0) BreakPlate(best.Man, best, way);
            else Refuse(p, best.Man, best, way);
            return true;
        }
    }
}
