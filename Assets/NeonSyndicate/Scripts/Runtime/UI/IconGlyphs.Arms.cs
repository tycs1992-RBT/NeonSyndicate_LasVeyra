using System;

namespace NeonSyndicate
{
    /// <summary>The glyphs of the four families, their crystals, the twelve forms, the twelve named gauntlets and the five answers.</summary>
    public static partial class IconGlyphs
    {
        private const int Main = IconTone.Main, Pale = IconTone.Pale, Gold = IconTone.Gold, Steel = IconTone.Steel, Hole = IconTone.Hole;

        private static float Ax(float cx, float r, float deg) { return cx + r * (float)Math.Cos(deg * Math.PI / 180.0); }
        private static float Ay(float cy, float r, float deg) { return cy - r * (float)Math.Sin(deg * Math.PI / 180.0); }

        // ------------------------------------------------------------------ families and their crystals

        private static void Family(IconShape s, int id)
        {
            switch (id)
            {
                case 0: // a flame
                    s.Flame(0.5f, 0.54f, 0.42f);
                    s.Spark(0.36f, 0.4f, 0.06f);
                    break;
                case 1: // a stroke of lightning
                    s.Bolt(0.62f, 0.06f, 0.4f, 0.96f, 0.3f);
                    s.Spark(0.4f, 0.3f, 0.07f);
                    break;
                case 2: // a whirl that draws in
                    for (int k = 0; k < 3; k++)
                    {
                        float a = k * 120f + 20f;
                        s.Bez(0.2f, 0.03f, Ax(0.5f, 0.2f, a), Ay(0.5f, 0.2f, a), Ax(0.5f, 0.5f, a + 50f), Ay(0.5f, 0.5f, a + 50f), Ax(0.5f, 0.42f, a + 125f), Ay(0.5f, 0.42f, a + 125f));
                    }
                    s.T(Hole).Disc(0.5f, 0.5f, 0.13f, 8);
                    s.T(Pale).Ring(0.5f, 0.5f, 0.13f, 0.045f, 8);
                    break;
                default: // a star of ice
                    for (int k = 0; k < 6; k++) s.Shard(0.5f, 0.5f, Ax(0.5f, 0.46f, k * 60f + 30f), Ay(0.5f, 0.46f, k * 60f + 30f), 0.2f);
                    s.T(Pale).Disc(0.5f, 0.5f, 0.09f, 6).Lit();
                    s.Spark(0.3f, 0.3f, 0.06f);
                    break;
            }
        }

