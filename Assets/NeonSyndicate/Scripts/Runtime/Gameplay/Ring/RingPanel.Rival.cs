using UnityEngine;

namespace NeonSyndicate
{
    // The page RIVAL: his three fights, what each of them is, what it needs in the story and whether it was won.
    public sealed partial class RingPanel
    {
        private int _rival = 1;

        private void OpenRival()
        {
            _page = Page.Rival;
            _note = "";
            _rival = RingSystem.RivalSuggested();
        }

        private void DrawRival(Rect p)
        {
            float x, w, y;
            Head(p, "ILVEN SARROW, THE PALE HEIR", "The last of a Veyari house, and his white beast Vesk. The ring catches you as always.", out x, out w, out y);
            bool open = RingSystem.RivalOpen(_rival);

            // First on the page, so the pad starts here: one press calls him.
            float bw = Mathf.Min(560f, w * 0.42f);
            if (UIKit.Button(new Rect(x, y, bw, 64f), open ? "CALL HIM: " + RivalRules.Title(_rival).ToUpperInvariant() : "NOT YET", false, 24))
            {
                if (open) Start(Then.Rival);
                else _note = RivalRules.Needs(_rival);
            }
            if (UIKit.Button(new Rect(x + bw + 14f, y, 260f, 64f), "BACK", false, 24))
            {
                _page = Page.Choose;
                _note = "";
            }
            UIKit.Text(new Rect(x + bw + 300f, y, w - bw - 300f, 64f), "You fight with your own hands and your own pet. When it is too young for him, the ring lends you one.", 17, Soft, TextAnchor.MiddleLeft, FontStyle.Normal, true, true);
            y += 84f;

            const float gap = 14f;
            float ch = Mathf.Min(190f, (p.yMax - 44f - y - gap * 2f) / 3f);
            for (int f = 1; f <= RivalRules.Fights; f++)
            {
                Rect r = new Rect(x, y + (f - 1) * (ch + gap), w, ch);
                bool chosen = f == _rival, may = RingSystem.RivalOpen(f), won = RingSystem.RivalWon(f);
                if (UIKit.Button(r, "", chosen, 20))
                {
                    if (chosen && may) Start(Then.Rival);
                    _rival = f;
                    _note = "";
                }
                Color ink = chosen ? Color.black : Color.white, soft = chosen ? new Color(0f, 0f, 0f, 0.8f) : Soft;
                float tx = r.x + 22f, tw = r.width - 44f;
                UIKit.Text(new Rect(tx, r.y + 12f, tw * 0.6f, 40f), f + "   " + RivalRules.Title(f), 30, ink, TextAnchor.MiddleLeft, FontStyle.Bold, !chosen);
                string state = won ? "Won. He comes again when you call." : may ? "He is ready." : "Not yet.";
                Color sc = chosen ? Color.black : won ? UIKit.Gold : may ? UIKit.Health : Soft;
                UIKit.Text(new Rect(tx + tw * 0.5f, r.y + 12f, tw * 0.5f, 40f), state, 20, sc, TextAnchor.MiddleRight, FontStyle.Bold, !chosen);
                UIKit.Text(new Rect(tx, r.y + 56f, tw, 56f), RivalRules.Tells(f), 20, soft, TextAnchor.UpperLeft, FontStyle.Normal, !chosen, true);
                if (!may) UIKit.Text(new Rect(tx, r.yMax - 40f, tw, 30f), RivalRules.Needs(f), 18, chosen ? Color.black : UIKit.Gold, TextAnchor.MiddleLeft, FontStyle.Bold, !chosen);
                else if (!won) UIKit.Text(new Rect(tx, r.yMax - 40f, tw, 30f), Pays(f), 18, chosen ? Color.black : UIKit.Gold, TextAnchor.MiddleLeft, FontStyle.Bold, !chosen);
            }
        }

        private static string Pays(int f)
        {
            int n = RivalRules.Crystals(f), s = RivalRules.Stones(f);
            string crystals = n <= 0 ? "" : f == 1 ? n + " Glass crystals" : n + " crystals of each family";
            string stones = s <= 0 ? "" : s == 1 ? "a facet stone" : s + " facet stones";
            return "The first win gives " + crystals + (crystals.Length > 0 && stones.Length > 0 ? " and " : "") + stones + ".";
        }
    }
}
