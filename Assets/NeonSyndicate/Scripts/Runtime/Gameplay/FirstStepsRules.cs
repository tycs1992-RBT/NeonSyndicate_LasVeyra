using System;

namespace NeonSyndicate
{
    /// <summary>What the first lessons can see of the game at one moment.</summary>
    public struct FirstStepsSight
    {
        /// <summary>Malik is on his feet, awake and not in a vehicle.</summary>
        public bool OnFoot;
        /// <summary>A controller was touched last.</summary>
        public bool Pad;
        /// <summary>Fists or a blade are in the hand.</summary>
        public bool Melee;
        /// <summary>A gun is in the hand.</summary>
        public bool Gun;
        /// <summary>He owns fists or a blade and a gun, so there is something to change to.</summary>
        public bool Several;
        /// <summary>Meters to the nearest foe who wants to fight (very large when there is none).</summary>
        public float Foe;
        /// <summary>Meters to the nearest foe who has not noticed anything (very large when there is none).</summary>
        public float Unaware;
        /// <summary>A foe with a gun fights from a distance.</summary>
        public bool Shooter;
        /// <summary>The cover mark shows on something close.</summary>
        public bool Cover;
        /// <summary>Heat of the gun in the hand, 0 to 1.</summary>
        public float Heat;
        /// <summary>Health, 0 to 1.</summary>
        public float Health;
        /// <summary>Shard Tonics left.</summary>
        public int Tonics;
        /// <summary>A power is unlocked, paid for and ready.</summary>
        public bool Power;
        /// <summary>The Third Eye is open to him and has energy.</summary>
        public bool Eye;
        /// <summary>A mission runs.</summary>
        public bool Mission;
        /// <summary>Seconds since the last fight.</summary>
        public float Calm;
        /// <summary>Seconds played in this session.</summary>
        public float Played;
    }

    /// <summary>One lesson: the card and the moment it belongs to.</summary>
    public sealed class FirstLesson
    {
        /// <summary>Its name in the move book.</summary>
        public string Id;
        /// <summary>The large words of the card.</summary>
        public string Title;
        /// <summary>Keyboard and mouse.</summary>
        public string Keys;
        /// <summary>Controller, in plain names (the move book writes the names of the real pad).</summary>
        public string Pad;
        /// <summary>One or two short sentences.</summary>
        public string Text;
        /// <summary>The move can be used right now.</summary>
        public Func<FirstStepsSight, bool> Fits;
    }

    /// <summary>
    /// The first lessons of the game as plain rules: which card belongs to which moment, in which order, and how much quiet
    /// lies between two cards. Pure, so the tests can play through it.
    /// </summary>
    public static class FirstStepsRules
    {
        /// <summary>At least this many seconds from one lesson to the next.</summary>
        public const float Between = 12f;
        /// <summary>At least this many seconds after somebody else's card.</summary>
        public const float AfterOthers = 3f;
        /// <summary>Nothing is taught in the first seconds of a session.</summary>
        public const float Settle = 6f;
        /// <summary>A move must stay possible this long before its card comes, so that it does not teach what is already over.</summary>
        public const float Steady = 0.6f;
        /// <summary>The group in the move book.</summary>
        public const string Group = "Basics";

        private static bool Close(FirstStepsSight s, float meters) { return s.OnFoot && s.Foe < meters; }
        private static bool Strikes(FirstStepsSight s) { return s.Melee || s.Pad; }
        private static bool Quiet(FirstStepsSight s, float seconds) { return !s.Mission && s.Calm > seconds && s.Foe > 60f; }

