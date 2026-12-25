using System;

namespace NeonSyndicate
{
    /// <summary>The hints on the loading picture: what each says and when it shows. Pure, no engine calls.</summary>
    public static class LoadingTips
    {
        /// <summary>Seconds one hint stays.</summary>
        public const float Seconds = 7f;

        public static readonly string[] Heads =
        {
            "MARK, THEN SET IT OFF", "TWO MARKS MAKE A FUSION", "GLINT FIGHTS WITH YOU", "THE POWER IN YOUR HANDS", "COVER SAVES LIVES",
            "PARRY AND STRIKE BACK", "THE EIGHT KEEPS", "WHAT NEXT?", "CLIMB AND FLY", "EVERY GUN IS DIFFERENT", "NIGHT IS COMING", "YOUR OWN HOME"
        };

        public static readonly string[] Texts =
        {
            "Your hits leave a crystal mark. A clap, your second pair, a power or your pet sets it off in a great burst.",
            "Put a second crystal family on a marked enemy. Six pairs, six different effects. The FUSIONS page shows them all.",
            "Give your companion another crystal heart: it changes colour, and its attack changes with it.",
            "Malik's bracer grows a blade, a cannon, a fist or a shield. Hold the button to choose, tap it to strike.",
            "Press the cover button at a low wall. You can shoot over it and run to the next one.",
            "Raise your guard in the moment of a blow. The enemy stumbles, and your counter hits much harder.",
            "Each rival house holds a keep on the map. Take its heartshard for yourself, or shatter it for the city.",
            "Open the pause menu and choose NEXT. It always knows a good thing to do and shows the way.",
            "Most tall walls can be climbed. Later in the story you glide from the roofs, and then you fly.",
            "Six makers, six characters: some climb when they fire, some never move. Look at the ARSENAL page.",
            "Every third night the rivals come for your crystal. The war report at dawn warns you in good time.",
            "Hearthspire grows with every heartshard: watchtower, bulwark, garden and a dais for flying."
        };

        /// <summary>The hint shown now: another first one every day, then one after the other.</summary>
        public static int At(int day, float clock)
        {
            int n = Heads.Length, step = (int)(Math.Max(0f, clock) / Seconds);
            return ((day % n + n) % n + step) % n;
        }

        /// <summary>0 to 1: a hint fades in and out at its ends.</summary>
        public static float Fade(float clock)
        {
            float t = Math.Max(0f, clock) % Seconds, a = Math.Min(t, Seconds - t) * 2.2f;
            return a > 1f ? 1f : a;
        }
    }
}
