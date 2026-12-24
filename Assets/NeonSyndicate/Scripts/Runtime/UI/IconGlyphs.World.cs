namespace NeonSyndicate
{
    /// <summary>The glyphs of the twelve Artifacts, the six hidden places, the four swarm kinds and the five horde bosses.</summary>
    public static partial class IconGlyphs
    {
        private static void Artifact(IconShape s, int id)
        {
            switch (id)
            {
                case 0: // Kiln Heart: a furnace stone in the shape of a heart
                    s.Heart(0.5f, 0.56f, 0.4f);
                    s.T(Pale).Bolt(0.58f, 0.3f, 0.44f, 0.88f, 0.09f).Lit();
                    s.T(Gold).Flame(0.5f, 0.14f, 0.14f, false);
                    break;
                case 1: // Choir Lens: a lens on its stand that gathers light
                    s.T(Pale).Taper(0f, 0.26f, 0.32f, 0.38f, 0.06f, 0.04f).Taper(0f, 0.58f, 0.32f, 0.46f, 0.06f, 0.04f).Taper(0.7f, 0.42f, 1f, 0.42f, 0.12f, 0f);
                    s.T(Gold).Line(0.5f, 0.74f, 0.5f, 0.9f, 0.07f).Line(0.28f, 0.92f, 0.72f, 0.92f, 0.08f);
                    s.T(Main).P(0.5f, 0.06f, 0.66f, 0.22f, 0.72f, 0.42f, 0.66f, 0.62f, 0.5f, 0.78f, 0.34f, 0.62f, 0.28f, 0.42f, 0.34f, 0.22f).Ridge(0.5f, 0.78f, 0.5f, 0.06f);
                    s.Spark(0.42f, 0.28f, 0.07f);
                    break;
                case 2: // Tide Knot: three rings tied into each other
                    s.Ring(0.34f, 0.38f, 0.22f, 0.09f, 10);
                    s.T(Pale).Ring(0.66f, 0.38f, 0.22f, 0.09f, 10);
                    s.T(Main).Ring(0.5f, 0.66f, 0.22f, 0.09f, 10);
                    break;
                case 3: // Stormcage Key: a key whose bow is a cage
                    s.T(Main).Line(0.4f, 0.4f, 0.9f, 0.9f, 0.1f).Line(0.7f, 0.7f, 0.84f, 0.56f, 0.09f).Line(0.82f, 0.82f, 0.96f, 0.68f, 0.09f);
                    s.T(Gold).Ring(0.28f, 0.28f, 0.2f, 0.08f, 10).Line(0.28f, 0.1f, 0.28f, 0.46f, 0.05f).Line(0.1f, 0.28f, 0.46f, 0.28f, 0.05f);
                    break;
                case 4: // Rime Mirror: a hand mirror with frost on it
                    s.T(Gold).Line(0.5f, 0.68f, 0.5f, 0.98f, 0.1f).Ell(0.5f, 0.38f, 0.32f, 0.36f, 12);
                    s.T(Main).Ell(0.5f, 0.38f, 0.24f, 0.28f, 12);
                    s.T(Pale).Line(0.4f, 0.5f, 0.62f, 0.26f, 0.05f).Lit();
                    s.Spark(0.4f, 0.28f, 0.1f);
                    break;
                case 5: // Veil Compass: a needle of all four families
                    s.T(Gold).Ring(0.5f, 0.5f, 0.42f, 0.08f, 16);
                    s.T(IconTone.Ember).P(0.5f, 0.1f, 0.6f, 0.5f, 0.4f, 0.5f);
                    s.T(IconTone.Storm).P(0.9f, 0.5f, 0.5f, 0.6f, 0.5f, 0.4f);
                    s.T(IconTone.Void).P(0.5f, 0.9f, 0.4f, 0.5f, 0.6f, 0.5f);
                    s.T(IconTone.Glass).P(0.1f, 0.5f, 0.5f, 0.4f, 0.5f, 0.6f);
                    s.T(Gold).Disc(0.5f, 0.5f, 0.07f, 6);
                    break;
                case 6: // Brannoch's Knuckle: a champion's knuckle iron
                    s.T(Gold).P(0.04f, 0.6f, 0.96f, 0.6f, 0.86f, 0.86f, 0.14f, 0.86f);
                    for (int i = 0; i < 4; i++) s.T(Gold).Ring(0.17f + i * 0.22f, 0.4f, 0.13f, 0.09f, 8);
                    s.T(Main).Gem(0.5f, 0.73f, 0.14f, 0.18f);
                    break;
                case 7: // Horde Crown
                    s.T(Gold).P(0.1f, 0.84f, 0.06f, 0.3f, 0.3f, 0.54f, 0.5f, 0.14f, 0.7f, 0.54f, 0.94f, 0.3f, 0.9f, 0.84f);
                    s.T(Main).Gem(0.5f, 0.64f, 0.16f, 0.24f).Disc(0.24f, 0.72f, 0.06f, 6).Disc(0.76f, 0.72f, 0.06f, 6);
                    s.Disc(0.06f, 0.28f, 0.06f, 6).Disc(0.5f, 0.12f, 0.07f, 6).Disc(0.94f, 0.28f, 0.06f, 6);
                    break;
                case 8: // Reader's Eye: an eye over an open book
                    {
                        IconShape eye = new IconShape();
                        Eye(eye);
                        s.Place(eye, 0.5f, 0.34f, 0.76f);
                        s.T(Gold).P(0.06f, 0.66f, 0.47f, 0.76f, 0.47f, 0.98f, 0.06f, 0.88f).P(0.94f, 0.66f, 0.53f, 0.76f, 0.53f, 0.98f, 0.94f, 0.88f);
                    }
                    break;
                case 9: // Harvest Sickle
                    Sickle(s, Gold);
                    s.Spark(0.66f, 0.16f, 0.07f);
                    break;
                case 10: // Deepcoil Scale: one scale of a great beast
                    s.Arc(0.5f, 0.52f, 0.36f, 0.16f, -20f, 270f).Head(0.94f, 0.86f, 290f, 0.3f);
                    s.T(Pale).Arc(0.5f, 0.52f, 0.13f, 0.1f, 150f, 430f);
                    s.Spark(0.3f, 0.3f, 0.07f);
                    break;
                default: // Keepbreaker Sigil: a keep split by a bolt
                    s.P(0.22f, 0.94f, 0.22f, 0.2f, 0.34f, 0.2f, 0.34f, 0.32f, 0.44f, 0.32f, 0.44f, 0.2f, 0.56f, 0.2f, 0.56f, 0.32f, 0.66f, 0.32f, 0.66f, 0.2f, 0.78f, 0.2f, 0.78f, 0.94f);
                    s.T(Hole).Bolt(0.66f, 0f, 0.4f, 1f, 0.18f);
                    s.T(Pale).Bolt(0.64f, 0.04f, 0.42f, 0.96f, 0.1f).Lit();
                    break;
            }
        }

        private static void Place(IconShape s, int id)
        {
            switch (id)
            {
                case 0: // Cinderthroat Kiln: a split chimney rock with fire in the crack
                    s.T(Pale).Line(0.5f, 0.34f, 0.5f, 0.94f, 0.1f).Lit();
                    s.T(Main).P(0.14f, 0.94f, 0.2f, 0.3f, 0.34f, 0.1f, 0.47f, 0.3f, 0.45f, 0.94f).P(0.55f, 0.94f, 0.53f, 0.36f, 0.64f, 0.18f, 0.78f, 0.34f, 0.86f, 0.94f);
                    s.T(Pale).Flame(0.5f, 0.16f, 0.13f, false);
                    break;
                case 1: // The Hanging Choir: bells over a floating rock
                    s.T(Steel).P(0.2f, 0.56f, 0.8f, 0.56f, 0.68f, 0.72f, 0.5f, 0.96f, 0.34f, 0.74f);
                    s.T(Main).Bell(0.2f, 0.32f, 0.15f).Bell(0.8f, 0.32f, 0.15f).Bell(0.5f, 0.22f, 0.18f);
                    break;
                case 2: // The Tidegrave: a half sunk ring, stones fall upward
                    s.T(Main).Arc(0.5f, 0.72f, 0.32f, 0.14f, 0f, 180f);
                    s.T(Steel).Path(0.07f, 0.02f, 0.78f, 0.2f, 0.72f, 0.5f, 0.8f, 0.8f, 0.72f, 0.98f, 0.78f);
                    s.T(Pale).Gem(0.5f, 0.4f, 0.1f, 0.16f).Gem(0.34f, 0.2f, 0.08f, 0.13f).Gem(0.66f, 0.14f, 0.08f, 0.13f);
                    break;
                case 3: // Stormcage Spire: a tower in ring cages, struck by lightning
                    s.T(Steel).Taper(0.5f, 0.96f, 0.5f, 0.26f, 0.16f, 0.07f);
                    s.T(Main).EllRing(0.5f, 0.44f, 0.2f, 0.07f, 0.055f).EllRing(0.5f, 0.62f, 0.28f, 0.08f, 0.055f).EllRing(0.5f, 0.82f, 0.36f, 0.09f, 0.055f);
                    s.T(Pale).Bolt(0.62f, 0f, 0.48f, 0.34f, 0.1f).Lit();
                    break;
                case 4: // Rimehollow: a frozen fall with a fire alive inside
                    s.T(Main).P(0.06f, 0.06f, 0.94f, 0.06f, 0.9f, 0.76f, 0.8f, 0.34f, 0.72f, 0.6f, 0.64f, 0.3f, 0.5f, 0.24f, 0.36f, 0.3f, 0.28f, 0.6f, 0.2f, 0.34f, 0.1f, 0.76f);
                    s.T(IconTone.Ember).Flame(0.5f, 0.7f, 0.22f);
                    break;
                default: // The Veilwell: standing stones around a tower that is not there
                    s.T(Pale).P(0.4f, 0.94f, 0.42f, 0.16f, 0.5f, 0.04f, 0.58f, 0.16f, 0.6f, 0.94f).Cut(0.46f, 0.94f, 0.47f, 0.24f, 0.53f, 0.24f, 0.54f, 0.94f);
                    s.T(Steel).P(0.04f, 0.94f, 0.07f, 0.54f, 0.19f, 0.5f, 0.22f, 0.94f).P(0.26f, 0.94f, 0.27f, 0.68f, 0.36f, 0.66f, 0.37f, 0.94f);
                    s.P(0.63f, 0.94f, 0.64f, 0.66f, 0.73f, 0.68f, 0.74f, 0.94f).P(0.78f, 0.94f, 0.81f, 0.5f, 0.93f, 0.54f, 0.96f, 0.94f);
                    s.T(IconTone.Ember).Disc(0.22f, 0.32f, 0.05f, 6);
                    s.T(IconTone.Storm).Disc(0.78f, 0.3f, 0.05f, 6);
                    s.T(IconTone.Void).Disc(0.28f, 0.12f, 0.045f, 6);
                    s.T(IconTone.Glass).Disc(0.74f, 0.1f, 0.045f, 6);
                    break;
            }
        }

        private static void Swarm(IconShape s, int id)
        {
            switch (id)
            {
                case 0: // Cinder Mite: a six legged shard bug
                    s.T(Main);
                    for (int i = 0; i < 3; i++)
                    {
                        float y = 0.36f + i * 0.17f, t = 0.18f + i * 0.33f;
                        s.Line(0.32f, y, 0f, t, 0.07f).Line(0.68f, y, 1f, t, 0.07f);
                    }
                    s.Disc(0.5f, 0.14f, 0.13f, 6);
                    s.Ell(0.5f, 0.54f, 0.26f, 0.36f, 8);
                    s.T(Pale).Gem(0.5f, 0.54f, 0.16f, 0.4f);
                    break;
                case 1: // Spark Hound: a lean head with antler spikes
                    s.Shard(0.26f, 0.34f, 0.12f, 0f, 0.12f).Shard(0.4f, 0.32f, 0.44f, 0f, 0.12f);
                    s.P(0.08f, 0.3f, 0.4f, 0.26f, 0.64f, 0.4f, 0.98f, 0.52f, 0.94f, 0.66f, 0.58f, 0.68f, 0.42f, 0.86f, 0.18f, 0.82f, 0.06f, 0.58f);
                    s.T(Pale).Disc(0.48f, 0.46f, 0.06f, 6).Lit().P(0.62f, 0.68f, 0.74f, 0.68f, 0.68f, 0.82f);
                    break;
                case 2: // Grasp: a dark hand walking on its fingers
                    s.Taper(0.3f, 0.4f, 0.1f, 0.88f, 0.12f, 0.05f).Taper(0.42f, 0.5f, 0.34f, 0.94f, 0.12f, 0.05f).Taper(0.58f, 0.5f, 0.66f, 0.94f, 0.12f, 0.05f).Taper(0.7f, 0.4f, 0.9f, 0.88f, 0.12f, 0.05f);
                    s.Taper(0.3f, 0.26f, 0.02f, 0.36f, 0.12f, 0.05f);
                    s.Disc(0.5f, 0.32f, 0.25f, 8);
                    s.T(Pale).Gem(0.5f, 0.32f, 0.16f, 0.26f);
                    break;
                default: // Glass Eye: a floating prism with one iris
                    s.Gem(0.5f, 0.5f, 0.64f, 0.96f);
                    s.T(Hole).Disc(0.5f, 0.5f, 0.2f, 8);
                    s.T(Pale).Disc(0.5f, 0.5f, 0.1f, 6).Lit();
                    break;
            }
        }

        private static void Boss(IconShape s, int id)
        {
            switch (id)
            {
                case 0: // Gleaner: sickle arms that gather the swarm
                    s.Bez(0.18f, 0f, 0.36f, 0.52f, -0.02f, 0.44f, 0.22f, 0.04f).Bez(0.18f, 0f, 0.64f, 0.52f, 1.02f, 0.44f, 0.78f, 0.04f);
                    s.Shard(0.5f, 0.5f, 0.5f, 0.98f, 0.3f);
                    s.P(0.32f, 0.26f, 0.68f, 0.26f, 0.5f, 0.62f);
                    s.T(Pale).Disc(0.43f, 0.36f, 0.04f, 6).Lit().Disc(0.57f, 0.36f, 0.04f, 6).Lit();
                    break;
                case 1: // Static Brood: a clutch of charged eggs
                    s.T(Pale).Bolt(0.44f, 0.34f, 0.32f, 0.6f, 0.06f).Bolt(0.56f, 0.34f, 0.68f, 0.6f, 0.06f).Line(0.36f, 0.7f, 0.64f, 0.7f, 0.05f);
                    s.T(Main).Ell(0.5f, 0.26f, 0.18f, 0.22f, 8).Ell(0.26f, 0.7f, 0.18f, 0.22f, 8).Ell(0.74f, 0.7f, 0.18f, 0.22f, 8);
                    s.T(Pale).Disc(0.5f, 0.28f, 0.06f, 6).Lit().Disc(0.26f, 0.72f, 0.06f, 6).Lit().Disc(0.74f, 0.72f, 0.06f, 6).Lit();
                    break;
                case 2: // Hollow Maw: a ring of teeth around nothing
                    s.Ring(0.5f, 0.5f, 0.4f, 0.14f, 12);
                    s.T(Pale);
                    for (int k = 0; k < 8; k++) s.Taper(Ax(0.5f, 0.34f, k * 45f), Ay(0.5f, 0.34f, k * 45f), Ax(0.5f, 0.13f, k * 45f), Ay(0.5f, 0.13f, k * 45f), 0.12f, 0f);
                    break;
                case 3: // Mirror Matron: a crowned lady among panes
                    s.T(Pale).Gem(0.1f, 0.54f, 0.14f, 0.34f).Gem(0.9f, 0.54f, 0.14f, 0.34f);
                    s.T(Main).P(0.5f, 0.4f, 0.82f, 0.98f, 0.18f, 0.98f);
                    s.T(Pale).Gem(0.5f, 0.36f, 0.24f, 0.32f);
                    s.T(Gold).P(0.32f, 0.2f, 0.34f, 0f, 0.43f, 0.1f, 0.5f, -0.04f, 0.57f, 0.1f, 0.66f, 0f, 0.68f, 0.2f);
                    break;
                default: // The Tear Itself: a rift of all four families
                    s.T(IconTone.Ember).P(0.5f, 0f, 0.62f, 0.24f, 0.54f, 0.32f, 0.46f, 0.3f, 0.38f, 0.26f);
                    s.T(IconTone.Storm).P(0.46f, 0.3f, 0.54f, 0.32f, 0.72f, 0.5f, 0.28f, 0.5f);
                    s.T(IconTone.Void).P(0.28f, 0.5f, 0.72f, 0.5f, 0.6f, 0.58f, 0.66f, 0.76f, 0.34f, 0.74f, 0.4f, 0.56f);
                    s.T(IconTone.Glass).P(0.34f, 0.74f, 0.66f, 0.76f, 0.5f, 1f);
                    s.T(Pale).Gem(0.14f, 0.24f, 0.1f, 0.16f).Gem(0.86f, 0.3f, 0.1f, 0.16f).Gem(0.18f, 0.78f, 0.08f, 0.12f).Gem(0.84f, 0.76f, 0.08f, 0.12f);
                    break;
            }
        }
    }
}
