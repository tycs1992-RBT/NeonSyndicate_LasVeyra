using System.Text;
using UnityEngine;

namespace NeonSyndicate
{
    // F2 > Artifacts and the calls for the test bot. Every call is one line of C# and answers with words.
    public static partial class Artifacts
    {
        private const int DebugOrder = 64;

        /// <summary>Gives one as if he had taken it (0 to 11), or all twelve with -1 (without the lines on the screen).</summary>
        public static string DebugGrant(int id)
        {
            if (id >= 0)
            {
                if (!ArtifactRules.Valid(id)) return Say("there is no Artifact " + id + " (0 to " + (ArtifactRules.Count - 1) + ", -1 for all)");
                return Say(Grant(id) ? ArtifactRules.Name(id) + " was given. " + DebugState() : ArtifactRules.Name(id) + " is his already");
            }
            BattleSave s = Book;
            s.Artifacts = ArtifactRules.All;
            if (s.Artifact < 0) s.Artifact = 0;
            RaiseChanged();
            return Say("all twelve are his. " + DebugState());
        }

        /// <summary>Puts one on, also in a fight, and gives it first when he does not have it. -1 takes it off.</summary>
        public static string DebugWear(int id)
        {
            if (id >= ArtifactRules.Count) return Say("there is no Artifact " + id);
            if (id >= 0 && !Owns(id))
            {
                BattleSave s = Book;
                s.Artifacts = ArtifactRules.With(s.Artifacts, id);
            }
            Put(id);
            return Say(DebugState());
        }

        /// <summary>Does what one of them does, once, on the nearest enemy within 25 m, whatever he wears.</summary>
        public static string DebugFire(int id)
        {
            ArtifactEffects e = ArtifactEffects.Instance;
            if (e == null) return Say("the effects are not ready");
            if (!ArtifactRules.Valid(id)) return Say("there is no Artifact " + id);
            return Say(ArtifactRules.Name(id) + ": " + e.Fire(id));
        }

        /// <summary>Takes all of them away again: a new playthrough as far as the Artifacts go. What he has earned comes back by itself.</summary>
        public static string DebugClear()
        {
            BattleSave s = Book;
            s.Artifacts = 0;
            s.Artifact = -1;
            s.ArtifactNew = -1;
            RaiseChanged();
            return Say(DebugState());
        }

        /// <summary>Everything about them in one line.</summary>
        public static string DebugState()
        {
            StringBuilder b = new StringBuilder();
            b.Append(Count).Append(" of ").Append(ArtifactRules.Count).Append(" (");
            bool any = false;
            for (int i = 0; i < ArtifactRules.Count; i++)
            {
                if (!Owns(i)) continue;
                b.Append(any ? ", " : "").Append(i).Append(' ').Append(ArtifactRules.Name(i));
                any = true;
            }
            b.Append(any ? "" : "none").Append("), worn ").Append(Worn < 0 ? "none" : ArtifactRules.Name(Worn));
            b.Append(", newest ").Append(Newest).Append(MayChange ? "" : ", not changeable now (a fight)");
            b.Append(" | earned so far:");
            for (int i = 0; i < ArtifactRules.Count; i++)
                if (ArtifactRules.Needs(i) > 0) b.Append(' ').Append(ArtifactRules.Name(i)).Append(' ').Append(Have(i)).Append('/').Append(ArtifactRules.Needs(i)).Append(';');
            b.Append(" | ward edge x").Append(RelicMods.WardEdge.ToString("0.00")).Append(", sees fears ").Append(RelicMods.SeesFears).Append(", tag rest x").Append(RelicMods.TagRest.ToString("0.00"));
            b.Append(", step in ").Append(RelicMods.StepSooner.ToString("0")).Append(" s sooner, far free ").Append(RelicMods.FarFree).Append(", crystals +").Append(RelicMods.MoreCrystals).Append(", blows x").Append(RelicMods.Worth.ToString("0.00"));
            if (ArtifactEffects.Instance != null) b.Append(" | ").Append(ArtifactEffects.Instance.State);
            b.Append(" | hall ").Append(Reliquary.Built ? "stands" : "not built");
            return b.ToString();
        }

        private static string Say(string line)
        {
            Log.Info(LogPrefix + line);
            return line;
        }

        // ================================================================== F2 > Artifacts

        internal static void AddDebugPage() { DebugPages.Register(new MenuPage { Title = "Artifacts", Order = DebugOrder, Draw = DrawDebug }); }

        private static void DrawDebug(Rect body)
        {
            float x = body.x, y = body.y, w = body.width;
            UIKit.Text(new Rect(x, y, w, 26f), "ARTIFACTS", 22, UIKit.Cyan, TextAnchor.MiddleLeft, FontStyle.Bold);
            y += 30f;
            UIKit.Text(new Rect(x, y, w, 92f), DebugState(), 15, Color.white, TextAnchor.UpperLeft, FontStyle.Normal, true, true);
            y += 98f;
            float part = (w - 24f) / 4f;
            if (UIKit.Button(new Rect(x, y, part, 34f), "Give all twelve", false, 16)) DebugGrant(-1);
            if (UIKit.Button(new Rect(x + part + 8f, y, part, 34f), "Take the worn one off", false, 16)) DebugWear(-1);
            if (UIKit.Button(new Rect(x + (part + 8f) * 2f, y, part, 34f), "Take all away", false, 16)) DebugClear();
            if (UIKit.Button(new Rect(x + (part + 8f) * 3f, y, part, 34f), "Show the shelf", false, 16)) { GauntletsPage.OpenArtifacts(); return; }
            y += 44f;
            for (int i = 0; i < ArtifactRules.Count; i++)
            {
                float left = x + (i % 2) * (w * 0.5f + 4f), row = y + i / 2 * 40f, half = w * 0.5f - 4f;
                LookIcons.Draw(new Rect(left, row, 34f, 34f), IconKind.Artifact, i, ArtifactRules.Family(i), -1, Owns(i) ? 1f : 0.35f);
                UIKit.Text(new Rect(left + 42f, row, half - 262f, 34f), i + "  " + ArtifactRules.Name(i), 16, Wears(i) ? UIKit.Gold : Color.white, TextAnchor.MiddleLeft, Wears(i) ? FontStyle.Bold : FontStyle.Normal);
                if (UIKit.Button(new Rect(left + half - 214f, row, 66f, 34f), "Give", false, 15)) DebugGrant(i);
                if (UIKit.Button(new Rect(left + half - 142f, row, 66f, 34f), "Wear", Wears(i), 15)) DebugWear(i);
                // The debug menu pauses the game: the effect is seen as soon as it is closed.
                if (UIKit.Button(new Rect(left + half - 70f, row, 66f, 34f), "Fire", false, 15))
                {
                    if (Game.Menus != null) Game.Menus.Close();
                    DebugFire(i);
                }
            }
        }
    }
}
