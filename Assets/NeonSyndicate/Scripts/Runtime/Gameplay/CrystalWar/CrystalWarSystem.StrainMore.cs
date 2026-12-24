using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The later Strains and their small icons. The icons stand in one narrow column against the minimap's right edge,
    /// with the lowest beside the power line: a tile with two letters in its family's colour per socketed Strain, a thin
    /// empty frame for a free socket. A tile flares when its Strain happens, and the name flashes under the crosshair
    /// like the first three.
    /// </summary>
    public sealed partial class CrystalWarSystem
    {
        private StrainWorks _works;
        private readonly float[] _iconFlare = new float[ResonatorRules.MaxSockets];

        /// <summary>The Strains that answer a power (null before the war is set up).</summary>
        public StrainWorks Strains { get { return _works; } }

        /// <summary>How hard Strains hit and heal at the core's level.</summary>
        public float StrainStrength { get { return ResonatorRules.StrengthFor(CoreLevel); } }

        private void InitMoreStrains()
        {
            _works = StrainWorks.Create(this);
        }

        /// <summary>A Strain just happened: its name, its icon, its move card and its count.</summary>
        public void StrainFired(string strain)
        {
            int n;
            _strainFired.TryGetValue(strain, out n);
            _strainFired[strain] = n + 1;
            // A Strain that happens many times a second (Mirrorskin) keeps one calm line instead of a flicker.
            _flashText = "STRAIN: " + StrainRules.NameOf(strain).ToUpperInvariant();
            _flashColor = KeepLook.Glow(StrainRules.FamilyOf(strain));
            _flashUntil = Time.unscaledTime + 1.3f;
            NoteStrain(strain);
        }

        /// <summary>The icon flares and the move book ticks the move off (called by every Strain).</summary>
        private void NoteStrain(string strain)
        {
            int slot = Book != null ? Book.Sockets.IndexOf(strain) : -1;
            if (slot >= 0 && slot < _iconFlare.Length) _iconFlare[slot] = Time.unscaledTime + 0.6f;
            int at = System.Array.IndexOf(StrainRules.All, strain);
            if (at >= 0) MoveBook.Used(StrainWorks.MoveIds[at]);
        }

        /// <summary>Where socket icon i of n sits: a column between the minimap's frame and the bottom strip (1080 high space).</summary>
        public static Rect StrainIconRect(float w, float h, int i, int n)
        {
            const float size = 22f, step = 26f;
            return new Rect(HudLayout04E.MinimapX + HudLayout04E.MinimapW + 9f, h - 66f - (n - 1 - i) * step, size, size);
        }

        private void DrawStrainIcons(float w, float h)
        {
            // Only while the HUD is painted: the book hands out a fresh read-only view of its sockets each time.
            if (Book == null || Event.current == null || Event.current.type != EventType.Repaint || Book.StrainsOwned.Count == 0) return;
            IList<string> sockets = Book.Sockets;
            int n = Mathf.Min(sockets.Count, ResonatorRules.MaxSockets);
            for (int i = 0; i < n; i++)
            {
                string id = sockets[i];
                Rect r = CalmHud.On ? CalmHud.StrainIcon(i) : StrainIconRect(w, h, i, n);
                if (string.IsNullOrEmpty(id)) { CrystalUi.Socket(r, Color.white, 0.30f); continue; }
                Color c = KeepLook.Glow(StrainRules.FamilyOf(id));
                float flare = Mathf.Clamp01((_iconFlare[i] - Time.unscaledTime) / 0.6f);
                if (flare > 0f)
                {
                    float grow = 7f * flare;
                    UIKit.Frame(new Rect(r.x - grow, r.y - grow, r.width + 2f * grow, r.height + 2f * grow), new Color(c.r, c.g, c.b, flare), 2f);
                }
                // The Strain's own gem, a little larger than its place so it reads at a glance; a soft light when it answers.
                if (flare > 0f) CrystalUi.Glow(new Rect(r.x - 8f, r.y - 8f, r.width + 16f, r.height + 16f), new Color(c.r, c.g, c.b, 0.7f * flare));
                PageIcons.Strain(new Rect(r.x - 2f, r.y - 2f, r.width + 4f, r.height + 4f), id);
            }
        }
    }
}
