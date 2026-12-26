using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Three made-up playthroughs for the debug commands and the tests: "start" (the prologue is just over), "mid" (half of
    /// the story, two keeps) and "end" (the story is told and a lot is done). Engine-free.
    /// </summary>
    public static class NextSamples
    {
        /// <summary>Done at the start, in the middle and at the end, and how much there is, in the order of NextArea.</summary>
        private static readonly int[,] Numbers =
        {
            { 1, 5, 12, 12 }, { 0, 3, 16, 28 }, { 0, 14, 71, 81 }, { 0, 4, 20, 20 }, { 0, 2, 7, 8 }, { 0, 5, 14, 18 }, { 0, 2, 9, 10 },
            { 0, 1, 7, 9 }, { 0, 3, 8, 9 }, { 1, 18, 55, 70 }, { 1, 2, 4, 5 }, { 1, 2, 5, 6 }, { 0, 11, 41, 45 }, { 0, 1, 3, 3 },
            { 0, 6, 25, 28 }, { 0, 21, 122, 180 }, { 0, 1, 6, 7 }, { 0, 12, 60, 81 }, { 0, 7, 21, 24 }, { 0, 16, 88, 120 }, { 0, 2, 8, 10 }
        };

        /// <summary>The playthrough of that name; an unknown name gives the start.</summary>
        public static NextFacts Make(string when)
        {
            int at = string.Equals(when, "end", System.StringComparison.OrdinalIgnoreCase) ? 2 : string.Equals(when, "mid", System.StringComparison.OrdinalIgnoreCase) ? 1 : 0;
            NextFacts f = new NextFacts();
            for (int i = 0; i < NextAreas.Count; i++)
            {
                f.Done[i] = Numbers[i, at];
                f.Total[i] = Numbers[i, 3];
            }
            f.PlayerLevel = at == 2 ? 31 : at == 1 ? 9 : 1;
            f.Rune = NextThing.There("Market Shrine", new Vector3(120f, 0f, 60f));
            f.Ride = NextThing.There("Veyra Lofts", new Vector3(-80f, 0f, 150f));
            f.BeastLeft = true;
            if (at == 0)
            {
                f.Story = NextThing.There("The Caged Shard", new Vector3(240f, 0f, 90f), "Jax Calder", "5 shard chunks");
                for (int i = 0; i < NextAreas.Count; i++) f.Allowed[i] = NextAreas.Gate((NextArea)i).Length == 0;
                return f;
            }
            f.Chest = NextThing.There("Chest", new Vector3(180f, 0f, -140f));
            f.Quest = NextThing.There("Smoke over Rimewood", new Vector3(520f, 0f, 380f), "Warden Halla", "1,500 vey, 200 Lumen, 1 skill point");
            f.Contract = NextThing.There("Brass Union board", new Vector3(-420f, 0f, 90f), "Brass Union");
            f.Land = NextThing.There("Rook's Corner", new Vector3(-300f, 0f, -260f), "Ember Court", "450 vey a day");
            f.Relay = NextThing.There("Dune Relay", new Vector3(900f, 0f, -700f), "", "8 Sunglass");
            f.Room = NextThing.There("The Quiet Noodle House", new Vector3(60f, 0f, -90f));
            f.Wild = NextThing.There("The Sunken Temple", new Vector3(1200f, 0f, 420f), "Redspire Badlands", "300 vey and 120 Lumen");
            f.Race = NextThing.There("Canal Sprint", new Vector3(340f, 0f, -60f), "", "4,000 vey");
            f.Business = NextThing.There("Neon Laundry", new Vector3(-150f, 0f, 320f), "", "900 vey a day");
            f.Tame = NextThing.There("Neon Jackal", new Vector3(260f, 0f, 260f));
            f.StreetMoney = at == 1 ? 1800 : 6200;
            f.SkillPoints = at == 1 ? 2 : 1;
            if (at == 1)
            {
                f.Story = NextThing.There("Ashline Treaty", new Vector3(-600f, 0f, 420f), "June Pyre", "9,000 vey");
                f.Under = NextThing.There("A Knock Beneath Home", new Vector3(40f, 0f, 30f), "Nessa Vale", "1,200 vey, 150 Lumen");
                f.Keep = NextThing.There("Glassmoot", new Vector3(-800f, 0f, 500f), "Glass Jury", "Mirrorskin", 3);
                f.Module = NextThing.There("Watchtower", new Vector3(20f, 0f, -300f), "", "One more tower");
                return f;
            }
            f.Keep = NextThing.There("Tidechantry", new Vector3(700f, 0f, 900f), "Canal Choir", "Tidemend", 5);
            f.NightChest = NextThing.There("Epic", new Vector3(20f, 0f, -300f));
            return f;
        }
    }
}
