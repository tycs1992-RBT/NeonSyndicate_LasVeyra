using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>One made piece of a boss that walks like a person: its file, the bone it hangs on, and what makes it fall.</summary>
    public sealed class BossPiece
    {
        /// <summary>The file name without its ending (Resources/Look/Kit).</summary>
        public readonly string File;
        /// <summary>The bone of RigLayout it hangs on.</summary>
        public readonly int Bone;
        /// <summary>True for a left piece: the right one seen in a mirror.</summary>
        public readonly bool Mirror;
        /// <summary>-1 left, 1 right: the half that opens with the crest the fight spreads. 0: an ordinary piece.</summary>
        public readonly int Vane;
        /// <summary>The breakable part of the creature it belongs to: its crystals break off with that part.</summary>
        public readonly PartAnchor Part;
        /// <summary>True when the whole piece goes with the part, not only its crystals (the crowns).</summary>
        public readonly bool Falls;

        /// <summary>Describes a piece.</summary>
        public BossPiece(string file, int bone, bool mirror, PartAnchor part, bool falls = false, int vane = 0)
        {
            File = file;
            Bone = bone;
            Mirror = mirror;
            Part = part;
            Falls = falls;
            Vane = vane;
        }
    }

    /// <summary>
    /// Which made part stands for which piece of a boss (pure tables, tested without Unity). The three machines of the Underheart keep their
    /// pieces, places and colliders and only change their shape; two bosses that walk like people wear pieces hung on their bones.
    /// The parts are made by tools/look/blender/kit_bosses.py.
    /// </summary>
    public static class LookBossBodyRules
    {
        /// <summary>The five bosses, as their files name them.</summary>
        public const string Valve = "valve", Vault = "vault", King = "king", Castellan = "castellan", Sovereign = "sovereign";
        /// <summary>The most points of a whole boss, close by and far away.</summary>
        public const int NearPoints = 34000, FarPoints = 12000;
        /// <summary>The most points of one file, and the most bytes of all files together.</summary>
        public const int FilePoints = 65535, AllBytes = 5 * 1024 * 1024;

        private static readonly Dictionary<string, BossPiece[]> Suits = new Dictionary<string, BossPiece[]>(StringComparer.Ordinal)
        {
            { Castellan, Suit(Castellan) }, { Sovereign, Suit(Sovereign) }
        };

        private static BossPiece[] Suit(string boss)
        {
            string f = "boss_" + boss + "_";
            return new[]
            {
                new BossPiece(f + "hips", RigLayout.Hips, false, PartAnchor.Chest),
                new BossPiece(f + "spine", RigLayout.Spine, false, PartAnchor.Chest),
                new BossPiece(f + "chest", RigLayout.Chest, false, PartAnchor.Chest),
                new BossPiece(f + "neck", RigLayout.Neck, false, PartAnchor.Head),
                new BossPiece(f + "head", RigLayout.Head, false, PartAnchor.Head),
                new BossPiece(f + "crown", RigLayout.Head, false, PartAnchor.Head, true),
                new BossPiece(f + "mantle", RigLayout.Chest, false, PartAnchor.Chest, false, 1),
                new BossPiece(f + "mantle", RigLayout.Chest, true, PartAnchor.Chest, false, -1),
                new BossPiece(f + "arm", RigLayout.UpperArmR, false, PartAnchor.ForeLimbs),
                new BossPiece(f + "arm", RigLayout.UpperArmL, true, PartAnchor.ForeLimbs),
                new BossPiece(f + "fore", RigLayout.ForearmR, false, PartAnchor.ForeLimbs),
                new BossPiece(f + "fore", RigLayout.ForearmL, true, PartAnchor.ForeLimbs),
                new BossPiece(f + "hand", RigLayout.HandR, false, PartAnchor.ForeLimbs),
                new BossPiece(f + "hand", RigLayout.HandL, true, PartAnchor.ForeLimbs),
                new BossPiece(f + "thigh", RigLayout.ThighR, false, PartAnchor.HindLimbs),
                new BossPiece(f + "thigh", RigLayout.ThighL, true, PartAnchor.HindLimbs),
                new BossPiece(f + "shin", RigLayout.ShinR, false, PartAnchor.HindLimbs),
                new BossPiece(f + "shin", RigLayout.ShinL, true, PartAnchor.HindLimbs),
                new BossPiece(f + "foot", RigLayout.FootR, false, PartAnchor.HindLimbs),
                new BossPiece(f + "foot", RigLayout.FootL, true, PartAnchor.HindLimbs)
            };
        }

        /// <summary>All pieces of a boss that walks like a person, or null for a name that is none.</summary>
        public static BossPiece[] SuitOf(string boss)
        {
            BossPiece[] suit;
            return boss != null && Suits.TryGetValue(boss, out suit) ? suit : null;
        }

        /// <summary>
        /// The file for a piece of a machine by the name the fight gives it (ArmL, ThighFR, SeamRear). Left pieces are the right ones in a
        /// mirror. False for a boss that is no machine.
        /// </summary>
        public static bool Piece(string boss, string part, out string file, out bool mirror)
        {
            file = null;
            mirror = false;
            if (string.IsNullOrEmpty(part) || boss != Valve && boss != Vault && boss != King) return false;
            string name = part;
            char side = part[part.Length - 1];
            if (part.Length > 2 && (side == 'L' || side == 'R'))
            {
                mirror = side == 'L';
                char row = part[part.Length - 2];
                name = part.Substring(0, part.Length - (row == 'F' || row == 'B' ? 2 : 1));
            }
            else if (part == "SeamRear") name = "rear";
            else if (part == "FrontPlates") name = "plates";
            file = "boss_" + boss + "_" + name.ToLowerInvariant();
            return true;
        }

        /// <summary>The slots that shine: they stay on the piece's own renderer, whose light the fight turns up and down.</summary>
        public static bool Lit(string slot) { return slot == "coals" || slot == "core" || slot == "gem" || slot == "heart"; }

        /// <summary>How far a made piece may reach beyond the old shape, in metres (the colliders stay as they are).</summary>
        public static float Margin(string boss)
        {
            switch (boss)
            {
                case Valve: return 0.19f;
                case Vault: return 0.25f;
                case King: return 0.40f;
                default: return 0.35f;
            }
        }

        /// <summary>
        /// Which boss of the two kingdoms this look belongs to, or null. They borrow the golem bodies, so size and colours tell them from the
        /// golems (CreatureDirector.HumanoidLook gives 2.2 and 7 to the Castellan, 2.8 and 9 to the Sovereign).
        /// </summary>
        public static string WalkerOf(HumanoidCreature kind, float scale, int colours)
        {
            if (kind == HumanoidCreature.GolemForeman && colours == 7 && scale > 2.1f && scale < 2.3f) return Castellan;
            if (kind == HumanoidCreature.GlacierTitan && colours == 9 && scale > 2.7f && scale < 2.9f) return Sovereign;
            return null;
        }

        /// <summary>The Glacier Titan's body in ice: the same shape, but forearms, knees and some plates are clear ice with white veins.</summary>
        public const string Ice = "glacier_titan_ice";
        /// <summary>Metres of the Titan's body to the measure its cover is laid in (written at the head of its file).</summary>
        public const float TitanUnit = 0.358f;
        /// <summary>The natural colour "ice" in the list of NeonCharacterURP.shader.</summary>
        public const byte IceTint = 13;
        /// <summary>The palette cell of the crystals that carry light.</summary>
        public static Vector2 VeinCell { get { return new Vector2(0.59375f, 0.78125f); } }

        /// <summary>The bending body under the pieces (Resources/Look/Beasts).</summary>
        public static string Under(string boss) { return boss == Castellan ? "veilglass_castellan" : boss == Sovereign ? "stormroot_sovereign" : null; }

        /// <summary>
        /// How bright the lit pieces of a walking boss burn: pulse is the rig's own glow (1 at rest, more while it winds up a blow), gone runs
        /// from 0 to 1 after its death.
        /// </summary>
        public static float Shine(float pulse, float gone, bool calm)
        {
            float k = pulse < 0.15f ? 0.15f : pulse > 3f ? 3f : pulse;
            if (calm && k > 1.3f) k = 1.3f;
            float left = 1f - (gone < 0f ? 0f : gone > 1f ? 1f : gone);
            return k * (0.06f + 0.94f * left);
        }
    }
}
