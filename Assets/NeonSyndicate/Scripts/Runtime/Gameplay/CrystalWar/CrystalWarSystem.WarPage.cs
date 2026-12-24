using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What Pause > WAR draws: on the left the keeps in the order they get harder, on the right the chosen keep's details and
    /// a short word about the Resonator. Its core, sockets and Strains have their own page, CRYSTALS (CrystalPage). Every
    /// button is a toolkit button, so the mouse and the controller reach the same things.
    /// </summary>
    public sealed partial class CrystalWarSystem
    {
        private void DrawWarPage(Rect body)
        {
            if (this == null || Book == null) return;
            UIKit.Rect(body, UIKit.Panel);
            float x = body.x + 18f, y = body.y + 8f, width = body.width - 36f;
            int mine = 0;
            for (int i = 0; i < Book.Count; i++) if (Book.Status(Book.IdAt(i)).State == SiegeState.Claimed) mine++;
            UIKit.Text(new Rect(x, y, width, 34f), "THE CRYSTAL WAR", 28, UIKit.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Text(new Rect(x, y, width, 34f), mine + " of " + Book.Count + " keeps yours     " + Book.StrainsOwned.Count + " of " + StrainRules.All.Length + " Strains", 20, Color.white,
                       TextAnchor.MiddleRight, FontStyle.Bold);
            UIKit.Text(new Rect(x, y + 36f, width, 24f), "Break a keep's pylons, siphon its Heartshard, then Claim or Shatter it. Carry the echo home to Hearthspire: it becomes a Strain for the Resonator.",
                       17, new Color(1f, 1f, 1f, 0.85f), TextAnchor.MiddleLeft);
            float top = y + 68f, height = body.yMax - top - 10f;
            float left = Mathf.Clamp(width * 0.44f, 420f, 780f), gutter = 18f;
            DrawKeepList(new Rect(x, top, left, height));
            Rect side = new Rect(x + left + gutter, top, width - left - gutter, height);
            const float resonator = 292f;
            Rect info = new Rect(side.x, side.y, side.width, Mathf.Max(226f, side.height - resonator - 10f));
            DrawKeepInfo(info);
            DrawCaptain(info);
            DrawResonator(new Rect(side.x, info.yMax + 10f, side.width, side.yMax - info.yMax - 10f));
        }

        // ================================================================== keeps

        private void DrawKeepList(Rect r)
        {
            int n = Mathf.Max(1, Book.Count);
            float row = Mathf.Clamp((r.height + 6f) / n - 6f, 38f, 86f), y = r.y;
            for (int i = 0; i < Book.Count; i++)
            {
                string id = Book.IdAt(i);
                KeepDefinition d = Book.Definition(id);
                KeepStatus s = Book.Status(id);
                if (_pageKeep == null) _pageKeep = id;
                Rect line = new Rect(r.x, y, r.width, row);
                bool chosen = _pageKeep == id;
                if (UIKit.Button(line, "", chosen, 18)) _pageKeep = id;
                Color c = KeepLook.Glow(d.Family), ink = chosen ? Color.black : Color.white;
                UIKit.Rect(new Rect(line.x, line.y, 8f, line.height), c);
                float half = Mathf.Min(line.height * 0.5f, 32f), from = line.y + line.height * 0.5f - half;
                UIKit.Text(new Rect(line.x + 20f, from + 1f, line.width - 120f, half + 2f), d.title, 21, ink, TextAnchor.MiddleLeft, FontStyle.Bold, !chosen);
                UIKit.Text(new Rect(line.x + 20f, from + half - 1f, line.width - 120f, half), FactionName(d.faction) + ", " + d.family + "   " + KeepView.StateWords(s), 16,
                           chosen ? ink : new Color(1f, 1f, 1f, 0.8f), TextAnchor.MiddleLeft, FontStyle.Normal, !chosen);
                UIKit.Text(new Rect(line.xMax - 110f, line.y, 98f, line.height), "LEVEL " + s.Level, 17, chosen ? ink : (s.State == SiegeState.Claimed ? KeepLook.Malik : c), TextAnchor.MiddleRight, FontStyle.Bold, !chosen);
                y += row + 6f;
            }
        }

        /// <summary>Who holds the chosen keep, beside its name.</summary>
        private void DrawCaptain(Rect box)
        {
            KeepDefinition k = Book.Definition(_pageKeep);
            if (k == null) return;
            CreatureSpecies beast = string.IsNullOrEmpty(k.waveCreature) ? null : CreatureSpeciesDb.Get(k.waveCreature);
            UIKit.Text(new Rect(box.x + 14f, box.y + 10f, box.width - 28f, 30f), k.captain + (beast != null ? "   " + beast.Name : ""), 16, new Color(1f, 1f, 1f, 0.8f), TextAnchor.MiddleRight);
        }

        // ================================================================== the Resonator, in short

        private void DrawResonator(Rect r)
        {
            UIKit.Rect(r, UIKit.PanelLight);
            float px = r.x + 14f, pw = r.width - 28f, py = r.y + 10f;
            UIKit.Text(new Rect(px, py, pw, 28f), "RESONATOR", 22, UIKit.Cyan, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Text(new Rect(px, py, pw, 28f), "CORE LEVEL " + CoreLevel + " OF " + ResonatorRules.MaxCore, 18, Color.white, TextAnchor.MiddleRight, FontStyle.Bold);
            py += 36f;
            // One small stone for every Strain: lit when it is his, brighter when it sits in a socket.
            int n = StrainRules.All.Length, wide = pw < n * 40f ? n / 2 : n;
            float step = Mathf.Min(48f, pw / wide), size = step - 8f;
            for (int i = 0; i < n; i++)
            {
                string id = StrainRules.All[i];
                bool owned = Book.Owns(id);
                Color c = KeepLook.Glow(StrainRules.FamilyOf(id));
                float dim = owned ? 1f : (Book.PendingEchoes.Contains(id) ? 0.7f : 0.25f);
                Rect icon = new Rect(px + i % wide * step, py + i / wide * step, size, size);
                UIKit.Rect(icon, new Color(c.r * 0.35f, c.g * 0.35f, c.b * 0.35f, dim));
                UIKit.Frame(icon, Book.IsSocketed(id) ? Color.white : new Color(c.r, c.g, c.b, dim), 2f);
                UIKit.Text(icon, StrainMoreRules.Letters(id), 16, new Color(1f, 1f, 1f, dim), TextAnchor.MiddleCenter, FontStyle.Bold);
            }
            py += step * (n / wide) + 6f;
            int carried = Book.PendingEchoes.Count;
            string line = carried == 0 ? "Strains in the light are yours, a white rim means one sits in a socket."
                                       : "You carry " + carried + (carried == 1 ? " echo" : " echoes") + (_homeMissing ? "." : ". Infuse " + (carried == 1 ? "it" : "them") + " at Hearthspire's core.");
            UIKit.Text(new Rect(px, py, pw, 26f), line, 16, carried > 0 ? UIKit.Gold : new Color(1f, 1f, 1f, 0.8f), TextAnchor.MiddleLeft);
            Rect button = new Rect(px, r.yMax - 52f, pw, 40f);
            if (_homeMissing && carried > 0)
            {
                button.width = pw * 0.5f - 6f;
                if (UIKit.Button(new Rect(button.xMax + 12f, button.y, button.width, button.height), "INFUSE THEM HERE", false, 18)) InfuseEchoes(Game.PlayerPosition);
            }
            if (UIKit.Button(button, "CORE, SOCKETS AND STRAINS", false, 18) && Game.Menus != null) Game.Menus.OpenPage(CrystalPage.Title);
        }
    }

    /// <summary>Plain words for a place on the map (engine-free).</summary>
    public static class KeepPlacementWords
    {
        private static readonly string[] Sides = { "north", "north-east", "east", "south-east", "south", "south-west", "west", "north-west" };

        /// <summary>The side of the city a point lies on (north is +z, east is +x).</summary>
        public static string Side(Vector3 p)
        {
            float a = Mathf.Atan2(p.x, p.z) * Mathf.Rad2Deg;
            return Sides[Mathf.RoundToInt((a + 360f) % 360f / 45f) % 8];
        }
    }
}
