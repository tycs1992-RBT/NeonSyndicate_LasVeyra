using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The GAUNTLETS tab of the Forge: it makes the three forms that are grown from family crystals (the Ember maul, the
    /// Storm spear and the Void hook, prices in FormEarnRules) and may raise the Resonator's core for its usual price.
    /// Left the things to choose from, right the chosen one with its price and one button. The last row shapes loot
    /// gauntlets (shells): it raises the level of one he wears or picked on the page, and changes one of its traits.
    /// </summary>
    public sealed partial class ForgeScreen
    {
        private static readonly ArmKind[] ForgeForms = { ArmKind.EmberMaul, ArmKind.StormSpear, ArmKind.VoidHook };
        private int _gauntletPick, _shellUid, _shellSlot, _changedUid, _changedOld = -1, _changedNew = -1;

        private void DrawGauntlets(Rect left, Rect right)
        {
            Label(left.x, left.y, left.width, "GROWN FROM FAMILY CRYSTALS");
            float y = left.y + 32f;
            for (int i = 0; i <= ForgeForms.Length + 1; i++)
            {
                bool core = i == ForgeForms.Length;
                if (i > ForgeForms.Length) { DrawShellRow(new Rect(left.x, y, left.width, 74f), i); y += 82f; continue; }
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
            UIKit.Text(new Rect(left.x, y + 6f, left.width, 80f), "Crystal crews leave the crystals of their family. The other styles come from trials, captains and bosses: Pause > GAUNTLETS says where.", 16, new Color(1f, 1f, 1f, 0.7f), TextAnchor.UpperLeft, FontStyle.Normal, true, true);
            if (_gauntletPick > ForgeForms.Length) DrawForgeShell(right);
            else if (_gauntletPick == ForgeForms.Length) DrawForgeCore(right);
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
            UIKit.Text(new Rect(x, y + 106f, w, 50f), "As your second pair: " + SpecialRules.Of(k).Name + ".", 17, new Color(1f, 1f, 1f, 0.75f), TextAnchor.UpperLeft, FontStyle.Normal, true, true);
            bool mine = Gauntlets.Earned(k);
            CoreCost cost = FormEarnRules.Price(k);
            bool can = !mine && DrawForgePrice(x, y + 164f, w, cost);
            Rect btn = new Rect(x, r.yMax - 70f, Mathf.Min(300f, w), 56f);
            if (mine)
            {
                UIKit.Text(btn, "This style is yours.", 22, ProgressionUI.Good, TextAnchor.MiddleLeft, FontStyle.Bold);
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

        // ================================================================== loot gauntlets (shells)

        private void DrawShellRow(Rect row, int index)
        {
            if (UIKit.Button(row, "", _gauntletPick == index, 20)) _gauntletPick = index;
            bool chosen = _gauntletPick == index;
            int worn = 0;
            for (int i = 0; i < GauntletRules.Forms; i++) if (LootGauntlets.WornOf((ArmKind)i) != null) worn++;
            LookIcons.Draw(new Rect(row.x + 6f, row.y + 10f, 54f, 54f), IconKind.Form, (int)Gauntlets.Main, GauntletRules.Family(Gauntlets.Main), 3);
            UIKit.Text(new Rect(row.x + 66f, row.y + 8f, row.width - 76f, 30f), "Shape a loot gauntlet", 22, chosen ? Color.black : CrystalUi.Gold, TextAnchor.MiddleLeft, FontStyle.Bold, !chosen);
            UIKit.Text(new Rect(row.x + 66f, row.y + 40f, row.width - 76f, 24f), worn == 0 ? "Raise its level, change a trait" : "You wear " + worn + ": raise a level, change a trait", 16, chosen ? Color.black : new Color(1f, 1f, 1f, 0.75f), TextAnchor.MiddleLeft, FontStyle.Normal, !chosen);
        }

        /// <summary>The shells the Forge works on: every one he wears, and the one picked on the page. Returns how many.</summary>
        private int ForgeShells(LootGauntletSave[] into)
        {
            int n = 0;
            LootGauntletSave picked = LootGauntlets.Find(GauntletsPage.PickedShell);
            if (picked != null) into[n++] = picked;
            for (int i = 0; i < GauntletRules.Forms && n < into.Length; i++)
            {
                LootGauntletSave s = LootGauntlets.WornOf((ArmKind)i);
                if (s != null && !ReferenceEquals(s, picked)) into[n++] = s;
            }
            return n;
        }

        private readonly LootGauntletSave[] ShellChoice = new LootGauntletSave[GauntletRules.Forms + 1];

        private void DrawForgeShell(Rect r)
        {
            float x = r.x + 20f, w = r.width - 40f, y = r.y + 14f;
            Label(x, y, w, "SHAPE A LOOT GAUNTLET");
            UIKit.Text(new Rect(x + 250f, y, w - 250f, 24f), "the ones you wear, and the one picked in Pause > GAUNTLETS > SHELLS", 15, new Color(1f, 1f, 1f, 0.6f), TextAnchor.UpperLeft);
            y += 30f;
            int count = ForgeShells(ShellChoice);
            if (count == 0)
            {
                UIKit.Text(new Rect(x, y + 10f, w, 80f), "You wear no loot gauntlet and picked none. They come out of breaches: close one and open its chest.", 20, Color.white, TextAnchor.UpperLeft, FontStyle.Normal, true, true);
                return;
            }
            LootGauntletSave s = null;
            for (int i = 0; i < count; i++) if (ShellChoice[i].Uid == _shellUid) s = ShellChoice[i];
            if (s == null) { s = ShellChoice[0]; _shellUid = s.Uid; _shellSlot = 0; }
            const float cell = 60f;
            int perRow = Mathf.Max(1, Mathf.FloorToInt((w + 6f) / (cell + 6f)));
            for (int i = 0; i < count; i++)
            {
                Rect c = new Rect(x + i % perRow * (cell + 6f), y + i / perRow * (cell + 6f), cell, cell);
                bool hot, focused;
                bool click = ProgressionUI.Hotspot(c, out hot, out focused);
                bool on = ShellChoice[i].Uid == _shellUid;
                CrystalUi.Panel(c, GauntletsPage.ShellColor(ShellChoice[i]), hot || on ? 1f : 0.8f, on ? 0.84f : 0.62f);
                GauntletsPage.ShellIcon(new Rect(c.x + 4f, c.y + 4f, cell - 8f, cell - 8f), ShellChoice[i], 1f);
                if (on) UIKit.Frame(c, Color.white, 2f);
                if (focused) UIKit.Frame(new Rect(c.x - 3f, c.y - 3f, c.width + 6f, c.height + 6f), UIKit.Cyan, 3f);
                if (click) { _shellUid = ShellChoice[i].Uid; _shellSlot = 0; s = ShellChoice[i]; }
            }
            y += ((count + perRow - 1) / perRow) * (cell + 6f) + 6f;

            ArmKind form = (ArmKind)s.Form;
            WarFamily f = GauntletRules.Family(form);
            Color rarity = GauntletsPage.ShellColor(s);
            GauntletsPage.ShellIcon(new Rect(x, y, 72f, 72f), s, 1f);
            UIKit.Text(new Rect(x + 84f, y, w - 84f, 34f), LootGauntletRules.NameOf(s), 28, s.Named >= 0 ? CrystalUi.Gold : Color.Lerp(rarity, Color.white, 0.35f), TextAnchor.MiddleLeft, FontStyle.Bold);
            int now = GauntletShellLayout.Percent(LootGauntletRules.Worth(s));
            string state = LootGauntlets.IsWorn(s) ? "worn on your " : "in the bag, for your ";
            UIKit.Text(new Rect(x + 84f, y + 36f, w - 84f, 26f), GauntletsPage.ShellUnder(s) + ", worth " + GauntletShellLayout.Signed(now) + ", " + state + GauntletRules.Names[s.Form], 18, Color.white, TextAnchor.MiddleLeft);
            y += 82f;

            // Raise its level.
            Label(x, y, w, "RAISE ITS LEVEL");
            y += 26f;
            bool top = s.Level >= LootGauntletRules.TopLevel;
            Rect raise = new Rect(r.xMax - 20f - 230f, y, 230f, 52f);
            if (top) UIKit.Text(new Rect(x, y, w - 250f, 28f), "Level " + s.Level + ": it cannot grow further.", 20, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            else
            {
                int after = GauntletShellLayout.Percent(LootGauntletRules.Worth(s) + LootGauntletRules.PerLevel), cost = LootGauntletRules.RaiseCost(s), have = FamilyCrystals.Count(f);
                UIKit.Text(new Rect(x, y, w - 250f, 28f), "Level " + s.Level + " to " + (s.Level + 1) + "     worth " + GauntletShellLayout.Signed(now) + " to " + GauntletShellLayout.Signed(after), 20, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
                LookIcons.Draw(new Rect(x - 2f, y + 29f, 26f, 26f), IconKind.Crystal, (int)f, f);
                UIKit.Text(new Rect(x + 30f, y + 28f, w - 280f, 28f), FamilyCrystals.Name(f) + "   " + have + " of " + cost, 20, have >= cost ? ProgressionUI.Good : ProgressionUI.Bad, TextAnchor.MiddleLeft, FontStyle.Bold);
                if (ProgressionUI.Button(raise, "RAISE IT", false, 22, have >= cost))
                {
                    string why;
                    bool ok = LootGauntlets.Raise(s.Uid, out why);
                    Status(ok ? LootGauntletRules.NameOf(s) + " is level " + s.Level + " now." : why, ok);
                }
            }
            y += 66f;

            // Change one trait.
            Label(x, y, w, "CHANGE ONE TRAIT");
            if (s.Named >= 0) UIKit.Text(new Rect(x + 210f, y, w - 210f, 24f), "its own rule always stays", 15, CrystalUi.Gold, TextAnchor.UpperLeft);
            y += 26f;
            if (_shellSlot >= s.Traits.Count) _shellSlot = 0;
            for (int i = 0; i < s.Traits.Count && i < GauntletShellLayout.TraitRows; i++)
            {
                int id = s.Traits[i];
                if (id < 0 || id >= LootGauntletRules.Traits.Length) continue;
                Rect row = new Rect(x, y, w, 46f);
                bool stays = s.Rarity == (int)Rarity.Mythic && i == 0, on = _shellSlot == i;
                if (UIKit.Button(row, "", on, 18)) _shellSlot = i;
                LookIcons.Draw(new Rect(row.x + 4f, row.y + 3f, 40f, 40f), IconKind.Trait, id, f, s.Rarity);
                UIKit.Text(new Rect(row.x + 52f, row.y, 170f, row.height), LootGauntletRules.Traits[id].Name + (stays ? " (stays)" : ""), 18, on ? Color.black : Color.white, TextAnchor.MiddleLeft, FontStyle.Bold, !on);
                UIKit.Text(new Rect(row.x + 226f, row.y + 2f, row.width - 232f, row.height - 4f), LootGauntletRules.Traits[id].Line, 15, on ? Color.black : new Color(1f, 1f, 1f, 0.85f), TextAnchor.MiddleLeft, FontStyle.Normal, !on, true);
                y += 50f;
            }
            int crystals = FamilyCrystals.Count(f), chunks = Game.Materials != null ? Game.Materials.Count("shard_chunk") : 0;
            bool can = crystals >= LootGauntlets.RerollCrystals && chunks >= LootGauntlets.RerollChunks;
            LookIcons.Draw(new Rect(x - 2f, y + 5f, 26f, 26f), IconKind.Crystal, (int)f, f);
            UIKit.Text(new Rect(x + 30f, y + 4f, w - 280f, 28f), FamilyCrystals.Name(f) + "   " + crystals + " of " + LootGauntlets.RerollCrystals, 20, crystals >= LootGauntlets.RerollCrystals ? ProgressionUI.Good : ProgressionUI.Bad, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Text(new Rect(x + 30f, y + 30f, w - 280f, 28f), MaterialDb.NameOf("shard_chunk") + "   " + chunks + " of " + LootGauntlets.RerollChunks, 20, chunks >= LootGauntlets.RerollChunks ? ProgressionUI.Good : ProgressionUI.Bad, TextAnchor.MiddleLeft, FontStyle.Bold);
            if (ProgressionUI.Button(new Rect(r.xMax - 20f - 230f, y + 4f, 230f, 52f), "CHANGE IT", false, 22, can) && _shellSlot < s.Traits.Count)
            {
                int old = s.Traits[_shellSlot];
                string why;
                bool ok = LootGauntlets.Reroll(s.Uid, _shellSlot, out why);
                if (ok) { _changedUid = s.Uid; _changedOld = old; _changedNew = s.Traits[_shellSlot]; }
                Status(ok ? LootGauntletRules.Traits[old].Name + " became " + LootGauntletRules.Traits[s.Traits[_shellSlot]].Name + "." : why, ok);
            }
            y += 66f;

            // What the last change did: before and after beside each other.
            if (_changedUid != s.Uid || _changedOld < 0 || _changedNew < 0 || y + 58f > r.yMax) return;
            float half = (w - 50f) * 0.5f;
            DrawChanged(new Rect(x, y, half, 58f), "BEFORE", _changedOld, f, s.Rarity, 0.55f);
            UIKit.Text(new Rect(x + half, y, 50f, 58f), ">", 30, CrystalUi.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            DrawChanged(new Rect(x + half + 50f, y, half, 58f), "NOW", _changedNew, f, s.Rarity, 1f);
        }

        private static void DrawChanged(Rect r, string head, int trait, WarFamily f, int rarity, float strength)
        {
            CrystalUi.Panel(r, strength >= 1f ? ProgressionUI.Good : CrystalUi.Pale, strength, 0.6f);
            LookIcons.Draw(new Rect(r.x + 6f, r.y + 7f, 44f, 44f), IconKind.Trait, trait, f, rarity, strength);
            UIKit.Text(new Rect(r.x + 58f, r.y + 4f, r.width - 62f, 16f), head, 12, strength >= 1f ? ProgressionUI.Good : new Color(1f, 1f, 1f, 0.6f), TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Text(new Rect(r.x + 58f, r.y + 19f, r.width - 62f, 20f), LootGauntletRules.Traits[trait].Name, 17, new Color(1f, 1f, 1f, strength), TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Text(new Rect(r.x + 58f, r.y + 37f, r.width - 62f, 19f), LootGauntletRules.Traits[trait].Line, 13, new Color(1f, 1f, 1f, strength * 0.85f), TextAnchor.MiddleLeft);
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
