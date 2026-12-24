using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The fourteen texts of the stone steles: a name and a few plain sentences each. A stele of the open world has its own
    /// text, a stele in a hidden place repeats the one about the crystal of that place. Forty words at the most.
    /// </summary>
    public static class SteleText
    {
        public const int Count = 14;

        private static readonly string[] Titles =
        {
            "The First Light", "Ember", "Storm", "Void", "Glass", "The Wheel", "The Shattering",
            "The Courts", "The Wardens", "The Beasts", "The Veil", "Hearthspire", "The Two Arms", "The Reliquary"
        };

        private static readonly string[] Texts =
        {
            "Before the city there was one crystal under the sand. It sang, and the song had four voices.",
            "Ember is the voice that begins. It warms, it forges, it eats glass. Those who carry it do not wait.",
            "Storm is the voice that moves. It wakes what sleeps and runs through the hollow dark. It fears only stillness.",
            "Void is the voice that takes. It pulls the far thing near and swallows flame. It breaks before the storm.",
            "Glass is the voice that keeps. It holds light, turns it, and stills the storm. Fire is its end.",
            "None of the four rules. Each one fears another and is feared by another. So the song never stops.",
            "Men cut the crystal to own one voice each. It broke into the lands you walk. The cut still bleeds light.",
            "Each crew keeps a shard and calls it a crown. A crown of one voice is a cage.",
            "We were set at the deep places so that no one voice would be carried off whole. Forgive us our welcome.",
            "The small ones drank from the cracks and grew hearts of crystal. They choose whom they follow. Be worth it.",
            "Where the song is thin you can step behind it. Things forgotten here still stand there.",
            "One tower kept all four voices at one fire. Its last keeper left the door open for you.",
            "A hand holds one voice. Two hands make a chord. The old knights called it a Fusion and bowed to it.",
            "What the wardens guarded was never meant to stay buried. Bring it home. Let the tower sing again."
        };

        public static string Title(int n) { return Titles[Mathf.Clamp(n, 0, Count - 1)]; }
        public static string Text(int n) { return Texts[Mathf.Clamp(n, 0, Count - 1)]; }

        /// <summary>Which text a stele carries: its own in the open world, the one about its crystal in a hidden place.</summary>
        public static int Of(ObjSpot s)
        {
            int own = s.Id - WorldObjectPlanner.FirstOf(ObjKind.Stele);
            return own >= 0 && own < Count ? own : 1 + ((int)s.Family & 3);
        }

        /// <summary>How many different texts he has read (the saved bits).</summary>
        public static int Read(int mask)
        {
            int n = 0;
            for (int i = 0; i < Count; i++) if ((mask & (1 << i)) != 0) n++;
            return n;
        }
    }
}