        private static void Crystal(IconShape s, int id)
        {
            switch (id)
            {
                case 0: // three fat pointed stones with a glowing heart
                    s.P(0.24f, 0.36f, 0.36f, 0.5f, 0.38f, 0.88f, 0.12f, 0.88f, 0.1f, 0.52f).Ridge(0.24f, 0.88f, 0.24f, 0.36f);
                    s.P(0.76f, 0.3f, 0.9f, 0.48f, 0.88f, 0.88f, 0.62f, 0.88f, 0.64f, 0.46f).Ridge(0.76f, 0.88f, 0.76f, 0.3f);
                    s.P(0.5f, 0.06f, 0.68f, 0.3f, 0.64f, 0.88f, 0.36f, 0.88f, 0.32f, 0.3f).Ridge(0.5f, 0.88f, 0.5f, 0.06f);
                    s.T(Pale).Drop(0.5f, 0.68f, 0.07f).Lit();
                    s.Spark(0.42f, 0.28f, 0.06f);
                    break;
                case 1: // a tree of thin needles
                    s.Taper(0.5f, 0.86f, 0.1f, 0.74f, 0.12f, 0f).Taper(0.5f, 0.86f, 0.9f, 0.74f, 0.12f, 0f);
                    s.Taper(0.5f, 0.7f, 0.16f, 0.46f, 0.12f, 0f).Taper(0.5f, 0.7f, 0.84f, 0.46f, 0.12f, 0f);
                    s.Taper(0.5f, 0.5f, 0.24f, 0.24f, 0.11f, 0f).Taper(0.5f, 0.5f, 0.76f, 0.24f, 0.11f, 0f);
                    s.Shard(0.5f, 0.92f, 0.5f, 0.02f, 0.2f);
                    s.Spark(0.44f, 0.4f, 0.06f);
                    break;
                case 2: // one heavy dark column and loose rubble
                    s.P(0.14f, 0.64f, 0.32f, 0.58f, 0.32f, 0.88f, 0.12f, 0.88f);
                    s.P(0.5f, 0.08f, 0.74f, 0.26f, 0.74f, 0.88f, 0.28f, 0.88f, 0.28f, 0.26f).Ridge(0.5f, 0.88f, 0.5f, 0.08f);
                    s.T(Pale).P(0.1f, 0.36f, 0.2f, 0.3f, 0.22f, 0.44f, 0.12f, 0.48f);
                    s.P(0.82f, 0.56f, 0.92f, 0.52f, 0.9f, 0.68f);
                    s.Spark(0.4f, 0.3f, 0.06f);
                    break;
                default: // three clean prisms
                    s.P(0.84f, 0.56f, 0.93f, 0.66f, 0.93f, 0.88f, 0.75f, 0.88f, 0.75f, 0.66f).Ridge(0.84f, 0.88f, 0.84f, 0.56f);
                    s.P(0.64f, 0.3f, 0.78f, 0.42f, 0.78f, 0.88f, 0.5f, 0.88f, 0.5f, 0.42f).Ridge(0.64f, 0.88f, 0.64f, 0.3f);
                    s.P(0.32f, 0.06f, 0.5f, 0.2f, 0.5f, 0.88f, 0.14f, 0.88f, 0.14f, 0.2f).Ridge(0.32f, 0.88f, 0.32f, 0.06f);
                    s.Spark(0.24f, 0.28f, 0.07f);
                    break;
            }
        }

        // ------------------------------------------------------------------ the twelve forms

