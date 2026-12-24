using System.Collections.Generic;
using System.Text;

namespace NeonSyndicate
{
    /// <summary>Play mode commands for the page NEXT, its quiet line and its cards. Every one says what it did.</summary>
    public static class NextStepDebug
    {
        private const string Missing = "Next steps are not running (the boot step \"Next steps\" is missing).";

        /// <summary>Opens the page NEXT of the running game.</summary>
        public static string Show()
        {
            NextStepSystem s = NextStepSystem.Instance;
            if (s == null || Game.Menus == null) return Missing;
            s.PretendTo(null);
            return Game.Menus.OpenPage(NextStepSystem.PageTitle) ? "The page NEXT is open." : "The menu cannot open now (state " + Game.State + ").";
        }

        /// <summary>Shows the quiet line now, also in a fight.</summary>
        public static string Line()
        {
            NextStepSystem s = NextStepSystem.Instance;
            return s == null ? Missing : s.DebugLine();
        }

        /// <summary>The three steps, what else is ready, and every area with its numbers.</summary>
        public static string List()
        {
            NextStepSystem s = NextStepSystem.Instance;
            return s == null ? Missing : Text(s.Facts(0f), s.Choose(0f));
        }

        /// <summary>Opens the page as it would look at "start", "mid" or "end". Nothing is changed or saved; closing the menu ends it.</summary>
        public static string Pretend(string when)
        {
            NextStepSystem s = NextStepSystem.Instance;
            if (s == null || Game.Menus == null) return Missing;
            if (!Game.Menus.OpenPage(NextStepSystem.PageTitle)) return "The menu cannot open now (state " + Game.State + ").";
            s.PretendTo(when);
            NextFacts f = NextSamples.Make(when);
            return Text(f, NextStepRules.Refresh(f, null, 0f));
        }

        /// <summary>Shows the card of an area ("quests", "home", "keeps"...) without counting it as told.</summary>
        public static string Card(string area)
        {
            NextStepSystem s = NextStepSystem.Instance;
            return s == null ? Missing : s.DebugCard(area);
        }

        /// <summary>Shows the card that comes after the story, with the steps of the running game.</summary>
        public static string City()
        {
            NextStepSystem s = NextStepSystem.Instance;
            return s == null ? Missing : s.DebugCity();
        }

        /// <summary>A playthrough as plain text.</summary>
        internal static string Text(NextFacts f, List<NextStep> steps)
        {
            StringBuilder b = new StringBuilder();
            b.Append(NextAreas.Percent(f)).Append(" percent of the game. Three steps:\n");
            foreach (NextStep s in steps)
                b.Append("- ").Append(s.Title).Append(" [").Append(s.Id).Append(", ").Append(s.Score.ToString("0")).Append(s.Ready ? ", ready] " : "] ").Append(s.Why).Append(" Gives: ").Append(s.Reward)
                    .Append(s.Do == NextDo.Page ? ". Opens " + s.Page : s.Do == NextDo.Collector ? ". Calls the Collector" : ". At " + s.At.ToString("F0")).Append('\n');
            foreach (NextStep s in NextStepRules.AlsoReady(NextStepRules.Options(f), steps)) b.Append("  also ready: ").Append(s.Title).Append('\n');
            for (int i = 0; i < NextAreas.Count; i++)
                b.Append(NextAreas.Name((NextArea)i)).Append(": ").Append(f.Done[i]).Append(" of ").Append(f.Total[i]).Append(f.Allowed[i] ? "" : " (later)").Append('\n');
            return b.ToString();
        }
    }

    // The debug commands of the system itself.
    public sealed partial class NextStepSystem
    {
        internal string DebugLine()
        {
            if (!ShowLine()) return "There is nothing to do next.";
            _lineForced = true;
            return _line;
        }

        internal string DebugCard(string area)
        {
            AreaCard c = NewPlayerGateRules.Card(area);
            if (c == null) return "No such card. Try companions, quests, wilds, home, streets, keeps, contracts, relays or underheart.";
            OpenCard(c);
            _cardForced = true;
            return c.Head + ": " + c.Title + ". " + c.Text + " " + c.Where;
        }

        internal string DebugCity()
        {
            Choose(0f);
            _card = null;
            _cityAge = 0f;
            return "THE CITY IS YOURS, " + _steps.Count + " steps, " + NextAreas.Percent(_facts) + " percent.";
        }
    }
}