        /// <summary>All lessons. Those that save the player come first, then the fight from near to far, then the calm ones.</summary>
        public static readonly FirstLesson[] Lessons =
        {
            new FirstLesson
            {
                Id = "first.tonic", Title = "Drink a Shard Tonic", Keys = "Q", Pad = "X",
                Text = "It heals you. A rest at a shrine or a safehouse fills your tonics up again.",
                Fits = s => s.OnFoot && s.Health < 0.55f && s.Tonics > 0
            },
            new FirstLesson
            {
                Id = "first.vent", Title = "Cool your gun", Keys = "R", Pad = "Tap D-pad down",
                Text = "Crystal guns get hot. Let the heat out before the gun locks up.",
                Fits = s => s.OnFoot && s.Gun && s.Heat > 0.55f
            },
            new FirstLesson
            {
                Id = "first.light", Title = "Strike", Keys = "Left mouse", Pad = "RB",
                Text = "Quick blows. Do it again and again for a row of hits.",
                Fits = s => Close(s, 6f) && Strikes(s)
            },
            new FirstLesson
            {
                Id = "first.guard", Title = "Guard and parry", Keys = "Hold right mouse", Pad = "Hold LB",
                Text = "Stops blows. Raise it just before a blow lands and the foe loses his balance.",
                Fits = s => Close(s, 7f) && Strikes(s)
            },
            new FirstLesson
            {
                Id = "first.dodge", Title = "Dodge", Keys = "Tap Left Shift", Pad = "Tap B",
                Text = "A foe flashes before he swings. Roll at that moment and nothing hits you.",
                Fits = s => Close(s, 9f)
            },
            new FirstLesson
            {
                Id = "first.heavy", Title = "Heavy hit", Keys = "Hold left mouse", Pad = "RT",
                Text = "Slow, but it breaks a guard. Hold it longer for more power.",
                Fits = s => Close(s, 6f) && s.Melee
            },
            new FirstLesson
            {
                Id = "first.swap", Title = "Change your weapon", Keys = "Mouse wheel, or hold Tab", Pad = "Tap D-pad right or left",
                Text = "Fists and blades for close fights, guns for the rest.",
                Fits = s => s.OnFoot && s.Several && (s.Gun && !s.Pad && s.Foe < 4f || !s.Gun && s.Foe > 12f && s.Foe < 45f)
            },
            new FirstLesson
            {
                Id = "first.aim", Title = "Aim and shoot", Keys = "Hold right mouse, then left mouse", Pad = "Hold LT, then RT",
                Text = "The camera moves in while you aim. Heads and glowing spots hurt most.",
                Fits = s => s.OnFoot && s.Gun && s.Foe > 5f && s.Foe < 60f
            },
            new FirstLesson
            {
                Id = "first.lock", Title = "Lock on", Keys = "Z or middle mouse", Pad = "R3",
                Text = "The camera stays on one foe. Press it again to let go.",
                Fits = s => Close(s, 18f)
            },
            new FirstLesson
            {
                Id = "first.cover", Title = "Take cover", Keys = "X", Pad = "A",
                Text = "At walls, rides and crates with the mark. Hold aim to lean out and shoot.",
                Fits = s => s.OnFoot && s.Cover && s.Shooter && s.Foe < 60f
            },
            new FirstLesson
            {
                Id = "first.cast", Title = "Cast a power", Keys = "B", Pad = "LB + RT",
                Text = "It costs crystal energy and leaves a mark. Set the mark off with your other hand.",
                Fits = s => Close(s, 25f) && s.Power
            },
            new FirstLesson
            {
                Id = "first.eye", Title = "Open the Third Eye", Keys = "Tap T or Caps Lock", Pad = "LB + RB",
                Text = "Time slows down for everybody but you, as long as your crystal energy lasts.",
                Fits = s => Close(s, 30f) && s.Eye
            },
            new FirstLesson
            {
                Id = "first.takedown", Title = "Silent takedown", Keys = "E", Pad = "Y",
                Text = "This one has not seen you. Crouch, walk up from behind, then press it.",
                Fits = s => s.OnFoot && s.Unaware < 14f && s.Foe > 30f
            },
            new FirstLesson
            {
                Id = "first.journal", Title = "What to do next", Keys = "Esc, then NEXT", Pad = "Start, then NEXT",
                Text = "Three good things to do now, and the way to each. The yellow marker is the story.",
                Fits = s => Quiet(s, 8f) && s.Played > 15f
            },
            new FirstLesson
            {
                Id = "first.map", Title = "The map", Keys = "M", Pad = "Tap Select",
                Text = "Shops, shrines and missions. Click a place and a route leads you there.",
                Fits = s => Quiet(s, 8f) && s.Played > 30f
            },
            new FirstLesson
            {
                Id = "first.bike", Title = "Your hover bike", Keys = "P, then Bring my bike", Pad = "Hold Select, then Bring my bike",
                Text = "A runner brings it to you, wherever you are. Get on like onto any ride.",
                Fits = s => Quiet(s, 12f) && s.OnFoot && s.Played > 50f
            }
        };

        /// <summary>The first lesson that fits this moment and was not learned yet, or -1.</summary>
        public static int Pick(FirstStepsSight s, Func<string, bool> known)
        {
            for (int i = 0; i < Lessons.Length; i++)
                if (!known(Lessons[i].Id) && Lessons[i].Fits(s)) return i;
            return -1;
        }

        /// <summary>Enough quiet for the next card: seconds since the last lesson, since any other card, and since the session began.</summary>
        public static bool Time(float sinceLesson, float sinceOthers, float played)
        {
            return played >= Settle && sinceLesson >= Between && sinceOthers >= AfterOthers;
        }
    }
}
