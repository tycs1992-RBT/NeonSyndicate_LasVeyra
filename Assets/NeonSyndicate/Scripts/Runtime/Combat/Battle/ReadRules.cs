using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What becomes of a hand move that reaches a fighter who may know it.</summary>
    public enum ReadVerdict
    {
        /// <summary>It lands like any other.</summary>
        Lands,
        /// <summary>He knows it: blocked or dodged, no damage.</summary>
        Refused,
        /// <summary>Something else than he was ready for: his plate breaks and he stands open.</summary>
        Breaks
    }

    /// <summary>
    /// The numbers of enemies that learn, free of the engine: after the second same hand move in a row they know it, the third one
    /// is blocked or dodged, any other one breaks them open.
    /// </summary>
    public static class ReadRules
    {
        /// <summary>So many times the same move in a row until the plate grows, and until one is refused.</summary>
        public const int Known = 2, Refused = 3;
        /// <summary>Forgotten after this many seconds without the move.</summary>
        public const float Forget = 8f;
        /// <summary>He stands open for so long when his plate breaks, and takes this much more in that time.</summary>
        public const float OpenSeconds = 1.4f, OpenWorth = 1.5f;
        /// <summary>Plates grow on the enemies this near to the player, at most so many of them.</summary>
        public const float Near = 11f;
        public const int MostPlates = 8;
        /// <summary>A plate that no longer counts stands for this long, so one move that reaches several enemies breaks all of them.</summary>
        public const float Lingers = 0.5f;
        /// <summary>Seconds a dodge takes and the metres of the step aside.</summary>
        public const float SlideSeconds = 0.36f, SlideMetres = 1.9f;
        /// <summary>He must see it coming: at most so many degrees beside his own front.</summary>
        public const float SeesHalf = 105f;
        /// <summary>The number for a move that is none of the ten, or never counts as the same: it only ever breaks.</summary>
        public const int Other = -1;

        /// <summary>One refused move keeps being refused for so long, then the rest of it lands: a chain or a beam is never a dead end (0 Story).</summary>
        public static float Holds(int difficulty) { return difficulty <= 0 ? 0.8f : 1.3f; }

        /// <summary>After a block he strikes back, but never on Story.</summary>
        public static bool StrikesBack(int difficulty) { return difficulty > 0; }

        /// <summary>The energy that comes back when they knew it, on Story: the whole cost of a palm or a volley, and of a beam the cost of each bite that was refused.</summary>
        public static float GivesBack(int move) { return move == (int)HandMove.Palm ? HandMoveRules.PalmCost : move == (int)HandMove.Volley ? HandMoveRules.VolleyCost : move == (int)HandMove.Beam ? HandMoveRules.BeamCost * HandMoveRules.BeamBite : 0f; }

        /// <summary>The giant hand never counts as the same move twice.</summary>
        public static int Counted(HandMove m) { return m < 0 || m >= HandMove.Count || m == HandMove.GiantHand ? Other : (int)m; }

        /// <summary>Warders, strikers and captains block; casters and handlers step aside.</summary>
        public static bool Blocks(CrewKind kind, int rank) { return rank >= 2 || kind == CrewKind.Striker || kind == CrewKind.Warder; }

        /// <summary>The picture on the plate.</summary>
        public static ReadShape Shape(int move)
        {
            switch (move)
            {
                case (int)HandMove.Fists: return ReadShape.Fist;
                case (int)HandMove.Dash: return ReadShape.FistRush;
                case (int)HandMove.Palm: return ReadShape.Palm;
                case (int)HandMove.Volley: return ReadShape.PalmRays;
                case (int)HandMove.Clap: return ReadShape.TwoHands;
                case (int)HandMove.Beam: return ReadShape.TwoHandsBeam;
                case (int)HandMove.UpperSlam: return ReadShape.ArrowUp;
                case (int)HandMove.Charged: return ReadShape.FistWave;
                case (int)HandMove.Pound: return ReadShape.Wave;
                default: return ReadShape.Fist;
            }
        }
    }

    /// <summary>The pictures a plate can carry.</summary>
    public enum ReadShape { Fist, FistRush, Palm, PalmRays, TwoHands, TwoHandsBeam, ArrowUp, FistWave, Wave, Count }

    /// <summary>
    /// What a crew remembers of the hand moves it was hit with: the move, how often in a row, and when. One and the same blow (the
    /// serial) counts once, however many it reaches and however many punches a chain has.
    /// </summary>
    public sealed class ReadMemory
    {
        private int _serial, _refused;
        private float _refusedAt;
        private bool _pass;

        /// <summary>The last move that counted (the number of the HandMove), or -1.</summary>
        public int Move { get; private set; }
        /// <summary>How often in a row it came.</summary>
        public int Count { get; private set; }
        /// <summary>When it came last.</summary>
        public float At { get; private set; }

        public ReadMemory() { Clear(); }

        /// <summary>Forgets everything.</summary>
        public void Clear()
        {
            Move = ReadRules.Other;
            Count = 0;
            At = -99f;
            _serial = 0;
            _refused = 0;
            _refusedAt = -99f;
            _pass = false;
        }

        /// <summary>The move they know now, or -1: the plates carry it.</summary>
        public int Knows(float now) { return Move >= 0 && Count >= ReadRules.Known && now - At <= ReadRules.Forget ? Move : ReadRules.Other; }

        /// <summary>
        /// A hand move reached one of them. Move is ReadRules.Other for everything that is none of the counted ones; then the row
        /// is over. The same serial again changes nothing, it only keeps the memory awake. Every beam begins with a palm blast
        /// (opens: he still holds the button): to a crew that remembers the beam that blast says nothing, and then this is False.
        /// </summary>
        public bool Note(int move, int serial, float now, bool opens = false)
        {
            if (Move >= 0 && now - At > ReadRules.Forget) Clear();
            if (move < 0)
            {
                Clear();
                return true;
            }
            bool same = serial == _serial && serial != 0;
            if (move == (int)HandMove.Palm && Move == (int)HandMove.Beam && (opens || same))
            {
                At = now;
                return false;
            }
            if (move == Move && same)
            {
                At = now;
                return true;
            }
            if (move != Move)
            {
                Clear();
                Move = move;
            }
            // Two refusals never follow each other: the one after a refused move always goes through.
            _pass = _refused != 0 && _refused == _serial;
            _serial = serial;
            Count++;
            At = now;
            return true;
        }

        /// <summary>True while the next one of the move they know would be refused: the plate is bright. Right after a refused one it is dull.</summary>
        public bool Ready(float now) { return Knows(now) >= 0 && (_refused == 0 || _refused != _serial); }

        /// <summary>True when the move that is noted now is one they refuse. Holds is how long one move keeps being refused.</summary>
        public bool Refuses(float now, float holds)
        {
            if (Move < 0 || Count < ReadRules.Refused || _pass) return false;
            return _refused != _serial || now - _refusedAt <= holds;
        }

        /// <summary>One of them blocked or dodged it. True for the first of this move.</summary>
        public bool WasRefused(float now)
        {
            if (_refused == _serial && _refused != 0) return false;
            _refused = _serial;
            _refusedAt = now;
            return true;
        }

        /// <summary>What happens to the noted move on somebody with this plate (-1 for none), who can defend himself now or not.</summary>
        public ReadVerdict On(int plate, int move, bool able, float now, float holds)
        {
            if (plate < 0) return ReadVerdict.Lands;
            if (move != plate) return ReadVerdict.Breaks;
            return able && Refuses(now, holds) ? ReadVerdict.Refused : ReadVerdict.Lands;
        }
    }
}
