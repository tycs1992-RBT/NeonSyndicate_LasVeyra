namespace NeonSyndicate
{
    /// <summary>What a press of a test player means. Palms is the left trigger or the right mouse button, Grab is Y or E.</summary>
    public enum HandKey { Light, Heavy, Palms, Clap, Grab, Jump, Dodge, Forward }

    /// <summary>One button held from one moment of a move to another (seconds from its start).</summary>
    public struct HandPress
    {
        public HandKey Which;
        public float From, To;

        public HandPress(HandKey which, float from, float to)
        {
            Which = which;
            From = from;
            To = to;
        }
    }

    /// <summary>
    /// The ten hand moves as a person presses them, in the order of HandMove: the test players of the finished game
    /// (LookAutopilot, FightWalk) play from these tables. Engine-free.
    /// </summary>
    public static class HandPresses
    {
        /// <summary>On a gamepad: light on RB, heavy on RT.</summary>
        public static readonly HandPress[][] OnPad =
        {
            new[] { new HandPress(HandKey.Light, 0f, 0.06f), new HandPress(HandKey.Light, 0.38f, 0.44f), new HandPress(HandKey.Light, 0.76f, 0.82f), new HandPress(HandKey.Light, 1.14f, 1.2f) },
            new[] { new HandPress(HandKey.Palms, 0f, 0.5f), new HandPress(HandKey.Light, 0.15f, 0.21f) },
            new[] { new HandPress(HandKey.Heavy, 0f, 0.95f) },
            new[] { new HandPress(HandKey.Jump, 0f, 0.06f), new HandPress(HandKey.Heavy, 0.3f, 0.38f) },
            new[] { new HandPress(HandKey.Light, 0f, 0.06f), new HandPress(HandKey.Light, 0.38f, 0.44f), new HandPress(HandKey.Heavy, 0.8f, 0.88f), new HandPress(HandKey.Heavy, 1.5f, 1.58f) },
            new[] { new HandPress(HandKey.Forward, 0f, 0.7f), new HandPress(HandKey.Dodge, 0.1f, 0.16f), new HandPress(HandKey.Light, 0.4f, 0.46f) },
            new[] { new HandPress(HandKey.Palms, 0f, 0.7f), new HandPress(HandKey.Clap, 0.15f, 0.21f) },
            new[] { new HandPress(HandKey.Clap, 0f, 0.06f) },
            new[] { new HandPress(HandKey.Palms, 0f, 2.3f), new HandPress(HandKey.Light, 0.12f, 2.1f) },
            new[] { new HandPress(HandKey.Grab, 0.35f, 0.41f) }
        };

        /// <summary>The same moves with the left mouse button for light and heavy: a heavy press is one that is held.</summary>
        public static readonly HandPress[][] OnKeys =
        {
            OnPad[0], OnPad[1],
            new[] { new HandPress(HandKey.Light, 0f, 1.12f) },
            new[] { new HandPress(HandKey.Jump, 0f, 0.06f), new HandPress(HandKey.Light, 0.14f, 0.4f) },
            new[] { new HandPress(HandKey.Light, 0f, 0.06f), new HandPress(HandKey.Light, 0.38f, 0.44f), new HandPress(HandKey.Light, 0.62f, 0.86f), new HandPress(HandKey.Light, 1.32f, 1.56f) },
            OnPad[5], OnPad[6], OnPad[7], OnPad[8], OnPad[9]
        };

        /// <summary>Seconds of rest after each move, so that it plays to its end.</summary>
        public static readonly float[] Rests = { 0.45f, 0.42f, 0.45f, 0.85f, 0.65f, 0.5f, 0.55f, 0.65f, 0.4f, 1.35f };

        /// <summary>When the last button of a move is let go (seconds from its start).</summary>
        public static float Length(HandPress[] presses)
        {
            float end = 0f;
            for (int i = 0; presses != null && i < presses.Length; i++) if (presses[i].To > end) end = presses[i].To;
            return end;
        }
    }
}
