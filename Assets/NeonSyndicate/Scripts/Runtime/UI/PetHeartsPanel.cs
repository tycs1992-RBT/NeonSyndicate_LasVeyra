using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The crystal hearts on the BONDS page: which heart the pet carries and what it does, and one button per heart. A
    /// won heart is set with a click; one that is missing shows what it costs and is made from materials there.
    /// </summary>
    public static class PetHeartsPanel
    {
        /// <summary>Height this row takes on the page.</summary>
        public const float Height = 112f;

        /// <summary>Draws the row and returns the place below it.</summary>
        public static float Draw(Rect r, BondSystem b, CompanionRecord c, ref string message)
        {
            WarFamily worn = BondSystem.HeartOf(c);
            UIKit.Text(new Rect(r.x, r.y, r.width, 22f), "Crystal heart: " + PetHeartRules.Title(worn) + ". It leaves " + PetHeartRules.MarkName(worn) + ". On foot: hold " + (Pad.Connected && Pad.LastUsed ? Pad.Tag(PadButton.LB) + " + D-pad up" : "U") + " to swap.", 16, PetHeartRules.Ink(worn), TextAnchor.UpperLeft, FontStyle.Bold);
            UIKit.Text(new Rect(r.x, r.y + 21f, r.width, 20f), PetHeartRules.Effect(worn), 15, new Color(0.85f, 0.87f, 0.9f), TextAnchor.UpperLeft);
            float gap = 12f, bw = (r.width - gap * (PetHeartRules.Families - 1)) / PetHeartRules.Families;
            for (int i = 0; i < PetHeartRules.Families; i++)
            {
                WarFamily f = (WarFamily)i;
                Rect br = new Rect(r.x + i * (bw + gap), r.y + 44f, bw, 34f);
                if (b.OwnsHeart(c, f))
                {
                    if (UIKit.Button(br, PetHeartRules.Title(f) + " heart", f == worn, 17)) b.SetHeart(c.Uid, f, out message);
                }
                else
                {
                    bool can = BondSystem.CanCraftHeart(f);
                    if (ProgressionUI.Button(br, "Craft the " + PetHeartRules.Title(f) + " heart", false, 16, can)) b.TryCraftHeart(f, out message);
                    UIKit.Text(new Rect(br.x, br.yMax + 1f, bw, 20f), BondSystem.HeartCostText(f), 13, can ? ProgressionUI.Good : ProgressionUI.Dim, TextAnchor.UpperLeft);
                }
                UIKit.Rect(new Rect(br.x, br.yMax - 3f, bw, 3f), PetHeartRules.Crystal(f));
            }
            return r.y + Height - 8f;
        }
    }
}
