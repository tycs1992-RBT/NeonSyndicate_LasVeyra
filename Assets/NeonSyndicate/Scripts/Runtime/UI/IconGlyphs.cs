using System;

namespace NeonSyndicate
{
    /// <summary>What an icon stands for. Each kind has its own plate, so one tells a Strain from a facet at once.</summary>
    public enum IconKind { Family, Form, Power, Facet, Strain, Trait, Named, Artifact, Place, Crystal, Answer, SwarmKind, HordeBoss }

    /// <summary>
    /// The pure shapes of every icon: for each kind and id a short list of cut pieces in a unit square, the plate of the
    /// kind, the names and the family an icon has when nobody says otherwise. Free of the engine and tested offline; the
    /// pictures are made from it by IconPainter and shown by LookIcons. Ids: Form is the ArmKind, Power its place in
    /// Abilities.Spells, Facet power times two plus 0 or 1, Strain its place in StrainRules.All, Trait 0 to 23, Named 0 to
    /// 11, Artifact 0 to 11, Place 0 to 5, Crystal and Family the WarFamily, Answer Guard, Parry, Catch, Slip, Clash,
    /// SwarmKind 0 to 3, HordeBoss 0 to 4. An id out of range gives the plain gem of the family.
    /// </summary>
    public static partial class IconGlyphs
    {
        /// <summary>How many kinds there are.</summary>
        public const int Kinds = 13;

        private static readonly int[] Counts = { 4, 12, 17, 34, 16, 24, 12, 12, 6, 4, 5, 4, 5 };

        /// <summary>How many icons a kind has.</summary>
        public static int Count(IconKind kind)
        {
            int k = (int)kind;
            return k >= 0 && k < Counts.Length ? Counts[k] : 0;
        }

        /// <summary>True when the kind has an icon of its own for this id.</summary>
        public static bool Known(IconKind kind, int id) { return id >= 0 && id < Count(kind); }

        private static readonly string[] FamilyNames = { "Ember", "Storm", "Void", "Glass" };
        private static readonly string[] FormNames = { "Ember blade", "Storm cannon", "Void fist", "Glass shield", "Ember claws", "Storm whip", "Void scythe", "Glass bow", "Ember maul", "Storm spear", "Void hook", "Glass fans" };
        private static readonly string[] PowerNames = { "Ember Chain", "Quartz Ward", "Mirage Step", "Static Lance", "Gravity Well", "Glass Sight", "Canal Mend", "Roc Call", "Ghost Frequency", "Drive Sigil", "Sunbolt", "Shard Gaze", "Cinderfall", "Volt Dash", "Null Dart", "Glass Needles", "Shardfall Garden" };
        private static readonly string[] FacetNames =
        {
            "Ring Lash", "Slow Fuse", "Standing Shell", "Shellbreak", "Drag Wake", "Night Door", "Planted Rod", "Through Line", "Slow Sinkhole", "Rolling Well",
            "Glass Motes", "Still Glass", "Healing Pool", "Breaking Wave", "Circling Roc", "Talons", "Hush Field", "Cold Passing", "Storm Wake", "Thunder Prow",
            "Three Suns", "Hanging Sun", "Split Gaze", "Ember Script", "Cinder Rain", "Drawing Star", "Storm Trail", "Leaping Bolt", "Dark Moons", "Null Seed",
            "Skipping Needles", "Full Circle", "Garden Ring", "Standing Garden"
        };
        private static readonly string[] StrainNames = { "Chainflare", "Overclock", "Event Horizon", "Mirrorskin", "Flarequartz", "Twin Roc", "Afterimage", "Tidemend", "Cinder Ring", "Crosscurrent", "Fallstone", "Glass Twin", "Kilnburst", "Splitbolt", "Third Toll", "Kinlight" };
        private static readonly string[] TraitNames =
        {
            "Reaper", "Wide Arc", "Splinter", "Twin Mark", "Long Chain", "Overtone", "Quick Hands", "Drinker", "Riposte", "Slipstream", "Bulwark", "Titan Grip",
            "Pack Bond", "Tag Echo", "Molten Form", "Harvest", "Far Reach", "Hair Trigger", "Skyhook", "Juggernaut", "Wheelbreaker", "Leech", "Aftershock", "Tide Caller"
        };
        private static readonly string[] NamedNames = { "Dawnsplitter", "Thunderhead", "Null Anvil", "Pale Aegis", "Cinder Kin", "Skein's Tongue", "Harrow", "Long Winter", "Kiln Heart", "Rod of Nine", "Undertow", "Mirage Wings" };
        private static readonly string[] ArtifactNames = { "Kiln Heart", "Choir Lens", "Tide Knot", "Stormcage Key", "Rime Mirror", "Veil Compass", "Brannoch's Knuckle", "Horde Crown", "Reader's Eye", "Harvest Sickle", "Deepcoil Scale", "Keepbreaker Sigil" };
        private static readonly string[] PlaceNames = { "Cinderthroat Kiln", "The Hanging Choir", "The Tidegrave", "Stormcage Spire", "Rimehollow", "The Veilwell" };
        private static readonly string[] AnswerNames = { "Guard", "Parry", "Catch", "Slip", "Clash" };
        private static readonly string[] SwarmNames = { "Cinder Mite", "Spark Hound", "Grasp", "Glass Eye" };
        private static readonly string[] BossNames = { "Gleaner", "Static Brood", "Hollow Maw", "Mirror Matron", "The Tear Itself" };

