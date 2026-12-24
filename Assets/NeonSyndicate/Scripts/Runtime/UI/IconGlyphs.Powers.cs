namespace NeonSyndicate
{
    /// <summary>The glyphs of the seventeen powers and of their thirty four facets: each shows what the power does.</summary>
    public static partial class IconGlyphs
    {
        private static void Eye(IconShape s)
        {
            s.P(0.04f, 0.5f, 0.28f, 0.26f, 0.5f, 0.18f, 0.72f, 0.26f, 0.96f, 0.5f, 0.72f, 0.74f, 0.5f, 0.82f, 0.28f, 0.74f).Ridge(0.04f, 0.5f, 0.96f, 0.5f);
            s.T(Hole).Disc(0.5f, 0.5f, 0.21f, 8);
            s.T(Pale).Gem(0.5f, 0.5f, 0.18f, 0.32f);
            s.Spark(0.4f, 0.4f, 0.06f);
        }

        private static void Wave(IconShape s)
        {
            s.P(0.02f, 0.88f, 0.08f, 0.56f, 0.24f, 0.3f, 0.48f, 0.16f, 0.72f, 0.18f, 0.88f, 0.32f, 0.9f, 0.5f, 0.76f, 0.6f, 0.74f, 0.44f, 0.6f, 0.36f, 0.48f, 0.46f, 0.5f, 0.66f, 0.68f, 0.82f, 0.98f, 0.88f);
            s.T(Pale).Disc(0.9f, 0.66f, 0.05f, 6).Disc(0.97f, 0.54f, 0.035f, 6);
        }

        private static void Power(IconShape s, int id)
        {
            switch (id)
            {
                case 0: // Ember Chain: links that end in fire
                    s.Ring(0.22f, 0.78f, 0.12f, 0.07f, 8).Ring(0.42f, 0.58f, 0.12f, 0.07f, 8).Ring(0.61f, 0.39f, 0.12f, 0.07f, 8);
                    s.Flame(0.8f, 0.2f, 0.19f);
                    break;
                case 1: // Quartz Ward: a dome over him
                    s.Arc(0.5f, 0.74f, 0.4f, 0.11f, 0f, 180f);
                    s.T(Steel).Line(0.04f, 0.8f, 0.96f, 0.8f, 0.07f);
                    s.T(Pale).Gem(0.5f, 0.56f, 0.18f, 0.34f);
                    s.Spark(0.24f, 0.4f, 0.06f);
                    break;
                case 2: // Mirage Step: he is ahead, his images hang behind
                    s.T(Pale).Gem(0.2f, 0.5f, 0.16f, 0.36f).Cut(IconShape.GemPts(0.2f, 0.5f, 0.07f, 0.2f));
                    s.Gem(0.44f, 0.5f, 0.22f, 0.5f).Cut(IconShape.GemPts(0.44f, 0.5f, 0.1f, 0.3f));
                    s.T(Main).Gem(0.74f, 0.5f, 0.3f, 0.66f);
                    break;
                case 3: // Static Lance: a spear whose shaft is lightning
                    s.Bolt(0.6f, 0.4f, 0.06f, 0.94f, 0.18f);
                    s.Shard(0.5f, 0.5f, 0.96f, 0.04f, 0.26f);
                    break;
                case 4: // Gravity Well: everything turns into the hole
                    for (int k = 0; k < 3; k++)
                    {
                        float a = k * 120f;
                        s.Bez(0.16f, 0.02f, Ax(0.5f, 0.16f, a), Ay(0.5f, 0.16f, a), Ax(0.5f, 0.5f, a + 40f), Ay(0.5f, 0.5f, a + 40f), Ax(0.5f, 0.46f, a + 110f), Ay(0.5f, 0.46f, a + 110f));
                    }
                    s.T(Hole).Disc(0.5f, 0.5f, 0.15f, 8);
                    s.T(Pale).Ring(0.5f, 0.5f, 0.15f, 0.04f, 8);
                    break;
                case 5: // Glass Sight: an eye of glass
                    Eye(s);
                    break;
                case 6: // Canal Mend: water that heals
                    s.Drop(0.5f, 0.6f, 0.29f);
                    s.T(Pale).Line(0.5f, 0.44f, 0.5f, 0.8f, 0.1f).Lit().Line(0.32f, 0.62f, 0.68f, 0.62f, 0.1f).Lit();
                    break;
                case 7: // Roc Call: the great bird dives
                    s.Bird(0.5f, 0.52f, 0.5f);
                    s.T(Pale).Gem(0.5f, 0.42f, 0.1f, 0.4f);
                    break;
                case 8: // Ghost Frequency: a tone that spreads
                    s.Gem(0.2f, 0.5f, 0.22f, 0.46f);
                    s.Arc(0.2f, 0.5f, 0.32f, 0.08f, -52f, 52f);
                    s.T(Pale).Arc(0.2f, 0.5f, 0.5f, 0.08f, -48f, 48f);
                    s.T(Main).Arc(0.2f, 0.5f, 0.68f, 0.07f, -40f, 40f);
                    break;
                case 9: // Drive Sigil: a wheel charged with lightning
                    s.Ring(0.5f, 0.5f, 0.38f, 0.11f, 12);
                    s.T(Steel).Disc(0.5f, 0.5f, 0.1f, 6);
                    s.T(Pale).Bolt(0.64f, 0.08f, 0.38f, 0.94f, 0.2f);
                    break;
                case 10: // Sunbolt: a small sun
                    s.Star(0.5f, 0.5f, 0.48f, 0.25f, 8);
                    s.T(Pale).Disc(0.5f, 0.5f, 0.17f, 8).Lit();
                    break;
                case 11: // Shard Gaze: a beam out of the eye
                    {
                        IconShape eye = new IconShape();
                        Eye(eye);
                        s.T(Pale).Taper(0.4f, 0.4f, 0.98f, 0.86f, 0.1f, 0.3f);
                        s.Place(eye, 0.32f, 0.32f, 0.6f);
                    }
                    break;
                case 12: // Cinderfall: a burning stone falls
                    s.T(Pale).Taper(0.3f, 0.56f, 0.6f, 0.08f, 0.12f, 0f).Taper(0.5f, 0.74f, 0.96f, 0.4f, 0.12f, 0f);
                    s.T(Main).Taper(0.38f, 0.62f, 0.92f, 0.06f, 0.2f, 0f);
                    s.P(0.18f, 0.56f, 0.4f, 0.5f, 0.54f, 0.66f, 0.46f, 0.9f, 0.22f, 0.92f, 0.1f, 0.74f);
                    break;
                case 13: // Volt Dash: he is the bolt
                    s.T(Pale).Line(0.04f, 0.8f, 0.36f, 0.8f, 0.06f).Line(0.16f, 0.2f, 0.46f, 0.2f, 0.06f);
                    s.T(Main).Bolt(0.02f, 0.4f, 0.7f, 0.58f, 0.22f);
                    s.Head(1f, 0.6f, -12f, 0.36f);
                    break;
                case 14: // Null Dart: three dark shards
                    s.Shard(0.08f, 0.6f, 0.6f, 0.08f, 0.16f).Shard(0.48f, 0.96f, 0.96f, 0.48f, 0.16f);
                    s.Shard(0.2f, 0.86f, 0.86f, 0.2f, 0.2f);
                    break;
                case 15: // Glass Needles: a fan of needles
                    for (int k = 0; k < 5; k++) s.Taper(0.5f, 0.94f, Ax(0.5f, k == 2 ? 0.9f : 0.8f, 46f + k * 22f), Ay(0.94f, k == 2 ? 0.9f : 0.8f, 46f + k * 22f), 0.12f, 0f);
                    break;
                default: // Shardfall Garden: blades grow out of the ground
                    s.T(Steel).Line(0.04f, 0.88f, 0.96f, 0.88f, 0.07f);
                    s.T(Main).Blade(0.18f, 0.86f, 0.1f, 0.52f, 0.14f).Blade(0.84f, 0.86f, 0.92f, 0.54f, 0.14f);
                    s.Blade(0.34f, 0.86f, 0.3f, 0.28f, 0.16f).Blade(0.68f, 0.86f, 0.74f, 0.32f, 0.16f);
                    s.Blade(0.51f, 0.86f, 0.52f, 0.08f, 0.18f);
                    break;
            }
        }

        private static void Facet(IconShape s, int id)
        {
            switch (id)
            {
                case 0: // Ring Lash: fire all around, foes thrown back
                    s.Ring(0.5f, 0.5f, 0.24f, 0.1f, 10);
                    s.T(Pale).Disc(0.5f, 0.5f, 0.08f, 6);
                    for (int k = 0; k < 4; k++) s.Head(Ax(0.5f, 0.56f, k * 90f + 45f), Ay(0.5f, 0.56f, k * 90f + 45f), k * 90f + 45f, 0.2f);
                    break;
                case 1: // Slow Fuse: glows, then bursts
                    s.Disc(0.42f, 0.62f, 0.3f, 8);
                    s.T(Steel).Bez(0.07f, 0.06f, 0.58f, 0.4f, 0.66f, 0.16f, 0.82f, 0.22f);
                    s.T(Pale).Star(0.84f, 0.2f, 0.17f, 0.07f, 6).Lit();
                    s.Spark(0.3f, 0.5f, 0.07f);
                    break;
                case 2: // Standing Shell: the dome stays, pinned to the ground
                    s.Arc(0.5f, 0.62f, 0.36f, 0.11f, 0f, 180f);
                    s.T(Steel).Line(0.06f, 0.68f, 0.94f, 0.68f, 0.07f);
                    s.T(Pale).Head(0.5f, 0.98f, 270f, 0.24f);
                    s.Drop(0.5f, 0.5f, 0.07f);
                    break;
                case 3: // Shellbreak: the ward breaks outward
                    s.Arc(0.44f, 0.64f, 0.38f, 0.11f, 124f, 172f).Arc(0.5f, 0.56f, 0.38f, 0.11f, 66f, 114f).Arc(0.56f, 0.64f, 0.38f, 0.11f, 8f, 56f);
                    s.T(Pale).Star(0.5f, 0.66f, 0.2f, 0.07f, 4).Lit();
                    break;
                case 4: // Drag Wake: foes dragged along behind
                    s.Taper(0.6f, 0.42f, 0.04f, 0.2f, 0.08f, 0f).Taper(0.6f, 0.58f, 0.04f, 0.8f, 0.08f, 0f);
                    s.Head(1f, 0.5f, 0f, 0.44f);
                    s.T(Pale).Disc(0.34f, 0.5f, 0.09f, 6).Disc(0.1f, 0.5f, 0.07f, 6);
                    break;
                case 5: // Night Door: a door that stays open
                    s.P(0.22f, 0.94f, 0.22f, 0.36f, 0.34f, 0.16f, 0.5f, 0.08f, 0.66f, 0.16f, 0.78f, 0.36f, 0.78f, 0.94f).Cut(0.35f, 0.94f, 0.35f, 0.4f, 0.5f, 0.24f, 0.65f, 0.4f, 0.65f, 0.94f);
                    s.T(Pale).Star(0.5f, 0.62f, 0.13f, 0.05f, 4).Lit();
                    break;
                case 6: // Planted Rod: the spear stays and strikes around it
                    s.T(Steel).Line(0.12f, 0.9f, 0.88f, 0.9f, 0.07f);
                    s.T(Pale).Bolt(0.42f, 0.3f, 0.1f, 0.7f, 0.08f).Bolt(0.58f, 0.3f, 0.9f, 0.7f, 0.08f);
                    s.T(Main).Line(0.5f, 0.2f, 0.5f, 0.88f, 0.09f);
                    s.Gem(0.5f, 0.16f, 0.2f, 0.26f);
                    break;
                case 7: // Through Line: through every foe on the line
                    s.T(Pale).Gem(0.2f, 0.5f, 0.2f, 0.56f).Gem(0.46f, 0.5f, 0.2f, 0.56f).Gem(0.72f, 0.5f, 0.2f, 0.56f);
                    s.T(Main).Arrow(0f, 0.5f, 1.04f, 0.5f, 0.11f);
                    break;
                case 8: // Slow Sinkhole: a pit that keeps dragging down
                    s.EllRing(0.5f, 0.66f, 0.42f, 0.2f, 0.09f);
                    s.T(Hole).Ell(0.5f, 0.68f, 0.18f, 0.08f, 8);
                    s.T(Pale).Arrow(0.5f, 0.04f, 0.5f, 0.62f, 0.1f);
                    break;
                case 9: // Rolling Well: the well rolls forward
                    s.T(Steel).Line(0.04f, 0.86f, 0.96f, 0.86f, 0.06f);
                    s.T(Main).Disc(0.38f, 0.5f, 0.3f, 8);
                    s.T(Hole).Disc(0.38f, 0.5f, 0.13f, 8);
                    s.T(Pale).Line(0.72f, 0.5f, 0.84f, 0.5f, 0.08f).Head(1f, 0.5f, 0f, 0.22f);
                    break;
                case 10: // Glass Motes: three motes circle him
                    s.T(Pale).Ring(0.5f, 0.52f, 0.3f, 0.04f, 14);
                    s.Disc(0.5f, 0.52f, 0.07f, 6);
                    s.T(Main).Gem(0.5f, 0.2f, 0.2f, 0.3f).Gem(0.22f, 0.68f, 0.2f, 0.3f).Gem(0.78f, 0.68f, 0.2f, 0.3f);
                    break;
                case 11: // Still Glass: a foe frozen in a block of glass
                    s.Gem(0.5f, 0.5f, 0.62f, 0.9f);
                    s.T(Hole).Disc(0.5f, 0.36f, 0.08f, 6).P(0.5f, 0.44f, 0.62f, 0.54f, 0.58f, 0.76f, 0.42f, 0.76f, 0.38f, 0.54f);
                    s.Spark(0.32f, 0.3f, 0.08f);
                    break;
                case 12: // Healing Pool: a pool that heals
                    s.Ell(0.5f, 0.76f, 0.44f, 0.15f);
                    s.T(Hole).Ell(0.5f, 0.76f, 0.26f, 0.07f, 10);
                    s.T(Pale).Line(0.5f, 0.08f, 0.5f, 0.52f, 0.12f).Lit().Line(0.28f, 0.3f, 0.72f, 0.3f, 0.12f).Lit();
                    break;
                case 13: // Breaking Wave: a wave throws foes back
                    Wave(s);
                    break;
                case 14: // Circling Roc: the Roc circles
                    s.T(Pale).Arc(0.5f, 0.5f, 0.42f, 0.07f, 40f, 330f).Head(0.97f, 0.5f, 78f, 0.2f);
                    s.T(Main).Bird(0.5f, 0.5f, 0.28f);
                    break;
                case 15: // Talons: it lifts one foe high
                    s.T(Pale).Gem(0.5f, 0.76f, 0.22f, 0.34f);
                    s.T(Main).Bez(0.16f, 0f, 0.28f, 0.2f, 0f, 0.5f, 0.34f, 0.84f).Bez(0.16f, 0f, 0.72f, 0.2f, 1f, 0.5f, 0.66f, 0.84f);
                    s.Taper(0.5f, 0.2f, 0.5f, 0.6f, 0.16f, 0f);
                    s.Line(0.2f, 0.14f, 0.8f, 0.14f, 0.16f);
                    break;
                case 16: // Hush Field: a field of silence
                    s.T(Pale).Arc(0.32f, 0.5f, 0.14f, 0.07f, -55f, 55f).Arc(0.32f, 0.5f, 0.3f, 0.07f, -48f, 48f);
                    s.T(Main).Ring(0.5f, 0.5f, 0.42f, 0.08f, 12);
                    s.Line(0.2f, 0.8f, 0.8f, 0.2f, 0.1f);
                    break;
                case 17: // Cold Passing: a ghost brushes past
                    s.T(Pale).Line(0f, 0.34f, 0.24f, 0.34f, 0.06f).Line(0.04f, 0.52f, 0.24f, 0.52f, 0.06f).Line(0f, 0.7f, 0.24f, 0.7f, 0.06f);
                    s.T(Main).P(0.34f, 0.92f, 0.34f, 0.4f, 0.44f, 0.18f, 0.62f, 0.08f, 0.8f, 0.18f, 0.9f, 0.4f, 0.9f, 0.92f, 0.78f, 0.78f, 0.68f, 0.92f, 0.56f, 0.78f, 0.46f, 0.92f)
                        .CutDisc(0.52f, 0.4f, 0.06f, 6).CutDisc(0.72f, 0.4f, 0.06f, 6);
                    break;
                case 18: // Storm Wake: lightning stays on the road behind
                    s.T(Steel).Line(0f, 0.86f, 1f, 0.86f, 0.06f);
                    s.T(Pale).Bolt(0.5f, 0.74f, 0.3f, 0.16f, 0.1f).Bolt(0.26f, 0.74f, 0.06f, 0.3f, 0.09f);
                    s.T(Main).Ring(0.76f, 0.58f, 0.2f, 0.1f, 10);
                    s.T(Steel).Disc(0.76f, 0.58f, 0.06f, 6);
                    break;
                case 19: // Thunder Prow: a pulse ahead of the prow
                    s.P(0.02f, 0.16f, 0.56f, 0.5f, 0.02f, 0.84f, 0.18f, 0.5f);
                    s.T(Pale).Arc(0.36f, 0.5f, 0.38f, 0.08f, -42f, 42f).Arc(0.36f, 0.5f, 0.58f, 0.08f, -36f, 36f);
                    break;
                case 20: // Three Suns
                    s.Star(0.5f, 0.24f, 0.22f, 0.11f, 8).Star(0.22f, 0.7f, 0.22f, 0.11f, 8).Star(0.78f, 0.7f, 0.22f, 0.11f, 8);
                    s.T(Pale).Disc(0.5f, 0.24f, 0.07f, 6).Lit().Disc(0.22f, 0.7f, 0.07f, 6).Lit().Disc(0.78f, 0.7f, 0.07f, 6).Lit();
                    break;
                case 21: // Hanging Sun: it hangs, burns, then bursts
                    s.T(Steel).Line(0.08f, 0.94f, 0.92f, 0.94f, 0.06f);
                    s.T(Pale).Taper(0.5f, 0.6f, 0.5f, 0.88f, 0.08f, 0f).Taper(0.32f, 0.56f, 0.2f, 0.82f, 0.08f, 0f).Taper(0.68f, 0.56f, 0.8f, 0.82f, 0.08f, 0f);
                    s.T(Main).Star(0.5f, 0.32f, 0.3f, 0.17f, 8);
                    s.T(Pale).Disc(0.5f, 0.32f, 0.1f, 6).Lit();
                    break;
                case 22: // Split Gaze: the beam forks
                    s.T(Pale).Line(0.36f, 0.5f, 0.6f, 0.5f, 0.09f).Taper(0.56f, 0.5f, 1f, 0.14f, 0.09f, 0.04f).Taper(0.56f, 0.5f, 1f, 0.86f, 0.09f, 0.04f);
                    s.T(Main).P(0f, 0.5f, 0.2f, 0.3f, 0.4f, 0.5f, 0.2f, 0.7f);
                    s.T(Hole).Disc(0.2f, 0.5f, 0.07f, 6);
                    break;
                case 23: // Ember Script: fire written on the ground
                    s.T(Pale).Taper(0.98f, 0.02f, 0.86f, 0.68f, 0.04f, 0.1f);
                    s.Drop(0.28f, 0.3f, 0.07f).Drop(0.6f, 0.3f, 0.07f);
                    s.T(Main).Path(0.1f, 0.06f, 0.82f, 0.28f, 0.54f, 0.44f, 0.82f, 0.62f, 0.54f, 0.86f, 0.78f);
                    break;
                case 24: // Cinder Rain: five small crystals rain down
                    for (int k = 0; k < 5; k++)
                    {
                        float x = k == 4 ? 0.5f : 0.2f + (k % 2) * 0.6f, y = k == 4 ? 0.54f : 0.34f + (k / 2) * 0.5f;
                        s.T(Pale).Taper(x + 0.04f, y - 0.1f, x + 0.14f, y - 0.36f, 0.09f, 0f);
                        s.T(Main).Gem(x, y, 0.22f, 0.3f);
                    }
                    break;
                case 25: // Drawing Star: it drags foes to the middle
                    s.Star(0.5f, 0.5f, 0.24f, 0.1f, 8);
                    s.T(Pale);
                    for (int k = 0; k < 4; k++) s.Head(Ax(0.5f, 0.3f, k * 90f + 45f), Ay(0.5f, 0.3f, k * 90f + 45f), k * 90f + 225f, 0.22f);
                    break;
                case 26: // Storm Trail: his way stays charged
                    s.T(Pale).Bolt(0.2f, 0.66f, 0.28f, 0.1f, 0.09f).Bolt(0.48f, 0.66f, 0.54f, 0.22f, 0.09f).Bolt(0.76f, 0.66f, 0.84f, 0.1f, 0.09f);
                    s.T(Main).Line(0.02f, 0.74f, 0.98f, 0.74f, 0.14f);
                    break;
                case 27: // Leaping Bolt: from foe to foe
                    s.T(Pale).Bez(0.08f, 0.08f, 0.12f, 0.64f, 0.31f, 0.06f, 0.5f, 0.64f).Bez(0.08f, 0.08f, 0.5f, 0.64f, 0.69f, 0.06f, 0.88f, 0.62f);
                    s.T(Main).Disc(0.12f, 0.76f, 0.11f, 6).Disc(0.5f, 0.76f, 0.11f, 6).Disc(0.88f, 0.76f, 0.11f, 6);
                    break;
                case 28: // Dark Moons: shards circle him
                    for (int k = 0; k < 3; k++)
                    {
                        float a = 90f + k * 120f, x = Ax(0.5f, 0.3f, a), y = Ay(0.52f, 0.3f, a);
                        s.Disc(x, y, 0.18f, 10).CutDisc(Ax(x, 0.1f, a), Ay(y, 0.1f, a), 0.15f, 10);
                    }
                    s.T(Pale).Disc(0.5f, 0.52f, 0.07f, 6);
                    break;
                case 29: // Null Seed: one seed drags foes in
                    s.T(Pale).Taper(0f, 0.16f, 0.28f, 0.4f, 0.09f, 0f).Taper(1f, 0.16f, 0.72f, 0.4f, 0.09f, 0f).Taper(0f, 0.86f, 0.28f, 0.62f, 0.09f, 0f).Taper(1f, 0.86f, 0.72f, 0.62f, 0.09f, 0f);
                    s.T(Main).Gem(0.5f, 0.5f, 0.36f, 0.78f);
                    s.T(Hole).Gem(0.5f, 0.5f, 0.12f, 0.3f);
                    break;
                case 30: // Skipping Needles: a needle skips on
                    s.T(Steel).Line(0.1f, 0.84f, 0.74f, 0.84f, 0.07f);
                    s.T(Pale).Line(0.04f, 0.14f, 0.4f, 0.74f, 0.06f);
                    s.T(Main).Shard(0.4f, 0.76f, 0.96f, 0.12f, 0.16f);
                    s.Spark(0.4f, 0.74f, 0.1f);
                    break;
                case 31: // Full Circle: needles all around
                    for (int k = 0; k < 12; k++) s.Taper(Ax(0.5f, 0.12f, k * 30f), Ay(0.5f, 0.12f, k * 30f), Ax(0.5f, 0.5f, k * 30f), Ay(0.5f, 0.5f, k * 30f), 0.09f, 0f);
                    s.T(Pale).Disc(0.5f, 0.5f, 0.09f, 6);
                    break;
                case 32: // Garden Ring: blades in a ring around him
                    for (int k = 0; k < 6; k++) s.Shard(Ax(0.5f, 0.2f, k * 60f), Ay(0.5f, 0.2f, k * 60f), Ax(0.5f, 0.5f, k * 60f), Ay(0.5f, 0.5f, k * 60f), 0.2f);
                    s.T(Hole).Disc(0.5f, 0.5f, 0.14f, 6);
                    s.T(Pale).Disc(0.5f, 0.5f, 0.07f, 6);
                    break;
                default: // Standing Garden: the blades stay, then shatter
                    s.T(Steel).Line(0.06f, 0.92f, 0.94f, 0.92f, 0.06f);
                    s.T(Main).Blade(0.24f, 0.9f, 0.22f, 0.36f, 0.18f).Blade(0.76f, 0.9f, 0.78f, 0.36f, 0.18f).Blade(0.5f, 0.9f, 0.5f, 0.16f, 0.2f);
                    s.T(Pale).Gem(0.12f, 0.2f, 0.1f, 0.16f).Gem(0.88f, 0.2f, 0.1f, 0.16f).Gem(0.3f, 0.1f, 0.08f, 0.12f).Gem(0.7f, 0.1f, 0.08f, 0.12f);
                    break;
            }
        }
    }
}
