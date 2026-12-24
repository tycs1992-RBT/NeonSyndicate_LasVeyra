using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Every step NEXT can suggest: its words, its button and how good it is. A step is only made when its thing is open,
    /// its area was introduced, and the player is free for it. Engine-free, tested offline.
    /// </summary>
    public static partial class NextStepRules
    {
        /// <summary>Everything the player can do now, each with its score.</summary>
        public static List<NextStep> Options(NextFacts f)
        {
            List<NextStep> to = new List<NextStep>();
            if (f == null) return to;
            Story(to, f);
            if (f.Prologue) return to;
            Waiting(to, f);
            War(to, f);
            People(to, f);
            World(to, f);
            return to;
        }

        /// <summary>Adds a step of a thing: near the player it counts more. free: it needs a player without a mission.</summary>
        private static void Add(List<NextStep> to, NextFacts f, NextArea area, string id, float score, NextThing t, bool free, string title, string why, string reward)
        {
            if (!t.Open || !f.Allowed[(int)area] || (free && f.Busy)) return;
            string page = NextAreas.Page(area);
            if (!t.Placed && page.Length == 0) return;
            if (t.Placed) score += Near(Vector3.Distance(f.Here, t.At));
            to.Add(new NextStep
            {
                Id = id, Area = area, Title = title, Why = why, Reward = Cut(reward), Score = score, Quest = t.Key ?? "",
                Do = t.Placed ? NextDo.Route : NextDo.Page, Page = t.Placed ? "" : page, At = t.At, Placed = t.Placed
            });
        }

        /// <summary>Adds a step that is done on a pause page or with a call.</summary>
        private static void Ready(List<NextStep> to, NextFacts f, NextArea area, string id, float score, bool open, NextDo how, string page, string title, string why, string reward)
        {
            if (!open || !f.Allowed[(int)area]) return;
            to.Add(new NextStep { Id = id, Area = area, Title = title, Why = why, Reward = Cut(reward), Score = score + ReadyBonus, Ready = true, Do = how, Page = page });
        }

        /// <summary>A placed thing that only waits to be collected.</summary>
        private static void Fetch(List<NextStep> to, NextFacts f, NextArea area, string id, float score, NextThing t, bool free, string title, string why, string reward)
        {
            int before = to.Count;
            Add(to, f, area, id, score + ReadyBonus, t, free, title, why, reward);
            if (to.Count > before) to[before].Ready = true;
        }

        private static string Plural(int n, string one, string many) { return n + " " + (n == 1 ? one : many); }

        private static string First(string name)
        {
            string n = (name ?? "").Trim();
            int space = n.IndexOf(' ');
            return space > 0 ? n.Substring(0, space) : n;
        }

        private static string Or(string text, string instead) { return string.IsNullOrEmpty(text) ? instead : text; }

        /// <summary>"Find" and the name of a place, with a small "the".</summary>
        private static string Find(string name)
        {
            string n = Or(name, "");
            if (n.StartsWith("The ", System.StringComparison.Ordinal)) n = "the " + n.Substring(4);
            return "Find " + n;
        }

        // ------------------------------------------------------------------ the story

        private static void Story(List<NextStep> to, NextFacts f)
        {
            if (!f.StoryLeft || !f.Story.Open) return;
            int done = f.Done[(int)NextArea.Story];
            string who = Or(f.Story.By, "Somebody"), opens = StoryOpens(done), gives = Or(f.Story.Gives, "");
            string why = f.StoryRuns ? "You are in the middle of it, so follow the yellow marker."
                : !string.IsNullOrEmpty(f.Running) ? "First finish what you are doing now, then " + who + " waits for you."
                : done == f.Total[(int)NextArea.Story] - 1 ? "It is the last mission of the story, and " + who + " waits for you."
                : who + " waits for you at the yellow marker, and the story opens more of the city.";
            to.Add(new NextStep
            {
                Id = "story", Area = NextArea.Story, Title = Short(f.Story.Name, "Go on with the story"), Why = why, Score = 100f,
                Reward = opens.Length > 0 ? (gives.Length > 0 ? gives + " and " + opens : opens) : gives,
                Do = f.Story.Placed ? NextDo.Route : NextDo.Page, Page = f.Story.Placed ? "" : NextAreas.Page(NextArea.Story), At = f.Story.At, Placed = f.Story.Placed
            });
        }

        // ------------------------------------------------------------------ what waits to be collected or spent

        private static void Waiting(List<NextStep> to, NextFacts f)
        {
            Ready(to, f, NextArea.Powers, "skills", 36f, f.SkillPoints > 0, NextDo.Page, "SKILLS", "Spend your skill points",
                "You have " + Plural(f.SkillPoints, "skill point", "skill points") + ", and every one makes you stronger for good.", Plural(f.SkillPoints, "new skill", "new skills"));
            Fetch(to, f, NextArea.Powers, "level", 34f, f.LevelUp, false, "Level up at a shrine",
                "You carry enough Lumen for the next level, and it is only spent at a shrine.", "Level " + f.LevelUp.Level);
            Ready(to, f, NextArea.Guns, "gun", 34f, f.GunsWaiting > 0, NextDo.Page, "ARSENAL", "Take your waiting gun",
                "A weapon you have earned waits to be taken.", Plural(f.GunsWaiting, "crystal weapon", "crystal weapons"));
            Ready(to, f, NextArea.Guns, "rewards", 32f, f.RewardsWaiting > 0, NextDo.Page, "BUILD", "Take your waiting rewards",
                "There was no room for them when you earned them.", Plural(f.RewardsWaiting, "reward", "rewards"));
            Ready(to, f, NextArea.Guns, "pack", 26f, f.PackFull, NextDo.Page, "ARSENAL", "Make room in your pack",
                "Your gun pack is full, so new guns stay on the ground.", "Crystal cores for old guns");
            Ready(to, f, NextArea.Companions, "heart", 34f, f.Heart.Open, NextDo.Page, "BONDS", Short("Give " + f.Heart.Name + " a heart", "Give your companion a heart"),
                "You have all it needs, and a crystal heart gives your companion a new power.", Or(f.Heart.Gives, "A new power"));
            Ready(to, f, NextArea.Streets, "street", 32f, f.StreetMoney >= MinStreetMoney, NextDo.Collector, "", "Collect your street money",
                "The Collector holds what your streets have paid, and a call is enough.", MathUtil.Money(f.StreetMoney));
            Ready(to, f, NextArea.Chests, "gift", 32f, f.Gift, NextDo.Collector, "", "Call the Collector",
                "You found enough satchels, and he keeps his word.", "A gun from the Collector");
            Fetch(to, f, NextArea.Home, "nightchest", 36f, f.NightChest, false, "Open the night chest",
                "It stands in your yard since the last night you won.", Or(f.NightChest.Name, "Good") + " loot");
            Fetch(to, f, NextArea.Home, "echo", 34f, f.Echo, false, "Bring the echo home",
                "You carry the echo of " + Or(f.Echo.Name, "a crystal") + ", and your home core turns it into a lasting power.", Or(f.Echo.Name, "A new Strain"));
            Fetch(to, f, NextArea.Home, "core", 34f, f.Core, false, "Raise your home core",
                "You can pay for level " + f.Core.Level + " now, and it makes your whole home stronger.", Or(f.Core.Gives, "A stronger home"));
            Fetch(to, f, NextArea.Home, "module", 26f, f.Module, false, "Build at your home",
                "You can pay for this now: " + Or(f.Module.Name, "a new part") + ".", Or(f.Module.Gives, "A stronger home"));
            Fetch(to, f, NextArea.Keeps, "choice", 38f, f.Choice, true, Short("Decide about " + f.Choice.Name, "Decide about your keep"),
                "You broke it open, and now you choose: hold it or shatter its crystal.", "Daily tribute or one big haul");
            Fetch(to, f, NextArea.Keeps, "tribute", 28f, f.Tribute, false, Short("Fetch tribute at " + f.Tribute.Name, "Fetch your tribute"),
                "Your keep has money and crystals for you, and its store holds only three days.", f.Tribute.Gives);
        }

        /// <summary>The Collector is worth a card from this much money on.</summary>
        public const int MinStreetMoney = 500;

        // ------------------------------------------------------------------ keeps, home and streets

        private static void War(List<NextStep> to, NextFacts f)
        {
            Add(to, f, NextArea.Keeps, "defend", 80f, f.Attack, true, Short("Defend " + f.Attack.Name, "Defend your keep"),
                Or(f.Attack.By, "The syndicate") + " comes to break in, and takes a part of the tribute if nobody is there.", "All of your tribute stays yours");
            Add(to, f, NextArea.Home, "night", 66f, f.Night, true, "Be home at nine",
                "Beasts test your ward tonight, and a won night leaves a chest in the yard.", "A chest with loot");
            Add(to, f, NextArea.Home, "home", 56f, f.Home, true, "Claim your home base",
                "The crystal fort Hearthspire belongs to nobody: rest there, build it up and grow your powers.", "A home with a crystal core");
            bool first = f.Done[(int)NextArea.Keeps] == 0;
            if (KeepFits(f.Keep.Level, f.PlayerLevel))
                Add(to, f, NextArea.Keeps, "keep", first ? 54f : 48f, f.Keep, true, Short("Win " + f.Keep.Name, "Win a crystal keep"),
                    Or(f.Keep.By, "A syndicate") + " holds it, and the crystal inside changes what your marks do.", Or(f.Keep.Gives, "A new Strain") + " and daily tribute");
            Add(to, f, NextArea.Streets, "land", f.Done[(int)NextArea.Streets] == 0 ? 44f : 37f, f.Land, true, Short("Take over " + f.Land.Name, "Take over a street"),
                "Beat the people of " + Or(f.Land.By, "the gang") + " there, and the street pays you from then on.", f.Land.Gives);
            Add(to, f, NextArea.Relays, "relay", 36f, f.Relay, true, "Win a crystal relay",
                "Beat its wardens once, and " + Or(f.Relay.Name, "the relay") + " is yours.", Or(f.Relay.Gives, "Crystals for the Forge"));
        }

        // ------------------------------------------------------------------ people

        private static void People(List<NextStep> to, NextFacts f)
        {
            string under = Or(f.Under.By, "Somebody"), giver = Or(f.Quest.By, "Somebody");
            Add(to, f, NextArea.Underheart, "under", 46f, f.Under, true, Short(f.Under.Name, "Go below the city"),
                under + " knows the next step into the old city under the streets.", f.Under.Gives);
            Add(to, f, NextArea.Quests, "quest", 44f, f.Quest, true, Short(f.Quest.Name, Short("Work for " + First(giver), "Take a quest")),
                giver + " asks for help, and every quest is a story of its own.", f.Quest.Gives);
            Add(to, f, NextArea.Contracts, "contract", 33f, f.Contract, true, "Take a short contract",
                "The board of " + Or(f.Contract.By, "the guild") + " has quick jobs for you.", "Money and reputation");
            Add(to, f, NextArea.Games, "payphone", 62f, f.Payphone, true, "Answer the singing calling stone",
                "Iris Moon has a job, and the stone does not sing for long.", Or(f.Payphone.Gives, "Good money for one job"));
            Add(to, f, NextArea.Games, "race", 36f, f.Race, true, "Win a street race",
                "Nobody has seen you win " + Or(f.Race.Name, "this one") + " yet, and the first win pays the full prize.", f.Race.Gives);
            Add(to, f, NextArea.Games, "rampage", 28f, f.Rampage, true, "Start a rout",
                "You get one weapon and two minutes against a whole gang.", Or(f.Rampage.Gives, "Good money"));
        }

        // ------------------------------------------------------------------ the world

        private static void World(List<NextStep> to, NextFacts f)
        {
            Add(to, f, NextArea.Events, "event", 60f, f.Event, true, Short(f.Event.Name, "Look what happens there"),
                "It happens right now, not far from you.", "Money and crystals");
            Add(to, f, NextArea.Wilds, "light", 58f, f.Light, true, "A light in the west",
                "Something glows over the red rocks at night, and no map says what it is.", "A place nobody speaks of");
            Add(to, f, NextArea.Companions, "tame", 42f, f.Tame, true, Short("Tame a " + f.Tame.Name, "Tame a wild creature"),
                "Crouch close to a calm one and offer a crystal, and it stays with you.", "A new companion");
            Add(to, f, NextArea.Wilds, "wildtask", 41f, f.WildTask, true, Short(f.WildTask.Name, "Finish an old place"),
                "You found " + Or(f.WildTask.By, "the place") + ", but something there still waits for you.", f.WildTask.Gives);
            Add(to, f, NextArea.Wilds, "wild", 40f, f.Wild, false, Short(Find(f.Wild.Name), "Find an old place"),
                "It lies out in the " + Or(f.Wild.By, "wilds") + ", and you have never been there.", f.Wild.Gives);
            Add(to, f, NextArea.Property, "business", 38f, f.Business, false, Short("Buy " + f.Business.Name, "Buy a business"),
                "You have the money for it, and it pays you every morning.", f.Business.Gives);
            Add(to, f, NextArea.Chests, "chest", 34f, f.Chest, false, "Open a hidden chest",
                f.Chest.Level > 0 ? "A crew guards it, and one of them carries the key." : "It stands not far from you, and nobody has opened it yet.",
                f.Chest.Level > 0 ? "A better gun" : "A gun or crystals");
            Add(to, f, NextArea.Shrines, "ground", 30f, f.Ground, true, "Wake a ground shrine",
                "Read the core and touch three runes, and it gives its memory back.", Or(f.Ground.Gives, "Lumen and crystals"));
            Add(to, f, NextArea.Powers, "rune", 28f, f.Rune, false, "Wake a new shrine",
                "Rest there to heal, and to turn your Lumen into levels.", "A safe place to rest");
            Add(to, f, NextArea.Rooms, "room", 26f, f.Room, false, "Look behind a door",
                "The light is on in " + Or(f.Room.Name, "this house") + ", and you have never been inside.", "Another place you know");
            Add(to, f, NextArea.Garage, "ride", 26f, f.Ride, false, "Keep a ride you like",
                "Bring any ride onto the blue ring there, and your slate brings it back.", "A ride of your own");
            if (f.BeastLeft && f.Allowed[(int)NextArea.Beasts])
                to.Add(new NextStep
                {
                    Id = "beast", Area = NextArea.Beasts, Title = "Study a new creature", Why = "Look at one through the Third Eye, and the book shows its weak point.",
                    Reward = "Lumen and a weak point", Score = 14f, Do = NextDo.Page, Page = NextAreas.Page(NextArea.Beasts)
                });
        }
    }
}
