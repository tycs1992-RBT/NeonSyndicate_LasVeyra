using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The look table rows of the art banks: the Gothic Realm blocks (g_), the Ascension H2 stone modules (h2_), the Visual
    /// Rebirth 04A kit (a_), the inhabited rooms (r_), the snow lands, the Veil and the Underheart. Each bank asks through
    /// LookMats.Bank, so one table decides what stone, slate, bronze or timber looks like everywhere.
    /// </summary>
    public static partial class LookMats
    {
        public const string CrystalShaderName = "NeonSyndicate/Look Crystal";
        public const string FoliageShaderName = "NeonSyndicate/Look Foliage";
        public const string WaterShaderName = "NeonSyndicate/Look Water";
        private static Shader _crystal, _foliage, _water;

        private static void ResetPartStatics()
        {
            _crystal = null;
            _foliage = null;
            _water = null;
        }

        /// <summary>The material of an art bank role (prefix g_, h2_, a_ or r_), tinted, or null when the bank keeps its own.</summary>
        public static Material Bank(string key, Color? tint = null)
        {
            if (!On) return null;
            LookRow row = Row(key);
            if (row != null) return Make("Look " + key, row, tint);
            Material m = Special(key);
            if (m != null && tint.HasValue && m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", m.GetColor("_BaseColor") * tint.Value);
            return m;
        }

        private static void AddBankRows(Dictionary<string, LookRow> t)
        {
            // Gothic Realm blocks: the stone every Heart street is built from.
            t["g_stone"] = new LookRow { Map = "StoneAshlar", Tile = 3.2f, Desat = 0.62f, Tint = C(0.90f, 0.90f, 0.94f), Bump = 1.35f, Smooth = 0.7f, Grime = 0.7f, Moss = 0.75f };
            t["g_paving"] = new LookRow { Map = "PavingSlabs", Tile = 2.6f, Tint = C(0.88f, 0.88f, 0.92f), Bump = 1.3f, Smooth = 0.85f, Grime = 0.4f, Moss = 0.55f, Wet = 1f, Puddle = 0.75f };
            t["g_metal"] = new LookRow { Map = "MetalPlate2", Tile = 1.8f, Desat = 1f, Tint = C(1.35f, 1.12f, 0.92f), Metal = 0.8f, Smooth = 0.9f, SmoothAdd = 0.06f, Grime = 0.5f, Moss = 0.05f };
            t["g_timber"] = new LookRow { Map = "WoodPlanks", Tile = 1.8f, Tint = C(0.86f, 0.78f, 0.70f), Smooth = 0.75f, Grime = 0.4f, Moss = 0.3f };
            // Ascension modules: arches, buttresses, vaults and columns are carved from the same quarry.
            t["h2_masonry"] = new LookRow { Map = "StoneCastle", Tile = 2.6f, Desat = 0.55f, Tint = C(1.02f, 1.0f, 1.0f), Bump = 1.4f, Smooth = 0.7f, Grime = 0.75f, Moss = 0.85f };
            t["h2_basalt"] = new LookRow { Map = "RockCliff", Tile = 3.6f, Desat = 0.75f, Tint = C(0.66f, 0.70f, 0.74f), Bump = 1.5f, Smooth = 0.75f, Grime = 0.3f, Moss = 0.9f };
            t["h2_slate"] = new LookRow { Map = "RoofSlate", Tile = 3.0f, Tint = C(0.80f, 0.84f, 0.95f), Bump = 1.4f, Smooth = 1f, Grime = 0.6f, Moss = 0.9f, Wet = 1f };
            t["h2_iron"] = new LookRow { Map = "MetalPlate2", Tile = 1.6f, Desat = 1f, Tint = G(0.95f), Metal = 0.85f, Smooth = 0.9f, SmoothAdd = 0.04f, Grime = 0.45f, Moss = 0.03f };
            t["h2_root"] = new LookRow { Map = "Bark", Tile = 1.8f, Tint = C(0.92f, 0.88f, 0.84f), Bump = 1.6f, Smooth = 0.5f, Grime = 0.2f, Moss = 1.1f };
            // Visual Rebirth kit.
            t["a_stone"] = new LookRow { Map = "StoneRough", Tile = 3.0f, Desat = 0.35f, Tint = C(0.94f, 0.94f, 0.96f), Bump = 1.35f, Smooth = 0.7f, Grime = 0.65f, Moss = 0.7f };
            t["a_trim"] = new LookRow { Map = "StoneTrim", Tile = 2.0f, Desat = 0.45f, Tint = C(0.78f, 0.78f, 0.80f), Bump = 1.2f, Smooth = 0.7f, Grime = 0.7f, Moss = 0.6f };
            t["a_roof"] = new LookRow { Map = "RoofSlate", Tile = 3.0f, Tint = C(0.78f, 0.82f, 0.92f), Bump = 1.4f, Smooth = 1f, Grime = 0.6f, Moss = 0.9f, Wet = 1f };
            t["a_metal"] = new LookRow { Map = "MetalPlate2", Tile = 1.8f, Desat = 1f, Tint = C(1.45f, 1.35f, 1.25f), Metal = 0.8f, Smooth = 0.9f, SmoothAdd = 0.06f, Grime = 0.5f, Moss = 0.04f };
            t["a_gilt"] = new LookRow { Map = "MetalPlate2", Tile = 1.4f, Desat = 1f, Tint = C(3.3f, 2.45f, 1.25f), Metal = 0.95f, Smooth = 1.0f, SmoothAdd = 0.12f, Grime = 0.45f, Moss = 0f };
            t["a_bark"] = new LookRow { Map = "Bark", Tile = 1.4f, Tint = C(0.88f, 0.86f, 0.82f), Bump = 1.6f, Smooth = 0.4f, Grime = 0.2f, Moss = 0.8f };
            t["a_paving"] = new LookRow { Map = "PavingLarge", Tile = 3.2f, Tint = C(0.84f, 0.84f, 0.86f), Bump = 1.25f, Smooth = 0.85f, Grime = 0.45f, Moss = 0.55f, Wet = 1f, Puddle = 0.75f };
            t["a_soil"] = new LookRow { Map = "Soil", Tile = 1.8f, Tint = C(0.92f, 0.90f, 0.86f), Vary = true, Bump = 1.3f, Smooth = 0.5f, Grime = 0.1f, Moss = 0.7f, Wet = 1f, Map2 = "ForestFloor", Tile2 = 3.1f, BlendSize = 8f };
            t["a_cloth"] = new LookRow { Map = "Linen", Tile = 0.6f, Desat = 1f, Tint = G(1.45f), Smooth = 0.5f, Grime = 0.35f, Moss = 0f, Snow = 0.2f, Wet = 0.6f };
            // Citadels, strongholds and keeps: heavier blocks, carved trim, woven banners.
            t["c_stone"] = new LookRow { Map = "StoneRough", Tile = 3.2f, Desat = 0.6f, Bump = 1.5f, Smooth = 0.7f, Grime = 0.7f, Moss = 0.55f };
            t["c_trim"] = new LookRow { Map = "StoneTrim", Tile = 2.0f, Desat = 0.6f, Bump = 1.2f, Smooth = 0.75f, Grime = 0.65f, Moss = 0.45f };
            t["c_floor"] = new LookRow { Map = "PavingSlabs", Tile = 2.6f, Desat = 0.5f, Bump = 1.3f, Smooth = 0.85f, Grime = 0.45f, Moss = 0.4f, Wet = 1f, Puddle = 0.6f };
            t["c_cloth"] = new LookRow { Map = "Linen", Tile = 0.6f, Desat = 1f, Smooth = 0.5f, Grime = 0.35f, Moss = 0f, Snow = 0.2f, Wet = 0.6f };
            t["c_gilt"] = new LookRow { Map = "MetalPlate2", Tile = 1.4f, Desat = 1f, Metal = 0.9f, Smooth = 1f, SmoothAdd = 0.1f, Grime = 0.45f, Moss = 0f };
            t["c_bark"] = new LookRow { Map = "Bark", Tile = 1.4f, Bump = 1.6f, Smooth = 0.4f, Grime = 0.2f, Moss = 0.8f };
            // The older crystal city kit (sandstone, basalt, bronze, glazed roofs).
            t["d_sandstone"] = new LookRow { Map = "StoneAshlar", Tile = 3.2f, Desat = 0.35f, Bump = 1.35f, Smooth = 0.7f, Grime = 0.65f, Moss = 0.55f };
            t["d_basalt"] = new LookRow { Map = "StoneRough", Tile = 3.0f, Desat = 0.8f, Bump = 1.35f, Smooth = 0.8f, Grime = 0.6f, Moss = 0.45f };
            t["d_promenade"] = new LookRow { Map = "PavingLarge", Tile = 3.2f, Desat = 0.5f, Bump = 1.25f, Smooth = 0.9f, Grime = 0.45f, Moss = 0.5f, Wet = 1f, Puddle = 0.75f };
            t["d_bronze"] = new LookRow { Map = "MetalPlate2", Tile = 1.6f, Desat = 1f, Metal = 0.85f, Smooth = 0.95f, SmoothAdd = 0.06f, Grime = 0.5f, Moss = 0.04f };
            t["d_ceramic"] = new LookRow { Map = "RoofSlate", Tile = 3.0f, Desat = 0.8f, Bump = 1.4f, Smooth = 1.1f, SmoothAdd = 0.08f, Grime = 0.55f, Moss = 0.75f, Wet = 1f };
            t["d_bark"] = new LookRow { Map = "Bark", Tile = 1.4f, Bump = 1.6f, Smooth = 0.4f, Grime = 0.2f, Moss = 0.8f };
            t["d_fabric"] = new LookRow { Map = "Linen", Tile = 0.6f, Desat = 1f, Smooth = 0.5f, Grime = 0.3f, Moss = 0f, Snow = 0.2f, Wet = 0.6f };
            // Imported Blender modules of the live world, in the palette of the place they stand in.
            t["lw_stone"] = new LookRow { Map = "StoneCastle", Tile = 2.6f, Desat = 0.45f, Bump = 1.4f, Smooth = 0.7f, Grime = 0.75f, Moss = 0.85f };
            t["lw_trim"] = new LookRow { Map = "StoneTrim", Tile = 2.0f, Desat = 0.95f, Bump = 1.2f, Smooth = 0.7f, Grime = 0.7f, Moss = 0.6f };
            t["lw_bark"] = new LookRow { Map = "Bark", Tile = 1.8f, Bump = 1.6f, Smooth = 0.45f, Grime = 0.2f, Moss = 1.0f };
            t["lw_metal"] = new LookRow { Map = "MetalPlate2", Tile = 1.6f, Desat = 1f, Metal = 0.85f, Smooth = 0.95f, SmoothAdd = 0.05f, Grime = 0.45f, Moss = 0.03f };
            // The wilds.
            t["w_adobe"] = new LookRow { Map = "PlasterOld", Tile = 2.4f, Desat = 0.6f, Bump = 1.3f, Smooth = 0.4f, Grime = 0.6f, Moss = 0.1f };
            t["w_stone"] = new LookRow { Map = "StoneRough", Tile = 3.0f, Desat = 0.35f, Bump = 1.5f, Smooth = 0.6f, Grime = 0.5f, Moss = 0.5f };
            t["w_rust"] = new LookRow { Map = "MetalRust", Tile = 1.6f, Bump = 1.3f, Metal = 0.35f, Smooth = 0.7f, Grime = 0.5f, Moss = 0.1f };
            t["w_cloth"] = new LookRow { Map = "Linen", Tile = 0.6f, Desat = 1f, Smooth = 0.4f, Grime = 0.5f, Moss = 0f };
            t["w_bone"] = new LookRow { Map = "StoneTrim", Tile = 1.6f, Desat = 0.6f, Bump = 0.8f, Smooth = 0.9f, Grime = 0.45f, Moss = 0.2f };
            t["w_salt"] = new LookRow { Map = "Snow", Tile = 2.4f, Desat = 1f, Smooth = 0.7f, Grime = 0f, Moss = 0f, Dust = 0.4f, Cracked = 1.4f };
            t["w_redrock"] = new LookRow { Map = "RockCliff", Tile = 5.0f, Bump = 1.6f, Smooth = 0.5f, Grime = 0.15f, Moss = 0.15f, Dust = 0.9f, Vary = true, Strata = 1f };
            t["w_palerock"] = new LookRow { Map = "RockCliff", Tile = 5.0f, Desat = 0.3f, Bump = 1.6f, Smooth = 0.5f, Grime = 0.15f, Moss = 0.3f, Dust = 0.9f, Vary = true, Strata = 1f };
            t["w_darkrock"] = new LookRow { Map = "RockCliff", Tile = 4.4f, Desat = 0.8f, Bump = 1.6f, Smooth = 0.9f, Grime = 0.2f, Moss = 0.3f, Dust = 0.7f, Vary = true, Strata = 1f };
            t["w_redearth"] = new LookRow { Map = "RedEarth", Tile = 2.6f, Vary = true, Bump = 1.3f, Smooth = 0.4f, Grime = 0f, Moss = 0.05f, Dust = 0.3f, Wet = 0.9f, Puddle = 0.3f, Map2 = "RockDry", Tile2 = 3.4f, Tint2 = C(0.62f, 0.42f, 0.32f), BlendSize = 20f, BlendBias = -0.2f, Ripple = 0.5f, Cracked = 0.36f };
            t["w_dune"] = new LookRow { Map = "Sand", Tile = 2.2f, Vary = true, Bump = 1.4f, Smooth = 0.4f, Grime = 0f, Moss = 0f, Dust = 0.2f, Wet = 0.6f, Ripple = 1f };
            t["w_glasssand"] = new LookRow { Map = "SandGravel", Tile = 2.6f, Desat = 0.7f, Vary = true, Bump = 1.2f, Smooth = 0.8f, SmoothAdd = 0.06f, Grime = 0f, Moss = 0.05f, Dust = 0.2f, Wet = 0.8f, Puddle = 0.3f, Ripple = 0.75f, Cracked = 0.20f };
            t["w_dryturf"] = new LookRow { Map = "GrassSparse", Tile = 2.4f, Vary = true, Tint = C(1.32f, 1.38f, 1.55f), Bump = 1.2f, Smooth = 0.35f, Grime = 0f, Moss = 0.15f, Dust = 0.5f, Map2 = "SandGravel", Tile2 = 2.6f, Tint2 = C(0.80f, 0.78f, 0.72f), BlendSize = 10f, BlendBias = 0.02f };
            // Rooms people live in: clean, dry and unmossed.
            t["r_timber"] = new LookRow { Map = "WoodPlanks", Tile = 1.8f, Tint = C(1.05f, 0.95f, 0.84f), Smooth = 0.9f, Grime = 0.2f, Moss = 0f, Dust = 0f, Snow = 0f, Wet = 0f };
            t["r_linen"] = new LookRow { Map = "Linen", Tile = 0.5f, Desat = 1f, Tint = C(1.36f, 1.30f, 1.14f), Smooth = 0.4f, Grime = 0.1f, Moss = 0f, Dust = 0f, Snow = 0f, Wet = 0f };
            t["r_plaster"] = new LookRow { Map = "Plaster", Tile = 3f, Desat = 0.5f, Tint = C(1.30f, 1.30f, 1.24f), Smooth = 0.6f, Grime = 0.12f, Moss = 0f, Dust = 0f, Snow = 0f, Wet = 0f };
            // Snow lands.
            t["snow"] = new LookRow { Map = "Snow", Tile = 2.4f, Tint = C(1.06f, 1.10f, 1.16f), Smooth = 0.6f, Vary = true, Bump = 1.1f, Macro = 0.35f, Grime = 0f, Moss = 0f, Dust = 0f, Snow = 1f, Wet = 0f, Ripple = 0.45f };
            t["snowpeak"] = new LookRow { Map = "Snow", Tile = 2.4f, Tint = C(1.06f, 1.10f, 1.16f), Smooth = 0.6f, Macro = 0.35f, Grime = 0f, Moss = 0f, Dust = 0f, Snow = 1f, Wet = 0f };
            t["snowthin"] = new LookRow { Map = "SandGravel", Tile = 2.6f, Desat = 0.5f, Tint = C(0.82f, 0.85f, 0.90f), Smooth = 0.4f, Vary = true, Bump = 1.2f, Grime = 0f, Moss = 0.1f, Dust = 0f, Snow = 1f, Wet = 0f, Map2 = "Snow", Tile2 = 2.4f, Tint2 = C(1.25f, 1.28f, 1.34f), BlendSize = 5f, BlendBias = 0.05f };
            t["frostrock"] = new LookRow { Map = "RockCliff", Tile = 4f, Desat = 0.8f, Tint = C(0.80f, 0.84f, 0.92f), Bump = 1.5f, Smooth = 0.7f, Grime = 0.15f, Moss = 0.2f, Snow = 1.2f };
            t["wardenstone"] = new LookRow { Map = "StoneRough", Tile = 3f, Desat = 0.7f, Tint = C(0.72f, 0.76f, 0.84f), Bump = 1.35f, Smooth = 0.7f, Grime = 0.5f, Moss = 0.1f, Snow = 1.2f };
            // The Veil and the Underheart.
            t["innerrock"] = new LookRow { Map = "RockCliff", Tile = 4f, Desat = 0.85f, Tint = C(0.56f, 0.42f, 0.62f), Bump = 1.6f, Smooth = 0.9f, Grime = 0.2f, Moss = 0f, Dust = 0f, Snow = 0f, Wet = 0f };
            t["uh_concrete"] = new LookRow { Map = "ConcreteWorn", Tile = 3.2f, Tint = G(1.25f), Smooth = 0.7f, Grime = 0.8f, Moss = 0f, Dust = 0f, Snow = 0f, Wet = 0f };
            t["uh_concretefloor"] = new LookRow { Map = "ConcreteWorn", Tile = 3.2f, Tint = G(1.05f), Smooth = 0.9f, Grime = 0.6f, Moss = 0f, Dust = 0f, Snow = 0f, Wet = 0f };
            t["uh_brick"] = new LookRow { Map = "BrickOld", Tile = 3f, Desat = 0.35f, Tint = C(0.95f, 0.92f, 0.90f), Bump = 1.3f, Smooth = 0.7f, Grime = 0.8f, Moss = 0f, Dust = 0f, Snow = 0f, Wet = 0f };
            t["uh_tile"] = new LookRow { Map = "StoneAshlar", Tile = 2.6f, Desat = 0.7f, Tint = G(1.15f), Smooth = 1.2f, SmoothAdd = 0.08f, Grime = 0.6f, Moss = 0f, Dust = 0f, Snow = 0f, Wet = 0f };
            t["uh_marble"] = new LookRow { Map = "StoneTrim", Tile = 2f, Desat = 0.4f, Tint = C(0.44f, 0.38f, 0.32f), Bump = 1.2f, Smooth = 1.1f, Grime = 0.35f, Moss = 0f, Dust = 0f, Snow = 0f, Wet = 0f };
            t["uh_soil"] = new LookRow { Map = "Soil", Tile = 1.8f, Vary = true, Bump = 1.3f, Smooth = 0.6f, Grime = 0f, Moss = 0f, Dust = 0f, Snow = 0f, Wet = 0f };
            t["uh_iron"] = new LookRow { Map = "MetalPlate2", Tile = 1.8f, Desat = 1f, Tint = G(0.95f), Metal = 0.8f, Smooth = 0.9f, SmoothAdd = 0.05f, Grime = 0.5f, Moss = 0f, Dust = 0f, Snow = 0f, Wet = 0f };
            t["uh_plate"] = new LookRow { Map = "MetalPlate", Tile = 0.9f, Desat = 0.9f, Tint = G(1.9f), Metal = 0.75f, Smooth = 1f, Grime = 0.5f, Moss = 0f, Dust = 0f, Snow = 0f, Wet = 0f };
            t["uh_copper"] = new LookRow { Map = "MetalPlate2", Tile = 1.4f, Desat = 1f, Tint = C(3.0f, 1.75f, 1.2f), Metal = 0.9f, Smooth = 1f, SmoothAdd = 0.08f, Grime = 0.5f, Moss = 0f, Dust = 0f, Snow = 0f, Wet = 0f };
            t["uh_rock0"] = new LookRow { Map = "RockCliff", Tile = 3.6f, Desat = 0.75f, Tint = C(0.62f, 0.58f, 0.58f), Bump = 1.7f, Smooth = 0.9f, SmoothAdd = 0.06f, Grime = 0.3f, Moss = 0f, Dust = 0f, Snow = 0f, Wet = 0f };
            t["uh_rock1"] = new LookRow { Map = "RockCliff", Tile = 3.6f, Desat = 0.35f, Tint = C(0.86f, 0.62f, 0.50f), Bump = 1.7f, Smooth = 0.8f, Grime = 0.3f, Moss = 0f, Dust = 0f, Snow = 0f, Wet = 0f };
            t["uh_rock2"] = new LookRow { Map = "RockCliff", Tile = 3.6f, Desat = 0.8f, Tint = C(0.60f, 0.70f, 0.74f), Bump = 1.7f, Smooth = 1f, SmoothAdd = 0.1f, Grime = 0.3f, Moss = 0.35f, Dust = 0f, Snow = 0f, Wet = 0f };
            t["uh_rock3"] = new LookRow { Map = "RockDry", Tile = 3.6f, Desat = 0.8f, Tint = C(0.86f, 0.86f, 0.90f), Bump = 1.4f, Smooth = 0.6f, Grime = 0.3f, Moss = 0f, Dust = 0f, Snow = 0f, Wet = 0f };
            t["uh_rock4"] = new LookRow { Map = "RockCliff", Tile = 3.6f, Desat = 0.5f, Tint = C(0.74f, 0.52f, 0.46f), Bump = 1.7f, Smooth = 0.9f, SmoothAdd = 0.05f, Grime = 0.3f, Moss = 0f, Dust = 0f, Snow = 0f, Wet = 0f };
            t["uh_ash"] = new LookRow { Map = "Sand", Tile = 2.2f, Desat = 1f, Tint = G(0.82f), Vary = true, Bump = 1.2f, Smooth = 0.4f, Grime = 0f, Moss = 0f, Dust = 0f, Snow = 0f, Wet = 0f };
            t["uh_terrazzo"] = new LookRow { Map = "PavingSlabs", Tile = 2.4f, Desat = 0.6f, Tint = G(0.95f), Smooth = 1.1f, Grime = 0.5f, Moss = 0f, Dust = 0f, Snow = 0f, Wet = 0f };
            t["uh_grating"] = new LookRow { Map = "MetalPlate", Tile = 1.1f, Desat = 1f, Tint = G(1.1f), Metal = 0.8f, Smooth = 1f, Bump = 1.3f, Grime = 0.5f, Moss = 0f, Dust = 0f, Snow = 0f, Wet = 0f };
            t["uh_rail"] = new LookRow { Map = "MetalPainted", Tile = 1.4f, Desat = 1f, Tint = C(1.7f, 1.05f, 0.24f), Metal = 0.35f, Smooth = 0.9f, Grime = 0.7f, Moss = 0f, Dust = 0f, Snow = 0f, Wet = 0f };
            t["uh_weave"] = new LookRow { Map = "Linen", Tile = 0.8f, Desat = 0.6f, Tint = C(0.40f, 0.15f, 0.11f), Bump = 1.3f, Smooth = 0.3f, Grime = 0.3f, Moss = 0f, Dust = 0f, Snow = 0f, Wet = 0f };
            t["uh_blackstone"] = new LookRow { Map = "StoneRough", Tile = 3f, Desat = 0.8f, Tint = C(0.46f, 0.46f, 0.52f), Bump = 1.35f, Smooth = 0.9f, Grime = 0.4f, Moss = 0f, Dust = 0f, Snow = 0f, Wet = 0f };
        }

        /// <summary>Families that need their own shader: crystals and leaves.</summary>
        private static Material Special(string key)
        {
            switch (key)
            {
                case "g_amethyst":
                case "h2_amethyst": return Crystal("Look amethyst", C(0.30f, 0.16f, 0.52f), C(0.07f, 0.03f, 0.18f), C(0.34f, 0.13f, 0.60f), 0.14f);
                case "g_teal":
                case "h2_azure": return Crystal("Look azure crystal", C(0.34f, 0.60f, 0.64f), C(0.05f, 0.16f, 0.20f), C(0.05f, 0.30f, 0.38f), 0.42f);
                case "innercrystal": return Heart(Crystal("Look veil crystal", C(0.36f, 0.12f, 0.46f), C(0.06f, 0.01f, 0.09f), C(0.80f, 0.22f, 1.0f), 0.1f), new Color(1.0f, 0.14f, 1.25f), new Color(1.6f, 0.5f, 1.8f), new Vector4(0.36f, 0.24f, 0.4f, 0.7f));
                case "innercrystalcrimson": return Heart(Crystal("Look veil crystal crimson", C(0.50f, 0.06f, 0.07f), C(0.12f, 0.006f, 0.014f), C(1.0f, 0.15f, 0.12f), 0.1f), new Color(1.7f, 0.28f, 0.06f), new Color(2.8f, 1.1f, 0.25f), new Vector4(0.24f, 0.27f, 0.8f, 1f));
                case "icecrystal": return Crystal("Look ice crystal", C(0.62f, 0.86f, 0.96f), C(0.16f, 0.36f, 0.50f), C(0.10f, 0.34f, 0.52f), 0.45f);
                case "glacierice": return Crystal("Look glacier ice", C(0.60f, 0.78f, 0.88f), C(0.14f, 0.32f, 0.44f), C(0.02f, 0.08f, 0.13f), 0.7f);
                case "wilds_quartz": return Crystal("Look wilds quartz", C(0.76f, 0.70f, 0.84f), C(0.30f, 0.23f, 0.40f), C(0.18f, 0.11f, 0.36f), 0.55f);
                case "uh_crystal0": return Cut(FamilyCrystal("ember"));
                case "uh_crystal1": return Cut(FamilyCrystal("storm"));
                case "uh_crystal2": return Cut(Crystal("Look gold crystal", C(0.62f, 0.38f, 0.08f), C(0.16f, 0.07f, 0.006f), C(1.10f, 0.56f, 0.09f), 0.1f));
                case "uh_crystal3": return Cut(FamilyCrystal("crimson"));
                case "uh_crystal4": return Cut(Crystal("Look hot crystal", C(0.95f, 0.66f, 0.34f), C(0.34f, 0.13f, 0.03f), C(2.4f, 1.25f, 0.42f), 0.1f));
                case "uh_crystal5": return Cut(Crystal("Look cooling crystal", C(0.32f, 0.58f, 0.90f), C(0.05f, 0.15f, 0.32f), C(0.12f, 0.46f, 1.0f), 0.3f));
                case "treeleaf": return Leaf("Look tree leaf", C(0.21f, 0.31f, 0.12f), C(0.55f, 0.72f, 0.20f), 0.25f);
                case "h2_leaf":
                case "a_leaf": return Leaf("Look kit leaf", C(0.22f, 0.33f, 0.14f), C(0.55f, 0.72f, 0.22f), 0.25f);
                case "palmleaf": return Leaf("Look palm leaf", C(0.24f, 0.36f, 0.14f), C(0.60f, 0.72f, 0.24f), 0.35f);
                case "palmdead": return Leaf("Look dead frond", C(0.44f, 0.35f, 0.22f), C(0.60f, 0.45f, 0.24f), 0.15f);
                case "pineneedles": return Leaf("Look pine needles", C(0.12f, 0.20f, 0.12f), C(0.28f, 0.42f, 0.18f), 0.2f);
                case "cactus": return Leaf("Look cactus", C(0.27f, 0.37f, 0.22f), C(0.10f, 0.14f, 0.05f), 0.3f);
                case "lakeice": return Crystal("Look lake ice", C(0.66f, 0.80f, 0.88f), C(0.20f, 0.36f, 0.46f), C(0.01f, 0.03f, 0.05f), 0.8f);
                // Canals, ponds and fountains: clear green river water. The Underheart pools carry a cold light of their own.
                case "water": return Water("Look water", new Vector4(0.30f, 0.43f, 0.33f, 1f), new Vector4(0.017f, 0.031f, 0.020f, 1f), Color.black, 0.70f);
                case "uh_water": return Water("Look cooled pool", new Vector4(0.42f, 0.74f, 0.80f, 1f), new Vector4(0.020f, 0.080f, 0.105f, 1f), new Color(0.010f, 0.050f, 0.075f), 0.45f);
                default: return null;
            }
        }

        /// <summary>The crystal surface at the scale of a shape made by code (the grown Blender crystals bring their own).</summary>
        private static Material Cut(Material m)
        {
            if (m != null) m.SetFloat("_Scale", 1.4f);
            return m;
        }

        /// <summary>Moving water: the light it keeps per metre, its own colour, light of its own and how rough it is.</summary>
        public static Material Water(string name, Vector4 keeps, Vector4 glow, Color light, float ripple)
        {
            if (!On) return null;
            if (_water == null) _water = LoadShader("LookWater", WaterShaderName);
            if (_water == null) return null;
            LookWorld.Ensure();
            Material m = new Material(_water);
            m.name = name;
            m.SetVector("_Shallow", keeps);
            m.SetVector("_Scatter", glow);
            m.SetColor("_EmissionColor", light);
            m.SetFloat("_Height", ripple);
            return Whole(m);
        }

        /// <summary>
        /// The four crystal families of the game. Ember is jagged with a molten heart, Storm branches and is milky, Void is heavy
        /// and dark with a violet heart, Glass is smooth and clear. Older style names of the world map onto them.
        /// </summary>
        public static string Family(string style)
        {
            switch (style)
            {
                case "ember": case "crimson": return "ember";
                case "storm": case "teal": return "storm";
                case "glass": case "quartz": case "ice": case "frost": return "glass";
                default: return "void";
            }
        }

        /// <summary>The material of a grown crystal of one family (style also allows "veil", the magenta Void of the Inner World).</summary>
        public static Material FamilyCrystal(string style)
        {
            Material m;
            switch (Family(style))
            {
                case "ember":
                    m = Crystal("Look ember crystal", C(0.34f, 0.026f, 0.022f), C(0.060f, 0.004f, 0.006f), C(0.60f, 0.07f, 0.02f), 0.04f);
                    if (m != null) { m.SetFloat("_Hue", 0.85f); m.SetFloat("_Deep", 0.6f); }
                    return Heart(m, new Color(1.75f, 0.22f, 0.022f), new Color(3.0f, 1.05f, 0.14f), new Vector4(0.22f, 0.22f, 1.05f, 1f));
                case "storm":
                    m = Crystal("Look storm crystal", C(0.20f, 0.64f, 0.66f), C(0.02f, 0.20f, 0.25f), C(0.08f, 0.50f, 0.56f), 0.34f);
                    if (m != null) { m.SetFloat("_Hue", 0.8f); m.SetFloat("_Deep", 0.35f); }
                    return Heart(m, new Color(0.03f, 0.36f, 0.38f), new Color(0.05f, 0.30f, 0.34f), new Vector4(0.42f, 0.36f, 0f, 0.4f));
                case "glass":
                    m = Crystal("Look glass crystal", style == "quartz" ? C(0.50f, 0.47f, 0.63f) : C(0.42f, 0.64f, 0.76f), C(0.06f, 0.16f, 0.25f), C(0.06f, 0.18f, 0.27f), 0.08f);
                    if (m != null) m.SetFloat("_Hue", 0.35f);
                    return Heart(m, new Color(0.10f, 0.17f, 0.21f), new Color(0.08f, 0.12f, 0.14f), new Vector4(0.16f, 0.30f, 0.35f, 0f));
                default:
                    m = Crystal(style == "veil" ? "Look void crystal veil" : "Look void crystal", C(0.034f, 0.020f, 0.058f), C(0.006f, 0.004f, 0.012f), C(0.16f, 0.05f, 0.32f), 0.0f);
                    // At night Void is dark stone with a light at its heart, not a purple lamp (LookCrystal.shader, _NightDark).
                    if (m != null && style != "veil") { m.SetFloat("_NightDark", 1f); m.SetFloat("_NightGlow", 0.6f); }
                    if (m != null) m.SetFloat("_Deep", 0.7f);
                    return Heart(m, style == "veil" ? new Color(1.35f, 0.16f, 1.60f) : new Color(0.34f, 0.05f, 0.95f), style == "veil" ? new Color(2.4f, 0.8f, 2.6f) : new Color(0.95f, 0.30f, 2.1f), new Vector4(0.30f, 0.15f, 0.42f, 0.7f));
            }
        }

        /// <summary>Puts light into the heart of a crystal (shape: height, radius, glowing cracks, breathing).</summary>
        private static Material Heart(Material m, Color light, Color hot, Vector4 shape)
        {
            if (m == null) return null;
            light.a = 1f;
            m.SetColor("_HeartColor", light);
            m.SetColor("_HotColor", hot);
            m.SetVector("_Heart", shape);
            return m;
        }

        /// <summary>A mineral crystal with depth (body, deep colour, inner light, cloudiness).</summary>
        public static Material Crystal(string name, Color body, Color deep, Color glow, float cloudy)
        {
            if (!On) return null;
            if (_crystal == null) _crystal = LoadShader("LookCrystal", CrystalShaderName);
            if (_crystal == null) return null;
            LookWorld.Ensure();
            Material m = new Material(_crystal);
            m.name = name;
            m.SetColor("_BaseColor", body);
            m.SetColor("_DeepColor", deep);
            m.SetColor("_EmissionColor", glow);
            m.SetFloat("_Frost", cloudy);
            m.enableInstancing = true;
            return Whole(m);
        }

        /// <summary>Leaves, needles and grass: two-sided with light shining through. picture may be null for plain leaf shapes.</summary>
        public static Material Leaf(string name, Color tint, Color through, float smooth, Texture2D picture = null, Texture2D normal = null, float cutoff = 0.4f)
        {
            if (!On) return null;
            if (_foliage == null) _foliage = LoadShader("LookFoliage", FoliageShaderName);
            if (_foliage == null) return null;
            LookWorld.Ensure();
            Material m = new Material(_foliage);
            m.name = name;
            m.SetColor("_BaseColor", tint);
            m.SetColor("_ThroughColor", through);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Cutoff", cutoff);
            if (picture != null) m.SetTexture("_BaseMap", picture);
            else m.renderQueue = 2000; // plain leaf shapes have nothing to cut out
            if (normal != null) m.SetTexture("_BumpMap", normal);
            m.enableInstancing = true;
            return Whole(m);
        }
    }
}
