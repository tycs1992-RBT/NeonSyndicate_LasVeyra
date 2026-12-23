using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>How a keep's Heartshard is cut. Family is the older cut that follows the crystal family.</summary>
    public enum ShardCut { Family, Pane, Column, Talon, Petal, Reed }

    /// <summary>The shape of a keep's ward pylons.</summary>
    public enum PylonShape { Obelisk, Mirror, Geode, Fork, Bud, Pipes }

    /// <summary>The sign a keep's syndicate carries on its banners and over its gate.</summary>
    public enum KeepSigil { Flame, Bolt, Anchor, Scales, Crown, Mask, Lotus, Tide }

    /// <summary>
    /// What makes each keep look like its own place: the tint of its stone and trim, its sigil, its pylons and the cut of
    /// its Heartshard. The first three keeps keep the look they always had and only gain a sigil. Engine-free data.
    /// </summary>
    public sealed class KeepStyle
    {
        /// <summary>The catalog id of the keep this look belongs to.</summary>
        public readonly string KeepId;
        /// <summary>Tint of the walls and towers.</summary>
        public readonly Color Stone;
        /// <summary>Tint of the metal bands, posts and pylon frames.</summary>
        public readonly Color Trim;
        /// <summary>The sign on the banners and over the gate.</summary>
        public readonly KeepSigil Sigil;
        /// <summary>The shape of its ward pylons.</summary>
        public readonly PylonShape Pylon;
        /// <summary>How its Heartshard is cut.</summary>
        public readonly ShardCut Cut;

        private KeepStyle(string keepId, Color stone, Color trim, KeepSigil sigil, PylonShape pylon, ShardCut cut)
        {
            KeepId = keepId;
            Stone = stone;
            Trim = trim;
            Sigil = sigil;
            Pylon = pylon;
            Cut = cut;
        }

        /// <summary>Flagstones are the keep's stone, a good deal darker.</summary>
        public Color Floor { get { return Stone * 0.72f + new Color(0f, 0f, 0f, 0.28f); } }

        /// <summary>Every keep's look, in the order of the catalog.</summary>
        public static readonly KeepStyle[] All =
        {
            // Cinderhall: dark brick and copper.
            new KeepStyle("keep_ember_court", new Color(0.36f, 0.29f, 0.26f), new Color(0.66f, 0.38f, 0.21f), KeepSigil.Flame, PylonShape.Obelisk, ShardCut.Family),
            // Staticfane: blue grey and polished steel.
            new KeepStyle("keep_static_saints", new Color(0.43f, 0.47f, 0.55f), new Color(0.74f, 0.78f, 0.86f), KeepSigil.Bolt, PylonShape.Obelisk, ShardCut.Family),
            // Anchorhold: violet slate and old brass.
            new KeepStyle("keep_brass_union", new Color(0.31f, 0.28f, 0.36f), new Color(0.62f, 0.5f, 0.3f), KeepSigil.Anchor, PylonShape.Obelisk, ShardCut.Family),
            // Glassmoot: pale court stone and silver.
            new KeepStyle("keep_glass_jury", new Color(0.62f, 0.68f, 0.7f), new Color(0.84f, 0.9f, 0.94f), KeepSigil.Scales, PylonShape.Mirror, ShardCut.Pane),
            // Kilnthrone: red desert sandstone and gold.
            new KeepStyle("keep_quartz_kings", new Color(0.56f, 0.34f, 0.24f), new Color(0.86f, 0.62f, 0.26f), KeepSigil.Crown, PylonShape.Geode, ShardCut.Column),
            // Thunderroost: roof slate and vermilion lacquer.
            new KeepStyle("keep_roof_oni", new Color(0.27f, 0.32f, 0.4f), new Color(0.74f, 0.22f, 0.16f), KeepSigil.Mask, PylonShape.Fork, ShardCut.Talon),
            // Hazebower: plum stone and rose gold.
            new KeepStyle("keep_mirage_lotus", new Color(0.45f, 0.31f, 0.44f), new Color(0.88f, 0.58f, 0.54f), KeepSigil.Lotus, PylonShape.Bud, ShardCut.Petal),
            // Tidechantry: deep canal green and verdigris.
            new KeepStyle("keep_canal_choir", new Color(0.22f, 0.4f, 0.4f), new Color(0.44f, 0.68f, 0.56f), KeepSigil.Tide, PylonShape.Pipes, ShardCut.Reed)
        };

        /// <summary>The look of a keep; an unknown id takes the look of the first keep of its family.</summary>
        public static KeepStyle For(string keepId, WarFamily family)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].KeepId == keepId) return All[i];
            return All[family == WarFamily.Glass ? 3 : (int)family];
        }
    }
}