        private static string[] Names(IconKind kind)
        {
            switch (kind)
            {
                case IconKind.Family: case IconKind.Crystal: return FamilyNames;
                case IconKind.Form: return FormNames;
                case IconKind.Power: return PowerNames;
                case IconKind.Facet: return FacetNames;
                case IconKind.Strain: return StrainNames;
                case IconKind.Trait: return TraitNames;
                case IconKind.Named: return NamedNames;
                case IconKind.Artifact: return ArtifactNames;
                case IconKind.Place: return PlaceNames;
                case IconKind.Answer: return AnswerNames;
                case IconKind.SwarmKind: return SwarmNames;
                case IconKind.HordeBoss: return BossNames;
                default: return null;
            }
        }

        /// <summary>The name under an icon on the sheet, empty for an id out of range.</summary>
        public static string Name(IconKind kind, int id)
        {
            string[] names = Names(kind);
            if (names == null || id < 0 || id >= names.Length) return "";
            return kind == IconKind.Crystal ? names[id] + " Crystal" : names[id];
        }

        private static readonly byte[] PowerFamily = { 0, 0, 2, 1, 2, 3, 3, 1, 2, 1, 0, 0, 0, 1, 2, 3, 3 };
        private static readonly byte[] StrainFamily = { 0, 1, 2, 3, 0, 1, 2, 3, 0, 1, 2, 3, 0, 1, 2, 3 };
        private static readonly byte[] TraitFamily = { 2, 0, 3, 0, 1, 3, 1, 3, 0, 1, 3, 2, 0, 1, 0, 3, 1, 1, 3, 2, 2, 0, 2, 3 };
        private static readonly byte[] ArtifactFamily = { 0, 3, 2, 1, 3, 2, 0, 2, 3, 0, 1, 1 };
        private static readonly byte[] PlaceFamily = { 0, 3, 2, 1, 3, 2 };
        private static readonly byte[] AnswerFamily = { 3, 0, 1, 2, 0 };
        private static readonly byte[] BossFamily = { 0, 1, 2, 3, 2 };

        /// <summary>The family (0 Ember, 1 Storm, 2 Void, 3 Glass) an icon is shown in when the caller has none of its own.</summary>
        public static int FamilyOf(IconKind kind, int id)
        {
            if (!Known(kind, id)) return 0;
            switch (kind)
            {
                case IconKind.Power: return PowerFamily[id];
                case IconKind.Facet: return PowerFamily[id / 2];
                case IconKind.Strain: return StrainFamily[id];
                case IconKind.Trait: return TraitFamily[id];
                case IconKind.Artifact: return ArtifactFamily[id];
                case IconKind.Place: return PlaceFamily[id];
                case IconKind.Answer: return AnswerFamily[id];
                case IconKind.HordeBoss: return BossFamily[id];
                default: return id % 4;
            }
        }

        /// <summary>The interface colour of a family, the same numbers as CrystalUi.Family (a test holds them together).</summary>
        public static void FamilyRgb(int family, out float r, out float g, out float b)
        {
            switch (family)
            {
                case 0: r = 1f; g = 0.47f; b = 0.22f; break;
                case 1: r = 0.30f; g = 0.93f; b = 0.88f; break;
                case 2: r = 0.72f; g = 0.48f; b = 1f; break;
                default: r = 0.76f; g = 0.91f; b = 1f; break;
            }
        }

        /// <summary>Where the glyph of a kind sits on its plate: the middle and the size of its unit square.</summary>
        public static void Box(IconKind kind, out float cx, out float cy, out float scale)
        {
            cx = 0.5f; cy = 0.5f;
            switch (kind)
            {
                case IconKind.Family: scale = 0.80f; break;
                case IconKind.Form: scale = 0.80f; break;
                case IconKind.Power: scale = 0.78f; break;
                case IconKind.Facet: scale = 0.66f; break;
                case IconKind.Strain: scale = 0.76f; break;
                case IconKind.Trait: scale = 0.84f; break;
                case IconKind.Named: scale = 0.76f; break;
                case IconKind.Artifact: scale = 0.6f; break;
                case IconKind.Place: scale = 0.78f; cy = 0.53f; break;
                case IconKind.Crystal: scale = 0.80f; cy = 0.56f; break;
                case IconKind.Answer: scale = 0.70f; cy = 0.44f; break;
                case IconKind.SwarmKind: scale = 0.62f; cy = 0.38f; break;
                default: scale = 0.68f; break;
            }
        }

