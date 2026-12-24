using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The GAUNTLETS tab of the Forge: it makes the three forms that are grown from family crystals (the Ember maul, the
    /// Storm spear and the Void hook, prices in FormEarnRules) and may raise the Resonator's core for its usual price.
    /// Left the four things to choose from, right the chosen one with its price and one button.
    /// </summary>
    public sealed partial class ForgeScreen
    {
        private static readonly ArmKind[] ForgeForms = { ArmKind.EmberMaul, ArmKind.StormSpear, ArmKind.VoidHook };
        private int _gauntletPick;

        private void DrawGauntlets(Rect left, Rect right)
        {
            Label(left.x, left.y, left.width, "GROWN FROM FAMILY CRYSTALS");
            float y = left.y + 32f;
            for (int i = 0; i <= ForgeForms.Length; i++)
            {
                bool core = i == ForgeForms.Length;
                Rect row = new Rect(left.x, y, left.width, 74f);
                if (UIKit.Button(row, "", _gauntletPick == i, 20)) _gauntletPick = i;
                bool chosen = _gauntletPick == i;
                Color c = core ? CrystalUi.Pale : CrystalUi.Family(ForgeForms[i]);
                CrystalUi.Gem(new Rect(row.x + 16f, row.y + 9f, 34f, 56f), c, 1f);
                string name = core ? "The Resonator core" : GauntletRules.Names[(int)ForgeForms[i]];
                string under = core ? CoreLine() : (Gauntlets.Earned(ForgeForms[i]) ? "Yours" : FormEarnRules.ForgeCrystals + " " + FamilyCrystals.Name(GauntletRules.Family(ForgeForms[i])) + "s and two finds");
                UIKit.Text(new Rect(row.x + 66f, row.y + 8f, row.width - 76f, 30f), name, 22, chosen ? Color.black : Color.Lerp(c, Color.white, 0.3f), TextAnchor.MiddleLeft, FontStyle.Bold, !chosen);
                UIKit.Text(new Rect(row.x + 66f, row.y + 40f, row.width - 76f, 24f), under, 16, chosen ? Color.black : new Color(1f, 1f, 1f, 0.75f), TextAnchor.MiddleLeft, FontStyle.Normal, !chosen);
                y += 82f;
            }
            UIKit.Text(new Rect(left.x, y + 6f, left.width, 80f), "Crystal crews leave the crystals of their family. The other forms come from trials, captains and bosses: Pause > GAUNTLETS says where.", 16, new Color(1f, 1f, 1f, 0.7f), TextAnchor.UpperLeft, FontStyle.Normal, true, true);
            if (_gauntletPick >= ForgeForms.Length) DrawForgeCore(right);
            else DrawForgeForm(right, ForgeForms[_gauntletPick]);
        }

        private static string CoreLine()
        {
            CrystalWarSystem war = CrystalWarSystem.Instance;
            return war == null || war.Book == null ? "Rests in this session" : "Level " + war.CoreLevel + " of " + ResonatorRules.MaxCore;
        }

        private void DrawForgeForm(Rect r, ArmKind k)
        {
            Color c = CrystalUi.Family(k);
            float x = r.x + 20f, w = r.width - 40f, y = r.y + 16f;
            Rect crystal = new Rect(r.xMax - 190f, r.y + 20f, 150f, Mathf.Min(330f, r.height - 120f));
            GauntletsPage.BigCrystal(crystal, k, 3, 0f, 1f);
            w -= 200f;
            UIKit.Text(new Rect(x, y, w, 40f), GauntletRules.Names[(int)k], 32, Color.Lerp(c, Color.white, 0.3f), TextAnchor.UpperLeft, FontStyle.Bold);
            UIKit.Text(new Rect(x, y + 44f, w, 60f), GauntletRules.Blurbs[(int)k], 19, Color.white, TextAnchor.UpperLeft, FontStyle.Normal, true, true);
            UIKit.Text(new Rect(x, y + 106f, w, 50f), "In the off hand: " + SpecialRules.Of(k).Name + ".", 17, new Color(1f, 1f, 1f, 0.75f), TextAnchor.UpperLeft, FontStyle.Normal, true, true);
            bool mine = Gauntlets.Earned(k);
            CoreCost cost = FormEarnRules.Price(k);
            bool can = !mine && DrawForgePrice(x, y + 164f, w, cost);
            Rect btn = new Rect(x, r.yMax - 70f, Mathf.Min(300f, w), 56f);
            if (mine)
            {
                UIKit.Text(btn, "This form is yours.", 22, ProgressionUI.Good, TextAnchor.MiddleLeft, FontStyle.Bold);
                return;
            }
            if (!ProgressionUI.Button(btn, "GROW IT", false, 24, can)) return;
            string why;
            bool ok = FormRewards.Forge(k, out why);
            Status(ok ? GauntletRules.Names[(int)k] + " is yours. Leave the Forge to put it on." : why, ok);
        }

        private void DrawForgeCore(Rect r)
        {
            float x = r.x + 20f, w = r.width - 40f, y = r.y + 16f;
            CrystalWarSystem war = CrystalWarSystem.Instance;
            UIKit.Text(new Rect(x, y, w, 40f), "The Resonator core", 32, CrystalUi.Pale, TextAnchor.UpperLeft, FontStyle.Bold);
            if (war == null || war.Book == null)
            {
                UIKit.Text(new Rect(x, y + 44f, w, 60f), "The core rests in this session.", 19, Color.white, TextAnchor.UpperLeft);
                return;
            }
            int level = war.CoreLevel;
            for (int i = 0; i < ResonatorRules.MaxCore; i++)
                CrystalUi.Gem(new Rect(x + i * 34f, y + 84f - (18f + i * 3f), 26f, 18f + i * 3f), i < level ? CrystalUi.Gold : CrystalUi.Pale, i < level ? 1f : 0f);
            UIKit.Text(new Rect(x + 360f, y + 50f, w - 360f, 34f), "Level " + level + " of " + ResonatorRules.MaxCore, 22, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            CoreCost cost = ResonatorRules.CostFrom(level);
            if (cost == null)
            {
                UIKit.Text(new Rect(x, y + 100f, w, 60f), "The core is complete: six sockets, and everything at full strength.", 19, Color.white, TextAnchor.UpperLeft, FontStyle.Normal, true, true);
                return;
            }
            UIKit.Text(new Rect(x, y + 100f, w, 56f), "Next: " + ResonatorRules.NextGives(level), 20, Color.white, TextAnchor.UpperLeft, FontStyle.Bold, true, true);
            bool can = DrawForgePrice(x, y + 164f, w, cost);
            if (!ProgressionUI.Button(new Rect(x, r.yMax - 70f, Mathf.Min(300f, w), 56f), "RAISE THE CORE", false, 24, can)) return;
            string why;
            bool ok = war.RaiseCoreAtForge(out why);
            Status(ok ? "The core is level " + war.CoreLevel + " now." : why, ok);
        }

        /// <summary>The pieces of a price, each with what he has and what it takes. True when all of it is in hand.</summary>
        private static bool DrawForgePrice(float x, float y, float w, CoreCost cost)
        {
            if (cost == null) return false;
            Label(x, y, w, "IT TAKES");
            y += 30f;
            bool all = true;
            if (cost.Money > 0)
            {
                bool rich = Game.Economy != null && Game.Economy.CanAfford(cost.Money);
                all &= rich;
                UIKit.Text(new Rect(x, y, w, 28f), MathUtil.Money(cost.Money), 20, rich ? ProgressionUI.Good : ProgressionUI.Bad, TextAnchor.MiddleLeft, FontStyle.Bold);
                y += 30f;
            }
            for (int i = 0; i < cost.Materials.Count; i++)
            {
                int have = Game.Materials != null ? Game.Materials.Count(cost.Materials[i].Key) : 0, need = cost.Materials[i].Value;
                all &= have >= need;
                WarFamily f;
                if (FamilyCrystals.TryFamily(cost.Materials[i].Key, out f)) CrystalUi.Gem(new Rect(x, y + 1f, 16f, 26f), CrystalUi.Family(f), 1f);
                UIKit.Text(new Rect(x + 26f, y, w - 26f, 28f), MaterialDb.NameOf(cost.Materials[i].Key) + "   " + have + " of " + need, 20, have >= need ? ProgressionUI.Good : ProgressionUI.Bad, TextAnchor.MiddleLeft, FontStyle.Bold);
                y += 30f;
            }
            return all;
        }
    }
}
