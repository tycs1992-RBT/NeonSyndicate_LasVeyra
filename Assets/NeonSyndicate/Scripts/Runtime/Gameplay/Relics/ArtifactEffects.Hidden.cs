using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Hidden things on the map after a tear of the Veil Compass: every chip, shard, stone and Echo Relic he has not found within
    /// forty metres gets a dot on both maps for a while. Whoever hides other things (the objects of the hidden places) adds them with Dot.
    /// </summary>
    public sealed partial class ArtifactEffects
    {
        /// <summary>How long the dots stay. The tear itself is gone after three seconds, too short to look at a map in a fight.</summary>
        public const float ShownSeconds = 25f;
        private const int ShownMost = 16;

        private readonly List<Blip> _shown = new List<Blip>(ShownMost);
        private float _shownUntil = -9f;

        private void ShowHidden(Vector3 at)
        {
            HideThings();
            _shownUntil = Time.time + ShownSeconds;
            if (WorldObjects.Instance != null) WorldObjects.Instance.EachHidden(at, ArtifactRules.TearShows, Dot);
            CityLayout city = Game.Layout;
            Collectibles found = Game.Collectibles;
            if (city == null || found == null) return;
            Dots(city.DataChipSpots, found.Chips, new Color(0.3f, 0.6f, 1f), at);
            Dots(city.CrystalShardSpots, found.Shards, new Color(0.75f, 0.35f, 1f), at);
            Dots(city.SpellStoneSpots, found.Stones, new Color(1f, 0.6f, 0.2f), at);
            Dots(city.CreatureSpots, found.Relics, new Color(0.3f, 1f, 0.6f), at);
        }

        private void Dots(List<Vector3> spots, HashSet<int> got, Color c, Vector3 at)
        {
            for (int i = 0; spots != null && i < spots.Count; i++)
                if (!got.Contains(i) && MathUtil.FlatSqrDistance(spots[i], at) <= ArtifactRules.TearShows * ArtifactRules.TearShows) Dot(spots[i], c);
        }

        /// <summary>One hidden thing on both maps until the dots of this tear go out, sixteen at the most.</summary>
        internal void Dot(Vector3 spot, Color c)
        {
            if (_shown.Count >= ShownMost) return;
            Blip b = Blip.Add(BlipKind.Pickup, null, spot, c, "", "Shown by the Veil Compass", false);
            b.Size = 0.9f;
            _shown.Add(b);
        }

        private void StepThings()
        {
            if (_shown.Count > 0 && Time.time >= _shownUntil) HideThings();
        }

        private void HideThings()
        {
            for (int i = 0; i < _shown.Count; i++) Blip.Remove(_shown[i]);
            _shown.Clear();
            _shownUntil = -9f;
        }
    }
}
