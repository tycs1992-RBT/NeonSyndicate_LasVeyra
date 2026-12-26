using System;

namespace NeonSyndicate
{
    /// <summary>What is made ready before its first use, and how much of a frame that may cost. Plain rules, no engine.</summary>
    public static class FirstUseRules
    {
        /// <summary>Thousandths of a second a frame may spend: on the title screen and while the game loads or stands still, and while he walks about.</summary>
        public const float AtRest = 5f, Walking = 1f;

        /// <summary>Frames between two meshes or sounds while he walks about (one of them can cost a hundredth of a second).</summary>
        public const int WalkGap = 45;

        private static readonly string[] Names =
        {
            "ArmWeapons", "ArmSounds", "Abilities", "BattleFx", "BattleSounds", "BattleHooks", "BondSystem", "CaughtArm", "CaughtBolt", "ClashCore", "ClashRules",
            "CharacterBase", "CharacterHealth", "CombatDirector", "CombatFeedbackH8S", "CombatTellsH8S", "CompanionController", "Creature", "CrewBattle", "CrewWard",
            "DamageNumbers", "FacetFx", "FightFeel", "Fx",
            "Gauntlet", "GloveGlow", "HandFist", "HandFx", "HandLight", "HandPalm", "HandMove", "HandSounds", "HumanoidPose", "LinkRules", "LinkSign", "LookArm",
            "LookGlove", "LookMachineSuit", "LootGauntlets", "MarkFusion", "MeleeImpact", "MeleeTrail", "NpcController", "PlayerCamera", "PlayerCombat", "PlayerController",
            "PoliceManager", "PowerFx", "PowerHands", "PowerShots", "Ragdoll", "ReadRules", "ReadSign",
            "ResonanceSystem", "ShatterCut"
        };

        /// <summary>True for a type of the fight (its name without the namespace, "Outer+Inner" for a nested one).</summary>
        public static bool Wanted(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            int plus = name.IndexOf('+');
            string outer = plus < 0 ? name : name.Substring(0, plus);
            for (int i = 0; i < Names.Length; i++)
                if (Names[i].Length <= 3 ? outer == Names[i] : outer.StartsWith(Names[i], StringComparison.Ordinal)) return true;
            return false;
        }

        /// <summary>Thousandths of a second this frame may spend: nothing while he fights, little while he plays, more while nothing moves.</summary>
        public static float Budget(bool playing, bool fighting) { return fighting ? 0f : playing ? Walking : AtRest; }
    }
}
