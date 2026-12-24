using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Look Revamp: the pieces of the later forms of the gauntlets (claws, whip, scythe, bow, maul, spear, hook, fans), the
    /// crystal clusters that mastery adds, and the gem and shards of a Resonator core. The points are the tables of
    /// tools/look/blender/arm_forms.py and arm_ranks.py in the axes of the game's bones (see LookArmRules).
    /// </summary>
    public static partial class LookArmRules
    {
        /// <summary>The loose parts of the storm whip, the glass bow and the void hook.</summary>
        public const string WhipLink = "arm_whip_link", WhipTip = "arm_whip_tip", BowArrow = "arm_bow_arrow",
            HookLink = "arm_hook_link", HookHead = "arm_hook_head", SpearLoose = "arm_spear_loose", FanLoose = "arm_fans_loose";
        /// <summary>The gem that closes over the stone of the bracer and one shard of its ring.</summary>
        public const string CoreGem = "arm_core_gem", CoreShard = "arm_core_shard";
        /// <summary>The chain of the whip: how many links, the distance from one to the next, the length of its tip.</summary>
        public const int WhipLinks = 10;
        public const float WhipStep = 0.180f, WhipTipLength = 0.55f;
        /// <summary>The chain of the hook: links, their distance and the length of the head.</summary>
        public const int HookLinks = 12;
        public const float HookStep = 0.115f, HookHeadLength = 0.36f;
        /// <summary>Half the length of the bow string, and how far it can be drawn.</summary>
        public const float BowHalf = 0.585f, BowDraw = 0.46f;
        /// <summary>Most shards a core can carry (one for each level).</summary>
        public const int CoreLevels = 10;

        /// <summary>Where the chain of the whip leaves the hand, and where the chain of the hook does.</summary>
        public static readonly Vector3 WhipStart = new Vector3(0f, -0.235f, 0f), HookStart = new Vector3(0f, -0.160f, 0f);
        /// <summary>The bow on the forearm: the middle of the string at rest (the ends lie BowHalf to both sides along z).</summary>
        public static readonly Vector3 BowNotch = new Vector3(0.080f, -0.158f, 0f);
        /// <summary>The middle of the gem of a core on the forearm.</summary>
        public static readonly Vector3 CoreAt = new Vector3(0.074f, -0.147f, 0f);

        private static readonly float[] Tips = { BladeTip, Muzzle, 0.52f, 0.46f, 0.81f, 2.85f, 1.05f, 0.68f, 0.56f, 1.58f, 2.17f, 0.78f };
        private static readonly string[] FamilyNames = { "ember", "storm", "void", "glass" };

        /// <summary>
        /// All twelve forms behind the name the first table had, so Pieces reads the later forms too whether it asks for
        /// Table[k] or for Table[k % Table.Length].
        /// </summary>
        private sealed class FormTable
        {
            public int Length { get { return GauntletRules.Forms; } }
            public ArmPiece[] this[int kind] { get { return FormPieces((ArmKind)kind); } }
        }

        private static readonly FormTable Table = new FormTable();
        private static ArmPiece[][] _forms;
        private static ArmPiece[][] _ranks;
        private static ArmPiece[][] _cores;
        private static ArmPiece[][] _crews;

        /// <summary>The pieces of a form. A form that has no parts of its own wears those of the first form of its family.</summary>
        private static ArmPiece[] FormPieces(ArmKind k)
        {
            if (_forms == null) _forms = Later();
            int i = Mathf.Clamp((int)k, 0, GauntletRules.Forms - 1);
            if (i < 4) return FirstFour[i];
            return _forms[i - 4] ?? FirstFour[i % 4];
        }

        /// <summary>True when the form has parts of its own (the first four always have).</summary>
        public static bool Own(ArmKind k)
        {
            if (_forms == null) _forms = Later();
            int i = Mathf.Clamp((int)k, 0, GauntletRules.Forms - 1);
            return i < 4 || _forms[i - 4] != null;
        }

        /// <summary>How far the tip of a form is from the elbow, in metres on a body of normal size: where the streak of a cut runs.</summary>
        public static float Tip(ArmKind k) { return Tips[Mathf.Clamp((int)k, 0, Tips.Length - 1)]; }

        /// <summary>The name of a family as the part files spell it.</summary>
        public static string FamilyName(WarFamily f) { return FamilyNames[Mathf.Clamp((int)f, 0, 3)]; }

        /// <summary>
        /// The crystal clusters mastery has grown on an arm: none at level 1, then one more with every level up to 5 (wrist,
        /// elbow, upper arm, shoulder). All of them up to the level are returned.
        /// </summary>
        public static ArmPiece[] Ranks(WarFamily family, int level)
        {
            if (_ranks == null) _ranks = new ArmPiece[4 * GauntletRules.MasteryLevels][];
            int f = Mathf.Clamp((int)family, 0, 3), l = Mathf.Clamp(level, 1, GauntletRules.MasteryLevels);
            int key = f * GauntletRules.MasteryLevels + l - 1;
            if (_ranks[key] != null) return _ranks[key];
            ArmPiece[] list = new ArmPiece[l - 1];
            for (int i = 0; i < list.Length; i++)
            {
                int rank = i + 2;
                ArmPiece p = new ArmPiece { Part = "arm_" + FamilyNames[f] + "_rank_" + rank, From = 0.02f * i, To = 0.34f + 0.03f * i };
                switch (rank)
                {
                    case 2: p.Bone = ArmBone.Forearm; p.At = new Vector3(0.020f, -0.161f, 0f); break;
                    case 3: p.Bone = ArmBone.Forearm; p.At = new Vector3(0.020f, -0.020f, -0.030f); break;
                    case 4: p.Bone = ArmBone.UpperArm; p.At = new Vector3(0.020f, -0.179f, 0f); break;
                    default: p.Bone = ArmBone.UpperArm; p.At = new Vector3(0.050f, -0.004f, 0f); break;
                }
                list[i] = p;
            }
            _ranks[key] = list;
            return list;
        }

        /// <summary>
        /// A Resonator core on the bracer: the gem and one shard around it for every level (1 to 10). Level 0 or less is no
        /// core at all.
        /// </summary>
        public static ArmPiece[] Core(int level)
        {
            if (_cores == null) _cores = new ArmPiece[CoreLevels + 1][];
            int l = Mathf.Clamp(level, 0, CoreLevels);
            if (_cores[l] != null) return _cores[l];
            ArmPiece[] list = new ArmPiece[l == 0 ? 0 : l + 1];
            if (l > 0) list[0] = new ArmPiece { Part = CoreGem, Bone = ArmBone.Forearm, At = CoreAt, From = 0f, To = 0.22f };
            for (int i = 0; i < l; i++)
            {
                float a = (90f - 36f * i) * Mathf.Deg2Rad;
                Vector3 o = new Vector3(0f, -Mathf.Cos(a), Mathf.Sin(a));
                list[i + 1] = new ArmPiece
                {
                    Part = CoreShard, Bone = ArmBone.Forearm, At = CoreAt + o * 0.0262f + new Vector3(0.002f, 0f, 0f),
                    From = 0.04f + 0.010f * i, To = 0.18f + 0.012f * i, Aim = o * 0.80f + new Vector3(0.60f, 0f, 0f)
                };
            }
            _cores[l] = list;
            return list;
        }

        /// <summary>
        /// The plain gauntlet of a crew of a family: one piece on the forearm and one on the shoulder (crew_ember_arm,
        /// crew_ember_shoulder and so on), each under 900 triangles. Wear them with the constructor of LookArmShape that
        /// takes a list, at a growth of 1.
        /// </summary>
        public static ArmPiece[] Crew(WarFamily family)
        {
            if (_crews == null) _crews = new ArmPiece[4][];
            int f = Mathf.Clamp((int)family, 0, 3);
            if (_crews[f] == null)
            {
                _crews[f] = new[]
                {
                    new ArmPiece { Part = "crew_" + FamilyNames[f] + "_arm", Bone = ArmBone.Forearm, At = new Vector3(0.030f, -0.147f, 0f), From = 0f, To = 0.5f },
                    new ArmPiece { Part = "crew_" + FamilyNames[f] + "_shoulder", Bone = ArmBone.UpperArm, At = new Vector3(0.040f, -0.020f, 0f), From = 0f, To = 0.5f }
                };
            }
            return _crews[f];
        }

        /// <summary>
        /// Every part file the tables name: forms, loose parts, mastery clusters and the core. For the test that checks the
        /// files are there.
        /// </summary>
        public static string[] AllParts()
        {
            System.Collections.Generic.List<string> all = new System.Collections.Generic.List<string>();
            for (int k = 0; k < GauntletRules.Forms; k++)
            {
                ArmPiece[] list = FormPieces((ArmKind)k);
                for (int i = 0; i < list.Length; i++) if (!all.Contains(list[i].Part)) all.Add(list[i].Part);
            }
            for (int f = 0; f < 4; f++)
            {
                ArmPiece[] list = Ranks((WarFamily)f, GauntletRules.MasteryLevels);
                for (int i = 0; i < list.Length; i++) all.Add(list[i].Part);
                list = Crew((WarFamily)f);
                for (int i = 0; i < list.Length; i++) all.Add(list[i].Part);
            }
            all.Add(Disc);
            all.Add(WhipLink);
            all.Add(WhipTip);
            all.Add(BowArrow);
            all.Add(CoreGem);
            all.Add(CoreShard);
            if (Own(ArmKind.VoidHook))
            {
                all.Add(HookLink);
                all.Add(HookHead);
            }
            if (Own(ArmKind.StormSpear)) all.Add(SpearLoose);
            if (Own(ArmKind.GlassFans)) all.Add(FanLoose);
            return all.ToArray();
        }

        private static ArmPiece[][] Later()
        {
            return new[]
            {
                // Ember claws: three talons on the knuckles.
                new[]
                {
                    Arm("arm_claws_roots", 0.050f, -0.147f, 0f, 0f, 0.34f, false, 0f),
                    Arm("arm_claws_spikes", 0.030f, -0.230f, 0f, 0.16f, 0.50f, false, 0f),
                    Fist("arm_claws_claw_0", 0.030f, -0.020f, -0.026f, 0.46f, 0.86f, true, 0f),
                    Fist("arm_claws_claw_1", 0.030f, -0.020f, 0f, 0.52f, 0.93f, true, 0f),
                    Fist("arm_claws_claw_2", 0.030f, -0.020f, 0.026f, 0.58f, 1f, true, 0f)
                },
                // Storm whip: a coil on the arm and a cage on the fist; the chain itself is LookWhip.
                new[]
                {
                    Arm("arm_whip_roots", 0.050f, -0.147f, 0f, 0f, 0.34f, false, 0f),
                    Arm("arm_whip_coil", 0f, -0.134f, 0f, 0.16f, 0.50f, false, 0f),
                    Fist("arm_whip_cage", 0f, 0.013f, 0f, 0.40f, 0.80f, false, 0f),
                    Fist("arm_whip_ring", 0f, -0.165f, 0f, 0.60f, 1f, false, 50f)
                },
                // Void scythe: a haft out of the fist and the great blade.
                new[]
                {
                    Arm("arm_scythe_spikes", 0.030f, -0.161f, 0f, 0f, 0.50f, false, 0f),
                    Fist("arm_scythe_fist", 0f, -0.062f, 0f, 0.30f, 0.66f, false, 0f),
                    Fist("arm_scythe_haft", 0f, -0.085f, 0f, 0.50f, 0.78f, true, 0f),
                    Fist("arm_scythe_blade", 0f, -0.300f, 0f, 0.66f, 1f, false, 0f),
                    Fist("arm_scythe_stones", 0f, -0.300f, 0f, 0.60f, 1f, false, 40f)
                },
                // Glass bow: two limbs of ice on the forearm; string and arrow are LookBow.
                new[]
                {
                    Arm("arm_bow_grip", 0.050f, -0.134f, 0f, 0f, 0.50f, false, 0f),
                    Arm("arm_bow_heart", 0.076f, -0.205f, 0f, 0.36f, 0.66f, false, 0f),
                    Arm("arm_bow_limb_a", 0.080f, -0.205f, 0.018f, 0.55f, 1f, false, 0f),
                    Arm("arm_bow_limb_b", 0.080f, -0.205f, -0.018f, 0.55f, 1f, false, 0f)
                },
                // Ember maul: a block of burning rock across the fist. While he walks about (growth 0.55) it is only half its size.
                new[]
                {
                    Arm("arm_maul_roots", 0.050f, -0.147f, 0f, 0f, 0.40f, false, 0f),
                    Fist("arm_maul_head", 0f, -0.062f, 0f, 0.48f, 0.92f, false, 0f),
                    Fist("arm_maul_crown", 0f, -0.062f, 0f, 0.70f, 1f, false, 0f),
                    Fist("arm_maul_cinders", 0f, -0.062f, 0f, 0.74f, 1f, false, 35f)
                },
                // Storm spear: the shaft shoots out of the fist; thrown, it is the loose part and this one grows again.
                new[]
                {
                    Arm("arm_spear_roots", 0.050f, -0.147f, 0f, 0f, 0.34f, false, 0f),
                    Fist("arm_spear_grip", 0f, -0.062f, 0f, 0.22f, 0.62f, false, 0f),
                    Fist("arm_spear_shaft", 0f, -0.062f, 0f, 0.50f, 1f, true, 0f),
                    Fist("arm_spear_ring", 0f, -0.512f, 0f, 0.80f, 1f, false, 90f)
                },
                // Void hook: a heavy fist with a winch; chain and anchor are a LookWhip made for the hook.
                new[]
                {
                    Arm("arm_hook_spikes", 0.030f, -0.161f, 0f, 0f, 0.50f, false, 0f),
                    Fist("arm_hook_fist", 0f, -0.062f, 0f, 0.30f, 0.76f, false, 0f),
                    Fist("arm_hook_spool", 0f, -0.062f, 0f, 0.60f, 1f, false, 45f)
                },
                // Glass fans: one fan opens at the fist, its twin lies back over the forearm.
                new[]
                {
                    Arm("arm_fans_grip", 0.050f, -0.134f, 0f, 0f, 0.50f, false, 0f),
                    Fist("arm_fans_front_a", 0f, -0.062f, 0f, 0.48f, 0.90f, true, 0f),
                    Fist("arm_fans_front_b", 0f, -0.062f, 0f, 0.58f, 1f, true, 0f),
                    Arm("arm_fans_back", 0.030f, -0.214f, 0f, 0.56f, 0.96f, false, 0f)
                }
            };
        }

        private static ArmPiece Arm(string part, float x, float y, float z, float from, float to, bool isLong, float spin)
        {
            return new ArmPiece { Part = part, Bone = ArmBone.Forearm, At = new Vector3(x, y, z), From = from, To = to, Long = isLong, Spin = spin };
        }

        private static ArmPiece Fist(string part, float x, float y, float z, float from, float to, bool isLong, float spin)
        {
            return new ArmPiece { Part = part, Bone = ArmBone.Hand, At = new Vector3(x, y, z), From = from, To = to, Long = isLong, Spin = spin };
        }
    }
}