        /// <summary>The plate of a kind: its outline is the whole icon, nothing is painted outside it.</summary>
        public static IconShape Plate(IconKind kind)
        {
            IconShape s = new IconShape();
            switch (kind)
            {
                case IconKind.Family: // a seal: a square with soft corners
                    return s.P(0.14f, 0.02f, 0.86f, 0.02f, 0.95f, 0.05f, 0.98f, 0.14f, 0.98f, 0.86f, 0.95f, 0.95f, 0.86f, 0.98f, 0.14f, 0.98f, 0.05f, 0.95f, 0.02f, 0.86f, 0.02f, 0.14f, 0.05f, 0.05f);
                case IconKind.Form: // a tall shard
                case IconKind.Named:
                    return s.P(0.5f, 0.01f, 0.92f, 0.2f, 0.92f, 0.8f, 0.5f, 0.99f, 0.08f, 0.8f, 0.08f, 0.2f);
                case IconKind.Power: // a round stone
                    return s.Disc(0.5f, 0.5f, 0.485f, 24);
                case IconKind.Facet: // a diamond with full sides
                    return s.P(0.5f, 0.01f, 0.8f, 0.2f, 0.99f, 0.5f, 0.8f, 0.8f, 0.5f, 0.99f, 0.2f, 0.8f, 0.01f, 0.5f, 0.2f, 0.2f);
                case IconKind.Strain: // a six sided stone lying flat
                    return s.P(0.26f, 0.06f, 0.74f, 0.06f, 0.99f, 0.5f, 0.74f, 0.94f, 0.26f, 0.94f, 0.01f, 0.5f);
                case IconKind.Trait: // a square with cut corners
                    return s.P(0.2f, 0.03f, 0.8f, 0.03f, 0.97f, 0.2f, 0.97f, 0.8f, 0.8f, 0.97f, 0.2f, 0.97f, 0.03f, 0.8f, 0.03f, 0.2f);
                case IconKind.Artifact: // a disc in a ring
                    return s.Ring(0.5f, 0.5f, 0.468f, 0.045f, 24).Disc(0.5f, 0.5f, 0.41f, 24);
                case IconKind.Place: // an arch
                    return s.P(0.06f, 0.98f, 0.06f, 0.42f, 0.11f, 0.24f, 0.22f, 0.11f, 0.36f, 0.04f, 0.5f, 0.02f, 0.64f, 0.04f, 0.78f, 0.11f, 0.89f, 0.24f, 0.94f, 0.42f, 0.94f, 0.98f);
                case IconKind.Crystal: // a house of stone with a pointed roof
                    return s.P(0.5f, 0.02f, 0.95f, 0.34f, 0.95f, 0.9f, 0.87f, 0.98f, 0.13f, 0.98f, 0.05f, 0.9f, 0.05f, 0.34f);
                case IconKind.Answer: // a shield
                    return s.P(0.08f, 0.03f, 0.92f, 0.03f, 0.97f, 0.1f, 0.97f, 0.5f, 0.82f, 0.78f, 0.5f, 0.99f, 0.18f, 0.78f, 0.03f, 0.5f, 0.03f, 0.1f);
                case IconKind.SwarmKind: // a fang
                    return s.P(0.03f, 0.13f, 0.13f, 0.03f, 0.87f, 0.03f, 0.97f, 0.13f, 0.57f, 0.98f, 0.43f, 0.98f);
                default: // a star of eight points
                    return s.Star(0.5f, 0.5f, 0.5f, 0.4f, 8);
            }
        }

        /// <summary>The cut pieces of one icon. An id out of range gives the plain gem.</summary>
        public static IconShape Glyph(IconKind kind, int id)
        {
            IconShape s = new IconShape();
            if (!Known(kind, id)) { PlainGem(s); return s; }
            switch (kind)
            {
                case IconKind.Family: Family(s, id); break;
                case IconKind.Form: Form(s, id); break;
                case IconKind.Power: Power(s, id); break;
                case IconKind.Facet: Facet(s, id); break;
                case IconKind.Strain: Strain(s, id); break;
                case IconKind.Trait: Trait(s, id); break;
                case IconKind.Named: Named(s, id); break;
                case IconKind.Artifact: Artifact(s, id); break;
                case IconKind.Place: Place(s, id); break;
                case IconKind.Crystal: Crystal(s, id); break;
                case IconKind.Answer: Answer(s, id); break;
                case IconKind.SwarmKind: Swarm(s, id); break;
                case IconKind.HordeBoss: Boss(s, id); break;
            }
            if (s.Parts.Count == 0) PlainGem(s);
            return s;
        }

        /// <summary>The plain cut gem every screen already uses: a table, a crown and a point.</summary>
        private static void PlainGem(IconShape s)
        {
            s.P(0.3f, 0.2f, 0.7f, 0.2f, 0.86f, 0.42f, 0.5f, 0.86f, 0.14f, 0.42f).Ridge(0.5f, 0.86f, 0.56f, 0.2f);
            s.T(IconTone.Pale).P(0.36f, 0.26f, 0.64f, 0.26f, 0.74f, 0.4f, 0.26f, 0.4f).Lit();
            s.Spark(0.36f, 0.3f, 0.07f);
        }
    }
}
