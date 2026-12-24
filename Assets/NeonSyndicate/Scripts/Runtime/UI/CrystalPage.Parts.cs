using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The pieces of the old CRYSTALS tab that the GAUNTLETS page shows now (GauntletsPage): the core with its sockets and
    /// every Strain, and the powers with both facets of each. They are drawn into any rectangle. Nothing the old tab could
    /// do is gone; only the changing of a facet may be tied to a place (FacetBlock).
    /// </summary>
    public static partial class CrystalPage
    {
        /// <summary>Why a facet cannot be changed from here, or null when it can (unset: it always can).</summary>
        public static Func<string> FacetBlock;

        /// <summary>The line the page shows now, or null when the last one is old.</summary>
        internal static string Note { get { return _note != null && Time.unscaledTime < _noteUntil ? _note : null; } }

        /// <summary>Shows a line at the head of the page for some seconds.</summary>
        internal static void Tell(string text) { Say(text); }

        /// <summary>The core, its six sockets, the sixteen Strains and the words about the chosen one.</summary>
        internal static void DrawCoreColumn(Rect r, bool narrow) { DrawCore(r, narrow); }

        /// <summary>The seventeen powers with their two facets.</summary>
        internal static void DrawPowerColumn(Rect r, bool narrow) { DrawPowers(r, narrow); }

        /// <summary>Chooses a socket for the next Strain (-1: none), and shows the Strain that sits there.</summary>
        internal static void ChooseSocket(int slot)
        {
            _socket = slot;
            CrystalWarSystem war = CrystalWarSystem.Instance;
            if (war == null || war.Book == null || slot < 0 || slot >= war.Book.Sockets.Count) return;
            if (!string.IsNullOrEmpty(war.Book.Sockets[slot])) _strain = war.Book.Sockets[slot];
        }

        /// <summary>The money of a price and one of its materials, green when in hand.</summary>
        internal static string MoneyText(CoreCost cost) { return Money(cost); }
        internal static string PieceText(KeyValuePair<string, int> piece, bool narrow) { return Piece(piece, narrow); }

        /// <summary>The facet a power wears now (0: the plain power), and whether one of its facets is open.</summary>
        internal static int FacetWorn(int power) { return FacetChosen(power); }
        internal static bool FacetIsOpen(int power, int facet) { return FacetOpen(power, facet); }
    }
}