        private static void Form(IconShape s, int id)
        {
            switch (id)
            {
                case 0: // Ember blade
                    s.T(Steel).Line(0.3f, 0.7f, 0.15f, 0.85f, 0.08f);
                    s.T(Gold).Line(0.19f, 0.55f, 0.45f, 0.81f, 0.08f);
                    s.T(Main).Blade(0.32f, 0.68f, 0.9f, 0.08f, 0.2f);
                    s.Spark(0.54f, 0.36f, 0.06f);
                    break;
                case 1: // Storm cannon
                    s.T(Steel).Line(0.1f, 0.88f, 0.26f, 0.72f, 0.24f);
                    s.T(Main).Line(0.24f, 0.74f, 0.62f, 0.36f, 0.32f);
                    s.T(Gold).Line(0.36f, 0.62f, 0.43f, 0.55f, 0.34f);
                    s.T(Main).Line(0.6f, 0.38f, 0.72f, 0.26f, 0.44f);
                    s.T(Pale).Star(0.85f, 0.14f, 0.13f, 0.05f, 4).Lit();
                    break;
                case 2: // Void fist
                    s.T(Steel).Line(0.3f, 0.9f, 0.72f, 0.9f, 0.09f);
                    s.T(Main);
                    for (int i = 0; i < 4; i++)
                    {
                        float x = 0.2f + i * 0.15f;
                        s.P(x + 0.005f, 0.46f, x + 0.01f, 0.3f, x + 0.045f, 0.23f, x + 0.105f, 0.23f, x + 0.14f, 0.3f, x + 0.145f, 0.46f);
                    }
                    s.P(0.2f, 0.4f, 0.8f, 0.4f, 0.85f, 0.56f, 0.76f, 0.82f, 0.28f, 0.82f, 0.15f, 0.6f);
                    s.T(Pale).P(0.12f, 0.57f, 0.5f, 0.5f, 0.6f, 0.6f, 0.5f, 0.71f, 0.2f, 0.73f);
                    break;
                case 3: // Glass shield
                    s.P(0.5f, 0.06f, 0.88f, 0.2f, 0.84f, 0.6f, 0.5f, 0.94f, 0.16f, 0.6f, 0.12f, 0.2f).Ridge(0.5f, 0.94f, 0.5f, 0.06f);
                    s.T(Pale).Gem(0.5f, 0.46f, 0.24f, 0.4f);
                    s.Spark(0.28f, 0.26f, 0.07f);
                    break;
                case 4: // Ember claws
                    s.T(Steel).Line(0.12f, 0.56f, 0.56f, 0.92f, 0.13f);
                    s.T(Main).Bez(0.18f, 0f, 0.2f, 0.6f, 0.26f, 0.14f, 0.68f, 0.06f);
                    s.Bez(0.18f, 0f, 0.36f, 0.74f, 0.5f, 0.3f, 0.9f, 0.3f);
                    s.Bez(0.18f, 0f, 0.5f, 0.86f, 0.72f, 0.54f, 0.94f, 0.62f);
                    break;
                case 5: // Storm whip
                    s.T(Steel).Line(0.12f, 0.9f, 0.3f, 0.72f, 0.12f);
                    s.T(Main).Bez(0.11f, 0.09f, 0.3f, 0.72f, 0.72f, 0.94f, 0.74f, 0.5f);
                    s.Bez(0.09f, 0.07f, 0.74f, 0.5f, 0.76f, 0.12f, 0.42f, 0.14f);
                    s.Bez(0.07f, 0.02f, 0.42f, 0.14f, 0.18f, 0.16f, 0.26f, 0.4f);
                    s.T(Pale).Star(0.27f, 0.42f, 0.1f, 0.04f, 4).Lit();
                    break;
                case 6: // Void scythe
                    s.T(Steel).Line(0.24f, 0.92f, 0.7f, 0.16f, 0.07f);
                    s.T(Main).Bez(0.3f, 0f, 0.74f, 0.16f, 0.3f, -0.04f, 0.08f, 0.48f);
                    s.Spark(0.5f, 0.12f, 0.06f);
                    break;
                case 7: // Glass bow
                    s.Bez(0.14f, 0.04f, 0.72f, 0.5f, 0.72f, 0.12f, 0.3f, 0.06f);
                    s.Bez(0.14f, 0.04f, 0.72f, 0.5f, 0.72f, 0.88f, 0.3f, 0.94f);
                    s.T(Pale).Line(0.3f, 0.06f, 0.3f, 0.94f, 0.035f).Lit();
                    s.Arrow(0.12f, 0.5f, 0.98f, 0.5f, 0.06f);
                    break;
                case 8: // Ember maul
                    s.T(Steel).Line(0.14f, 0.92f, 0.6f, 0.42f, 0.08f);
                    s.T(Main).Line(0.42f, 0.12f, 0.88f, 0.54f, 0.34f);
                    s.T(Pale).Bolt(0.58f, 0.2f, 0.72f, 0.46f, 0.06f).Lit();
                    break;
                case 9: // Storm spear
                    s.T(Steel).Line(0.1f, 0.92f, 0.62f, 0.38f, 0.055f);
                    s.T(Main).Taper(0.6f, 0.42f, 0.4f, 0.34f, 0.1f, 0f).Taper(0.6f, 0.42f, 0.68f, 0.62f, 0.1f, 0f);
                    s.Shard(0.54f, 0.46f, 0.94f, 0.04f, 0.22f);
                    break;
                case 10: // Void hook
                    s.T(Steel).Ring(0.5f, 0.12f, 0.08f, 0.05f, 8);
                    s.T(Main).Line(0.5f, 0.2f, 0.5f, 0.8f, 0.1f);
                    s.Line(0.34f, 0.32f, 0.66f, 0.32f, 0.07f);
                    s.Arc(0.5f, 0.52f, 0.3f, 0.11f, 200f, 340f);
                    s.Head(0.2f, 0.42f, 90f, 0.22f).Head(0.8f, 0.42f, 90f, 0.22f);
                    break;
                default: // Glass fans
                    s.T(Pale).Sector(0.34f, 0.92f, 0.14f, 0.74f, 20f, 39f).Sector(0.34f, 0.92f, 0.14f, 0.74f, 41f, 60f).Sector(0.34f, 0.92f, 0.14f, 0.74f, 62f, 81f);
                    s.T(Main).Sector(0.66f, 0.92f, 0.14f, 0.74f, 99f, 118f).Sector(0.66f, 0.92f, 0.14f, 0.74f, 120f, 139f).Sector(0.66f, 0.92f, 0.14f, 0.74f, 141f, 160f);
                    s.T(Gold).Disc(0.34f, 0.92f, 0.07f, 6).Disc(0.66f, 0.92f, 0.07f, 6);
                    break;
            }
        }

