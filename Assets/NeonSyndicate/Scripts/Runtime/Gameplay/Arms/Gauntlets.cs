using System;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What Malik wears on his two arms: the form in the main and in the off hand, which forms he owns and how well he knows
    /// each. It lives in the save block of the crystal war (BattleSave); before that system is up it uses an empty block.
    /// </summary>
    public static class Gauntlets
    {
        private static BattleSave _plain;

        /// <summary>The Proving Ring lends every form while he trains there: main and off hand then come from Lent, not from the save.</summary>
        public static bool Lending { get; private set; }
        private static ArmKind _lentMain, _lentOff;

        /// <summary>A form was earned.</summary>
        public static event Action<ArmKind> Granted;
        /// <summary>A form reached a new mastery level.</summary>
        public static event Action<ArmKind, int> LevelUp;

        /// <summary>The block that is saved.</summary>
        public static BattleSave Save
        {
            get
            {
                CrystalWarSystem war = CrystalWarSystem.Instance;
                if (war != null && war.Book != null) return war.Book.Battle;
                return _plain ?? (_plain = new BattleSave());
            }
        }

        public static void ResetStatics()
        {
            _plain = null;
            Lending = false;
            Granted = null;
            LevelUp = null;
        }

        private static int StoryDone { get { return Game.Missions != null ? Game.Missions.StoryProgress : 0; } }
        private static bool FreeRoam { get { return Game.Root != null && Game.Root.FreeRoam; } }

        /// <summary>True when he has earned this form (the story gives the first four).</summary>
        public static bool Earned(ArmKind k)
        {
            return ArmRules.Unlocked(k, StoryDone, FreeRoam) || (Save.Forms & (1 << (int)k)) != 0;
        }

        /// <summary>True when he may wear it now: earned, or lent by the Proving Ring.</summary>
        public static bool Owns(ArmKind k) { return Lending || Earned(k); }

        /// <summary>How many forms he has earned.</summary>
        public static int Count
        {
            get
            {
                int n = 0;
                for (int i = 0; i < GauntletRules.Forms; i++) if (Earned((ArmKind)i)) n++;
                return n;
            }
        }

        /// <summary>The form that attacks.</summary>
        public static ArmKind Main
        {
            get
            {
                if (Lending) return _lentMain;
                ArmKind k = (ArmKind)Mathf.Clamp(Save.Main, 0, GauntletRules.Forms - 1);
                return Earned(k) ? k : ArmKind.Ember;
            }
        }

        /// <summary>The form that guards and has the special. While he owns only one form both arms wear it.</summary>
        public static ArmKind Off
        {
            get
            {
                if (Lending) return _lentOff;
                ArmKind main = Main, k = (ArmKind)Mathf.Clamp(Save.Off, 0, GauntletRules.Forms - 1);
                if (Earned(k) && k != main) return k;
                for (int i = 0; i < GauntletRules.Forms; i++) if ((ArmKind)i != main && Earned((ArmKind)i)) return (ArmKind)i;
                return main;
            }
        }

        /// <summary>True when the second gauntlet is awake.</summary>
        public static bool Two { get { return Off != Main; } }

        /// <summary>Main and off hand change places. False while he has only one form.</summary>
        public static bool Swap()
        {
            ArmKind main = Main, off = Off;
            if (main == off) return false;
            Set(off, main);
            BattleHooks.RaiseSwapped(off, main);
            return true;
        }

        /// <summary>Puts a form into the main hand; when it was in the other one they change places.</summary>
        public static void SetMain(ArmKind k)
        {
            if (!Owns(k) || k == Main) return;
            ArmKind off = Off;
            Set(k, off == k ? Main : off);
        }

        /// <summary>Puts a form into the off hand; when it was in the main one they change places.</summary>
        public static void SetOff(ArmKind k)
        {
            if (!Owns(k) || k == Off) return;
            ArmKind main = Main;
            Set(main == k ? Off : main, k);
        }

        private static void Set(ArmKind main, ArmKind off)
        {
            if (Lending)
            {
                _lentMain = main;
                _lentOff = off;
                return;
            }
            Save.Main = (int)main;
            Save.Off = (int)off;
        }

        /// <summary>The Proving Ring lends every form, or takes them back; what he wore before comes back with it.</summary>
        public static void Lend(bool on)
        {
            if (on == Lending) return;
            if (on)
            {
                _lentMain = Main;
                _lentOff = Off;
            }
            Lending = on;
        }

        /// <summary>Earns a form for good. False when he had it already.</summary>
        public static bool Grant(ArmKind k)
        {
            if ((Save.Forms & (1 << (int)k)) != 0) return false;
            bool news = !Earned(k);
            Save.Forms |= 1 << (int)k;
            if (!news) return false;
            if (Granted != null)
            {
                try { Granted(k); }
                catch (Exception e) { Log.Exception("A form was earned: " + k, e); }
            }
            return true;
        }

        /// <summary>Mastery level 1 to 5 of a form.</summary>
        public static int Level(ArmKind k)
        {
            int[] use = Save.FormUse;
            int i = (int)k;
            return use != null && i < use.Length ? GauntletRules.Level(use[i]) : 1;
        }

        /// <summary>He used this form: points towards its next level. Lent forms learn nothing until they are earned.</summary>
        public static void Practise(ArmKind k, int points)
        {
            int[] use = Save.FormUse;
            int i = (int)k;
            if (points <= 0 || use == null || i >= use.Length || !Earned(k)) return;
            int before = GauntletRules.Level(use[i]);
            use[i] = Mathf.Min(1000000, use[i] + points);
            int now = GauntletRules.Level(use[i]);
            if (now <= before || LevelUp == null) return;
            try { LevelUp(k, now); }
            catch (Exception e) { Log.Exception("Mastery of " + k, e); }
        }
    }
}
