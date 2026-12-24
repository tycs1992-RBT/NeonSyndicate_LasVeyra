using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The close moves of the twelve gauntlet forms, free of the engine. Every form has its own light chain, a heavy that
    /// charges, a dash attack, an attack out of a roll, one in the air, a counter hit and four ends of a chain (guard opener,
    /// launcher, big end, heavy after heavy). Reach, speed and width are different on purpose: the blade cuts, the cannon
    /// shocks, the fist breaks, the shield turns aside, the claws tear one enemy, the scythe sweeps a crowd.
    /// </summary>
    public static class GauntletMoves
    {
        /// <summary>The first class of the gauntlets; the class of a form is this plus the number of the form.</summary>
        public const MeleeClass First = MeleeClass.EmberBlade;

        /// <summary>The move class of a form.</summary>
        public static MeleeClass ClassOf(ArmKind form) { return (MeleeClass)((int)First + Mathf.Clamp((int)form, 0, GauntletRules.Forms - 1)); }

        /// <summary>True for the classes of the gauntlets.</summary>
        public static bool Is(MeleeClass c) { return c >= First && (int)c < (int)First + GauntletRules.Forms; }

        /// <summary>The form of a gauntlet class.</summary>
        public static ArmKind FormOf(MeleeClass c) { return (ArmKind)Mathf.Clamp((int)c - (int)First, 0, GauntletRules.Forms - 1); }

        /// <summary>Everything one form can do up close.</summary>
        private sealed class Set
        {
            public float Base;
            public MeleeMove[] Lights, More, Enders;
            public MeleeMove Heavy, Dash, Roll, Riposte, Air, Plunge;
        }

        private static readonly Set[] Sets =
        {
            // Ember blade: long burning cuts, balanced.
            new Set
            {
                Base = 17f,
                Lights = new[]
                {
                    Light("Ember cut", MeleeAnim.SlashRight, 0.12f, 0.10f, 0.20f, 1.00f, 1.0f, 8f, 2.1f, 120f, 0.7f),
                    Light("Ember return", MeleeAnim.SlashLeft, 0.12f, 0.10f, 0.20f, 1.00f, 1.0f, 8f, 2.1f, 120f, 0.6f),
                    Light("Ember overhand", MeleeAnim.Overhead, 0.16f, 0.10f, 0.26f, 1.35f, 1.5f, 10f, 2.1f, 80f, 0.8f)
                },
                More = new[] { Light("Ember thrust", MeleeAnim.Thrust, 0.14f, 0.10f, 0.26f, 1.55f, 1.6f, 11f, 2.6f, 60f, 1.2f) },
                Heavy = Heavy("Burning overhead", MeleeAnim.Overhead, 0.34f, 0.12f, 0.36f, 2.6f, 3.2f, 20f, 2.3f, 90f, 1.0f, 6f, false, 0.55f),
                Dash = Run("Ember dash", MeleeAnim.SlashRight, 0.12f, 0.14f, 0.30f, 1.7f, 2.0f, 12f, 2.3f, 120f, 3.2f, 4f),
                Roll = Rise("Ember rise", MeleeAnim.RisingSlash, 0.08f, 0.10f, 0.26f, 1.4f, 1.5f, 10f, 2.1f, 110f, 1.0f),
                Riposte = Counter("Ember answer", MeleeAnim.Thrust, 0.14f, 0.10f, 0.42f, 4.2f, 2.4f, 7f),
                Air = Air("Falling cut", MeleeAnim.SlashRight, 0.09f, 0.12f, 0.16f, 1.4f, 1.4f, 2.2f, 130f),
                Plunge = Plunge("Meteor cut", MeleeAnim.Overhead, 2.4f, 3.4f, 2.8f),
                Enders = new[]
                {
                    End("Pommel kick", MeleeAnim.Kick, 0.16f, 0.10f, 0.28f, 1.5f, 5.0f, 12f, 2.0f, 85f, 0.9f, 9f, false),
                    End("Phoenix rise", MeleeAnim.RisingSlash, 0.17f, 0.12f, 0.32f, 2.2f, 3.4f, 14f, 2.2f, 110f, 0.7f, 12.5f, true),
                    End("Ring of fire", MeleeAnim.SpinSlash, 0.19f, 0.24f, 0.34f, 2.9f, 4.6f, 18f, 2.5f, 320f, 0.5f, 8f, false),
                    End("Kiln fall", MeleeAnim.Slam, 0.28f, 0.14f, 0.42f, 2.8f, 5.5f, 20f, 2.8f, 320f, 0.5f, 9f, false)
                }
            },
            // Storm cannon: quick shocks, light on balance, four in a row.
            new Set
            {
                Base = 13f,
                Lights = new[]
                {
                    Light("Spark jab", MeleeAnim.Jab, 0.08f, 0.08f, 0.15f, 0.95f, 0.8f, 6f, 1.8f, 85f, 0.6f),
                    Light("Spark cross", MeleeAnim.Cross, 0.09f, 0.08f, 0.16f, 1.05f, 0.9f, 6f, 1.8f, 85f, 0.6f),
                    Light("Coil hook", MeleeAnim.Hook, 0.11f, 0.09f, 0.18f, 1.15f, 1.2f, 7f, 1.8f, 120f, 0.5f),
                    Light("Muzzle strike", MeleeAnim.ShieldBash, 0.12f, 0.10f, 0.26f, 1.55f, 2.0f, 9f, 2.1f, 95f, 0.8f)
                },
                More = new[] { Light("Double spark", MeleeAnim.Flurry, 0.10f, 0.22f, 0.24f, 1.8f, 1.8f, 10f, 1.9f, 95f, 0.6f) },
                Heavy = Heavy("Point blank", MeleeAnim.ShieldBash, 0.30f, 0.12f, 0.36f, 2.7f, 3.0f, 18f, 2.8f, 95f, 0.7f, 11f, true, 0.55f),
                Dash = Run("Live wire", MeleeAnim.Cross, 0.10f, 0.12f, 0.26f, 1.7f, 1.8f, 11f, 2.0f, 95f, 3.6f, 5f),
                Roll = Rise("Coil spring", MeleeAnim.Uppercut, 0.08f, 0.10f, 0.24f, 1.4f, 1.6f, 9f, 1.8f, 95f, 1.1f),
                Riposte = Counter("Grounded", MeleeAnim.Flurry, 0.12f, 0.34f, 0.36f, 4.3f, 2.0f, 8f),
                Air = Air("Sky spark", MeleeAnim.Cross, 0.08f, 0.10f, 0.15f, 1.3f, 1.1f, 2.0f, 100f),
                Plunge = Plunge("Lightning fall", MeleeAnim.Slam, 2.4f, 3.0f, 3.0f),
                Enders = new[]
                {
                    End("Shock kick", MeleeAnim.Kick, 0.15f, 0.10f, 0.26f, 1.5f, 4.6f, 11f, 1.9f, 85f, 0.9f, 9f, false),
                    End("Arc riser", MeleeAnim.Uppercut, 0.16f, 0.12f, 0.30f, 2.1f, 3.6f, 13f, 1.9f, 100f, 0.6f, 13f, true),
                    End("Thunder ring", MeleeAnim.Slam, 0.24f, 0.14f, 0.38f, 2.8f, 4.8f, 18f, 3.2f, 320f, 0.4f, 9f, false),
                    End("Storm palm", MeleeAnim.ShieldBash, 0.20f, 0.12f, 0.34f, 2.5f, 4.0f, 17f, 2.8f, 120f, 0.6f, 11f, false)
                }
            },
            // Void fist: slow, heavy, breaks balance.
            new Set
            {
                Base = 23f,
                Lights = new[]
                {
                    Light("Stone jab", MeleeAnim.Jab, 0.14f, 0.10f, 0.22f, 0.95f, 1.8f, 10f, 1.8f, 90f, 0.7f, 4f),
                    Light("Anvil cross", MeleeAnim.Cross, 0.16f, 0.10f, 0.24f, 1.10f, 2.2f, 11f, 1.9f, 90f, 0.8f, 5f),
                    Light("Weight of night", MeleeAnim.Hook, 0.20f, 0.12f, 0.30f, 1.45f, 3.0f, 13f, 1.9f, 140f, 0.6f, 7f)
                },
                More = new[] { Light("Black hammer", MeleeAnim.Overhead, 0.22f, 0.12f, 0.34f, 1.7f, 3.4f, 15f, 2.1f, 100f, 0.8f, 8f) },
                Heavy = Heavy("Gravity well", MeleeAnim.Slam, 0.44f, 0.14f, 0.46f, 2.6f, 6.0f, 26f, 3.0f, 320f, 0.5f, 10f, true, 0.60f),
                Dash = Run("Falling star", MeleeAnim.Cross, 0.16f, 0.14f, 0.36f, 1.7f, 3.6f, 15f, 2.0f, 95f, 3.6f, 9f),
                Roll = Rise("Undertow", MeleeAnim.Uppercut, 0.12f, 0.12f, 0.32f, 1.4f, 2.6f, 13f, 1.9f, 100f, 0.9f),
                Riposte = Counter("Collapse", MeleeAnim.Overhead, 0.20f, 0.12f, 0.46f, 3.8f, 2.2f, 13f),
                Air = Air("Drop fist", MeleeAnim.Cross, 0.11f, 0.12f, 0.20f, 1.3f, 2.2f, 1.9f, 100f),
                Plunge = Plunge("Event fall", MeleeAnim.Slam, 2.3f, 6.0f, 3.6f),
                Enders = new[]
                {
                    End("Shoulder of stone", MeleeAnim.ShieldBash, 0.20f, 0.12f, 0.32f, 1.4f, 6.0f, 15f, 2.0f, 95f, 1.1f, 9f, false),
                    End("Lift the dark", MeleeAnim.Uppercut, 0.24f, 0.13f, 0.38f, 2.0f, 5.0f, 18f, 1.9f, 105f, 0.7f, 14f, true),
                    End("World press", MeleeAnim.Slam, 0.34f, 0.15f, 0.48f, 2.7f, 8.0f, 24f, 3.4f, 320f, 0.5f, 12f, true),
                    End("Grinding orbit", MeleeAnim.SpinSlash, 0.28f, 0.28f, 0.42f, 2.4f, 6.0f, 23f, 2.4f, 320f, 0.5f, 10f, false)
                }
            },
            // Glass shield: solid, wide, keeps him covered.
            new Set
            {
                Base = 15f,
                Lights = new[]
                {
                    Light("Rim cut", MeleeAnim.SlashRight, 0.12f, 0.10f, 0.20f, 1.00f, 1.2f, 8f, 1.9f, 130f, 0.6f),
                    Light("Rim return", MeleeAnim.SlashLeft, 0.12f, 0.10f, 0.20f, 1.05f, 1.2f, 8f, 1.9f, 130f, 0.6f),
                    Light("Pane bash", MeleeAnim.ShieldBash, 0.15f, 0.10f, 0.26f, 1.35f, 2.8f, 11f, 2.0f, 110f, 0.9f, 6f)
                },
                More = new[] { Light("Glass turn", MeleeAnim.SpinSlash, 0.16f, 0.20f, 0.28f, 1.6f, 2.4f, 13f, 2.2f, 320f, 0.5f) },
                Heavy = Heavy("Frozen wall", MeleeAnim.ShieldBash, 0.32f, 0.14f, 0.38f, 2.5f, 4.6f, 20f, 2.3f, 130f, 1.2f, 12f, true, 0.55f),
                Dash = Run("Ice rush", MeleeAnim.ShieldBash, 0.12f, 0.16f, 0.32f, 1.6f, 3.4f, 13f, 2.0f, 120f, 3.4f, 9f),
                Roll = Rise("Shard sweep", MeleeAnim.SlashLeft, 0.08f, 0.10f, 0.26f, 1.3f, 1.8f, 10f, 2.0f, 130f, 0.9f),
                Riposte = Counter("Mirror edge", MeleeAnim.Stab, 0.16f, 0.10f, 0.44f, 4.2f, 2.1f, 7f),
                Air = Air("Pane drop", MeleeAnim.SlashLeft, 0.09f, 0.12f, 0.17f, 1.3f, 1.6f, 2.0f, 130f),
                Plunge = Plunge("Icefall", MeleeAnim.Slam, 2.3f, 4.2f, 3.0f),
                Enders = new[]
                {
                    End("Rim kick", MeleeAnim.Kick, 0.16f, 0.10f, 0.28f, 1.4f, 5.4f, 12f, 1.9f, 85f, 0.9f, 9f, false),
                    End("Frost lift", MeleeAnim.RisingSlash, 0.17f, 0.12f, 0.32f, 2.1f, 3.6f, 14f, 2.0f, 120f, 0.7f, 12.5f, true),
                    End("Shatter wheel", MeleeAnim.SpinSlash, 0.20f, 0.24f, 0.36f, 2.7f, 5.2f, 19f, 2.6f, 320f, 0.5f, 8f, false),
                    End("Glacier drop", MeleeAnim.Slam, 0.30f, 0.14f, 0.44f, 2.7f, 6.2f, 21f, 3.0f, 320f, 0.4f, 9f, false)
                }
            },
            // Ember claws: very fast, one enemy at a time.
            new Set
            {
                Base = 11f,
                Lights = new[]
                {
                    Light("First claw", MeleeAnim.Hook, 0.06f, 0.07f, 0.12f, 0.95f, 0.6f, 5f, 1.7f, 80f, 0.8f),
                    Light("Second claw", MeleeAnim.SlashLeft, 0.07f, 0.07f, 0.12f, 1.00f, 0.6f, 5f, 1.7f, 80f, 0.7f),
                    Light("Twin rake", MeleeAnim.Flurry, 0.08f, 0.18f, 0.14f, 1.60f, 1.0f, 7f, 1.7f, 80f, 0.6f),
                    Light("Rending pull", MeleeAnim.SlashRight, 0.09f, 0.08f, 0.18f, 1.40f, 1.2f, 7f, 1.8f, 90f, 0.7f)
                },
                More = new[] { Light("Burning storm of claws", MeleeAnim.Flurry, 0.08f, 0.26f, 0.20f, 2.3f, 1.4f, 9f, 1.8f, 90f, 0.6f) },
                Heavy = Heavy("Gutting leap", MeleeAnim.Stab, 0.26f, 0.10f, 0.30f, 3.0f, 2.2f, 15f, 1.9f, 65f, 2.6f, 5f, false, 0.45f),
                Dash = Run("Pounce", MeleeAnim.Hook, 0.08f, 0.12f, 0.22f, 2.0f, 1.6f, 10f, 1.9f, 85f, 4.4f, 5f),
                Roll = Rise("Low rake", MeleeAnim.RisingSlash, 0.06f, 0.08f, 0.20f, 1.7f, 1.2f, 8f, 1.7f, 90f, 1.4f),
                Riposte = Counter("Heart of the kiln", MeleeAnim.Flurry, 0.10f, 0.34f, 0.34f, 6.2f, 1.9f, 6f),
                Air = Air("Hawk rake", MeleeAnim.SlashRight, 0.06f, 0.10f, 0.12f, 1.5f, 1.0f, 1.9f, 95f),
                Plunge = Plunge("Talon drop", MeleeAnim.Stab, 3.4f, 3.0f, 2.2f),
                Enders = new[]
                {
                    End("Heel spike", MeleeAnim.Kick, 0.12f, 0.10f, 0.22f, 1.7f, 4.4f, 10f, 1.8f, 80f, 1.0f, 8f, false),
                    End("Rising fang", MeleeAnim.Uppercut, 0.13f, 0.11f, 0.26f, 2.6f, 2.8f, 11f, 1.8f, 90f, 0.8f, 12.5f, true),
                    End("Tear the dawn", MeleeAnim.SpinSlash, 0.14f, 0.24f, 0.28f, 3.8f, 3.4f, 14f, 1.9f, 320f, 0.9f, 7f, false),
                    End("Second heart", MeleeAnim.Stab, 0.18f, 0.10f, 0.28f, 3.4f, 3.0f, 14f, 2.0f, 60f, 1.8f, 7f, false)
                }
            },
            // Storm whip: far around him, for crowds, little weight.
            new Set
            {
                Base = 12f,
                Lights = new[]
                {
                    Light("Crack", MeleeAnim.SlashRight, 0.15f, 0.12f, 0.22f, 1.00f, 0.8f, 8f, 3.8f, 150f, 0.3f),
                    Light("Back crack", MeleeAnim.SlashLeft, 0.15f, 0.12f, 0.22f, 1.00f, 0.8f, 8f, 3.8f, 150f, 0.3f),
                    Light("Circle of wire", MeleeAnim.SpinSlash, 0.17f, 0.22f, 0.28f, 1.30f, 1.2f, 11f, 3.8f, 320f, 0.2f)
                },
                More = new[] { Light("Long bite", MeleeAnim.Thrust, 0.16f, 0.12f, 0.26f, 1.7f, 1.4f, 11f, 4.6f, 40f, 0.3f) },
                Heavy = Heavy("Sky lash", MeleeAnim.Overhead, 0.36f, 0.14f, 0.38f, 2.6f, 2.6f, 20f, 4.6f, 60f, 0.4f, 7f, true, 0.55f),
                Dash = Run("Reeling dash", MeleeAnim.SlashLeft, 0.14f, 0.14f, 0.30f, 1.5f, 1.6f, 12f, 3.4f, 160f, 2.8f, 4f),
                Roll = Rise("Ankle crack", MeleeAnim.SlashRight, 0.10f, 0.12f, 0.26f, 1.3f, 2.0f, 10f, 3.4f, 170f, 0.6f),
                Riposte = Counter("Live noose", MeleeAnim.Thrust, 0.16f, 0.12f, 0.44f, 4.4f, 3.0f, 7f),
                Air = Air("Falling line", MeleeAnim.Overhead, 0.10f, 0.12f, 0.18f, 1.4f, 1.2f, 3.4f, 90f),
                Plunge = Plunge("Storm drop", MeleeAnim.Slam, 2.3f, 2.8f, 4.2f),
                Enders = new[]
                {
                    End("Snap at the wrist", MeleeAnim.Stab, 0.16f, 0.10f, 0.28f, 1.4f, 4.6f, 12f, 3.6f, 50f, 0.3f, 6f, false),
                    End("Pull the sky", MeleeAnim.RisingSlash, 0.20f, 0.14f, 0.34f, 2.0f, 3.0f, 15f, 3.4f, 120f, 0.3f, 13f, true),
                    End("Eye of the storm", MeleeAnim.SpinSlash, 0.22f, 0.32f, 0.38f, 2.7f, 3.6f, 19f, 4.4f, 320f, 0.2f, 8f, false),
                    End("Grounding strike", MeleeAnim.Overhead, 0.28f, 0.14f, 0.40f, 2.8f, 4.2f, 19f, 4.4f, 60f, 0.4f, 9f, false)
                }
            },
            // Void scythe: great sweeps, slow, drags them together.
            new Set
            {
                Base = 20f,
                Lights = new[]
                {
                    Light("Reap", MeleeAnim.SlashRight, 0.19f, 0.14f, 0.26f, 1.00f, 1.6f, 12f, 2.5f, 190f, 0.5f, 4f),
                    Light("Reap back", MeleeAnim.SlashLeft, 0.19f, 0.14f, 0.26f, 1.05f, 1.6f, 12f, 2.5f, 190f, 0.5f, 4f),
                    Light("Crescent", MeleeAnim.SpinSlash, 0.22f, 0.24f, 0.32f, 1.35f, 2.2f, 15f, 2.6f, 320f, 0.4f, 5f)
                },
                More = new[] { Light("Moonset", MeleeAnim.Overhead, 0.22f, 0.12f, 0.34f, 1.8f, 2.8f, 15f, 2.6f, 100f, 0.8f, 7f) },
                Heavy = Heavy("Harvest", MeleeAnim.SpinSlash, 0.42f, 0.28f, 0.44f, 2.5f, 4.4f, 26f, 3.0f, 320f, 0.6f, 10f, true, 0.60f),
                Dash = Run("Gravewind", MeleeAnim.SlashRight, 0.16f, 0.16f, 0.34f, 1.6f, 2.6f, 15f, 2.9f, 190f, 3.2f, 6f),
                Roll = Rise("Hook the heel", MeleeAnim.RisingSlash, 0.12f, 0.12f, 0.30f, 1.3f, 2.2f, 13f, 2.7f, 150f, 0.8f),
                Riposte = Counter("Last crescent", MeleeAnim.SlashRight, 0.20f, 0.14f, 0.46f, 4.0f, 2.8f, 10f),
                Air = Air("Falling moon", MeleeAnim.SlashLeft, 0.12f, 0.14f, 0.20f, 1.4f, 1.8f, 2.8f, 190f),
                Plunge = Plunge("Eclipse", MeleeAnim.Overhead, 2.4f, 5.0f, 3.4f),
                Enders = new[]
                {
                    End("Haft ram", MeleeAnim.ShieldBash, 0.20f, 0.12f, 0.32f, 1.3f, 5.6f, 14f, 2.2f, 95f, 1.0f, 9f, false),
                    End("Moonrise", MeleeAnim.RisingSlash, 0.24f, 0.14f, 0.38f, 2.1f, 4.0f, 18f, 2.8f, 150f, 0.5f, 13.5f, true),
                    End("Black harvest", MeleeAnim.SpinSlash, 0.28f, 0.34f, 0.44f, 2.9f, 6.0f, 25f, 3.4f, 320f, 0.5f, 10f, true),
                    End("Tide of night", MeleeAnim.HomeRun, 0.30f, 0.16f, 0.44f, 2.8f, 5.4f, 23f, 3.1f, 200f, 0.6f, 13f, true)
                }
            },
            // Glass bow: keeps them away; the limbs strike and shove.
            new Set
            {
                Base = 13f,
                Lights = new[]
                {
                    Light("Limb strike", MeleeAnim.SlashRight, 0.11f, 0.10f, 0.18f, 1.00f, 1.0f, 7f, 2.0f, 110f, 0.4f),
                    Light("Limb return", MeleeAnim.SlashLeft, 0.11f, 0.10f, 0.18f, 1.00f, 1.0f, 7f, 2.0f, 110f, 0.4f),
                    Light("Push kick", MeleeAnim.Kick, 0.13f, 0.10f, 0.24f, 1.40f, 2.4f, 10f, 2.0f, 85f, 0.4f, 9f)
                },
                More = new[] { Light("Point of ice", MeleeAnim.Stab, 0.13f, 0.10f, 0.24f, 1.9f, 1.8f, 10f, 2.4f, 55f, 0.6f) },
                Heavy = Heavy("Splitting shot", MeleeAnim.Thrust, 0.32f, 0.12f, 0.36f, 2.8f, 3.0f, 19f, 3.4f, 45f, 0.3f, 9f, true, 0.55f),
                Dash = Run("Sliding shot", MeleeAnim.Thrust, 0.12f, 0.12f, 0.28f, 1.7f, 1.8f, 12f, 3.0f, 60f, 2.4f, 5f),
                Roll = Rise("Turning shot", MeleeAnim.SlashRight, 0.08f, 0.10f, 0.24f, 1.4f, 1.6f, 10f, 2.6f, 120f, 0.5f),
                Riposte = Counter("Arrow through ice", MeleeAnim.Thrust, 0.16f, 0.12f, 0.42f, 4.6f, 2.8f, 9f),
                Air = Air("High arrow", MeleeAnim.Thrust, 0.09f, 0.12f, 0.17f, 1.6f, 1.4f, 3.0f, 60f),
                Plunge = Plunge("Hail", MeleeAnim.Slam, 2.3f, 3.0f, 3.2f),
                Enders = new[]
                {
                    End("Boot of frost", MeleeAnim.Kick, 0.15f, 0.10f, 0.26f, 1.5f, 5.0f, 11f, 2.0f, 85f, 0.5f, 11f, false),
                    End("Sky arrow", MeleeAnim.RisingSlash, 0.17f, 0.12f, 0.32f, 2.2f, 3.2f, 14f, 2.4f, 90f, 0.4f, 13f, true),
                    End("Ring of shards", MeleeAnim.SpinSlash, 0.19f, 0.24f, 0.34f, 2.7f, 4.2f, 18f, 2.8f, 320f, 0.2f, 9f, false),
                    End("Avalanche point", MeleeAnim.Thrust, 0.26f, 0.12f, 0.38f, 3.0f, 4.0f, 18f, 3.6f, 45f, 0.6f, 9f, false)
                }
            },
            // Ember maul: very slow, splits the ground.
            new Set
            {
                Base = 27f,
                Lights = new[]
                {
                    Light("Forge swing", MeleeAnim.HomeRun, 0.28f, 0.14f, 0.34f, 1.00f, 2.8f, 16f, 2.1f, 170f, 0.6f, 8f),
                    Light("Forge fall", MeleeAnim.Overhead, 0.30f, 0.14f, 0.36f, 1.25f, 3.4f, 18f, 2.1f, 90f, 0.7f, 9f)
                },
                More = new[] { Light("Forge sweep", MeleeAnim.SpinSlash, 0.30f, 0.26f, 0.38f, 1.5f, 3.6f, 20f, 2.3f, 320f, 0.4f, 9f) },
                Heavy = Heavy("Eruption", MeleeAnim.Slam, 0.54f, 0.16f, 0.52f, 2.9f, 8.0f, 31f, 3.6f, 320f, 0.5f, 13f, true, 0.70f),
                Dash = Run("Rolling mountain", MeleeAnim.Overhead, 0.24f, 0.14f, 0.40f, 1.6f, 4.4f, 19f, 2.6f, 110f, 3.0f, 10f),
                Roll = Rise("Anvil lift", MeleeAnim.Uppercut, 0.18f, 0.14f, 0.38f, 1.4f, 3.4f, 17f, 2.4f, 110f, 0.7f),
                Riposte = Counter("Ruin", MeleeAnim.Overhead, 0.24f, 0.12f, 0.52f, 3.6f, 2.6f, 14f),
                Air = Air("Falling forge", MeleeAnim.Overhead, 0.14f, 0.12f, 0.24f, 1.3f, 3.0f, 2.4f, 110f),
                Plunge = Plunge("Volcano", MeleeAnim.Slam, 2.4f, 8.0f, 4.0f),
                Enders = new[]
                {
                    End("Haft of brass", MeleeAnim.ShieldBash, 0.24f, 0.12f, 0.36f, 1.2f, 6.4f, 17f, 2.2f, 95f, 0.9f, 10f, false),
                    End("Uplift", MeleeAnim.RisingSlash, 0.32f, 0.16f, 0.44f, 1.9f, 6.0f, 23f, 2.6f, 130f, 0.5f, 15f, true),
                    End("Heart of the forge", MeleeAnim.Slam, 0.40f, 0.16f, 0.54f, 2.7f, 9.0f, 29f, 3.8f, 320f, 0.4f, 13f, true),
                    End("Grindstone", MeleeAnim.SpinSlash, 0.34f, 0.30f, 0.46f, 2.2f, 6.4f, 26f, 2.9f, 320f, 0.4f, 11f, false)
                }
            },
            // Storm spear: long thrusts in a line.
            new Set
            {
                Base = 15f,
                Lights = new[]
                {
                    Light("Point", MeleeAnim.Thrust, 0.11f, 0.10f, 0.18f, 1.00f, 1.0f, 8f, 3.1f, 45f, 0.7f),
                    Light("Second point", MeleeAnim.Stab, 0.11f, 0.10f, 0.18f, 1.05f, 1.0f, 8f, 3.1f, 45f, 0.7f),
                    Light("Wide shaft", MeleeAnim.SlashRight, 0.15f, 0.12f, 0.24f, 1.25f, 1.6f, 10f, 2.9f, 160f, 0.4f, 4f)
                },
                More = new[] { Light("Rain of points", MeleeAnim.Flurry, 0.12f, 0.26f, 0.24f, 2.0f, 1.8f, 12f, 3.0f, 50f, 0.6f) },
                Heavy = Heavy("Thunder point", MeleeAnim.Thrust, 0.34f, 0.12f, 0.36f, 2.9f, 3.0f, 20f, 3.8f, 40f, 2.4f, 7f, false, 0.55f),
                Dash = Run("Charge", MeleeAnim.Thrust, 0.12f, 0.16f, 0.32f, 1.9f, 2.2f, 13f, 3.2f, 50f, 4.0f, 6f),
                Roll = Rise("Low point", MeleeAnim.Stab, 0.08f, 0.10f, 0.24f, 1.4f, 1.6f, 10f, 3.0f, 55f, 1.0f),
                Riposte = Counter("Lightning rod", MeleeAnim.Thrust, 0.15f, 0.10f, 0.42f, 4.4f, 3.2f, 7f),
                Air = Air("Diving point", MeleeAnim.Thrust, 0.09f, 0.12f, 0.17f, 1.5f, 1.4f, 3.0f, 55f),
                Plunge = Plunge("Bolt from above", MeleeAnim.Stab, 2.9f, 3.6f, 2.8f),
                Enders = new[]
                {
                    End("Butt of the shaft", MeleeAnim.ShieldBash, 0.16f, 0.10f, 0.28f, 1.4f, 5.0f, 12f, 2.0f, 85f, 0.8f, 8f, false),
                    End("Lift to the sky", MeleeAnim.RisingSlash, 0.18f, 0.12f, 0.32f, 2.1f, 3.4f, 15f, 2.8f, 110f, 0.5f, 13.5f, true),
                    End("Turning storm", MeleeAnim.SpinSlash, 0.20f, 0.28f, 0.36f, 2.7f, 4.4f, 19f, 3.3f, 320f, 0.4f, 8f, false),
                    End("Sky nail", MeleeAnim.Overhead, 0.26f, 0.12f, 0.40f, 2.9f, 4.8f, 19f, 3.2f, 70f, 1.0f, 9f, false)
                }
            },
            // Void hook: heavy swings of an anchor, pulls.
            new Set
            {
                Base = 21f,
                Lights = new[]
                {
                    Light("Anchor swing", MeleeAnim.HomeRun, 0.20f, 0.13f, 0.28f, 1.00f, 2.2f, 13f, 2.6f, 160f, 0.5f, 5f),
                    Light("Anchor return", MeleeAnim.SlashLeft, 0.20f, 0.13f, 0.28f, 1.05f, 2.2f, 13f, 2.6f, 160f, 0.5f, 5f),
                    Light("Drag down", MeleeAnim.Overhead, 0.22f, 0.12f, 0.32f, 1.45f, 3.0f, 15f, 2.6f, 90f, 0.7f, 8f)
                },
                More = new[] { Light("Chain round", MeleeAnim.SpinSlash, 0.24f, 0.28f, 0.34f, 1.6f, 3.0f, 17f, 3.0f, 320f, 0.3f, 6f) },
                Heavy = Heavy("Moor", MeleeAnim.Slam, 0.46f, 0.15f, 0.48f, 2.7f, 6.6f, 27f, 3.2f, 320f, 0.5f, 11f, true, 0.60f),
                Dash = Run("Weigh anchor", MeleeAnim.Hook, 0.16f, 0.14f, 0.34f, 1.7f, 3.2f, 15f, 2.4f, 120f, 3.4f, 8f),
                Roll = Rise("Fluke", MeleeAnim.RisingSlash, 0.12f, 0.12f, 0.32f, 1.3f, 2.6f, 13f, 2.5f, 130f, 0.8f),
                Riposte = Counter("Sound the deep", MeleeAnim.HomeRun, 0.20f, 0.14f, 0.48f, 3.9f, 2.6f, 13f),
                Air = Air("Dropped anchor", MeleeAnim.Overhead, 0.12f, 0.12f, 0.20f, 1.4f, 2.4f, 2.5f, 110f),
                Plunge = Plunge("Sea bed", MeleeAnim.Slam, 2.4f, 6.4f, 3.6f),
                Enders = new[]
                {
                    End("Chain jerk", MeleeAnim.ShieldBash, 0.20f, 0.12f, 0.32f, 1.3f, 6.0f, 15f, 2.3f, 95f, 0.9f, 8f, false),
                    End("Hoist", MeleeAnim.Uppercut, 0.26f, 0.14f, 0.40f, 2.0f, 5.0f, 19f, 2.4f, 110f, 0.6f, 14.5f, true),
                    End("Whirlpool", MeleeAnim.SpinSlash, 0.30f, 0.34f, 0.44f, 2.7f, 6.4f, 25f, 3.4f, 320f, 0.4f, 9f, false),
                    End("Keel breaker", MeleeAnim.HomeRun, 0.34f, 0.16f, 0.46f, 2.8f, 7.0f, 25f, 2.8f, 190f, 0.6f, 14f, true)
                }
            },
            // Glass fans: a dance around him, light and quick.
            new Set
            {
                Base = 12f,
                Lights = new[]
                {
                    Light("Open fan", MeleeAnim.SlashRight, 0.09f, 0.10f, 0.15f, 1.00f, 0.8f, 6f, 2.0f, 170f, 0.5f),
                    Light("Closed fan", MeleeAnim.SlashLeft, 0.09f, 0.10f, 0.15f, 1.00f, 0.8f, 6f, 2.0f, 170f, 0.5f),
                    Light("Turning fan", MeleeAnim.SpinSlash, 0.12f, 0.18f, 0.18f, 1.20f, 1.2f, 8f, 2.1f, 320f, 0.5f),
                    Light("Falling leaf", MeleeAnim.RisingSlash, 0.10f, 0.10f, 0.20f, 1.35f, 1.4f, 8f, 2.1f, 130f, 0.6f)
                },
                More = new[] { Light("Two moons", MeleeAnim.SpinSlash, 0.12f, 0.26f, 0.22f, 1.9f, 1.8f, 11f, 2.4f, 320f, 0.4f) },
                Heavy = Heavy("Mirror dance", MeleeAnim.SpinSlash, 0.30f, 0.28f, 0.34f, 2.6f, 3.4f, 18f, 2.6f, 320f, 0.8f, 8f, false, 0.55f),
                Dash = Run("Gliding step", MeleeAnim.SlashLeft, 0.10f, 0.14f, 0.24f, 1.6f, 1.6f, 11f, 2.2f, 180f, 3.6f, 4f),
                Roll = Rise("Unfold", MeleeAnim.SpinSlash, 0.07f, 0.16f, 0.22f, 1.4f, 1.4f, 9f, 2.1f, 320f, 0.7f),
                Riposte = Counter("Thousand mirrors", MeleeAnim.Flurry, 0.12f, 0.34f, 0.36f, 4.8f, 2.1f, 7f),
                Air = Air("Wind over glass", MeleeAnim.SpinSlash, 0.07f, 0.18f, 0.14f, 1.5f, 1.2f, 2.2f, 320f),
                Plunge = Plunge("Falling mirror", MeleeAnim.Slam, 2.3f, 3.2f, 3.2f),
                Enders = new[]
                {
                    End("Heel turn", MeleeAnim.Kick, 0.14f, 0.10f, 0.26f, 1.5f, 4.6f, 11f, 1.9f, 95f, 0.7f, 9f, false),
                    End("Lift the veil", MeleeAnim.RisingSlash, 0.15f, 0.12f, 0.28f, 2.1f, 3.0f, 13f, 2.1f, 130f, 0.6f, 12.5f, true),
                    End("Garden of glass", MeleeAnim.SpinSlash, 0.17f, 0.32f, 0.34f, 3.0f, 4.2f, 18f, 2.8f, 320f, 0.4f, 8f, false),
                    End("Closing petals", MeleeAnim.ShieldBash, 0.20f, 0.12f, 0.32f, 2.6f, 4.4f, 16f, 2.3f, 140f, 0.7f, 10f, false)
                }
            }
        };

        // ------------------------------------------------------------------ rows

        private static MeleeMove Light(string name, MeleeAnim anim, float windup, float active, float recovery, float damage, float poise, float stamina, float range, float arc, float lunge, float force = 2f)
        {
            return new MeleeMove
            {
                Name = name, Kind = MoveKind.Light, Anim = anim, Windup = windup, Active = active, Recovery = recovery, Damage = damage, Poise = poise,
                Stamina = stamina, Range = range, Arc = arc, Lunge = lunge, Force = force, CancelAt = 0.30f
            };
        }

        private static MeleeMove Heavy(string name, MeleeAnim anim, float windup, float active, float recovery, float damage, float poise, float stamina, float range, float arc, float lunge, float force, bool down, float charge)
        {
            return new MeleeMove
            {
                Name = name, Kind = MoveKind.Heavy, Anim = anim, Windup = windup, Active = active, Recovery = recovery, Damage = damage, Poise = poise,
                Stamina = stamina, Range = range, Arc = arc, Lunge = lunge, Force = force, Knockdown = down, HyperArmor = true, ChargeMax = charge, CancelAt = 0.45f
            };
        }

        private static MeleeMove Run(string name, MeleeAnim anim, float windup, float active, float recovery, float damage, float poise, float stamina, float range, float arc, float lunge, float force)
        {
            return new MeleeMove
            {
                Name = name, Kind = MoveKind.Running, Anim = anim, Windup = windup, Active = active, Recovery = recovery, Damage = damage, Poise = poise,
                Stamina = stamina, Range = range, Arc = arc, Lunge = lunge, Force = force, CancelAt = 0.40f
            };
        }

        private static MeleeMove Rise(string name, MeleeAnim anim, float windup, float active, float recovery, float damage, float poise, float stamina, float range, float arc, float lunge)
        {
            return new MeleeMove
            {
                Name = name, Kind = MoveKind.Roll, Anim = anim, Windup = windup, Active = active, Recovery = recovery, Damage = damage, Poise = poise,
                Stamina = stamina, Range = range, Arc = arc, Lunge = lunge, Force = 4f, CancelAt = 0.35f
            };
        }

        private static MeleeMove Counter(string name, MeleeAnim anim, float windup, float active, float recovery, float damage, float range, float force)
        {
            return new MeleeMove
            {
                Name = name, Kind = MoveKind.Riposte, Anim = anim, Windup = windup, Active = active, Recovery = recovery, Damage = damage, Poise = 0f,
                Stamina = 0f, Range = range, Arc = 100f, Lunge = 0.6f, Force = force, Knockdown = true, HyperArmor = true
            };
        }

        private static MeleeMove Air(string name, MeleeAnim anim, float windup, float active, float recovery, float damage, float poise, float range, float arc)
        {
            return new MeleeMove
            {
                Name = name, Kind = MoveKind.Air, Anim = anim, Windup = windup, Active = active, Recovery = recovery, Damage = damage, Poise = poise,
                Stamina = 8f, Range = range, Arc = arc, Lunge = 1.2f, Force = 3f, CancelAt = 0.2f
            };
        }

        /// <summary>The heavy hit out of the air: he drops onto the ground and it bursts around him.</summary>
        private static MeleeMove Plunge(string name, MeleeAnim anim, float damage, float poise, float range)
        {
            return new MeleeMove
            {
                Name = name, Kind = MoveKind.Air, Anim = anim, Windup = 0.16f, Active = 0.20f, Recovery = 0.34f, Damage = damage, Poise = poise,
                Stamina = 16f, Range = range, Arc = 320f, Lunge = 0.8f, Force = 10f, Knockdown = true, HyperArmor = true, Area = true, CancelAt = 0.5f
            };
        }

        private static MeleeMove End(string name, MeleeAnim anim, float windup, float active, float recovery, float damage, float poise, float stamina, float range, float arc, float lunge, float force, bool down)
        {
            return new MeleeMove
            {
                Name = name, Kind = MoveKind.Heavy, Anim = anim, Windup = windup, Active = active, Recovery = recovery, Damage = damage, Poise = poise,
                Stamina = stamina, Range = range, Arc = arc, Lunge = lunge, Force = force, Knockdown = down, HyperArmor = true, CancelAt = 0.45f
            };
        }

        // ------------------------------------------------------------------ reading them

        private static Set Of(MeleeClass c) { return Sets[(int)FormOf(c)]; }

        private static readonly MeleeMove[][] LongChains = new MeleeMove[GauntletRules.Forms][];

        /// <summary>How near he steps to an enemy with this form, measured from the skin: the fist has to arrive, not stop in the air.</summary>
        private static readonly float[] Near = { 1.22f, 0.95f, 0.72f, 0.75f, 0.8f, 1.22f, 1.22f, 0.85f, 1.2f, 1.22f, 1.22f, 1.05f };

        /// <summary>The distance a close move of this form wants to its target.</summary>
        public static float NearOf(ArmKind form, float range) { return Mathf.Min(range * 0.72f, Near[Mathf.Clamp((int)form, 0, Near.Length - 1)]); }

        /// <summary>The damage every move of this form is a multiple of.</summary>
        public static float BaseDamage(ArmKind form) { return Sets[Mathf.Clamp((int)form, 0, Sets.Length - 1)].Base; }

        /// <summary>The light chain; from mastery level 2 on it is one hit longer.</summary>
        public static MeleeMove[] Lights(MeleeClass c, int mastery)
        {
            Set s = Of(c);
            if (mastery < 2 || s.More == null) return s.Lights;
            int i = (int)FormOf(c);
            if (LongChains[i] == null)
            {
                MeleeMove[] all = new MeleeMove[s.Lights.Length + s.More.Length];
                s.Lights.CopyTo(all, 0);
                s.More.CopyTo(all, s.Lights.Length);
                LongChains[i] = all;
            }
            return LongChains[i];
        }

        public static MeleeMove Heavy(MeleeClass c) { return Of(c).Heavy; }
        public static MeleeMove Running(MeleeClass c) { return Of(c).Dash; }
        public static MeleeMove RollAttack(MeleeClass c) { return Of(c).Roll; }
        public static MeleeMove Riposte(MeleeClass c) { return Of(c).Riposte; }
        public static MeleeMove[] Enders(MeleeClass c) { return Of(c).Enders; }

        /// <summary>A light hit in the air, or the plunge of a heavy one.</summary>
        public static MeleeMove InAir(MeleeClass c, bool heavy) { return heavy ? Of(c).Plunge : Of(c).Air; }

        /// <summary>True for the hit that throws them up (the end of a chain after two lights).</summary>
        public static bool IsLauncher(MeleeClass c, MeleeMove m) { return Is(c) && m != null && ReferenceEquals(m, Of(c).Enders[1]); }

        /// <summary>The way a move counts for marks, Strains and mastery. A charge of 0.85 or more is a charged hit.</summary>
        public static GauntletHit HitOf(MeleeClass c, MeleeMove m, float charge)
        {
            if (m == null) return GauntletHit.Light;
            if (IsLauncher(c, m)) return GauntletHit.Launcher;
            switch (m.Kind)
            {
                case MoveKind.Riposte: return GauntletHit.Riposte;
                case MoveKind.Running:
                case MoveKind.Roll: return GauntletHit.Dash;
                case MoveKind.Air: return GauntletHit.Air;
                case MoveKind.Heavy: return m.ChargeMax > 0f && charge >= 0.85f ? GauntletHit.Charged : GauntletHit.Heavy;
                default: return GauntletHit.Light;
            }
        }
    }
}
