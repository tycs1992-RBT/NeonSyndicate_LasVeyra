using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The pet on the calm screen: a small card with its crystal heart, its name and its health. It opens to the full card
    /// when the pet is hurt, in a fight, and for a moment after one of its buttons.
    /// </summary>
    public sealed partial class BondSystem
    {
        /// <summary>A pet button was just used, is held, or its key hint shows.</summary>
        internal bool CalmTouched
        {
            get { return Time.unscaledTime - _cmdAtH8S < 0.2f || HoldProgress > 0f || BraceCapacity01 >= 0f || Time.unscaledTime < _hintUntil; }
        }

        private void DrawCalmCard(Rect panel, CompanionRecord r, CompanionProfile prof, PlayerController pl)
        {
            if (!CalmHud.On)
            {
                DrawCardH8S(panel, r, prof, pl);
                DrawLinkHud(panel, r, pl);
                return;
            }
            float open = CalmHud.Alpha(CalmBlock.PetDetail), small = open > 0f ? 0f : CalmHud.Alpha(CalmBlock.Pet);
            if (open > 0f)
            {
                CalmHud.Part(CalmBlock.PetDetail);
                DrawCardH8S(panel, r, prof, pl);
                DrawLinkHud(panel, r, pl);
            }
            else if (small > 0f)
            {
                CalmHud.Part(CalmBlock.Pet);
                DrawSmallCard(CalmLayout.PetSmall(panel), r, prof, pl);
            }
            CalmHud.Part(CalmBlock.World);
        }

        /// <summary>Where the pet's lines begin: above the card that shows now.</summary>
        private static float CalmLineBase(Rect panel)
        {
            return CalmHud.On ? Mathf.Lerp(CalmLayout.PetSmall(panel).y + 4f, panel.y, CalmHud.Alpha(CalmBlock.PetDetail)) : panel.y;
        }

        private void DrawSmallCard(Rect box, CompanionRecord r, CompanionProfile prof, PlayerController pl)
        {
            RefreshCardH8S(r, prof, pl);
            bool full = PetHeartRules.Full(_linkMeter) && BondRules.CanCombatAssist(r.Rank);
            UIKit.Rect(box, new Color(0f, 0f, 0f, 0.42f));
            UIKit.Rect(new Rect(box.x, box.y, 3f, box.height), prof.Accent);
            // The portrait: its crystal heart on a dark disc.
            Vector2 c = new Vector2(box.x + 27f, box.center.y);
            UIKit.Tex(new Rect(c.x - 18f, c.y - 18f, 36f, 36f), UIKit.Circle, new Color(prof.Accent.r * 0.25f, prof.Accent.g * 0.25f, prof.Accent.b * 0.25f, 0.9f));
            UIKit.Tex(new Rect(c.x - 18f, c.y - 18f, 36f, 36f), UIKit.Ring, prof.Accent);
            HeartSign(c, 22f, PetHeartRules.Crystal(HeartOf(r)), 1f);
            float x = box.x + 54f, w = box.width - 64f;
            UIKit.Text(new Rect(x, box.y + 6f, w, 22f), NameOf(r), 16, Color.white, TextAnchor.UpperLeft, FontStyle.Bold);
            // The link strike is ready: its button, in gold.
            if (full) UIKit.Text(new Rect(x, box.y + 6f, w, 22f), Pad.Connected && Pad.LastUsed ? "LB + UP" : "U", 14, UIKit.Gold, TextAnchor.UpperRight, FontStyle.Bold);
            UIKit.Bar(new Rect(x, box.y + 31f, w, 5f), r.Health01, CompanionCardRulesH8S.LowHealth(r.Health01) ? new Color(1f, 0.36f, 0.3f) : UIKit.Health, new Color(1f, 1f, 1f, 0.16f));
        }
    }
}
