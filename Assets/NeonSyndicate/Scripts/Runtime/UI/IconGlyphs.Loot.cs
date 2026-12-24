namespace NeonSyndicate
{
    /// <summary>The glyphs of the sixteen Strains and of the twenty four traits of the loot gauntlets: each shows its effect.</summary>
    public static partial class IconGlyphs
    {
        private static void Sickle(IconShape s, int handle)
        {
            s.T(handle).Line(0.2f, 0.94f, 0.38f, 0.62f, 0.09f);
            s.T(Main).Bez(0.08f, 0.2f, 0.36f, 0.64f, 0.08f, 0.2f, 0.5f, 0.1f);
            s.Bez(0.2f, 0f, 0.5f, 0.1f, 0.96f, 0.02f, 0.9f, 0.58f);
        }

        private static void Strain(IconShape s, int id)
        {
            switch (id)
            {
                case 0: // Chainflare: the fire leaps to two more
                    s.T(Pale).Bez(0.07f, 0.07f, 0.36f, 0.4f, 0.56f, 0.08f, 0.76f, 0.22f).Bez(0.07f, 0.07f, 0.36f, 0.62f, 0.56f, 0.94f, 0.76f, 0.8f);
                    s.T(Main).Flame(0.24f, 0.52f, 0.28f);
                    s.Flame(0.84f, 0.24f, 0.15f, false).Flame(0.84f, 0.78f, 0.15f, false);
                    break;
                case 1: // Overclock: the bar comes back
                    s.Arc(0.5f, 0.56f, 0.38f, 0.1f, -40f, 220f);
                    s.T(Pale).Bolt(0.74f, 0.2f, 0.44f, 0.64f, 0.12f);
                    s.T(Steel).Disc(0.5f, 0.6f, 0.09f, 6);
                    break;
                case 2: // Event Horizon: a hole with a ring of light
                    s.T(Pale).EllRing(0.5f, 0.5f, 0.46f, 0.15f, 0.07f);
                    s.T(Hole).Disc(0.5f, 0.5f, 0.3f, 12);
                    s.T(Main).Ring(0.5f, 0.5f, 0.29f, 0.06f, 12);
                    s.T(Pale).EllArc(0.5f, 0.5f, 0.46f, 0.15f, 0.07f, 180f, 360f);
                    break;
                case 3: // Mirrorskin: a pane that passes the hurt on
                    s.T(Pale).Head(0.02f, 0.5f, 180f, 0.16f).Head(0.98f, 0.5f, 0f, 0.16f);
                    s.T(Main).Gem(0.5f, 0.5f, 0.52f, 0.9f);
                    s.T(Pale).Line(0.36f, 0.56f, 0.58f, 0.28f, 0.07f).Lit().Line(0.5f, 0.68f, 0.64f, 0.5f, 0.05f).Lit();
                    break;
                case 4: // Flarequartz: the ward answers with fire
                    s.P(0.32f, 0.1f, 0.5f, 0.28f, 0.5f, 0.9f, 0.14f, 0.9f, 0.14f, 0.28f).Ridge(0.32f, 0.9f, 0.32f, 0.1f);
                    s.Flame(0.74f, 0.52f, 0.26f);
                    break;
                case 5: // Twin Roc: two birds
                    s.T(Pale).Bird(0.66f, 0.68f, 0.32f);
                    s.T(Main).Bird(0.36f, 0.34f, 0.34f);
                    break;
                case 6: // Afterimage: a copy of him that stays
                    s.T(Pale).Disc(0.7f, 0.32f, 0.13f, 8).P(0.48f, 0.9f, 0.52f, 0.64f, 0.62f, 0.52f, 0.8f, 0.52f, 0.9f, 0.64f, 0.94f, 0.9f);
                    s.T(Main).Disc(0.36f, 0.28f, 0.16f, 8).P(0.08f, 0.9f, 0.12f, 0.6f, 0.26f, 0.48f, 0.46f, 0.48f, 0.6f, 0.6f, 0.64f, 0.9f);
                    break;
                case 7: // Tidemend: the tide heals
                    s.Heart(0.5f, 0.36f, 0.28f);
                    s.T(Pale).Path(0.07f, 0.06f, 0.76f, 0.2f, 0.68f, 0.36f, 0.76f, 0.5f, 0.68f, 0.64f, 0.76f, 0.8f, 0.68f, 0.94f, 0.76f);
                    s.T(Main).Path(0.06f, 0.14f, 0.92f, 0.28f, 0.84f, 0.42f, 0.92f, 0.58f, 0.84f, 0.72f, 0.92f, 0.86f, 0.84f);
                    break;
                case 8: // Cinder Ring: a wheel of fire
                    for (int k = 0; k < 6; k++) s.Shard(Ax(0.5f, 0.24f, k * 60f), Ay(0.5f, 0.24f, k * 60f), Ax(0.5f, 0.5f, k * 60f + 40f), Ay(0.5f, 0.5f, k * 60f + 40f), 0.2f);
                    s.T(Pale).Ring(0.5f, 0.5f, 0.17f, 0.06f, 10);
                    break;
                case 9: // Crosscurrent: a swap throws lightning
                    s.T(Pale).Bolt(0.88f, 0.1f, 0.22f, 0.76f, 0.13f).Head(0.08f, 0.92f, 225f, 0.24f);
                    s.T(Main).Bolt(0.12f, 0.1f, 0.78f, 0.76f, 0.13f).Head(0.92f, 0.92f, 315f, 0.24f);
                    break;
                case 10: // Fallstone: a heavy dark stone falls
                    s.T(Steel).Line(0.08f, 0.94f, 0.92f, 0.94f, 0.06f);
                    s.T(Pale).Line(0.3f, 0.26f, 0.3f, 0.02f, 0.06f).Line(0.5f, 0.2f, 0.5f, 0f, 0.06f).Line(0.7f, 0.26f, 0.7f, 0.02f, 0.06f);
                    s.T(Main).P(0.5f, 0.36f, 0.78f, 0.46f, 0.86f, 0.68f, 0.66f, 0.87f, 0.34f, 0.87f, 0.14f, 0.68f, 0.24f, 0.46f);
                    break;
                case 11: // Glass Twin: a glass copy beside him
                    s.T(Pale).Gem(0.7f, 0.5f, 0.34f, 0.84f).Cut(IconShape.GemPts(0.7f, 0.5f, 0.16f, 0.52f));
                    s.T(Main).Gem(0.3f, 0.5f, 0.34f, 0.84f);
                    break;
                case 12: // Kilnburst: the ground erupts
                    s.T(Steel).Line(0.02f, 0.88f, 0.36f, 0.88f, 0.07f).Line(0.64f, 0.88f, 0.98f, 0.88f, 0.07f);
                    s.T(Main).Shard(0.44f, 0.92f, 0.14f, 0.3f, 0.2f).Shard(0.56f, 0.92f, 0.86f, 0.3f, 0.2f);
                    s.Shard(0.5f, 0.92f, 0.5f, 0.08f, 0.28f);
                    s.T(Pale).Drop(0.5f, 0.64f, 0.07f).Lit();
                    break;
                case 13: // Splitbolt: a caught bolt splits in three
                    s.T(Pale).Arrow(0.46f, 0.5f, 0.96f, 0.12f, 0.08f).Arrow(0.46f, 0.5f, 0.96f, 0.88f, 0.08f).Arrow(0.46f, 0.5f, 1f, 0.5f, 0.08f);
                    s.T(Main).Bolt(0f, 0.42f, 0.52f, 0.54f, 0.18f);
                    break;
                case 14: // Third Toll: the third stroke of the bell
                    s.Bell(0.5f, 0.56f, 0.36f);
                    s.T(Pale).Disc(0.24f, 0.16f, 0.07f, 6).Disc(0.5f, 0.08f, 0.07f, 6).Disc(0.76f, 0.16f, 0.07f, 6);
                    break;
                default: // Kinlight: the pet's light heals you both
                    s.Paw(0.42f, 0.58f, 0.36f);
                    s.T(Pale).Line(0.82f, 0.06f, 0.82f, 0.38f, 0.1f).Lit().Line(0.66f, 0.22f, 0.98f, 0.22f, 0.1f).Lit();
                    break;
            }
        }

        private static void Trait(IconShape s, int id)
        {
            switch (id)
            {
                case 0: // Reaper: kills feed the next blow
                    s.Skull(0.4f, 0.5f, 0.36f);
                    s.T(Pale).Arrow(0.86f, 0.9f, 0.86f, 0.14f, 0.09f);
                    break;
                case 1: // Wide Arc: sweeps reach farther
                    s.Bez(0.2f, 0.02f, 0.5f, 0.22f, 0.86f, 0.24f, 0.98f, 0.62f).Bez(0.2f, 0.02f, 0.5f, 0.22f, 0.14f, 0.24f, 0.02f, 0.62f);
                    s.T(Pale).Line(0.26f, 0.7f, 0.74f, 0.7f, 0.07f).Head(0.1f, 0.7f, 180f, 0.18f).Head(0.9f, 0.7f, 0f, 0.18f);
                    s.T(Main).Disc(0.5f, 0.9f, 0.07f, 6);
                    break;
                case 2: // Splinter: the dead burst
                    s.Shard(0.5f, 0.36f, 0.5f, 0.02f, 0.14f).Shard(0.34f, 0.46f, 0.04f, 0.22f, 0.14f).Shard(0.66f, 0.46f, 0.96f, 0.22f, 0.14f);
                    s.Shard(0.36f, 0.7f, 0.1f, 0.94f, 0.12f).Shard(0.64f, 0.7f, 0.9f, 0.94f, 0.12f);
                    s.T(Pale).Gem(0.5f, 0.56f, 0.26f, 0.36f);
                    break;
                case 3: // Twin Mark: a heavy hit marks at once
                    s.Gem(0.28f, 0.66f, 0.32f, 0.5f).Gem(0.72f, 0.66f, 0.32f, 0.5f);
                    s.T(Pale).P(0.26f, 0.06f, 0.74f, 0.06f, 0.5f, 0.36f);
                    break;
                case 4: // Long Chain: linked sparks
                    s.Path(0.06f, 0.12f, 0.74f, 0.36f, 0.3f, 0.64f, 0.7f, 0.88f, 0.26f);
                    s.T(Pale).Star(0.12f, 0.74f, 0.13f, 0.05f, 4).Lit().Star(0.36f, 0.3f, 0.13f, 0.05f, 4).Lit().Star(0.64f, 0.7f, 0.13f, 0.05f, 4).Lit().Star(0.88f, 0.26f, 0.13f, 0.05f, 4).Lit();
                    break;
                case 5: // Overtone: the same crystal, louder
                    s.Gem(0.5f, 0.5f, 0.3f, 0.62f);
                    s.T(Pale).Arc(0.5f, 0.5f, 0.3f, 0.07f, -45f, 45f).Arc(0.5f, 0.5f, 0.3f, 0.07f, 135f, 225f);
                    s.T(Main).Arc(0.5f, 0.5f, 0.46f, 0.07f, -40f, 40f).Arc(0.5f, 0.5f, 0.46f, 0.07f, 140f, 220f);
                    break;
                case 6: // Quick Hands: swap sooner
                    s.Arc(0.5f, 0.5f, 0.32f, 0.11f, 20f, 160f).Head(0.13f, 0.58f, 252f, 0.26f);
                    s.T(Pale).Arc(0.5f, 0.5f, 0.32f, 0.11f, 200f, 340f).Head(0.87f, 0.42f, 72f, 0.26f);
                    break;
                case 7: // Drinker: catches last
                    s.T(Pale).Bolt(0.6f, 0f, 0.44f, 0.44f, 0.12f);
                    s.T(Main).P(0.16f, 0.4f, 0.84f, 0.4f, 0.74f, 0.66f, 0.57f, 0.74f, 0.57f, 0.84f, 0.74f, 0.92f, 0.26f, 0.92f, 0.43f, 0.84f, 0.43f, 0.74f, 0.26f, 0.66f);
                    break;
                case 8: // Riposte: parries cut
                    s.T(Pale).Blade(0.9f, 0.9f, 0.3f, 0.26f, 0.14f);
                    s.T(Main).Blade(0.1f, 0.9f, 0.84f, 0.1f, 0.16f);
                    s.Spark(0.5f, 0.48f, 0.16f);
                    break;
                case 9: // Slipstream: slips last longer
                    s.T(Pale).Line(0.76f, 0.34f, 1f, 0.34f, 0.06f).Line(0.7f, 0.5f, 1f, 0.5f, 0.06f).Line(0.76f, 0.66f, 1f, 0.66f, 0.06f);
                    s.T(Main).P(0.14f, 0.12f, 0.66f, 0.12f, 0.46f, 0.5f, 0.66f, 0.88f, 0.14f, 0.88f, 0.34f, 0.5f);
                    s.T(Steel).Line(0.08f, 0.1f, 0.72f, 0.1f, 0.08f).Line(0.08f, 0.9f, 0.72f, 0.9f, 0.08f);
                    break;
                case 10: // Bulwark: guard costs less
                    s.P(0.14f, 0.92f, 0.14f, 0.14f, 0.29f, 0.14f, 0.29f, 0.28f, 0.42f, 0.28f, 0.42f, 0.14f, 0.58f, 0.14f, 0.58f, 0.28f, 0.71f, 0.28f, 0.71f, 0.14f, 0.86f, 0.14f, 0.86f, 0.92f);
                    s.T(Hole).P(0.4f, 0.92f, 0.4f, 0.64f, 0.5f, 0.52f, 0.6f, 0.64f, 0.6f, 0.92f);
                    break;
                case 11: // Titan Grip: win every push
                    {
                        IconShape fist = new IconShape();
                        Form(fist, 2);
                        s.T(Steel).Line(0f, 0.58f, 1f, 0.58f, 0.13f);
                        s.Place(fist, 0.5f, 0.5f, 0.72f);
                        s.T(Pale).Star(0.1f, 0.3f, 0.11f, 0.04f, 4).Lit().Star(0.9f, 0.3f, 0.11f, 0.04f, 4).Lit();
                    }
                    break;
                case 12: // Pack Bond: feeds the Bond
                    s.Paw(0.5f, 0.4f, 0.34f);
                    s.T(Steel).Line(0.12f, 0.9f, 0.88f, 0.9f, 0.11f).Shade();
                    s.T(Pale).Line(0.12f, 0.9f, 0.62f, 0.9f, 0.11f).Lit();
                    break;
                case 13: // Tag Echo: the pet strikes twice
                    s.T(Pale).Shard(0.74f, 0.34f, 0.62f, 0.96f, 0.1f).Shard(0.86f, 0.34f, 0.76f, 0.96f, 0.1f).Shard(0.98f, 0.34f, 0.9f, 0.96f, 0.1f);
                    s.T(Main).Shard(0.28f, 0.06f, 0.08f, 0.84f, 0.15f).Shard(0.46f, 0.06f, 0.28f, 0.84f, 0.15f).Shard(0.64f, 0.06f, 0.48f, 0.84f, 0.15f);
                    break;
                case 14: // Molten Form: the Bond Form burns on
                    s.Flame(0.5f, 0.4f, 0.38f);
                    s.Drop(0.28f, 0.9f, 0.06f).Drop(0.5f, 0.94f, 0.07f).Drop(0.72f, 0.9f, 0.06f);
                    break;
                case 15: // Harvest: more crystals
                    Sickle(s, Steel);
                    s.T(Pale).Gem(0.64f, 0.72f, 0.24f, 0.4f).Gem(0.86f, 0.82f, 0.14f, 0.24f);
                    break;
                case 16: // Far Reach: far moves cost less
                    s.Arrow(0.04f, 0.84f, 0.66f, 0.32f, 0.1f);
                    s.T(Pale).Ring(0.8f, 0.2f, 0.14f, 0.06f, 8).Disc(0.8f, 0.2f, 0.045f, 6);
                    break;
                case 17: // Hair Trigger: charged hits are quick
                    s.T(Steel).Line(0.5f, 0.04f, 0.5f, 0.2f, 0.16f);
                    s.T(Main).Ring(0.5f, 0.58f, 0.34f, 0.09f, 12);
                    s.T(Pale).Bolt(0.6f, 0.34f, 0.42f, 0.84f, 0.14f);
                    break;
                case 18: // Skyhook: air hits hold you up
                    s.Bez(0.2f, 0f, 0.4f, 0.4f, 0.2f, 0.06f, 0f, 0.3f).Bez(0.2f, 0f, 0.6f, 0.4f, 0.8f, 0.06f, 1f, 0.3f);
                    s.Gem(0.5f, 0.38f, 0.22f, 0.44f);
                    s.T(Pale).P(0.3f, 0.78f, 0.5f, 0.62f, 0.7f, 0.78f, 0.7f, 0.88f, 0.5f, 0.72f, 0.3f, 0.88f).P(0.36f, 0.94f, 0.5f, 0.83f, 0.64f, 0.94f, 0.64f, 1f, 0.5f, 0.9f, 0.36f, 1f);
                    break;
                case 19: // Juggernaut: dash through them
                    s.T(Steel).Line(0.56f, 0.02f, 0.56f, 0.32f, 0.13f).Line(0.56f, 0.68f, 0.56f, 0.98f, 0.13f);
                    s.T(Pale).Gem(0.78f, 0.22f, 0.1f, 0.15f).Gem(0.8f, 0.8f, 0.1f, 0.15f);
                    s.T(Main).Arrow(0f, 0.5f, 1f, 0.5f, 0.2f);
                    break;
                case 20: // Wheelbreaker: beats the wheel
                    s.T(IconTone.Ember).Arc(0.5f, 0.5f, 0.34f, 0.14f, 50f, 130f);
                    s.T(IconTone.Storm).Arc(0.5f, 0.5f, 0.34f, 0.14f, -40f, 40f);
                    s.T(IconTone.Void).Arc(0.5f, 0.5f, 0.34f, 0.14f, 230f, 310f);
                    s.T(IconTone.Glass).Arc(0.5f, 0.5f, 0.34f, 0.14f, 140f, 220f);
                    s.T(Pale).Bolt(0.64f, 0f, 0.38f, 1f, 0.12f).Lit();
                    break;
                case 21: // Leech: a drop flows into a heart of crystal
                    s.Heart(0.58f, 0.62f, 0.32f);
                    s.T(Pale).Bez(0.05f, 0.1f, 0.22f, 0.34f, 0.26f, 0.56f, 0.5f, 0.58f);
                    s.Drop(0.2f, 0.26f, 0.11f).Lit();
                    break;
                case 22: // Aftershock: specials strike twice
                    s.T(Pale).Arc(0.5f, 0.5f, 0.46f, 0.07f, 30f, 150f).Arc(0.5f, 0.5f, 0.46f, 0.07f, 210f, 330f);
                    s.T(Main).Arc(0.5f, 0.5f, 0.32f, 0.08f, 20f, 160f).Arc(0.5f, 0.5f, 0.32f, 0.08f, 200f, 340f);
                    s.Star(0.5f, 0.5f, 0.2f, 0.08f, 8);
                    break;
                default: // Tide Caller: crowds make you strong
                    {
                        IconShape wave = new IconShape();
                        Wave(wave);
                        s.Place(wave, 0.5f, 0.6f, 0.84f);
                        s.T(Pale).Disc(0.1f, 0.3f, 0.07f, 6).Disc(0.28f, 0.14f, 0.07f, 6).Disc(0.84f, 0.16f, 0.07f, 6);
                    }
                    break;
            }
        }
    }
}
