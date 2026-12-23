using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What follows the choice at a full siphon, once the book has recorded it, and the counterattack after a Claim.
    /// Claim: the keep flies Malik's colours (its banners, beacon and map marker), tribute builds up in the game's own
    /// money and the keep's material (collected at the Heartshard), and the syndicate comes back once: the book announces
    /// the attack at least two in-game hours ahead and never starts it during a story mission or another fight; the
    /// player who is there fights it with the same wave director (attackers come from outside the walls), and one who is
    /// away loses at most a quarter of the stored tribute. Shatter: one large loot burst (guns, money and material), a
    /// large reputation loss with the keep's syndicate and a gain with its rival; the book rebuilds the keep after seven
    /// in-game days. Strains, levels and Bonds are never taken.
    /// </summary>
    public sealed partial class CrystalWarSystem
    {
        private void ApplyChoice(KeepView view, SiegeChoice choice, KeepStatus before)
        {
            Vector3 heart = view.Center + Vector3.up * KeepGeometry.CoreHeight;
            if (choice == SiegeChoice.Claim)
            {
                CrystalWarSounds.Play(CrystalWarSounds.Clip.Claim, heart, 1f, 1f, 220f);
                if (Game.Fx != null)
                {
                    Game.Fx.Flash(heart, KeepLook.Malik, 9f, 24f, 0.6f);
                    Game.Fx.CrystalBurst(heart, KeepLook.Malik, 50, 1.8f);
                }
                Banner(view.Definition.title.ToUpperInvariant() + " CLAIMED", "Your colours fly over the keep. Tribute builds up at the Heartshard; the syndicate comes back every day or two, and you will be warned.",
                       KeepLook.Malik, 7f);
                return;
            }
            CrystalWarSounds.Play(CrystalWarSounds.Clip.Shatter, heart, 1f, 1f, 240f);
            if (Game.Fx != null)
            {
                Game.Fx.GlassBurst(heart, KeepLook.Glow(view.Family), 140);
                Game.Fx.Flash(heart, KeepLook.Glow(view.Family), 12f, 30f, 0.7f);
            }
            if (Game.Cam != null) Game.Cam.Shake(0.6f);
            ShatterBurst(view, before != null ? before.Level : view.Definition.level);
            ShatterReputation(view);
            Banner("HEARTSHARD SHATTERED", view.Definition.title + " lies in ruins. " + FactionName(view.Definition.faction) +
                   " will rebuild it in seven in-game days, a level stronger.", UIKit.Pink, 7f);
        }

        /// <summary>The Shatter loot burst: guns, piles of money and the keep's material, scattered around the plinth.</summary>
        private void ShatterBurst(KeepView view, int level)
        {
            KeepDefinition d = view.Definition;
            int guns = WarOutcomeRules.ShatterGuns(level);
            if (Game.Loot != null)
                for (int i = 0; i < guns; i++)
                {
                    try
                    {
                        LootGun g = Game.Loot.NewGun(GearScore.Bump(Rarity.Rare), LootSource.Champion);
                        if (g != null) Game.Loot.SpawnDrop(g, view.World(Around(i, guns, 3.2f)), true);
                    }
                    catch (System.Exception e) { Log.Exception(LogPrefix + "Shatter gun", e); }
                }
            int money = WarOutcomeRules.ShatterMoney(level, d.tributeMoney);
            if (Game.Pickups != null && money > 0)
                for (int i = 0; i < 4; i++) Game.Pickups.SpawnCash(view.World(Around(i, 4, 2.2f) + Vector3.up * 0.3f), Mathf.Max(1, money / 4));
            int material = WarOutcomeRules.ShatterMaterial(level, d.tributeMaterialCount);
            if (Game.Materials != null && material > 0) Game.Materials.Add(d.tributeMaterial, material, true);
            Log.Info(LogPrefix + d.title + ": Shatter burst of " + guns + " guns, " + money + " money, " + material + " " + d.tributeMaterial + ".");
        }

        private static Vector3 Around(int i, int n, float radius)
        {
            float a = (i + 0.5f) / Mathf.Max(1, n) * Mathf.PI * 2f;
            return new Vector3(Mathf.Sin(a) * radius, KeepGeometry.FloorTop + 0.4f, Mathf.Cos(a) * radius);
        }

        private void ShatterReputation(KeepView view)
        {
            if (Game.Factions == null) return;
            FactionDef owner = FactionDb.Get(view.Definition.faction);
            Game.Factions.AddRep(view.Definition.faction, -WarOutcomeRules.ShatterRepLoss, "Shattered the Heartshard of " + view.Definition.title);
            if (owner != null && !string.IsNullOrEmpty(owner.Rival) && FactionDb.Get(owner.Rival) != null)
                Game.Factions.AddRep(owner.Rival, WarOutcomeRules.ShatterRivalGain, "Shattered a rival's Heartshard");
        }

        /// <summary>The Heartshard of a claimed keep pays out its stored tribute (money and the keep's material).</summary>
        private void CollectTributeAt(KeepView view)
        {
            if (Book == null || view == null) return;
            KeepDefinition d = view.Definition;
            int money, material;
            if (!Book.CollectTribute(d.id, out money, out material))
            {
                Note("Nothing stored yet. Tribute builds up for every in-game day, for up to three days.", 4f);
                return;
            }
            if (Game.Economy != null && money > 0) Game.Economy.Earn(money, "Crystal War tribute");
            if (Game.Materials != null && material > 0) Game.Materials.Add(d.tributeMaterial, material, true);
            MaterialDef m = MaterialDb.Get(d.tributeMaterial);
            Note("Tribute from " + d.title + ": " + MathUtil.Money(money) + (material > 0 ? " and " + material + " " + (m != null ? m.Name : d.tributeMaterial) : "") + ".", 5f);
            CrystalWarSounds.Play(CrystalWarSounds.Clip.Chime, view.Center + Vector3.up * 1.5f, 0.9f, 1.1f, 40f);
            Log.Info(LogPrefix + d.title + ": tribute collected, " + money + " money and " + material + " " + d.tributeMaterial + ".");
        }

        // ================================================================== the counterattack

        /// <summary>Every frame: a counterattack the book started raises its attackers (the waves come from outside the walls).</summary>
        private void TickCounterattack()
        {
            string attack = Book.ActiveAttack;
            if (attack == null) return;
            if (_garrison != null && _garrison.View.Definition.id == attack) return;
            KeepView v = View(attack);
            if (v == null) return;
            ClearGarrison("a counterattack began");
            try { _garrison = new KeepGarrison(v, transform, Game.Seed * 17 + v.Index * 104729 + Book.Revision, null); }
            catch (System.Exception e) { Log.Exception(LogPrefix + "Counterattack " + attack, e); _garrison = null; }
            Log.Info(LogPrefix + v.Definition.title + ": counterattack under way, hold for " + Mathf.RoundToInt(WarClockRules.CounterattackSeconds) + " seconds.");
        }
    }
}
