using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The areas of the whole game, in the order of the page NEXT.</summary>
    public enum NextArea
    {
        Story, Underheart, Quests, Contracts, Keeps, Home, Streets,
        Relays, Companions, Powers, Guns, Garage, Wilds, Shrines,
        Rooms, Chests, Games, Events, Beasts, Finds, Property
    }

    /// <summary>What the button of a step does.</summary>
    public enum NextDo
    {
        /// <summary>Marks the way on the map.</summary>
        Route,
        /// <summary>Opens a page of the pause menu.</summary>
        Page,
        /// <summary>Calls the Collector: he pays the street money and hands over his gifts.</summary>
        Collector
    }

    /// <summary>One thing that is open to the player now, as the game sees it. A default one is not open.</summary>
    public struct NextThing
    {
        /// <summary>True when the player can do it now.</summary>
        public bool Open;
        /// <summary>What it is called ("Cinderhall"), who asks for it or owns it, and what it gives in a few words.</summary>
        public string Name, By, Gives;
        /// <summary>The id of a quest, so that the map can track its giver.</summary>
        public string Key;
        /// <summary>Where it is, when Placed.</summary>
        public Vector3 At;
        /// <summary>True when At is a real place.</summary>
        public bool Placed;
        /// <summary>The level of a keep, the next level of something, or a count.</summary>
        public int Level;

        /// <summary>An open thing at a place.</summary>
        public static NextThing There(string name, Vector3 at, string by = "", string gives = "", int level = 0, string key = "")
        {
            return new NextThing { Open = true, Name = name, By = by, Gives = gives, At = at, Placed = true, Level = level, Key = key };
        }

        /// <summary>An open thing without a place.</summary>
        public static NextThing Of(string name, string by = "", string gives = "", int level = 0)
        {
            return new NextThing { Open = true, Name = name, By = by, Gives = gives, Level = level };
        }
    }

    /// <summary>
    /// Everything the rules of NEXT know about a playthrough: a plain picture without any engine object, filled from the
    /// live game by NextStepSystem and by hand in the tests. What is not open now is simply not marked as open.
    /// </summary>
    public sealed class NextFacts
    {
        /// <summary>How much of each area is done, and how much there is (0: this area is not counted now).</summary>
        public readonly int[] Done = new int[NextAreas.Count], Total = new int[NextAreas.Count];
        /// <summary>False while an area was not introduced to a new player yet: nothing of it is suggested.</summary>
        public readonly bool[] Allowed = new bool[NextAreas.Count];

        public Vector3 Here;
        public int PlayerLevel = 1;
        public bool FreeRoam;
        /// <summary>A mission or a quest runs, so no second one can start.</summary>
        public bool Busy;
        /// <summary>The running mission is the story.</summary>
        public bool StoryRuns;
        /// <summary>The title of a running quest or job that is not the story ("" for none).</summary>
        public string Running = "";

        public NextThing Story, Under, Quest, Contract;
        /// <summary>The home base before it is claimed, and what waits there afterwards.</summary>
        public NextThing Home, Night, NightChest, Echo, Core, Module;
        /// <summary>The next keep to win, a won one that waits for a decision, one with full stores, one that is attacked soon.</summary>
        public NextThing Keep, Choice, Tribute, Attack;
        public NextThing Land, Relay, Heart, Tame, Rune, LevelUp, Ride, Wild, WildTask, Ground, Room, Chest;
        public NextThing Race, Payphone, Rampage, Event, Business;
        /// <summary>The first hidden place, until he has been there.</summary>
        public NextThing Light;

        public int SkillPoints, GunsWaiting, RewardsWaiting, StreetMoney;
        public bool PackFull, Gift, BeastLeft;

        /// <summary>Everything is allowed until somebody says otherwise.</summary>
        public NextFacts()
        {
            for (int i = 0; i < Allowed.Length; i++) Allowed[i] = true;
        }

        /// <summary>True while the story is not finished (never in Free Roam).</summary>
        public bool StoryLeft
        {
            get { return !FreeRoam && Done[(int)NextArea.Story] < Total[(int)NextArea.Story]; }
        }

        /// <summary>True during the prologue: only the story counts then.</summary>
        public bool Prologue { get { return StoryLeft && Done[(int)NextArea.Story] == 0; } }
    }
}
