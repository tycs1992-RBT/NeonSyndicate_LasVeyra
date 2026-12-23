using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What Pause > WAR draws: on the left the keeps in the order they get harder and the chosen keep's details, on the
    /// right the Resonator with its core level, price and button, up to four sockets and all eight Strains (yours, carried
    /// home, or still in a keep, with the keep's name and where it lies). Every button is a toolkit button, so the mouse
    /// and the controller reach the same things. It reads the book and sends requests, nothing else.
    /// </summary>
    public sealed partial class CrystalWarSystem
    {
        private const float NarrowPage = 760f;
        private string _pageNote;
        private float _pageNoteUntil;

        private void SayOnPage(string text)
        {
            _pageNote = text;
            _pageNoteUntil = Time.unscaledTime + 6f;
        }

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
            float left = Mathf.Clamp(width * 0.42f, 420f, 740f), gutter = 18f;
            DrawKeepList(new Rect(x, top, left, height));
            DrawResonator(new Rect(x + left + gutter, top, width - left - gutter, height));
        }

        // ================================================================== keeps

        private void DrawKeepList(Rect r)
        {
            const float info = 226f;
            int n = Mathf.Max(1, Book.Count);
            float row = Mathf.Clamp((r.height - info - 6f) / n - 4f, 38f, 60f), y = r.y;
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
                float half = line.height * 0.5f;
                UIKit.Text(new Rect(line.x + 20f, line.y + 1f, line.width - 120f, half + 2f), d.title, 20, ink, TextAnchor.MiddleLeft, FontStyle.Bold, !chosen);
                UIKit.Text(new Rect(line.x + 20f, line.y + half - 1f, line.width - 120f, half), FactionName(d.faction) + ", " + d.family + "   " + KeepView.StateWords(s), 15,
                           chosen ? ink : new Color(1f, 1f, 1f, 0.8f), TextAnchor.MiddleLeft, FontStyle.Normal, !chosen);
                UIKit.Text(new Rect(line.xMax - 110f, line.y, 98f, line.height), "LEVEL " + s.Level, 17, chosen ? ink : (s.State == SiegeState.Claimed ? KeepLook.Malik : c), TextAnchor.MiddleRight, FontStyle.Bold, !chosen);
                y += row + 4f;
            }
            Rect box = new Rect(r.x, y + 4f, r.width, Mathf.Max(200f, r.yMax - y - 4f));
            DrawKeepInfo(box);
            KeepDefinition k = Book.Definition(_pageKeep);
            if (k == null) return;
            CreatureSpecies beast = string.IsNullOrEmpty(k.waveCreature) ? null : CreatureSpeciesDb.Get(k.waveCreature);
            UIKit.Text(new Rect(box.x + 14f, box.y + 10f, box.width - 28f, 30f), k.captain + (beast != null ? "   " + beast.Name : ""), 16, new Color(1f, 1f, 1f, 0.8f), TextAnchor.MiddleRight);
        }

        // ================================================================== the Resonator

        private void DrawResonator(Rect r)
        {
            UIKit.Rect(r, UIKit.PanelLight);
            float px = r.x + 14f, pw = r.width - 28f, py = r.y + 8f;
            int level = CoreLevel;
            UIKit.Text(new Rect(px, py, pw, 28f), "RESONATOR   CORE LEVEL " + level + " OF " + ResonatorRules.MaxCore, 22, UIKit.Cyan, TextAnchor.MiddleLeft, FontStyle.Bold);
            for (int i = 0; i < ResonatorRules.MaxCore; i++)
            {
                Rect pip = new Rect(px + pw - (ResonatorRules.MaxCore - i) * 30f, py + 5f, 24f, 18f);
                UIKit.Rect(pip, i < level ? UIKit.Cyan : new Color(0f, 0f, 0f, 0.5f));
                UIKit.Frame(pip, new Color(1f, 1f, 1f, 0.5f), 1f);
            }
            py += 32f;
            DrawCoreRow(new Rect(px, py, pw, 46f));
            py += 52f;
            float gap = 10f, sw = (pw - gap * (ResonatorRules.MaxSockets - 1)) / ResonatorRules.MaxSockets;
            for (int slot = 0; slot < ResonatorRules.MaxSockets; slot++) DrawSocket(new Rect(px + slot * (sw + gap), py, sw, 52f), slot);
            py += 56f;
            string line = _pageNote != null && Time.unscaledTime < _pageNoteUntil ? _pageNote : "Press a Strain to put it in a free socket or take it out. Press a socket to go through your Strains.";
            UIKit.Text(new Rect(px, py, pw, 22f), line, 15, line == _pageNote ? UIKit.Gold : new Color(1f, 1f, 1f, 0.7f), TextAnchor.MiddleLeft);
            py += 26f;
            bool infuseHere = _homeMissing && Book.PendingEchoes.Count > 0;
            float room = r.yMax - py - (infuseHere ? 54f : 8f), row = Mathf.Clamp(room / StrainRules.All.Length - 5f, 40f, 62f);
            for (int i = 0; i < StrainRules.All.Length; i++) DrawStrainRow(new Rect(px, py + i * (row + 5f), pw, row), StrainRules.All[i]);
            if (infuseHere && UIKit.Button(new Rect(px, r.yMax - 48f, pw, 40f), "INFUSE CARRIED ECHOES HERE (THIS WORLD HAS NO HEARTHSPIRE)", false, 18))
                InfuseEchoes(Game.PlayerPosition);
        }

        /// <summary>What the next level gives and costs (green when it is in hand), and the one button that fits the place.</summary>
        private void DrawCoreRow(Rect r)
        {
            CoreCost cost = ResonatorRules.CostFrom(CoreLevel);
            if (cost == null)
            {
                UIKit.Text(r, "The core is complete: four sockets, and every Strain at full strength.", 18, Color.white, TextAnchor.MiddleLeft);
                return;
            }
            // A narrow screen (4:3) gets a smaller button and smaller words instead of an overlap.
            bool narrow = r.width < NarrowPage;
            float bw = narrow ? 200f : 290f;
            string price = Paint("$" + cost.Money.ToString("N0", System.Globalization.CultureInfo.InvariantCulture), Game.Economy != null && Game.Economy.CanAfford(cost.Money));
            foreach (KeyValuePair<string, int> m in cost.Materials)
            {
                int have = Game.Materials != null ? Game.Materials.Count(m.Key) : 0;
                price += "    " + Paint(MaterialDb.NameOf(m.Key) + " " + have + " of " + m.Value, have >= m.Value);
            }
            UIKit.Text(new Rect(r.x, r.y, r.width - bw - 12f, 23f), "Next level: " + ResonatorRules.NextGives(CoreLevel), 17, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Text(new Rect(r.x, r.y + 23f, r.width - bw - 12f, 23f), price, narrow ? 13 : 16, Color.white, TextAnchor.MiddleLeft);
            Rect button = new Rect(r.xMax - bw, r.y + 2f, bw, 42f);
            string place = CorePlaceProblem();
            if (place == null)
            {
                if (!UIKit.Button(button, "RAISE THE CORE", false, 19)) return;
                string why;
                if (!RaiseCore(out why)) SayOnPage(why);
                else SayOnPage("The core is level " + CoreLevel + " now.");
                return;
            }
            if (!UIKit.Button(button, narrow ? "MARK HEARTHSPIRE" : "MARK HEARTHSPIRE ON THE GPS", false, 16)) return;
            Vector3 core;
            if (Game.Gps != null && Game.Strongholds != null && Game.Strongholds.CrystalWarHomeCore(out core))
            {
                Game.Gps.SetWaypoint(core);
                SayOnPage(place + " A waypoint shows the way.");
            }
            else SayOnPage(place);
        }

        private static string Paint(string text, bool good)
        {
            return "<color=" + (good ? "#8DF5A8" : "#FF9A8A") + ">" + text + "</color>";
        }

        private void DrawSocket(Rect r, int slot)
        {
            if (slot >= Book.Sockets.Count)
            {
                UIKit.Rect(r, new Color(0f, 0f, 0f, 0.35f));
                UIKit.Frame(r, new Color(1f, 1f, 1f, 0.15f), 1f);
                UIKit.Text(r, "LOCKED\ncore level " + ResonatorRules.LevelForSocket(slot), 15, new Color(1f, 1f, 1f, 0.45f), TextAnchor.MiddleCenter);
                return;
            }
            string id = Book.Sockets[slot];
            bool empty = string.IsNullOrEmpty(id);
            Color c = empty ? new Color(1f, 1f, 1f, 0.35f) : KeepLook.Glow(StrainRules.FamilyOf(id));
            if (UIKit.Button(r, "SOCKET " + (slot + 1) + "\n" + (empty ? "empty" : StrainRules.NameOf(id)), false, 17)) CycleFree(slot);
            UIKit.Rect(new Rect(r.x, r.yMax - 5f, r.width, 5f), c);
        }

        private void DrawStrainRow(Rect r, string id)
        {
            WarFamily f = StrainRules.FamilyOf(id);
            bool owned = Book.Owns(id), carried = Book.PendingEchoes.Contains(id);
            int slot = Book.Sockets.IndexOf(id);
            if (owned)
            {
                if (UIKit.Button(r, "", false, 16)) ToggleStrain(id);
            }
            else UIKit.Rect(r, new Color(0f, 0f, 0f, 0.3f));
            Color c = KeepLook.Glow(f);
            float dim = owned ? 1f : (carried ? 0.85f : 0.55f), size = Mathf.Min(38f, r.height - 8f);
            Rect icon = new Rect(r.x + 8f, r.y + (r.height - size) * 0.5f, size, size);
            UIKit.Rect(icon, new Color(c.r * 0.35f, c.g * 0.35f, c.b * 0.35f, dim));
            UIKit.Frame(icon, new Color(c.r, c.g, c.b, dim), 2f);
            UIKit.Text(icon, StrainMoreRules.Letters(id), 17, new Color(1f, 1f, 1f, dim), TextAnchor.MiddleCenter, FontStyle.Bold);
            float tx = icon.xMax + 12f, tw = r.xMax - tx - 10f, half = r.height * 0.5f;
            UIKit.Text(new Rect(tx, r.y + 1f, tw * 0.5f, half + 2f), StrainRules.NameOf(id) + "   <size=15>" + f + ", " + StrainMoreRules.PowerOf(id) + "</size>", 18,
                       new Color(c.r, c.g, c.b, Mathf.Max(0.75f, dim)), TextAnchor.MiddleLeft, FontStyle.Bold);
            string status = slot >= 0 ? "IN SOCKET " + (slot + 1) : (owned ? "YOURS" : (carried ? "CARRIED: INFUSE IT AT HEARTHSPIRE" : "UNKNOWN: " + WhereIs(id, r.width < NarrowPage)));
            UIKit.Text(new Rect(tx + tw * 0.4f, r.y + 1f, tw * 0.6f, half + 2f), status, 15, slot >= 0 ? UIKit.Cyan : (carried ? UIKit.Gold : new Color(1f, 1f, 1f, owned ? 0.95f : 0.7f)),
                       TextAnchor.MiddleRight, FontStyle.Bold);
            UIKit.Text(new Rect(tx, r.y + half, tw, half - 1f), StrainRules.Describe(id), r.width < NarrowPage ? 13 : 15, new Color(1f, 1f, 1f, Mathf.Max(0.65f, dim)), TextAnchor.MiddleLeft);
        }

        /// <summary>The keep that holds a Strain and where it lies, for example "GLASSMOOT, NORTH OF THE CITY".</summary>
        private string WhereIs(string strain, bool shorter)
        {
            foreach (KeepDefinition k in Catalog.keeps)
            {
                if (k.strain != strain) continue;
                KeepView v = View(k.id);
                return k.title.ToUpperInvariant() + (v != null && !shorter ? ", " + KeepPlacementWords.Side(v.Origin).ToUpperInvariant() + " OF THE CITY" : "");
            }
            return "ITS KEEP";
        }

        private void ToggleStrain(string id)
        {
            int slot = Book.Sockets.IndexOf(id);
            if (slot >= 0)
            {
                Book.Unsocket(slot);
                SayOnPage(StrainRules.NameOf(id) + " rests.");
                return;
            }
            int free = Book.Sockets.IndexOf("");
            if (free < 0) { SayOnPage("Every socket is full. Press a Strain that sits in one to take it out first."); return; }
            if (Book.Socket(free, id)) SayOnPage(StrainRules.NameOf(id) + ": " + StrainMoreRules.Hint(id));
        }

        /// <summary>A press on a socket goes to the next owned Strain that sits in no other socket, then to empty.</summary>
        private void CycleFree(int slot)
        {
            if (Book.StrainsOwned.Count == 0) { SayOnPage("You own no Strain yet. Siphon a Heartshard and infuse its echo at Hearthspire."); return; }
            List<string> options = new List<string> { "" };
            foreach (string s in Book.StrainsOwned) if (!Book.IsSocketed(s) || Book.Sockets[slot] == s) options.Add(s);
            string next = options[(options.IndexOf(Book.Sockets[slot]) + 1) % options.Count];
            if (next.Length == 0) Book.Unsocket(slot);
            else Book.Socket(slot, next);
            SayOnPage(next.Length == 0 ? "Socket " + (slot + 1) + " is empty." : StrainRules.NameOf(next) + ": " + StrainMoreRules.Hint(next));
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
