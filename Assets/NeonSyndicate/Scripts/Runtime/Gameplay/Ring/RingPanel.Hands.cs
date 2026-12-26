using UnityEngine;

namespace NeonSyndicate
{
    // The page HAND MOVES: the ten moves of his bare hands with their buttons, what the family on his main hand makes of each of
    // them, a tick when he has done it, and the practice.
    public sealed partial class RingPanel
    {
        private void DrawHands(Rect p)
        {
            RingSetup s = Ring.Setup;
            s.Fix(BondSystem.LoanNames.Length);
            WarFamily f = GauntletRules.Family((ArmKind)s.Main);
            Color tint = CrystalUi.Family(f);
            bool pad = Pad.Connected && Pad.LastUsed;
            float x, w, y;
            Head(p, "THE TEN HAND MOVES", "Every pair of gauntlets can do them. Each family does them in its own way.", out x, out w, out y);

            // First on the page, so the pad starts here: one press begins the practice.
            float bw = (w - 4f * 14f) / 6f;
            if (UIKit.Button(new Rect(x, y, bw * 2f, 64f), RingSystem.HandsDone ? "PRACTICE AGAIN" : "PRACTICE THEM ALL", false, 26)) Start(Then.Hands);
            for (int i = 0; i < 4; i++)
            {
                WarFamily k = (WarFamily)i;
                if (!UIKit.Button(new Rect(x + bw * 2f + 14f + i * (bw * 0.78f + 10f), y, bw * 0.78f, 64f), RingRules.FamilyNames[i].ToUpperInvariant(), k == f, 22) || k == f) continue;
                // The first style of the family goes on the main hand; what was there takes its place when it is the same.
                if (s.Off == i) s.Off = s.Main;
                s.Main = i;
            }
            if (UIKit.Button(new Rect(p.xMax - 30f - bw * 0.7f, y, bw * 0.7f, 64f), "BACK", false, 24))
            {
                _page = Page.Choose;
                _note = "";
            }
            y += 74f;
            UIKit.Text(new Rect(x, y, w, 28f), HandMoveWords.FamilyNames[(int)f] + ": " + HandMoveWords.FamilySays[(int)f], 20, tint, TextAnchor.MiddleLeft, FontStyle.Bold);
            y += 36f;

            const int rows = 5;
            // The three links between the moves stand in one strip below them.
            float strip = 116f, gap = 10f, cw = (w - gap) * 0.5f, ch = (p.yMax - 42f - strip - gap - y - gap * (rows - 1)) / rows;
            for (int i = 0; i < HandMoveRules.Moves; i++)
            {
                Rect r = new Rect(x + (i / rows) * (cw + gap), y + (i % rows) * (ch + gap), cw, ch);
                bool known = MoveBook.Known(HandMoveWords.Ids[i]);
                UIKit.Rect(r, UIKit.PanelLight);
                UIKit.Rect(new Rect(r.x, r.y, 5f, r.height), new Color(tint.r, tint.g, tint.b, known ? 1f : 0.35f));
                float tx = r.x + 18f, tw = r.width - 32f;
                UIKit.Text(new Rect(tx, r.y + 6f, tw * 0.5f, 30f), (i + 1) + "  " + HandMoveWords.Names[i], 22, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
                UIKit.Text(new Rect(tx + tw * 0.44f, r.y + 6f, tw * 0.56f, 30f), pad ? MoveBook.PadNames(HandMoveWords.Pads[i]) : HandMoveWords.Keys[i], 18, UIKit.Gold, TextAnchor.MiddleRight, FontStyle.Bold);
                UIKit.Text(new Rect(tx, r.y + 36f, tw, r.height - 62f), HandMoveWords.Says[i], 17, Soft, TextAnchor.UpperLeft, FontStyle.Normal, true, true);
                UIKit.Text(new Rect(tx, r.yMax - 30f, tw - 90f, 26f), HandMoveWords.Family((HandMove)i, f), 18, tint, TextAnchor.MiddleLeft, FontStyle.Bold);
                UIKit.Text(new Rect(r.xMax - 104f, r.yMax - 30f, 90f, 26f), known ? "done" : "not yet", 16, known ? UIKit.Health : new Color(1f, 1f, 1f, 0.45f), TextAnchor.MiddleRight, FontStyle.Bold);
            }
            DrawLinks(new Rect(x, p.yMax - 42f - strip, w, strip), f, tint, pad);
        }

        /// <summary>One move opens the next: the three links with their buttons, and a tick when he has done one.</summary>
        private static void DrawLinks(Rect p, WarFamily f, Color tint, bool pad)
        {
            const float gap = 10f;
            float w = (p.width - gap * (LinkRules.Count - 1)) / LinkRules.Count;
            for (int i = 0; i < LinkRules.Count; i++)
            {
                Rect r = new Rect(p.x + i * (w + gap), p.y, w, p.height);
                bool known = MoveBook.Known(LinkWords.Ids[i]);
                UIKit.Rect(r, UIKit.PanelLight);
                UIKit.Rect(new Rect(r.x, r.y, r.width, 4f), new Color(tint.r, tint.g, tint.b, known ? 1f : 0.35f));
                float tx = r.x + 14f, tw = r.width - 26f;
                UIKit.Text(new Rect(tx, r.y + 8f, tw - 70f, 26f), LinkWords.Names[i], 20, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
                UIKit.Text(new Rect(r.xMax - 82f, r.y + 8f, 70f, 26f), known ? "done" : "not yet", 16, known ? UIKit.Health : new Color(1f, 1f, 1f, 0.45f), TextAnchor.MiddleRight, FontStyle.Bold);
                UIKit.Text(new Rect(tx, r.y + 36f, tw, 24f), pad ? MoveBook.PadNames(LinkWords.Pads[i]) : LinkWords.Keys[i], 17, UIKit.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
                string pet = LinkWords.Pet(i, f);
                UIKit.Text(new Rect(tx, r.y + 60f, tw, r.height - 64f), pet.Length > 0 ? pet : LinkWords.Says[i], 16, pet.Length > 0 ? tint : Soft, TextAnchor.UpperLeft, FontStyle.Normal, true, true);
            }
        }
    }
}