        // ------------------------------------------------------------------ the twelve named gauntlets

        private static void Named(IconShape s, int id)
        {
            IconShape form = new IconShape();
            Form(form, id);
            switch (id)
            {
                case 0: // Dawnsplitter: the blade with the rays of a rising sun at its point
                    s.Place(form, 0.44f, 0.58f, 0.82f);
                    s.T(Pale);
                    for (int k = 0; k < 5; k++)
                    {
                        float a = -30f + k * 38f;
                        if (k == 2) continue;
                        s.Taper(Ax(0.76f, 0.1f, a), Ay(0.24f, 0.1f, a), Ax(0.76f, 0.3f, a), Ay(0.24f, 0.3f, a), 0.07f, 0f);
                    }
                    break;
                case 1: // Thunderhead: the cannon throws three bolts
                    s.Place(form, 0.4f, 0.62f, 0.76f);
                    s.T(Pale).Bolt(0.62f, 0.34f, 0.58f, 0.02f, 0.08f).Bolt(0.66f, 0.36f, 0.94f, 0.08f, 0.08f).Bolt(0.68f, 0.42f, 0.98f, 0.46f, 0.08f);
                    break;
                case 2: // Null Anvil: the fist over the well it leaves
                    s.T(Pale).EllRing(0.5f, 0.86f, 0.4f, 0.1f, 0.05f);
                    s.T(Main).Ell(0.5f, 0.86f, 0.2f, 0.045f, 8);
                    s.Place(form, 0.5f, 0.4f, 0.74f);
                    break;
                case 3: // Pale Aegis: the shield in a ring of panes
                    s.Place(form, 0.5f, 0.5f, 0.66f);
                    s.T(Pale);
                    for (int k = 0; k < 8; k++) s.Shard(Ax(0.5f, 0.4f, k * 45f + 22.5f), Ay(0.5f, 0.4f, k * 45f + 22.5f), Ax(0.5f, 0.56f, k * 45f + 22.5f), Ay(0.5f, 0.56f, k * 45f + 22.5f), 0.1f);
                    break;
                case 4: // Cinder Kin: five long talons lit from the roots
                    for (int k = 0; k < 5; k++)
                    {
                        float a = 100f - k * 21f;
                        s.Bez(0.17f, 0f, 0.28f, 0.8f, Ax(0.28f, 0.42f, a + 22f), Ay(0.8f, 0.42f, a + 22f), Ax(0.28f, 0.72f, a), Ay(0.8f, 0.72f, a));
                    }
                    s.T(Steel).Disc(0.28f, 0.8f, 0.14f, 8);
                    s.T(Pale).Disc(0.28f, 0.8f, 0.06f, 6).Lit();
                    break;
                case 5: // Skein's Tongue: the lash forks
                    s.Place(form, 0.54f, 0.52f, 0.8f);
                    s.T(Pale).Bolt(0.34f, 0.42f, 0.12f, 0.66f, 0.07f).Bolt(0.36f, 0.44f, 0.46f, 0.74f, 0.07f);
                    break;
                case 6: // Harrow: the scythe and the thin moon that comes back
                    s.Place(form, 0.48f, 0.48f, 0.84f);
                    s.T(Pale).Disc(0.72f, 0.72f, 0.18f, 12).CutDisc(0.79f, 0.67f, 0.16f, 12);
                    break;
                case 7: // Long Winter: the bow over its wall of ice
                    s.Place(form, 0.5f, 0.38f, 0.7f);
                    s.T(Pale).P(0.1f, 0.96f, 0.18f, 0.74f, 0.28f, 0.9f, 0.38f, 0.68f, 0.5f, 0.9f, 0.6f, 0.72f, 0.7f, 0.9f, 0.8f, 0.76f, 0.9f, 0.96f);
                    break;
                case 8: // Kiln Heart: the maul with a furnace mouth and lava
                    s.Place(form, 0.48f, 0.46f, 0.82f);
                    s.T(Hole).Disc(0.6f, 0.31f, 0.1f, 8);
                    s.T(Pale).Disc(0.6f, 0.31f, 0.06f, 6).Lit();
                    s.Drop(0.8f, 0.68f, 0.06f).Drop(0.66f, 0.84f, 0.05f);
                    break;
                case 9: // Rod of Nine: a split rod of three prongs
                    s.T(Steel).Line(0.12f, 0.92f, 0.54f, 0.48f, 0.06f);
                    s.T(Main).Bez(0.12f, 0f, 0.5f, 0.52f, 0.3f, 0.3f, 0.58f, 0.06f);
                    s.Bez(0.12f, 0f, 0.5f, 0.52f, 0.74f, 0.72f, 0.94f, 0.42f);
                    s.Shard(0.46f, 0.56f, 0.9f, 0.1f, 0.16f);
                    s.T(Pale).Bolt(0.82f, 0.62f, 0.7f, 0.94f, 0.07f);
                    break;
                case 10: // Undertow: the hook brings three
                    s.Place(form, 0.5f, 0.42f, 0.72f);
                    s.T(Pale).Gem(0.24f, 0.8f, 0.13f, 0.2f).Gem(0.5f, 0.9f, 0.13f, 0.2f).Gem(0.76f, 0.8f, 0.13f, 0.2f);
                    break;
                default: // Mirage Wings: the fans and their two mirror fans
                    s.Place(form, 0.5f, 0.42f, 0.7f);
                    s.T(Pale).Sector(0.5f, 1f, 0.1f, 0.34f, 100f, 128f).Sector(0.5f, 1f, 0.1f, 0.34f, 52f, 80f);
                    break;
            }
        }

