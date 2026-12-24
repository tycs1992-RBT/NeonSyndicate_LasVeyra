using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The ARTIFACT socket on the GAUNTLETS page and the shelf behind it. The socket is a strip under the core: the one he wears
    /// with its name and what it does. R or X opens the shelf: the six that lie in hidden places over the six that are earned,
    /// and below them everything about the chosen one. Arrows or the D-pad choose, Enter or A wears it (or takes it off), Esc or
    /// B goes back to the arms. In a fight the shelf can be read, but nothing changes. The page owns nothing: what is his and
    /// what he wears is in Artifacts, the words are in ArtifactRules, the places of the pieces in ArtifactShelfLayout.
    /// </summary>
    public static partial class GauntletsPage
    {
        private static readonly string[] ShelfRows = { "THEY LIE IN HIDDEN PLACES", "THEY ARE EARNED" };
        /// <summary>A second press so soon after a change is a slip of the thumb.</summary>
        private const float ShelfRest = 0.35f;

        private static bool _shelfOpen;
        private static int _shelfPick, _shelfFrame = -99, _shelfKeys = -1, _shelfFocus;
        private static float _shelfChanged = -9f;

        private static void ResetArtifacts()
        {
            _shelfOpen = false;
            _shelfPick = _shelfFocus = 0;
            _shelfFrame = -99;
            _shelfKeys = -1;
            _shelfChanged = -9f;
        }

        // ================================================================== open and close

        /// <summary>Opens the pause menu on the shelf of the Artifacts, with this one chosen (-1: the newest, else the one he wears).</summary>
        public static void OpenArtifacts(int id = -1)
        {
            _tab = 0;
            OpenShelf(id);
            if (Game.Menus != null) Game.Menus.OpenPage(Title);
        }

        private static void OpenShelf(int id)
        {
            _shelfOpen = true;
            _shelfFrame = Time.frameCount;
            _shelfFocus = 2;
            if (!ArtifactRules.Valid(id)) id = Artifacts.Newest;
            if (!ArtifactRules.Valid(id)) id = Artifacts.Worn;
            for (int i = 0; id < 0 && i < ArtifactRules.Count; i++) if (Artifacts.Owns(i)) id = i;
            _shelfPick = Mathf.Max(0, id);
        }

        /// <summary>True while the shelf is on the screen. A page that was left closes it by itself.</summary>
        private static bool ShelfShown { get { return _shelfOpen && _tab == 0 && Time.frameCount - _shelfFrame <= 5; } }

        /// <summary>Back was pressed in the pause menu: an open shelf takes it and closes itself. True when it did (MenuSystem asks).</summary>
        internal static bool Back()
        {
            if (!ShelfShown) return false;
            _shelfOpen = false;
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.UIBack, 0.45f);
            return true;
        }

        // ================================================================== the socket

        /// <summary>The round socket with the one he wears: a strip under the core, or a small one behind the last power on a low page.</summary>
        private static void DrawArtifactSocket(Rect r, bool narrow)
        {
            bool hot, focused;
            bool click = ProgressionUI.Hotspot(r, out hot, out focused);
            int worn = Artifacts.Worn, newest = Artifacts.Newest, count = Artifacts.Count;
            bool any = worn >= 0, low = r.height < 50f;
            Color c = any ? CrystalUi.Family(ArtifactRules.Family(worn)) : CrystalUi.Gold;
            CrystalUi.Panel(r, c, hot ? 1f : any ? 0.9f : 0.6f, hot ? 0.80f : 0.66f);
            if (focused) UIKit.Frame(new Rect(r.x - 3f, r.y - 3f, r.width + 6f, r.height + 6f), UIKit.Cyan, 3f);
            float s = r.height - (low ? 4f : 8f);
            Rect round = new Rect(r.x + (low ? 4f : 8f), r.center.y - s * 0.5f, s, s);
            if (any)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 1.6f);
                CrystalUi.Glow(new Rect(round.x - 4f, round.y - 4f, s + 8f, s + 8f), Faded(c, 0.22f + 0.12f * pulse));
                LookIcons.Draw(round, IconKind.Artifact, worn, ArtifactRules.Family(worn));
            }
            else
            {
                CrystalUi.Ring(round, Faded(CrystalUi.Gold, hot ? 1f : 0.75f), 0f);
                if (count > 0) UIKit.Text(round, "+", low ? 18 : 28, CrystalUi.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            }
            float x = round.xMax + (low ? 6f : 12f), w = r.xMax - 10f - x;
            string name = any ? ArtifactRules.Name(worn) : count > 0 ? "None worn" : "None yet";
            string key = PadInUse ? Pad.Tag(PadButton.West) : "[R]";
            if (low)
            {
                UIKit.Text(new Rect(x, r.y + 1f, w, 14f), "ARTIFACT", 11, CrystalUi.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
                UIKit.Text(new Rect(x, r.y + 13f, w, r.height - 14f), name, narrow ? 13 : 15, any ? Ink(ArtifactRules.Family(worn)) : White(0.75f), TextAnchor.MiddleLeft, FontStyle.Bold);
                UIKit.Text(new Rect(x, r.y + 1f, w, 14f), key, 12, White(0.75f), TextAnchor.MiddleRight);
            }
            else
            {
                UIKit.Text(new Rect(x, r.y + 5f, w, 15f), "ARTIFACT", 13, CrystalUi.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
                UIKit.Text(new Rect(x + 86f, r.y + 5f, w - 86f, 15f), count + " of " + ArtifactRules.Count, 13, White(0.7f), TextAnchor.MiddleLeft);
                UIKit.Text(new Rect(x, r.y + 19f, w, 22f), name, narrow ? 17 : 20, any ? Ink(ArtifactRules.Family(worn)) : White(0.85f), TextAnchor.MiddleLeft, FontStyle.Bold);
                string says = any ? ArtifactRules.Line(worn) : count > 0 ? "Put one on. Each changes how you fight." : "Twelve are in the world. See where they lie.";
                UIKit.Text(new Rect(x, r.y + 40f, w, 17f), says, narrow ? 13 : 15, White(0.9f), TextAnchor.MiddleLeft);
                UIKit.Text(new Rect(x, r.y + 5f, w, 15f), key, 14, White(0.8f), TextAnchor.MiddleRight, FontStyle.Bold);
                if (newest >= 0 && newest != worn) Mark(new Rect(r.xMax - 54f, r.y + 23f, 44f, 18f), "NEW", CrystalUi.Gold);
            }
            // Keys are read once a frame, not once for every event of the frame.
            Event e = Event.current;
            if (e != null && e.type == EventType.Repaint && _shelfKeys != Time.frameCount)
            {
                _shelfKeys = Time.frameCount;
                if (GInput.Down(KeyCode.R) || (Pad.Connected && Pad.Down(PadButton.West)))
                {
                    click = true;
                    if (Game.Audio != null) Game.Audio.Play2D(SfxId.UIClick, 0.5f);
                }
            }
            if (click) OpenShelf(-1);
        }

        /// <summary>A small filled tag with one word.</summary>
        private static void Mark(Rect r, string word, Color ink)
        {
            UIKit.Rect(r, ink);
            UIKit.Text(r, word, 12, Color.black, TextAnchor.MiddleCenter, FontStyle.Bold, false);
        }

        // ================================================================== the shelf

        private static void DrawShelf(Rect body, bool narrow)
        {
            _shelfFrame = Time.frameCount;
            Rect inside = GauntletsPageLayout.Inside(body), head = ArtifactShelfLayout.Head(inside);
            UIKit.Text(head, "ARTIFACTS", 22, CrystalUi.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            int count = Artifacts.Count;
            UIKit.Text(new Rect(head.x + 158f, head.y, head.width - 158f, head.height), count + " of " + ArtifactRules.Count + " are yours. You keep all you find and wear one.", narrow ? 15 : 17, White(0.85f), TextAnchor.MiddleLeft);
            bool may = Artifacts.MayChange;
            if (!may) UIKit.Text(head, Artifacts.InAFight, narrow ? 15 : 17, CrystalUi.Gold, TextAnchor.MiddleRight, FontStyle.Bold);
            for (int i = 0; i < ArtifactShelfLayout.Rows; i++)
                UIKit.Text(ArtifactShelfLayout.RowName(inside, i), ShelfRows[i], 14, White(0.65f), TextAnchor.MiddleLeft, FontStyle.Bold);
            for (int i = 0; i < ArtifactRules.Count; i++) DrawArtifactCard(ArtifactShelfLayout.Card(inside, i), i, narrow);
            DrawArtifactPlate(ArtifactShelfLayout.Plate(inside), Mathf.Clamp(_shelfPick, 0, ArtifactRules.Count - 1), may, narrow);
            string keys = PadInUse
                ? "[D-pad] choose   " + Pad.Tag(PadButton.South) + " wear or take off   " + Pad.Tag(PadButton.East) + " back"
                : "Click picks, twice wears.   Arrows choose   [Enter] wear or take off   [Esc] back";
            UIKit.Text(ArtifactShelfLayout.Foot(inside), keys, narrow ? 13 : 15, White(0.6f), TextAnchor.MiddleLeft);
            // The first pictures put the focus on the chosen one, so that arrows and D-pad go on from there.
            if (Event.current != null && Event.current.type == EventType.Repaint && _shelfFocus > 0)
            {
                _shelfFocus--;
                PadNav.FocusOn(ArtifactShelfLayout.Card(inside, _shelfPick));
            }
        }

        /// <summary>One Artifact: its round picture, its name and its line; one he has not found stays dark and says how far he is.</summary>
        private static void DrawArtifactCard(Rect r, int id, bool narrow)
        {
            Event e = Event.current;
            bool twice = e != null && e.type == EventType.MouseDown && e.clickCount >= 2;
            bool hot, focused;
            bool click = ProgressionUI.Hotspot(r, out hot, out focused);
            bool owned = Artifacts.Owns(id), worn = Artifacts.Wears(id), chosen = _shelfPick == id;
            WarFamily f = ArtifactRules.Family(id);
            Color c = CrystalUi.Family(f);
            CrystalUi.Panel(r, c, owned ? (hot ? 1f : 0.85f) : hot ? 0.7f : 0.4f, chosen ? 0.82f : 0.62f);
            if (chosen) CrystalUi.Edge(r, Color.white, 1f);
            if (focused) UIKit.Frame(new Rect(r.x - 3f, r.y - 3f, r.width + 6f, r.height + 6f), UIKit.Cyan, 3f);
            Rect icon = ArtifactShelfLayout.CardIcon(r);
            if (owned)
            {
                float pulse = worn ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 1.6f) : 0f;
                CrystalUi.Glow(new Rect(icon.x - 6f, icon.y - 6f, icon.width + 12f, icon.height + 12f), Faded(c, worn ? 0.30f + 0.16f * pulse : 0.14f));
            }
            LookIcons.Draw(icon, IconKind.Artifact, id, f, -1, owned ? 1f : 0.22f);
            UIKit.Text(ArtifactShelfLayout.CardName(r), ArtifactRules.Name(id), narrow ? 16 : 18, Ink(f, owned ? 1f : 0.6f), TextAnchor.MiddleCenter, FontStyle.Bold);
            int needs = owned ? 0 : ArtifactRules.Needs(id), have = needs > 1 ? Artifacts.Have(id) : 0;
            string words = owned ? ArtifactRules.Line(id) : needs > 1 ? have + " of " + needs : "not found yet";
            UIKit.Text(ArtifactShelfLayout.CardWords(r), words, narrow ? 12 : 15, owned ? White(0.88f) : Faded(CrystalUi.Gold, 0.85f), TextAnchor.MiddleCenter);
            if (needs > 1) CrystalUi.Bar(ArtifactShelfLayout.CardBar(r), have / (float)needs, CrystalUi.Gold, 0.6f);
            if (worn) Mark(new Rect(r.x + 6f, r.y + 6f, 52f, 18f), "WORN", new Color(1f, 1f, 1f, 0.92f));
            else if (owned && id == Artifacts.Newest) Mark(new Rect(r.x + 6f, r.y + 6f, 44f, 18f), "NEW", CrystalUi.Gold);
            // The pad looks at one by standing on it; its confirm button wears it.
            if (focused && !chosen) _shelfPick = id;
            if (!click) return;
            if ((chosen && focused) || (twice && !worn)) WearArtifact(id);
            _shelfPick = id;
            PadNav.FocusOn(r);
        }

        /// <summary>Everything about the chosen one: what it does with its numbers, or what is said of one he has not found.</summary>
        private static void DrawArtifactPlate(Rect r, int id, bool may, bool narrow)
        {
            bool owned = Artifacts.Owns(id), worn = Artifacts.Wears(id);
            WarFamily f = ArtifactRules.Family(id);
            Color c = CrystalUi.Family(f);
            int needs = owned ? 0 : ArtifactRules.Needs(id), have = needs > 0 ? Artifacts.Have(id) : 0;
            CrystalUi.Panel(r, c, 1f, 0.76f);
            Rect ring = ArtifactShelfLayout.PlateRing(r);
            float s = ring.width * 0.80f;
            CrystalUi.Ring(ring, owned ? c : CrystalUi.Gold, owned ? 1f : needs > 0 ? have / (float)needs : 0f);
            LookIcons.Draw(new Rect(ring.center.x - s * 0.5f, ring.center.y - s * 0.5f, s, s), IconKind.Artifact, id, f, -1, owned ? 1f : 0.25f);

            string state = worn ? "YOU WEAR IT" : owned ? (id == Artifacts.Newest ? "NEW, AND YOURS" : "YOURS") : needs > 1 ? "NOT YOURS YET, " + have + " OF " + needs : "NOT FOUND YET";
            UIKit.Text(ArtifactShelfLayout.PlateLine(r, ArtifactShelfLayout.State), state, 14, CrystalUi.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Text(ArtifactShelfLayout.PlateLine(r, ArtifactShelfLayout.Name), ArtifactRules.Name(id), narrow ? 26 : 30, Ink(f, owned ? 1f : 0.75f), TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Text(ArtifactShelfLayout.PlateLine(r, ArtifactShelfLayout.Line), owned ? ArtifactRules.Line(id) : "They say: " + ArtifactRules.Line(id), narrow ? 17 : 20, White(owned ? 1f : 0.85f), TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Text(ArtifactShelfLayout.PlateLine(r, ArtifactShelfLayout.Rule), owned ? ArtifactRules.What(id) : "Its whole strength shows when you hold it.", narrow ? 16 : 18, White(owned ? 0.92f : 0.6f), TextAnchor.UpperLeft, FontStyle.Normal, true, true);
            string where = !owned ? ArtifactRules.Hint(id) : id == Artifacts.Newest ? "Its plinth is lit in the Reliquary at Hearthspire. Go and see it." : "It has its plinth in the Reliquary at Hearthspire.";
            UIKit.Text(ArtifactShelfLayout.PlateLine(r, ArtifactShelfLayout.Where), where, narrow ? 15 : 17, owned ? White(0.6f) : CrystalUi.Gold, TextAnchor.MiddleLeft, owned ? FontStyle.Normal : FontStyle.Bold);
            string note = CrystalPage.Note;
            if (note != null) UIKit.Text(ArtifactShelfLayout.PlateLine(r, ArtifactShelfLayout.Note), note, narrow ? 15 : 17, CrystalUi.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);

            int size = narrow ? 17 : 20;
            if (owned && ProgressionUI.Button(ArtifactShelfLayout.Button(r, 0), worn ? "TAKE OFF" : "WEAR", false, size, may)) WearArtifact(id);
            if (UIKit.Button(ArtifactShelfLayout.Button(r, 1), "BACK", false, size)) _shelfOpen = false;
        }

        /// <summary>Puts it on, or takes it off when he wears it, and says why when it cannot be done.</summary>
        private static void WearArtifact(int id)
        {
            if (Time.unscaledTime - _shelfChanged < ShelfRest) return;
            if (!Artifacts.Owns(id)) { CrystalPage.Tell("It is not yours yet."); return; }
            if (!Artifacts.MayChange) { CrystalPage.Tell(Artifacts.InAFight); return; }
            bool off = Artifacts.Wears(id);
            if (!Artifacts.Wear(off ? -1 : id)) return;
            _shelfChanged = Time.unscaledTime;
            CrystalPage.Tell(off ? "You wear no Artifact now." : "You wear it now.");
            if (!off && Game.Audio != null) Game.Audio.Play2D(SfxId.CrystalChime, 0.5f);
        }
    }
}
