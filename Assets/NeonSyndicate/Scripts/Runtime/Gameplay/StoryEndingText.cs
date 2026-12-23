using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What kind of picture a shot of the ending is.</summary>
    public enum EndingView
    {
        /// <summary>The camera glides past a place.</summary>
        Place,
        /// <summary>One person, close, with the place behind.</summary>
        Person,
        /// <summary>Malik and Luma from behind, looking at the rising sun.</summary>
        Dawn
    }

    /// <summary>One spoken line of the ending.</summary>
    public struct EndingLine
    {
        /// <summary>Who speaks.</summary>
        public string Speaker;
        /// <summary>The words.</summary>
        public string Text;

        /// <summary>A line with its speaker.</summary>
        public EndingLine(string speaker, string text)
        {
            Speaker = speaker;
            Text = text;
        }

        /// <summary>How long it stays on screen: a calm reading speed.</summary>
        public float Seconds { get { return Mathf.Clamp(1.3f + (Text == null ? 0 : Text.Length) * 0.045f, 2.4f, 6.5f); } }
    }

    /// <summary>One shot of the ending: where the camera is, who is in the picture, and what is said in each version.</summary>
    public sealed class EndingShot
    {
        /// <summary>A short name for the log.</summary>
        public string Id;
        /// <summary>Two shots in a row with the same place are joined by a cut, all others by a dip to black.</summary>
        public string Where;
        /// <summary>A named site that the points are measured from, or empty for points in the world.</summary>
        public string Site = "";
        /// <summary>The kind of picture.</summary>
        public EndingView View;
        /// <summary>Camera path (Place).</summary>
        public Vector3 From, To;
        /// <summary>What the camera looks at, at the start and at the end (Place).</summary>
        public Vector3 LookFrom, LookTo;
        /// <summary>Who stands there (Person).</summary>
        public string Who = "";
        /// <summary>Where this person stands (Person).</summary>
        public Vector3 Spot;
        /// <summary>The compass direction the camera looks in (Person).</summary>
        public float Yaw;
        /// <summary>1 puts the person right of the middle, -1 left (Person).</summary>
        public float Side = 1f;
        /// <summary>Distance from the camera to the person (Person).</summary>
        public float Distance = 2.8f;
        /// <summary>Lens angle in degrees.</summary>
        public float Fov = 40f;
        /// <summary>The hour of the morning.</summary>
        public float Hour = 6.6f;
        /// <summary>How far behind the camera the player waits, so that neither he nor his long shadow is in the picture.</summary>
        public float Behind = 10f;
        /// <summary>The lines after the law of Mercy.</summary>
        public EndingLine[] Mercy;
        /// <summary>The lines after the law of Power.</summary>
        public EndingLine[] Power;

        /// <summary>The lines of one version.</summary>
        public EndingLine[] Lines(bool power) { return power ? Power : Mercy; }

        /// <summary>How long the shot stands in one version.</summary>
        public float Seconds(bool power)
        {
            float t = StoryEndingText.LeadIn + StoryEndingText.LeadOut;
            EndingLine[] lines = Lines(power);
            for (int i = 0; i < lines.Length; i++) t += lines[i].Seconds + (i > 0 ? StoryEndingText.Gap : 0f);
            return t;
        }
    }

    /// <summary>
    /// The ending of the story as data: ten shots at seven real places of the city on the morning after the last choice, told
    /// by Luma, once for the law of Mercy and once for the law of Power. No engine calls, so the tests can read it.
    /// </summary>
    public static class StoryEndingText
    {
        /// <summary>Quiet seconds before the first line of a shot.</summary>
        public const float LeadIn = 0.6f;
        /// <summary>Quiet seconds after the last line of a shot.</summary>
        public const float LeadOut = 0.6f;
        /// <summary>Quiet seconds between two lines.</summary>
        public const float Gap = 0.35f;
        /// <summary>Seconds to go black between two places (inside the quiet end of a shot).</summary>
        public const float FadeOut = 0.35f;
        /// <summary>Seconds that stay black while the next place gets ready.</summary>
        public const float Hold = 0.8f;
        /// <summary>Seconds for the title card after the last shot.</summary>
        public const float Card = 4f;
        /// <summary>The narrator.</summary>
        public const string Teller = "Luma";

        /// <summary>The people whose fate the ending tells.</summary>
        public static readonly string[] People = { "Mara", "Jax", "Dante", "June", "Sable", "Nico", "Iris", "Valez" };

        private static EndingLine[] L(string text) { return new[] { new EndingLine(Teller, text) }; }

        /// <summary>All shots in order.</summary>
        public static readonly EndingShot[] Shots =
        {
            new EndingShot
            {
                Id = "manor", Where = "manor", Site = "CrystalManor", View = EndingView.Place, Hour = 6.45f, Fov = 48f, Behind = 14f,
                From = new Vector3(36f, 12f, -48f), To = new Vector3(27f, 9f, -37f), LookFrom = new Vector3(-2f, 3f, 4f), LookTo = new Vector3(-2f, 5f, 4f),
                Mercy = L("That morning the Manor opened its doors, and nobody had to kneel."),
                Power = L("That morning the Manor closed its doors behind you. The whole city heard it.")
            },
            new EndingShot
            {
                Id = "mara", Where = "court", View = EndingView.Person, Who = "Mara Solane", Spot = new Vector3(6.9f, 0f, -12.4f), Yaw = 304.7f, Side = -1f, Hour = 6.7f,
                Mercy = L("Mara took the lock off the clinic. She says sick people should never have to knock."),
                Power = L("Mara still heals everyone who comes. When your name is said, she looks at the floor.")
            },
            new EndingShot
            {
                Id = "jax", Where = "court", View = EndingView.Person, Who = "Jax Calder", Spot = new Vector3(2f, 0f, 20.5f), Yaw = 337f, Side = 1f, Hour = 6.7f,
                Mercy = L("Jax still does not fix people. But he fixed the school bus, and he did not send a bill."),
                Power = L("Jax builds cars for your guard now. He has not told a joke in weeks.")
            },
            new EndingShot
            {
                Id = "canal", Where = "canal", View = EndingView.Place, Hour = 6.8f, Fov = 50f, Behind = 14f,
                From = new Vector3(-213f, -2.9f, -560.1f), To = new Vector3(-201f, -3.4f, -560.1f), LookFrom = new Vector3(-150f, -3.6f, -560f), LookTo = new Vector3(-140f, -1.5f, -560f),
                Mercy = L("Dante has a boat again. He takes the canal children along, if they promise to row."),
                Power = L("Dante took the night boat. He said goodbye to me, Dad. Not to you.")
            },
            new EndingShot
            {
                Id = "june", Where = "gate", View = EndingView.Person, Who = "June Pyre", Spot = new Vector3(-156.6f, 0f, -405f), Yaw = 171.5f, Side = 1f, Hour = 6.9f, Distance = 3f,
                Mercy = L("June keeps both courts at one table. So far nobody has set it on fire."),
                Power = L("June says the streets are quiet. I asked if quiet is peace. She did not answer.")
            },
            new EndingShot
            {
                Id = "casino", Where = "strip", View = EndingView.Place, Hour = 7f, Fov = 50f, Behind = 24f,
                From = new Vector3(371f, 1.6f, -293f), To = new Vector3(371f, 2.6f, -286f), LookFrom = new Vector3(367f, 4f, -228f), LookTo = new Vector3(357f, 13f, -228f),
                Mercy = L("Sable's chair in the casino stays empty. Nobody wants to pay what it costs."),
                Power = L("Sable is gone, but this city would have been a dream for Sable. That is what scares me.")
            },
            new EndingShot
            {
                Id = "nico", Where = "strip", View = EndingView.Person, Who = "Nico Ash", Spot = new Vector3(372f, 0f, -279f), Yaw = 0.2f, Side = -1f, Hour = 7f, Behind = 24f,
                Mercy = L("Nico races the sunrise down the Strip every day. He says the sunrise cheats."),
                Power = L("Nico wins every race. Nobody dares to pass a friend of the king.")
            },
            new EndingShot
            {
                Id = "iris", Where = "archive", View = EndingView.Person, Who = "Iris Moon", Spot = new Vector3(-6f, 0f, 112f), Yaw = 0f, Side = 1f, Hour = 7.1f, Behind = 24f, Distance = 3.4f, Fov = 44f,
                Mercy = L("Iris opened the Archive. The names of the lost are free now. Everything else still costs."),
                Power = L("Iris gives you every secret for free. She once said free things cost the most.")
            },
            new EndingShot
            {
                Id = "valez", Where = "archive", View = EndingView.Person, Who = "Officer Valez", Spot = new Vector3(-9f, 0f, 104f), Yaw = 200f, Side = -1f, Hour = 7.1f,
                Mercy = L("Valez reads those names aloud, one by one, until every family has heard theirs."),
                Power = L("Valez wears a golden badge. It has your name on it, not the city's.")
            },
            new EndingShot
            {
                Id = "dawn", Where = "dawn", Site = "CrystalManor", View = EndingView.Dawn, Hour = 6.75f, Fov = 40f,
                Mercy = new[]
                {
                    new EndingLine("Luma", "The stones stopped crying, Dad. Are we home?"),
                    new EndingLine("Malik", "We are home."),
                    new EndingLine("Luma", "Then I want pancakes. And a door that stays open.")
                },
                Power = new[]
                {
                    new EndingLine("Luma", "The stones used to sing to me. When you come in, they hold their breath."),
                    new EndingLine("Malik", "Nobody will ever take you from me again."),
                    new EndingLine("Luma", "I know, Dad. The Warden said that too.")
                }
            }
        };

        /// <summary>True when shot i follows the one before with a cut instead of a dip to black.</summary>
        public static bool Cut(int i) { return i > 0 && i < Shots.Length && Shots[i - 1].Where == Shots[i].Where; }

        /// <summary>The whole length of one version in seconds, with the dips to black and the title card.</summary>
        public static float Total(bool power)
        {
            float t = Card;
            for (int i = 0; i < Shots.Length; i++) t += Shots[i].Seconds(power) + (Cut(i) ? 0f : Hold);
            return t;
        }

        /// <summary>The number of different places.</summary>
        public static int Places()
        {
            HashSet<string> seen = new HashSet<string>();
            foreach (EndingShot s in Shots) seen.Add(s.Where);
            return seen.Count;
        }

        /// <summary>The large words of the title card.</summary>
        public static string Title(bool power) { return power ? "THE LAW OF POWER" : "THE LAW OF MERCY"; }

        /// <summary>The small words of the title card.</summary>
        public static string Sub(bool power)
        {
            return power ? "The city wanted a neighbor. It got a king." : "The city wanted a monster. It got a neighbor.";
        }

        /// <summary>What there is to do after the story: a heading and where to find it.</summary>
        public static readonly string[] Next =
        {
            "Crystal war", "Take the keeps and their Heartshards. Pause > WAR shows where they stand.",
            "Pets", "Bond with more creatures and fight side by side. Pause > BONDS.",
            "Guild quests", "The guilds and their boards still need you. Pause > JOURNAL.",
            "Shatter Nights", "Every third night your home is attacked. Build it up at Hearthspire."
        };
    }
}
