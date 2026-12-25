// Written by tools/look/blender/kit_objects.py. Do not edit by hand: change the script and run it again.
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The table the 25 kinds of world objects are put together from: parts, poses, key crystals, solid boxes and far shapes.</summary>
    public static partial class WorldObjectLook
    {
        /// <summary>Width, height and depth of every kind while shut, in metres.</summary>
        private static readonly Vector3[] Sizes = { new Vector3(4.6f, 6.7f, 1f), new Vector3(1.4f, 2.6f, 1.4f), new Vector3(3.4f, 3f, 3.4f), new Vector3(4.4f, 2.4f, 1.2f), new Vector3(1.7f, 2.7f, 0.9f), new Vector3(4.4f, 4.3f, 4.4f), new Vector3(5.4f, 6.6f, 1f), new Vector3(1.9f, 6.4f, 1.9f), new Vector3(5.2f, 2.9f, 0.8f), new Vector3(3.6f, 3.9f, 3.2f), new Vector3(5.4f, 3.8f, 1f), new Vector3(5f, 2.3f, 5f), new Vector3(5.8f, 7.9f, 9.6f), new Vector3(3.2f, 2.6f, 2.8f), new Vector3(1.4f, 2.9f, 1.7f), new Vector3(2.8f, 1.8f, 1.4f), new Vector3(1.3f, 3.1f, 1.1f), new Vector3(2.9f, 2.5f, 0.8f), new Vector3(3.4f, 5f, 0.7f), new Vector3(2.8f, 3.3f, 2.8f), new Vector3(2.2f, 2.9f, 0.9f), new Vector3(1.2f, 1.35f, 1.2f), new Vector3(1.6f, 2.9f, 0.9f), new Vector3(1f, 1.3f, 1f), new Vector3(1.6f, 1.15f, 1f) };
        /// <summary>The family that opens a kind (0 Ember, 1 Storm, 2 Void, 3 Glass), or -1 when the object itself says it.</summary>
        private static readonly int[] Usual = { 0, 0, 0, 0, 0, 1, 1, 1, 1, 1, 2, 2, 2, 2, 2, 3, 3, 3, 3, 3, -1, -1, -1, -1, -1 };
        /// <summary>Triangles of every kind, shut and open (the largest family).</summary>
        private static readonly int[] TrisShut = { 790, 448, 1124, 1015, 587, 2292, 1382, 1316, 955, 1090, 1382, 1916, 920, 488, 1534, 694, 363, 468, 448, 1465, 1993, 972, 356, 1501, 1633 };
        private static readonly int[] TrisOpen = { 839, 798, 660, 700, 447, 2292, 1382, 1388, 955, 1090, 656, 1916, 700, 564, 1534, 1582, 363, 468, 1482, 913, 1993, 939, 356, 783, 1955 };
        /// <summary>The named children of every kind: name, part, when it shows, family variant, mover, family motion, pose shut, pose open.</summary>
        private static readonly Grp[][] Groups =
        {
            new Grp[] // GlassDoor
            {
                G("Body", "obj_glassdoor_body", 0, -1, false, false, false, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
                G("Slab", "obj_glassdoor_slab", 1, -1, false, false, true, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
                G("Sill", "obj_glassdoor_sill", 2, -1, false, true, false, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
            },
            new Grp[] // ColdBrazier
            {
                G("Body", "obj_coldbrazier_body", 0, -1, false, false, false, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
                G("Flame", null, 2, -1, false, true, false, 0f, 1.22f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 1.22f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
            },
            new Grp[] // IcePlug
            {
                G("Body", "obj_iceplug_body", 0, -1, false, false, false, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
                G("Ice", "obj_iceplug_ice", 1, -1, false, false, true, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
            },
            new Grp[] // ThornHedge
            {
                G("Body", "obj_thornhedge_body", 0, -1, false, false, false, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
                G("Hedge", "obj_thornhedge_hedge", 1, -1, false, false, true, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
                G("Stubs", "obj_thornhedge_stubs", 2, -1, false, true, false, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
            },
            new Grp[] // WaxSeal
            {
                G("Body", "obj_waxseal_body", 0, -1, false, false, false, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
                G("Seal", "obj_waxseal_seal", 1, -1, false, false, true, 0f, 1.25f, 0.36f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 1.25f, 0.36f, 0f, 0f, 0f, 1f, 1f, 1f),
                G("Drips", "obj_waxseal_drips", 2, -1, false, true, false, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
            },
            new Grp[] // DeadLift
            {
                G("Body", "obj_deadlift_body", 0, -1, false, false, false, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
                G("Lift", "obj_deadlift_lift", 0, -1, true, false, false, 0f, 0.05f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 0.55f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
            },
            new Grp[] // DeadGate
            {
                G("Body", "obj_deadgate_body", 0, -1, false, false, false, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
                G("Gate", "obj_deadgate_gate", 0, -1, true, false, false, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 2.9f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
            },
            new Grp[] // DeadBeacon
            {
                G("Body", "obj_deadbeacon_body", 0, -1, false, false, false, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
                G("Top", "obj_deadbeacon_top", 0, -1, false, false, false, 0.07f, 4.6f, 0.04f, 0f, 0f, -8f, 1f, 1f, 1f, 0f, 5.2f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
                G("Light", "obj_deadbeacon_light", 2, -1, false, true, false, 0f, 5.45f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 5.45f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
            },
            new Grp[] // ChainPosts
            {
                G("Body", "obj_chainposts_body", 0, -1, false, false, false, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
            },
            new Grp[] // DeadPump
            {
                G("Body", "obj_deadpump_body", 0, -1, false, false, false, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
                G("Water", "obj_deadpump_water", 0, -1, true, false, false, 0f, 0.3f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, -1.75f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
            },
            new Grp[] // CrackedWall
            {
                G("Body", "obj_crackedwall_body", 0, -1, false, false, false, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
                G("Wall", "obj_crackedwall_wall", 1, -1, false, false, true, 0f, 1.6f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 1.6f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
                G("Rubble", "obj_crackedwall_rubble", 2, -1, false, true, false, 0f, 0f, -1.2f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 0f, -1.2f, 0f, 0f, 0f, 1f, 1f, 1f),
            },
            new Grp[] // PullSlab
            {
                G("Body", "obj_pullslab_body", 0, -1, false, false, false, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
                G("Slab", "obj_pullslab_slab", 0, -1, true, false, false, 0f, -0.3f, 0f, -5f, 0f, 0f, 1f, 1f, 1f, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
            },
            new Grp[] // Keystone
            {
                G("Body", "obj_keystone_body", 0, -1, false, false, false, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
                G("Arch", "obj_keystone_arch", 1, -1, false, false, true, 0f, 4.5f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 4.5f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
                G("Keystone", "obj_keystone_keystone", 1, -1, true, false, true, 0f, 6.92f, 0f, 0f, 0f, -7f, 1f, 1f, 1f, 0f, 7.2f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
                G("Ramp", "obj_keystone_ramp", 2, -1, false, true, false, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
            },
            new Grp[] // HollowBoulder
            {
                G("Boulder", "obj_hollowboulder_boulder", 1, -1, false, false, true, 0f, 1f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 1f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
                G("Chunks", "obj_hollowboulder_chunks", 2, -1, false, true, false, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
            },
            new Grp[] // AnchorRing
            {
                G("Body", "obj_anchorring_body", 0, -1, false, false, false, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
                G("Ring", "obj_anchorring_ring", 0, -1, true, false, false, 0f, 0.66f, 1.12f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 0.66f, 1.12f, 62f, 0f, 0f, 1f, 1f, 1f),
            },
            new Grp[] // BridgeSeed
            {
                G("Body", "obj_bridgeseed_body", 0, -1, false, false, false, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
                G("Bud", "obj_bridgeseed_bud", 1, -1, false, false, true, 0f, 0.6f, -0.55f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 0.6f, -0.55f, 0f, 0f, 0f, 1f, 1f, 1f),
                G("Bloom", "obj_bridgeseed_bloom", 2, -1, false, true, false, 0f, 0.6f, -0.55f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 0.6f, -0.55f, 0f, 0f, 0f, 1f, 1f, 1f),
                G("Bridge", "obj_bridgeseed_bridge", 2, -1, true, false, false, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 0.02f, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
            },
            new Grp[] // Prism
            {
                G("Body", "obj_prism_body", 0, -1, false, false, false, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
                G("Head", "obj_prism_head", 0, -1, true, false, false, 0f, 1.3f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 1.3f, 0f, 0f, -45f, 0f, 1f, 1f, 1f),
            },
            new Grp[] // BeamLock
            {
                G("Body", "obj_beamlock_body", 0, -1, false, false, false, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
                G("Eye", "obj_beamlock_eye", 0, -1, true, false, false, 0f, 1.65f, 0.18f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 1.65f, 0.18f, 0f, 0f, 0f, 1f, 1f, 1f),
                G("LidUp", "obj_beamlock_lidup", 0, -1, true, false, false, 0f, 2.15f, 0.3f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 2.15f, 0.3f, 78f, 0f, 0f, 1f, 1f, 1f),
                G("LidDown", "obj_beamlock_liddown", 0, -1, true, false, false, 0f, 1.15f, 0.3f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 1.15f, 0.3f, -78f, 0f, 0f, 1f, 1f, 1f),
            },
            new Grp[] // MirrorStair
            {
                G("Body", "obj_mirrorstair_body", 0, -1, false, false, false, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
                G("Steps", "obj_mirrorstair_steps", 2, -1, true, false, false, 1.6f, 0f, 0f, 0f, 0f, 0f, 0.02f, 0.02f, 1f, 1.6f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
            },
            new Grp[] // LightCage
            {
                G("Body", "obj_lightcage_body", 0, -1, false, false, false, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
                G("Combs", "obj_lightcage_combs", 0, -1, false, false, false, 0f, 0.22f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 0.22f, 0f, 0f, 0f, 0f, 1f, 0.09f, 1f),
                G("Bars", "obj_lightcage_bars", 1, -1, true, false, true, 0f, 0.2f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 0.2f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
            },
            new Grp[] // WheelLock
            {
                G("Body", "obj_wheellock_body", 0, -1, false, false, false, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
                G("Wheel", "obj_wheellock_wheel", 0, -1, true, false, false, 0f, 1.95f, 0.1f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 1.95f, 0.1f, 0f, 0f, -45f, 1f, 1f, 1f),
                G("Bolts", "obj_wheellock_bolts", 0, -1, false, false, false, 0f, 1.95f, 0.1f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 1.95f, 0.1f, 0f, 0f, 0f, 1.32f, 1f, 1f),
                G("Gems", null, 0, 0, false, false, false, 0f, 1.95f, 0.1f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 1.95f, 0.1f, 0f, 0f, -45f, 1f, 1f, 1f),
                G("Gems", null, 0, 1, false, false, false, 0f, 1.95f, 0.1f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 1.95f, 0.1f, 0f, 0f, -45f, 1f, 1f, 1f),
                G("Gems", null, 0, 2, false, false, false, 0f, 1.95f, 0.1f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 1.95f, 0.1f, 0f, 0f, -45f, 1f, 1f, 1f),
                G("Gems", null, 0, 3, false, false, false, 0f, 1.95f, 0.1f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 1.95f, 0.1f, 0f, 0f, -45f, 1f, 1f, 1f),
            },
            new Grp[] // Node
            {
                G("Body", "obj_node_body", 0, -1, false, false, false, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
                G("Crystals", "obj_node_crystals", 1, -1, false, false, true, 0f, 0.22f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 0.22f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
                G("Stubs", null, 2, -1, false, true, false, 0f, 0.26f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 0.26f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
            },
            new Grp[] // Stele
            {
                G("Body", "obj_stele_body", 0, -1, false, false, false, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
            },
            new Grp[] // Breakable
            {
                G("Whole", "obj_breakable_whole_0", 1, 0, false, false, true, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
                G("Pieces", "obj_breakable_pieces_0", 2, 0, false, true, false, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
                G("Whole", "obj_breakable_whole_1", 1, 1, false, false, true, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
                G("Pieces", "obj_breakable_pieces_1", 2, 1, false, true, false, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
                G("Whole", "obj_breakable_whole_3", 1, 3, false, false, true, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
                G("Pieces", "obj_breakable_pieces_3", 2, 3, false, true, false, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
                G("Whole", "obj_breakable_whole_2", 1, 2, false, false, true, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
                G("Pieces", "obj_breakable_pieces_2", 2, 2, false, true, false, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
            },
            new Grp[] // EchoChest
            {
                G("Body", "obj_echochest_body", 0, -1, false, false, false, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
                G("Lid", "obj_echochest_lid", 0, -1, true, false, false, 0f, 0.66f, -0.44f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 0.66f, -0.44f, -105f, 0f, 0f, 1f, 1f, 1f),
                G("Echo", "obj_echochest_echo", 2, -1, false, true, false, 0f, 0.4f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 0f, 0.4f, 0f, 0f, 0f, 0f, 1f, 1f, 1f),
            },
        };
        /// <summary>The key crystals of every kind: group, shape, family (-1 the object's own), lit when open, place, turn, size.</summary>
        private static readonly Key[][] Keys =
        {
            new Key[] // GlassDoor
            {
                K(0, 1, -1, true, 0f, 5.25f, 0f, 0f, 0f, 0f, 1.45f, 1.45f, 1.45f),
                K(0, 2, -1, true, -1.8f, 0.1f, 0.42f, -28f, -205f, 0f, 1f, 1f, 1f),
                K(0, 2, -1, true, 1.8f, 0.1f, 0.42f, -28f, -155f, 0f, 1f, 1f, 1f),
            },
            new Key[] // ColdBrazier
            {
                K(0, 1, -1, true, 0f, 1.22f, 0f, 0f, 0f, 0f, 0.62f, 0.62f, 0.62f),
                K(1, 0, -1, true, 0f, 0f, 0f, 0f, 0f, 0f, 1.3f, 1.3f, 1.3f),
            },
            new Key[] // IcePlug
            {
                K(0, 2, -1, true, 1.061f, 0.12f, 1.061f, -24f, 45f, 0f, 1.2f, 1.2f, 1.2f),
                K(0, 2, -1, true, -1.061f, 0.12f, 1.061f, -24f, -45f, 0f, 1.2f, 1.2f, 1.2f),
                K(0, 2, -1, true, -1.061f, 0.12f, -1.061f, -24f, -135f, 0f, 1.2f, 1.2f, 1.2f),
                K(0, 2, -1, true, 1.061f, 0.12f, -1.061f, -24f, -225f, 0f, 1.2f, 1.2f, 1.2f),
            },
            new Key[] // ThornHedge
            {
                K(0, 1, -1, true, -2.05f, 0.18f, 0f, -12f, -90f, 0f, 0.62f, 0.62f, 0.62f),
                K(0, 1, -1, true, 2.05f, 0.18f, 0f, -12f, 90f, 0f, 0.62f, 0.62f, 0.62f),
            },
            new Key[] // WaxSeal
            {
                K(0, 2, -1, true, 0f, 2.55f, 0f, 0f, 0f, 0f, 0.75f, 0.75f, 0.75f),
            },
            new Key[] // DeadLift
            {
                K(1, 1, -1, true, 0f, 3.47f, 0f, -180f, 0f, 0f, 1f, 1f, 1f),
            },
            new Key[] // DeadGate
            {
                K(0, 1, -1, true, 0f, 5.42f, 0f, 0f, 0f, 0f, 1.15f, 1.15f, 1.15f),
            },
            new Key[] // DeadBeacon
            {
                K(0, 0, -1, true, 0f, 4.7f, 0f, 0f, 0f, 0f, 1.3f, 1.3f, 1.3f),
            },
            new Key[] // ChainPosts
            {
                K(0, 2, -1, true, -2.2f, 1.61f, 0f, 0f, 0f, 0f, 0.82f, 0.82f, 0.82f),
                K(0, 2, -1, true, 0f, 2.06f, 0f, 0f, 0f, 0f, 0.82f, 0.82f, 0.82f),
                K(0, 2, -1, true, 2.2f, 1.61f, 0f, 0f, 0f, 0f, 0.82f, 0.82f, 0.82f),
            },
            new Key[] // DeadPump
            {
                K(0, 1, -1, true, 0f, 2.8f, 0f, 0f, 0f, 0f, 0.95f, 0.95f, 0.95f),
            },
            new Key[] // CrackedWall
            {
                K(0, 2, -1, true, -2.35f, 4.15f, 0f, 0f, 0f, 0f, 0.8f, 0.8f, 0.8f),
                K(0, 2, -1, true, 2.35f, 2.55f, 0.1f, -20f, 60f, 0f, 0.55f, 0.55f, 0.55f),
                K(1, 1, -1, true, 0.1f, -0.05f, 0.36f, 62f, -12f, 0f, 1f, 1f, 1f),
            },
            new Key[] // PullSlab
            {
                K(1, 0, -1, true, 0f, -0.55f, 0f, -180f, 0f, 0f, 1.3f, 1.3f, 1.3f),
            },
            new Key[] // Keystone
            {
                K(0, 2, -1, true, -2.4f, 1.1f, 0.3f, -16f, -200f, 0f, 1f, 1f, 1f),
                K(0, 2, -1, true, 2.4f, 1.1f, 0.3f, -20f, -150f, 0f, 0.8f, 0.8f, 0.8f),
                K(2, 1, -1, true, 0f, -0.2f, 0.1f, -180f, 0f, 0f, 0.8f, 0.8f, 0.8f),
                K(2, 2, -1, true, 0.1f, 0.55f, 0f, 0f, 0f, 0f, 0.5f, 0.5f, 0.5f),
            },
            new Key[] // HollowBoulder
            {
                K(0, 1, -1, true, -0.25f, 0.85f, 0.35f, -18f, -160f, 0f, 1.05f, 1.05f, 1.05f),
                K(1, 2, -1, true, 1.385f, 0.3f, 0.529f, -35f, -100f, 0f, 0.5f, 0.5f, 0.5f),
                K(1, 2, -1, true, -1.3f, 0.25f, 0.9f, -30f, -230f, 0f, 0.42f, 0.42f, 0.42f),
            },
            new Key[] // AnchorRing
            {
                K(0, 2, -1, true, 0f, 1.19f, 1.36f, 90f, 0f, 0f, 0.4f, 0.4f, 0.4f),
            },
            new Key[] // BridgeSeed
            {
            },
            new Key[] // Prism
            {
                K(1, 2, -1, true, 0f, 1.44f, 0f, 0f, 0f, 0f, 0.4f, 0.4f, 0.4f),
            },
            new Key[] // BeamLock
            {
                K(0, 2, -1, true, -1.5f, 1.6f, 0f, -62f, -90f, 0f, 0.45f, 0.45f, 0.45f),
                K(0, 2, -1, true, 1.5f, 1.6f, 0f, -62f, 90f, 0f, 0.45f, 0.45f, 0.45f),
            },
            new Key[] // MirrorStair
            {
                K(0, 2, -1, true, 0f, 4.38f, 0.16f, 0f, 0f, 0f, 0.7f, 0.7f, 0.7f),
            },
            new Key[] // LightCage
            {
                K(0, 2, -1, true, 0f, 0.12f, 1.36f, 38f, 0f, 0f, 0.5f, 0.5f, 0.5f),
            },
            new Key[] // WheelLock
            {
                K(3, 0, -1, true, 0f, 0.5f, 0.1f, 90f, 0f, 0f, 0.46f, 0.46f, 0.46f),
                K(3, 2, 1, true, 0f, -0.5f, 0.1f, 90f, 0f, 0f, 0.3f, 0.3f, 0.3f),
                K(3, 2, 2, true, 0.5f, 0f, 0.1f, 90f, 0f, 0f, 0.3f, 0.3f, 0.3f),
                K(3, 2, 3, true, -0.5f, 0f, 0.1f, 90f, 0f, 0f, 0.3f, 0.3f, 0.3f),
                K(4, 2, 0, true, 0f, 0.5f, 0.1f, 90f, 0f, 0f, 0.3f, 0.3f, 0.3f),
                K(4, 0, -1, true, 0f, -0.5f, 0.1f, 90f, 0f, 0f, 0.46f, 0.46f, 0.46f),
                K(4, 2, 2, true, 0.5f, 0f, 0.1f, 90f, 0f, 0f, 0.3f, 0.3f, 0.3f),
                K(4, 2, 3, true, -0.5f, 0f, 0.1f, 90f, 0f, 0f, 0.3f, 0.3f, 0.3f),
                K(5, 2, 0, true, 0f, 0.5f, 0.1f, 90f, 0f, 0f, 0.3f, 0.3f, 0.3f),
                K(5, 2, 1, true, 0f, -0.5f, 0.1f, 90f, 0f, 0f, 0.3f, 0.3f, 0.3f),
                K(5, 0, -1, true, 0.5f, 0f, 0.1f, 90f, 0f, 0f, 0.46f, 0.46f, 0.46f),
                K(5, 2, 3, true, -0.5f, 0f, 0.1f, 90f, 0f, 0f, 0.3f, 0.3f, 0.3f),
                K(6, 2, 0, true, 0f, 0.5f, 0.1f, 90f, 0f, 0f, 0.3f, 0.3f, 0.3f),
                K(6, 2, 1, true, 0f, -0.5f, 0.1f, 90f, 0f, 0f, 0.3f, 0.3f, 0.3f),
                K(6, 2, 2, true, 0.5f, 0f, 0.1f, 90f, 0f, 0f, 0.3f, 0.3f, 0.3f),
                K(6, 0, -1, true, -0.5f, 0f, 0.1f, 90f, 0f, 0f, 0.46f, 0.46f, 0.46f),
            },
            new Key[] // Node
            {
                K(1, 2, -1, true, -0.04f, -0.02f, 0f, -13f, -35f, 0f, 1.08f, 1.08f, 1.08f),
                K(1, 2, -1, true, 0.36f, -0.06f, 0.14f, -36f, 70f, 0f, 0.62f, 0.62f, 0.62f),
                K(1, 2, -1, true, -0.36f, -0.08f, 0.24f, -40f, -120f, 0f, 0.5f, 0.5f, 0.5f),
                K(2, 2, -1, false, 0.05f, 0f, 0f, -8f, -40f, 0f, 0.3f, 0.3f, 0.3f),
                K(2, 2, -1, false, -0.2f, -0.04f, 0.12f, -30f, -140f, 0f, 0.22f, 0.22f, 0.22f),
                K(2, 2, -1, false, 0.18f, -0.04f, -0.14f, -34f, 60f, 0f, 0.2f, 0.2f, 0.2f),
            },
            new Key[] // Stele
            {
            },
            new Key[] // Breakable
            {
                K(6, 2, -1, true, 0.193f, 0.3f, 0.105f, -30f, -118.648f, 0f, 0.5f, 0.5f, 0.5f),
                K(6, 2, -1, true, -0.111f, 0.3f, 0.19f, -42f, -210.321f, 0f, 0.62f, 0.62f, 0.62f),
                K(6, 2, -1, true, -0.187f, 0.3f, -0.117f, -54f, -301.994f, 0f, 0.5f, 0.5f, 0.5f),
                K(6, 2, -1, true, 0.122f, 0.3f, -0.183f, -66f, -393.668f, 0f, 0.62f, 0.62f, 0.62f),
            },
            new Key[] // EchoChest
            {
                K(0, 2, -1, true, 0f, 0.4f, 0.46f, 90f, 0f, 0f, 0.34f, 0.34f, 0.34f),
            },
        };
        /// <summary>Boxes that block the way while shut: centre and size, six numbers each.</summary>
        private static readonly float[][] SolidShut =
        {
            new float[] { -1.79f, 1.8f, 0f, 0.58f, 3.6f, 0.8f, 1.79f, 1.8f, 0f, 0.58f, 3.6f, 0.8f, 0f, 4.1f, 0f, 4.6f, 1f, 0.92f, 0f, 1.8f, 0f, 3f, 3.6f, 0.26f }, // GlassDoor
            new float[] { 0f, 0.75f, 0f, 1f, 1.5f, 1f }, // ColdBrazier
            new float[] { 0f, 1.05f, 0f, 2.2f, 2.1f, 2f }, // IcePlug
            new float[] { 0f, 1.2f, 0f, 3.9f, 2f, 0.9f }, // ThornHedge
            new float[] { 0f, 1.05f, 0f, 1.6f, 2.1f, 0.84f }, // WaxSeal
            new float[] { 0f, 0.175f, 0f, 4f, 0.35f, 4f }, // DeadLift
            new float[] { -2.085f, 2.1f, 0f, 0.73f, 4.2f, 0.84f, 2.085f, 2.1f, 0f, 0.73f, 4.2f, 0.84f, 0f, 4.475f, 0f, 5.4f, 0.55f, 1f, 0f, 1.85f, 0f, 3.32f, 3.7f, 0.14f }, // DeadGate
            new float[] { 0f, 0.4f, 0f, 1.24f, 0.8f, 1.24f, 0f, 3.25f, 0f, 0.3f, 4.9f, 0.3f }, // DeadBeacon
            new float[] { -2.2f, 0.725f, 0f, 0.52f, 1.45f, 0.52f, 0f, 0.95f, 0f, 0.52f, 1.9f, 0.52f, 2.2f, 0.725f, 0f, 0.52f, 1.45f, 0.52f }, // ChainPosts
            new float[] { 0.919f, 0.225f, 0.919f, 0.9f, 0.45f, 0.9f, -0.919f, 0.225f, 0.919f, 0.9f, 0.45f, 0.9f, -0.919f, 0.225f, -0.919f, 0.9f, 0.45f, 0.9f, 0.919f, 0.225f, -0.919f, 0.9f, 0.45f, 0.9f, 0f, 0.15f, 0f, 2.2f, 0.3f, 2.2f }, // DeadPump
            new float[] { -2.35f, 2.1f, 0f, 0.7f, 4.2f, 0.96f, 2.35f, 1.3f, 0f, 0.7f, 2.6f, 0.96f, 0f, 1.6f, 0f, 4f, 3.2f, 0.68f }, // CrackedWall
            new float[] { 0f, -0.3f, 0f, 5f, 0.6f, 5f }, // PullSlab
            new float[] { -2.425f, 0.6f, 0f, 0.85f, 1.2f, 1.1f, -2.425f, 3.1f, 0f, 0.75f, 3.8f, 1f, 2.425f, 0.6f, 0f, 0.85f, 1.2f, 1.1f, 2.425f, 3.1f, 0f, 0.75f, 3.8f, 1f, 0f, 6.95f, 0f, 4.8f, 1.5f, 0.92f }, // Keystone
            new float[] { 0f, 1f, 0f, 2.6f, 2f, 2.2f }, // HollowBoulder
            new float[] { 0f, 0.68f, 0.7f, 0.92f, 1.36f, 1.4f }, // AnchorRing
            new float[] { 0f, -0.3f, -0.65f, 2.7f, 0.6f, 1.3f, -1.15f, 0.425f, -0.475f, 0.4f, 0.85f, 0.55f, 1.15f, 0.425f, -0.475f, 0.4f, 0.85f, 0.55f }, // BridgeSeed
            new float[] { 0f, 0.65f, 0f, 1.04f, 1.3f, 1.04f, 0f, 2.05f, 0f, 1.2f, 1.5f, 0.9f }, // Prism
            new float[] { 0f, 1.215f, 0f, 2.8f, 2.43f, 0.6f }, // BeamLock
            new float[] { 0f, 0.2f, 0.25f, 3.3f, 0.4f, 0.5f, 0f, 2.4f, 0.13f, 2.56f, 4f, 0.26f }, // MirrorStair
            new float[] { 0f, 1.25f, 0f, 2.2f, 2.5f, 2.2f, 0f, 0.11f, 0f, 2.6f, 0.22f, 2.6f }, // LightCage
            new float[] { 0f, 0.15f, 0f, 1.4f, 0.3f, 0.9f, 0f, 1.95f, 0.03f, 2.1f, 2.1f, 0.66f }, // WheelLock
            new float[] { 0f, 0.5f, 0f, 0.9f, 1f, 0.9f }, // Node
            new float[] { 0f, 1.425f, 0f, 1.24f, 2.85f, 0.68f }, // Stele
            new float[] { 0f, 0.55f, 0f, 0.8f, 1.1f, 0.8f }, // Breakable
            new float[] { 0f, 0.5f, 0f, 1.4f, 1f, 0.88f }, // EchoChest
        };
        /// <summary>Boxes of the far shape while shut: centre, size, colour (0 stone, 1 brass, 2 key crystal, 3 pale glass) and how much the top narrows.</summary>
        private static readonly float[][] FarShut =
        {
            new float[] { -1.79f, 1.8f, 0f, 0.58f, 3.6f, 0.8f, 0, 1f, 1.79f, 1.8f, 0f, 0.58f, 3.6f, 0.8f, 0, 1f, 0f, 4.45f, 0f, 4.6f, 1.7f, 0.92f, 0, 0.15f, 0f, 1.8f, 0f, 3f, 3.6f, 0.26f, 3, 1f, 0f, 5.95f, 0f, 1f, 1.5f, 0.6f, 2, 0.1f }, // GlassDoor
            new float[] { 0f, 0.15f, 0f, 1f, 0.3f, 1f, 0, 1f, 0f, 0.65f, 0f, 0.34f, 0.7f, 0.34f, 0, 1f, 0f, 1.25f, 0f, 1.2f, 0.5f, 1.2f, 1, 1f, 0f, 1.55f, 0f, 0.4f, 0.3f, 0.4f, 2, 0.3f }, // ColdBrazier
            new float[] { 0f, 1.05f, 0f, 2.2f, 2.1f, 2f, 3, 1f, 0f, 0.07f, 0f, 3.4f, 0.14f, 3.4f, 0, 1f, 1.3f, 0.725f, 1.3f, 0.5f, 1.25f, 0.5f, 2, 0.1f, -1.3f, 0.725f, -1.3f, 0.5f, 1.25f, 0.5f, 2, 0.1f }, // IcePlug
            new float[] { 0f, 1.2f, 0f, 3.9f, 2f, 0.9f, 1, 1f, 0f, 0.1f, 0f, 4.2f, 0.2f, 1.1f, 0, 1f, -2.05f, 0.525f, 0f, 0.4f, 0.65f, 0.4f, 2, 0.1f, 2.05f, 0.525f, 0f, 0.4f, 0.65f, 0.4f, 2, 0.1f }, // ThornHedge
            new float[] { 0f, 1f, 0f, 1.6f, 2f, 0.84f, 0, 1f, 0f, 2.3f, -0.01f, 1.72f, 0.6f, 0.82f, 0, 0.05f, 0f, 1.25f, 0.43f, 1f, 1f, 0.14f, 2, 1f }, // WaxSeal
            new float[] { 0f, 0.2f, 0f, 4f, 0.3f, 4f, 0, 1f, 1.8f, 1.775f, 1.8f, 0.32f, 2.85f, 0.32f, 0, 0.7f, -1.8f, 1.775f, 1.8f, 0.32f, 2.85f, 0.32f, 0, 0.7f, 1.8f, 1.775f, -1.8f, 0.32f, 2.85f, 0.32f, 0, 0.7f, -1.8f, 1.775f, -1.8f, 0.32f, 2.85f, 0.32f, 0, 0.7f }, // DeadLift
            new float[] { -2.085f, 2.1f, 0f, 0.73f, 4.2f, 0.84f, 0, 1f, 2.085f, 2.1f, 0f, 0.73f, 4.2f, 0.84f, 0, 1f, 0f, 4.475f, 0f, 5.4f, 0.55f, 1f, 0, 1f, 0f, 1.85f, 0f, 3.2f, 3.7f, 0.1f, 1, 1f, 0f, 5.975f, 0f, 0.5f, 1.15f, 0.5f, 2, 0.2f }, // DeadGate
            new float[] { 0f, 0.425f, 0f, 1.5f, 0.85f, 1.5f, 0, 1f, 0f, 2.775f, 0f, 0.76f, 3.85f, 0.76f, 0, 0.62f, 0f, 5.6f, 0f, 1f, 1.6f, 1f, 0, 0.2f, 0f, 5.3f, 0f, 0.44f, 1.2f, 0.44f, 2, 0.4f }, // DeadBeacon
            new float[] { -2.2f, 0.725f, 0f, 0.44f, 1.45f, 0.44f, 0, 1f, 0f, 0.95f, 0f, 0.44f, 1.9f, 0.44f, 0, 1f, 2.2f, 0.725f, 0f, 0.44f, 1.45f, 0.44f, 0, 1f, 0f, 2.4f, 0f, 0.2f, 1f, 0.2f, 2, 0.3f, 2.2f, 1.95f, 0f, 0.2f, 1f, 0.2f, 2, 0.3f }, // ChainPosts
            new float[] { 0f, 0.225f, 0f, 3f, 0.45f, 3f, 0, 1f, 0f, 0.335f, 0f, 2.1f, 0.27f, 2.1f, 2, 1f, 0f, 2.5f, 0f, 3.2f, 0.16f, 0.16f, 1, 1f, 0f, 1.475f, 0f, 0.18f, 2.05f, 0.18f, 1, 1f, 0f, 3.275f, 0f, 0.5f, 1.15f, 0.5f, 2, 0.2f }, // DeadPump
            new float[] { -2.35f, 2.1f, 0f, 0.7f, 4.2f, 0.96f, 0, 1f, 2.35f, 1.3f, 0f, 0.7f, 2.6f, 0.96f, 0, 1f, 0f, 1.6f, 0f, 4f, 3.2f, 0.68f, 0, 1f, 0.1f, 1.6f, 0.45f, 0.7f, 2.8f, 0.3f, 2, 1f, -2.35f, 4.575f, 0f, 0.4f, 0.75f, 0.4f, 2, 1f }, // CrackedWall
            new float[] { 0f, -0.3f, 0f, 5f, 0.6f, 5f, 0, 1f, 0f, -1.25f, 0f, 0.9f, 1.3f, 0.9f, 2, 0.45f, -1.3f, -1.375f, 0f, 0.6f, 0.45f, 5.4f, 0, 1f, 1.3f, -1.375f, 0f, 0.6f, 0.45f, 5.4f, 0, 1f, 0f, -0.17f, 2.66f, 0.8f, 0.86f, 0.2f, 2, 1f }, // PullSlab
            new float[] { -2.425f, 2.5f, 0f, 0.85f, 5f, 1.1f, 0, 1f, 2.425f, 2.5f, 0f, 0.85f, 5f, 1.1f, 0, 1f, 0f, 6.95f, 0f, 4.8f, 1.5f, 0.92f, 0, 1f, 0f, 6.525f, 0f, 0.6f, 0.85f, 0.6f, 2, 1f }, // Keystone
            new float[] { 0f, 1f, 0f, 2.6f, 2f, 2.2f, 0, 1f, 0.325f, 2.225f, 0.3f, 0.45f, 0.65f, 0.4f, 2, 1f, 0.75f, 1.25f, 1.2f, 0.5f, 0.5f, 0.6f, 2, 1f }, // HollowBoulder
            new float[] { 0f, 0.68f, 0.7f, 0.92f, 1.36f, 1.4f, 0, 1f, 0f, 1f, 0.1f, 1.24f, 2f, 0.2f, 0, 1f, 0f, 0f, 1.12f, 1.44f, 1.44f, 0.2f, 1, 1f, 0f, 1.19f, 1.4f, 0.4f, 0.34f, 0.2f, 2, 1f, 0f, 1.63f, 0.7f, 0.6f, 0.54f, 1f, 0, 0.8f }, // AnchorRing
            new float[] { 0f, -0.3f, -0.65f, 2.7f, 0.6f, 1.3f, 0, 1f, 0f, 0.875f, -0.55f, 0.8f, 1.75f, 0.8f, 2, 0.2f, 1.15f, 0.55f, -0.475f, 0.4f, 1.1f, 0.55f, 0, 1f, -1.15f, 0.55f, -0.475f, 0.4f, 1.1f, 0.55f, 0, 1f }, // BridgeSeed
            new float[] { 0f, 0.12f, 0f, 1f, 0.24f, 1f, 0, 1f, 0f, 0.77f, 0f, 0.52f, 1.06f, 0.52f, 0, 1f, 0f, 2f, 0f, 0.72f, 1f, 0.6f, 2, 1f, -0.59f, 1.95f, 0f, 0.1f, 1.1f, 0.1f, 1, 1f, 0.59f, 1.95f, 0f, 0.1f, 1.1f, 0.1f, 1, 1f }, // Prism
            new float[] { -0.9f, 0.45f, 0f, 0.4f, 0.9f, 0.6f, 0, 1f, 0.9f, 0.45f, 0f, 0.4f, 0.9f, 0.6f, 0, 1f, 0f, 1.65f, -0.02f, 3f, 1.4f, 0.36f, 0, 0.55f, 0f, 1.65f, 0.23f, 1f, 0.9f, 0.14f, 1, 1f }, // BeamLock
            new float[] { 0f, 0.2f, 0.25f, 3.3f, 0.4f, 0.5f, 0, 1f, 0f, 2.425f, 0.07f, 2.56f, 4.05f, 0.14f, 0, 0.5f, 0f, 2.35f, 0.17f, 2.1f, 3.7f, 0.06f, 2, 0.5f }, // MirrorStair
            new float[] { 0f, 1.25f, 0f, 2.2f, 2.5f, 2.2f, 2, 0.75f, 0f, 0.11f, 0f, 2.6f, 0.22f, 2.6f, 0, 1f, 0f, 2.94f, 0f, 1.2f, 0.88f, 1.2f, 2, 0.1f, 1.37f, 1.36f, 0f, 0.34f, 2.28f, 0.2f, 1, 0.5f }, // LightCage
            new float[] { 0f, 0.15f, 0f, 1.4f, 0.3f, 0.9f, 0, 1f, 0f, 1.45f, 0f, 1.1f, 1f, 0.4f, 0, 1.9f, 0f, 1.95f, 0.4f, 0.5f, 0.5f, 0.3f, 2, 1f, 0f, 2.475f, 0f, 2.1f, 1.05f, 0.4f, 0, 0.5f }, // WheelLock
            new float[] { 0f, 0.16f, 0f, 1f, 0.32f, 1f, 0, 1f, 0.07f, 0.83f, 0f, 0.66f, 1.14f, 0.52f, 2, 0.15f, -0.315f, 0.43f, 0.225f, 0.27f, 0.38f, 0.35f, 2, 0.15f, 0.35f, 0.48f, 0.125f, 0.3f, 0.48f, 0.35f, 2, 0.15f }, // Node
            new float[] { 0f, 0.2f, 0f, 1.6f, 0.4f, 0.9f, 0, 1f, 0f, 1.625f, 0f, 0.96f, 2.45f, 0.34f, 0, 0.6f, 0f, 1.275f, 0.19f, 0.52f, 1.15f, 0.04f, 2, 1f }, // Stele
            new float[] { 0f, 0.475f, 0f, 0.72f, 0.95f, 0.72f, 0, 0.6f, 0f, 1.125f, 0f, 0.2f, 0.35f, 0.2f, 2, 0.2f }, // Breakable
            new float[] { 0f, 0.38f, 0f, 1.4f, 0.56f, 0.88f, 0, 1f, 0f, 0.855f, 0f, 1.32f, 0.39f, 0.8f, 0, 0.55f, 0f, 0.22f, 0.51f, 0.6f, 0.24f, 0.22f, 0, 1f, 0f, 1.15f, 0f, 0.6f, 0.2f, 0.6f, 2, 0.8f }, // EchoChest
        };
        /// <summary>Boxes that block the way while open: centre and size, six numbers each.</summary>
        private static readonly float[][] SolidOpen =
        {
            new float[] { -1.79f, 1.8f, 0f, 0.58f, 3.6f, 0.8f, 1.79f, 1.8f, 0f, 0.58f, 3.6f, 0.8f, 0f, 4.1f, 0f, 4.6f, 1f, 0.92f }, // GlassDoor
            new float[] { 0f, 0.75f, 0f, 1f, 1.5f, 1f }, // ColdBrazier
            new float[] {  }, // IcePlug
            new float[] {  }, // ThornHedge
            new float[] { 0f, 1.05f, 0f, 1.6f, 2.1f, 0.84f }, // WaxSeal
            new float[] { 0f, 0.675f, 0f, 4f, 0.35f, 4f }, // DeadLift
            new float[] { -2.085f, 2.1f, 0f, 0.73f, 4.2f, 0.84f, 2.085f, 2.1f, 0f, 0.73f, 4.2f, 0.84f, 0f, 4.475f, 0f, 5.4f, 0.55f, 1f }, // DeadGate
            new float[] { 0f, 0.4f, 0f, 1.24f, 0.8f, 1.24f, 0f, 3.25f, 0f, 0.3f, 4.9f, 0.3f }, // DeadBeacon
            new float[] { -2.2f, 0.725f, 0f, 0.52f, 1.45f, 0.52f, 0f, 0.95f, 0f, 0.52f, 1.9f, 0.52f, 2.2f, 0.725f, 0f, 0.52f, 1.45f, 0.52f }, // ChainPosts
            new float[] { 0.919f, 0.225f, 0.919f, 0.9f, 0.45f, 0.9f, -0.919f, 0.225f, 0.919f, 0.9f, 0.45f, 0.9f, -0.919f, 0.225f, -0.919f, 0.9f, 0.45f, 0.9f, 0.919f, 0.225f, -0.919f, 0.9f, 0.45f, 0.9f }, // DeadPump
            new float[] { -2.35f, 2.1f, 0f, 0.7f, 4.2f, 0.96f, 2.35f, 1.3f, 0f, 0.7f, 2.6f, 0.96f }, // CrackedWall
            new float[] { 0f, -0.3f, 0f, 5f, 0.6f, 5f }, // PullSlab
            new float[] { -2.425f, 0.6f, 0f, 0.85f, 1.2f, 1.1f, 2.425f, 0.6f, 0f, 0.85f, 1.2f, 1.1f, 0f, 0.3f, 4.3f, 3.2f, 0.6f, 1.2f, 0f, 0.725f, 3.23f, 3.2f, 1.15f, 1.2f, 0f, 1.425f, 2.16f, 3.2f, 1.15f, 1.2f, 0f, 2.125f, 1.09f, 3.2f, 1.15f, 1.2f, 0f, 2.825f, 0.02f, 3.2f, 1.15f, 1.2f, 0f, 3.525f, -1.05f, 3.2f, 1.15f, 1.2f, 0f, 4.225f, -2.12f, 3.2f, 1.15f, 1.2f, 0f, 4.925f, -3.19f, 3.2f, 1.15f, 1.2f, 0f, 5.625f, -4.26f, 3.2f, 1.15f, 1.2f }, // Keystone
            new float[] {  }, // HollowBoulder
            new float[] { 0f, 0.68f, 0.7f, 0.92f, 1.36f, 1.4f }, // AnchorRing
            new float[] { 0f, -0.3f, -0.65f, 2.7f, 0.6f, 1.3f, 0f, -0.07f, 6f, 2.4f, 0.14f, 12f, -1.15f, 0.425f, -0.475f, 0.4f, 0.85f, 0.55f, 1.15f, 0.425f, -0.475f, 0.4f, 0.85f, 0.55f }, // BridgeSeed
            new float[] { 0f, 0.65f, 0f, 1.04f, 1.3f, 1.04f, 0f, 2.05f, 0f, 1.2f, 1.5f, 0.9f }, // Prism
            new float[] { 0f, 1.215f, 0f, 2.8f, 2.43f, 0.6f }, // BeamLock
            new float[] { 1.88f, 0.2f, 0.75f, 0.56f, 0.4f, 1.5f, 2.33f, 0.6f, 0.75f, 0.56f, 0.4f, 1.5f, 2.78f, 1f, 0.75f, 0.56f, 0.4f, 1.5f, 3.23f, 1.4f, 0.75f, 0.56f, 0.4f, 1.5f, 3.68f, 1.8f, 0.75f, 0.56f, 0.4f, 1.5f, 4.13f, 2.2f, 0.75f, 0.56f, 0.4f, 1.5f, 4.58f, 2.6f, 0.75f, 0.56f, 0.4f, 1.5f, 5.03f, 3f, 0.75f, 0.56f, 0.4f, 1.5f, 5.48f, 3.4f, 0.75f, 0.56f, 0.4f, 1.5f, 5.93f, 3.8f, 0.75f, 0.56f, 0.4f, 1.5f, 6.38f, 4.2f, 0.75f, 0.56f, 0.4f, 1.5f, 6.83f, 4.6f, 0.75f, 0.56f, 0.4f, 1.5f, 7.28f, 5f, 0.75f, 0.56f, 0.4f, 1.5f, 7.73f, 5.4f, 0.75f, 0.56f, 0.4f, 1.5f, 8.18f, 5.8f, 0.75f, 0.56f, 0.4f, 1.5f, 8.63f, 6.2f, 0.75f, 0.56f, 0.4f, 1.5f, 9.08f, 6.6f, 0.75f, 0.56f, 0.4f, 1.5f, 9.53f, 7f, 0.75f, 0.56f, 0.4f, 1.5f, 9.98f, 7.4f, 0.75f, 0.56f, 0.4f, 1.5f, 10.43f, 7.8f, 0.75f, 0.56f, 0.4f, 1.5f, 10.88f, 8.2f, 0.75f, 0.56f, 0.4f, 1.5f, 11.33f, 8.6f, 0.75f, 0.56f, 0.4f, 1.5f, 0f, 0.2f, 0.25f, 3.3f, 0.4f, 0.5f, 0f, 2.4f, 0.13f, 2.56f, 4f, 0.26f }, // MirrorStair
            new float[] { 0f, 0.11f, 0f, 2.6f, 0.22f, 2.6f }, // LightCage
            new float[] { 0f, 0.15f, 0f, 1.4f, 0.3f, 0.9f, 0f, 1.95f, 0.03f, 2.1f, 2.1f, 0.66f }, // WheelLock
            new float[] { 0f, 0.175f, 0f, 0.9f, 0.35f, 0.9f }, // Node
            new float[] { 0f, 1.425f, 0f, 1.24f, 2.85f, 0.68f }, // Stele
            new float[] {  }, // Breakable
            new float[] { 0f, 0.5f, 0f, 1.4f, 1f, 0.88f }, // EchoChest
        };
        /// <summary>Boxes of the far shape while open: centre, size, colour (0 stone, 1 brass, 2 key crystal, 3 pale glass) and how much the top narrows.</summary>
        private static readonly float[][] FarOpen =
        {
            new float[] { -1.79f, 1.8f, 0f, 0.58f, 3.6f, 0.8f, 0, 1f, 1.79f, 1.8f, 0f, 0.58f, 3.6f, 0.8f, 0, 1f, 0f, 4.45f, 0f, 4.6f, 1.7f, 0.92f, 0, 0.15f, 0f, 5.95f, 0f, 1f, 1.5f, 0.6f, 2, 0.1f }, // GlassDoor
            new float[] { 0f, 0.15f, 0f, 1f, 0.3f, 1f, 0, 1f, 0f, 0.65f, 0f, 0.34f, 0.7f, 0.34f, 0, 1f, 0f, 1.25f, 0f, 1.2f, 0.5f, 1.2f, 1, 1f, 0f, 2f, 0f, 0.8f, 1.2f, 0.8f, 2, 0.1f }, // ColdBrazier
            new float[] { 0f, 0.07f, 0f, 3.4f, 0.14f, 3.4f, 0, 1f, 1.3f, 0.725f, 1.3f, 0.5f, 1.25f, 0.5f, 2, 0.1f, -1.3f, 0.725f, -1.3f, 0.5f, 1.25f, 0.5f, 2, 0.1f }, // IcePlug
            new float[] { 0f, 0.1f, 0f, 4.2f, 0.2f, 1.1f, 0, 1f, -2.05f, 0.525f, 0f, 0.4f, 0.65f, 0.4f, 2, 0.1f, 2.05f, 0.525f, 0f, 0.4f, 0.65f, 0.4f, 2, 0.1f, 0f, 0.375f, 0f, 3.8f, 0.35f, 0.4f, 1, 1f }, // ThornHedge
            new float[] { 0f, 1f, 0f, 1.6f, 2f, 0.84f, 0, 1f, 0f, 2.3f, -0.01f, 1.72f, 0.6f, 0.82f, 0, 0.05f, 0f, 0.65f, 0.38f, 0.6f, 0.3f, 0.16f, 2, 1f }, // WaxSeal
            new float[] { 0f, 0.675f, 0f, 4f, 0.35f, 4f, 0, 1f, 1.8f, 1.775f, 1.8f, 0.32f, 2.85f, 0.32f, 0, 0.7f, -1.8f, 1.775f, 1.8f, 0.32f, 2.85f, 0.32f, 0, 0.7f, 1.8f, 1.775f, -1.8f, 0.32f, 2.85f, 0.32f, 0, 0.7f, -1.8f, 1.775f, -1.8f, 0.32f, 2.85f, 0.32f, 0, 0.7f }, // DeadLift
            new float[] { -2.085f, 2.1f, 0f, 0.73f, 4.2f, 0.84f, 0, 1f, 2.085f, 2.1f, 0f, 0.73f, 4.2f, 0.84f, 0, 1f, 0f, 4.475f, 0f, 5.4f, 0.55f, 1f, 0, 1f, 0f, 4.75f, 0f, 3.2f, 3.7f, 0.1f, 1, 1f, 0f, 5.975f, 0f, 0.5f, 1.15f, 0.5f, 2, 0.2f }, // DeadGate
            new float[] { 0f, 0.425f, 0f, 1.5f, 0.85f, 1.5f, 0, 1f, 0f, 2.775f, 0f, 0.76f, 3.85f, 0.76f, 0, 0.62f, 0f, 6.1f, 0f, 1f, 1.6f, 1f, 0, 0.2f, 0f, 5.3f, 0f, 0.44f, 1.2f, 0.44f, 2, 0.4f, 0f, 5.46f, 0f, 6.4f, 0.2f, 0.14f, 2, 1f }, // DeadBeacon
            new float[] { -2.2f, 0.725f, 0f, 0.44f, 1.45f, 0.44f, 0, 1f, 0f, 0.95f, 0f, 0.44f, 1.9f, 0.44f, 0, 1f, 2.2f, 0.725f, 0f, 0.44f, 1.45f, 0.44f, 0, 1f, 0f, 2.4f, 0f, 0.2f, 1f, 0.2f, 2, 0.3f, 2.2f, 1.95f, 0f, 0.2f, 1f, 0.2f, 2, 0.3f }, // ChainPosts
            new float[] { 0f, 0.225f, 0f, 3f, 0.45f, 3f, 0, 1f, 0f, 2.5f, 0f, 3.2f, 0.16f, 0.16f, 1, 1f, 0f, 1.475f, 0f, 0.18f, 2.05f, 0.18f, 1, 1f, 0f, 3.275f, 0f, 0.5f, 1.15f, 0.5f, 2, 0.2f }, // DeadPump
            new float[] { -2.35f, 2.1f, 0f, 0.7f, 4.2f, 0.96f, 0, 1f, 2.35f, 1.3f, 0f, 0.7f, 2.6f, 0.96f, 0, 1f, 0f, 0.15f, -1.6f, 3.6f, 0.3f, 2f, 0, 1f, -2.35f, 4.575f, 0f, 0.4f, 0.75f, 0.4f, 2, 1f }, // CrackedWall
            new float[] { 0f, -0.3f, 0f, 5f, 0.6f, 5f, 0, 1f, 0f, -1.25f, 0f, 0.9f, 1.3f, 0.9f, 2, 0.45f, -1.3f, -1.375f, 0f, 0.6f, 0.45f, 5.4f, 0, 1f, 1.3f, -1.375f, 0f, 0.6f, 0.45f, 5.4f, 0, 1f, 0f, -0.17f, 2.66f, 0.8f, 0.86f, 0.2f, 2, 1f }, // PullSlab
            new float[] { -2.425f, 0.6f, 0f, 0.85f, 1.2f, 1.1f, 0, 1f, 2.425f, 0.6f, 0f, 0.85f, 1.2f, 1.1f, 0, 1f, 0f, 0.7f, 3.2f, 3.2f, 1.4f, 3.2f, 0, 1f, 0f, 1.75f, 0f, 3.2f, 3.5f, 3.2f, 0, 1f, 0f, 2.8f, -3.2f, 3.2f, 5.6f, 3.2f, 0, 1f }, // Keystone
            new float[] { 1.433f, 0.25f, 0.443f, 0.9f, 0.5f, 0.8f, 0, 1f, -1.106f, 0.25f, 1.013f, 0.9f, 0.5f, 0.8f, 0, 1f, -0.316f, 0.25f, -1.466f, 0.9f, 0.5f, 0.8f, 0, 1f }, // HollowBoulder
            new float[] { 0f, 0.68f, 0.7f, 0.92f, 1.36f, 1.4f, 0, 1f, 0f, 1f, 0.1f, 1.24f, 2f, 0.2f, 0, 1f, 0f, 0f, 1.12f, 1.44f, 1.44f, 0.2f, 1, 1f, 0f, 1.19f, 1.4f, 0.4f, 0.34f, 0.2f, 2, 1f, 0f, 1.63f, 0.7f, 0.6f, 0.54f, 1f, 0, 0.8f }, // AnchorRing
            new float[] { 0f, -0.3f, -0.65f, 2.7f, 0.6f, 1.3f, 0, 1f, 0f, -0.07f, 6f, 2.4f, 0.14f, 12f, 2, 1f, 0f, 0.775f, -0.55f, 1.8f, 0.45f, 1.5f, 2, 0.6f, 1.15f, 0.55f, -0.475f, 0.4f, 1.1f, 0.55f, 0, 1f, -1.15f, 0.55f, -0.475f, 0.4f, 1.1f, 0.55f, 0, 1f }, // BridgeSeed
            new float[] { 0f, 0.12f, 0f, 1f, 0.24f, 1f, 0, 1f, 0f, 0.77f, 0f, 0.52f, 1.06f, 0.52f, 0, 1f, 0f, 2f, 0f, 0.72f, 1f, 0.6f, 2, 1f, -0.59f, 1.95f, 0f, 0.1f, 1.1f, 0.1f, 1, 1f, 0.59f, 1.95f, 0f, 0.1f, 1.1f, 0.1f, 1, 1f }, // Prism
            new float[] { -0.9f, 0.45f, 0f, 0.4f, 0.9f, 0.6f, 0, 1f, 0.9f, 0.45f, 0f, 0.4f, 0.9f, 0.6f, 0, 1f, 0f, 1.65f, -0.02f, 3f, 1.4f, 0.36f, 0, 0.55f, 0f, 1.65f, 0.25f, 0.84f, 0.8f, 0.18f, 2, 1f }, // BeamLock
            new float[] { 0f, 0.2f, 0.25f, 3.3f, 0.4f, 0.5f, 0, 1f, 0f, 2.425f, 0.07f, 2.56f, 4.05f, 0.14f, 0, 0.5f, 0f, 2.35f, 0.17f, 2.1f, 3.7f, 0.06f, 2, 0.5f, 4.1f, 2.4f, 0.75f, 5f, 4.4f, 1.5f, 2, 1f, 9.1f, 6.8f, 0.75f, 5f, 4.4f, 1.5f, 2, 1f }, // MirrorStair
            new float[] { 0f, 0.11f, 0f, 2.6f, 0.22f, 2.6f, 0, 1f, 0f, 0.36f, 0f, 2.36f, 0.28f, 2.36f, 2, 1f, 1.37f, 1.36f, 0f, 0.34f, 2.28f, 0.2f, 1, 0.5f }, // LightCage
            new float[] { 0f, 0.15f, 0f, 1.4f, 0.3f, 0.9f, 0, 1f, 0f, 1.45f, 0f, 1.1f, 1f, 0.4f, 0, 1.9f, 0f, 1.95f, 0.4f, 0.5f, 0.5f, 0.3f, 2, 1f, 0f, 2.475f, 0f, 2.1f, 1.05f, 0.4f, 0, 0.5f }, // WheelLock
            new float[] { 0f, 0.16f, 0f, 1f, 0.32f, 1f, 0, 1f }, // Node
            new float[] { 0f, 0.2f, 0f, 1.6f, 0.4f, 0.9f, 0, 1f, 0f, 1.625f, 0f, 0.96f, 2.45f, 0.34f, 0, 0.6f, 0f, 1.275f, 0.19f, 0.52f, 1.15f, 0.04f, 2, 1f }, // Stele
            new float[] { 0f, 0.075f, 0f, 1f, 0.15f, 1f, 0, 1f }, // Breakable
            new float[] { 0f, 0.38f, 0f, 1.4f, 0.56f, 0.88f, 0, 1f, 0f, 1f, -0.63f, 1.4f, 1f, 0.38f, 0, 1f, 0f, 0.22f, 0.51f, 0.6f, 0.24f, 0.22f, 0, 1f, 0f, 1.05f, 0f, 1.5f, 1.1f, 0.12f, 2, 1f }, // EchoChest
        };
    }
}
