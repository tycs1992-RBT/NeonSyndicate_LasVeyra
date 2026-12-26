using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// A pretend mouse and keyboard for the test players (LookAutopilot, FightWalk). GInput counts what is held here as
    /// pressed, next to the real devices, so the mouse and keyboard side of a move can be played with nobody at the PC. Nothing
    /// is ever held here in a normal game.
    /// </summary>
    public static class TestKeys
    {
        private const int Most = 8;
        private static readonly KeyCode[] _now = new KeyCode[Most], _before = new KeyCode[Most];
        private static bool _used;

        /// <summary>How far the pretend mouse moved in this frame, in the units of the real one.</summary>
        public static Vector2 Swipe { get; private set; }

        /// <summary>True while a key or a mouse button is held here.</summary>
        public static bool Any { get { return _used && _now[0] != KeyCode.None; } }

        public static void ResetStatics()
        {
            Next();
            Next();
            _used = false;
        }

        /// <summary>A new frame: what was held belongs to the past, and nothing is held or moved until Hold and Move say so.</summary>
        public static void Next()
        {
            Swipe = Vector2.zero;
            for (int i = 0; i < Most; i++)
            {
                _before[i] = _now[i];
                _now[i] = KeyCode.None;
            }
        }

        /// <summary>Holds a key for this frame. The mouse buttons are KeyCode.Mouse0 and Mouse1.</summary>
        public static void Hold(KeyCode key)
        {
            _used = true;
            for (int i = 0; i < Most; i++)
            {
                if (_now[i] == key) return;
                if (_now[i] != KeyCode.None) continue;
                _now[i] = key;
                return;
            }
        }

        /// <summary>Moves the mouse in this frame.</summary>
        public static void Move(Vector2 by) { Swipe = by; }

        public static bool Held(KeyCode key) { return _used && Has(_now, key); }

        public static bool Down(KeyCode key) { return _used && Has(_now, key) && !Has(_before, key); }

        public static bool Up(KeyCode key) { return _used && Has(_before, key) && !Has(_now, key); }

        private static bool Has(KeyCode[] keys, KeyCode key)
        {
            if (key == KeyCode.None) return false;
            for (int i = 0; i < Most; i++) if (keys[i] == key) return true;
            return false;
        }
    }
}