        // ------------------------------------------------------------------ the five answers

        private static void Answer(IconShape s, int id)
        {
            switch (id)
            {
                case 0: // Guard: two crossed arms
                    s.Taper(0.16f, 0.94f, 0.72f, 0.26f, 0.3f, 0.18f).Gem(0.78f, 0.17f, 0.3f, 0.32f);
                    s.T(Pale).Taper(0.84f, 0.94f, 0.28f, 0.26f, 0.3f, 0.18f).Gem(0.22f, 0.17f, 0.3f, 0.32f);
                    break;
                case 1: // Parry: a blade turns a blow aside
                    s.T(Pale).Taper(0.98f, 0.26f, 0.54f, 0.48f, 0.12f, 0.04f).Taper(0.54f, 0.48f, 0.9f, 0.86f, 0.07f, 0f);
                    s.T(Main).Blade(0.16f, 0.9f, 0.7f, 0.1f, 0.2f);
                    s.T(Gold).Star(0.52f, 0.46f, 0.2f, 0.08f, 4, 45f);
                    s.Spark(0.52f, 0.46f, 0.12f);
                    break;
                case 2: // Catch: an open hand closes on a bolt
                    s.Arc(0.42f, 0.5f, 0.32f, 0.16f, 55f, 305f);
                    s.T(Pale).Bolt(1f, 0.42f, 0.4f, 0.52f, 0.16f).Lit();
                    break;
                case 3: // Slip: the blow passes, he is already beside it
                    s.T(Pale).Blade(0.92f, 0.04f, 0.6f, 0.92f, 0.14f);
                    s.T(Hole).Gem(0.56f, 0.5f, 0.22f, 0.5f);
                    s.T(Main).Gem(0.26f, 0.5f, 0.3f, 0.62f);
                    s.Head(0.02f, 0.86f, 180f, 0.16f);
                    break;
                default: // Clash: two blows meet
                    s.Blade(0.04f, 0.92f, 0.5f, 0.42f, 0.24f);
                    s.T(Pale).Blade(0.96f, 0.92f, 0.5f, 0.42f, 0.24f);
                    s.T(Gold).Star(0.5f, 0.32f, 0.3f, 0.1f, 8);
                    s.Spark(0.5f, 0.32f, 0.16f);
                    break;
            }
        }
    }
}
