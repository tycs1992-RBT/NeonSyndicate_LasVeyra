using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The short way from the things a page knows (a power, a facet, a Strain by its id, a form, a family, an answer, a
    /// mark) to their cut-gem icon of LookIcons. Every page and every piece of the HUD asks here, so one thing has one
    /// picture everywhere. Nothing is kept and nothing is made per frame: a call is one draw. Use inside UIKit.BeginScaled.
    /// </summary>
    public static class PageIcons
    {
        /// <summary>The sizes every screen uses: in a row, on a card, on the card that explains one thing.</summary>
        public const float Row = 32f, Card = 64f, Detail = 128f;

        /// <summary>A square of this size around a point.</summary>
        public static Rect Around(Vector2 c, float size) { return new Rect(c.x - size * 0.5f, c.y - size * 0.5f, size, size); }

        /// <summary>A square of this size at the left end of a row, in the middle of its height.</summary>
        public static Rect LeftOf(Rect row, float size, float inset) { return new Rect(row.x + inset, row.y + (row.height - size) * 0.5f, size, size); }

        /// <summary>A crystal power (its place in Abilities.Spells) in the colour of its family.</summary>
        public static void Power(Rect r, int power, float alpha = 1f)
        {
            LookIcons.Draw(r, IconKind.Power, power, CrystalPowerRules.FamilyOf(power), -1, alpha);
        }

        /// <summary>A facet of a power: facet is 1 or 2, as FacetRules counts.</summary>
        public static void Facet(Rect r, int power, int facet, float alpha = 1f)
        {
            LookIcons.Draw(r, IconKind.Facet, power * 2 + facet - 1, CrystalPowerRules.FamilyOf(power), -1, alpha);
        }

        /// <summary>A Strain by its id. An id nobody knows shows the plain gem of Ember, never an error.</summary>
        public static void Strain(Rect r, string id, float alpha = 1f)
        {
            if (string.IsNullOrEmpty(id)) return;
            LookIcons.Draw(r, IconKind.Strain, System.Array.IndexOf(StrainRules.All, id), StrainRules.FamilyOf(id), -1, alpha);
        }

        /// <summary>A form of the gauntlets.</summary>
        public static void Form(Rect r, ArmKind kind, float alpha = 1f)
        {
            LookIcons.Draw(r, IconKind.Form, (int)kind, GauntletRules.Family(kind), -1, alpha);
        }

        /// <summary>The sign of a family (flame, bolt, spiral, star).</summary>
        public static void Family(Rect r, WarFamily f, float alpha = 1f)
        {
            LookIcons.Draw(r, IconKind.Family, (int)f, f, -1, alpha);
        }

        /// <summary>The raw crystal of a family: what he carries, pays with and gains.</summary>
        public static void Crystal(Rect r, WarFamily f, float alpha = 1f)
        {
            LookIcons.Draw(r, IconKind.Crystal, (int)f, f, -1, alpha);
        }

        /// <summary>An answer to a blow (guard, parry, catch, slip, clash). None draws nothing.</summary>
        public static void Answer(Rect r, BattleAnswer a, float alpha = 1f)
        {
            int id = (int)a - 1;
            if (id < 0) return;
            LookIcons.Draw(r, IconKind.Answer, id, (WarFamily)IconGlyphs.FamilyOf(IconKind.Answer, id), -1, alpha);
        }

        /// <summary>The family sign behind a mark on an enemy. No mark draws nothing.</summary>
        public static void Mark(Rect r, ResonanceState mark, float alpha = 1f)
        {
            WarFamily f;
            if (MarkFusionRules.FamilyOf(mark, out f)) Family(r, f, alpha);
        }

        /// <summary>A material of a price: the crystal of its family when it is one. True when something was drawn.</summary>
        public static bool Material(Rect r, string materialId, float alpha = 1f)
        {
            WarFamily f;
            if (!FamilyCrystals.TryFamily(materialId, out f)) return false;
            Crystal(r, f, alpha);
            return true;
        }

        /// <summary>Makes the next few icons while a page is open, so none of them shows as a plain gem. Cheap: call it once a frame.</summary>
        public static void Warm() { LookIcons.Warm(); }
    }
}
