namespace NeonSyndicate
{
    /// <summary>Which power sits on which of the four quick buttons, free of the engine.</summary>
    public static class QuickPowerRules
    {
        /// <summary>Number of quick buttons.</summary>
        public const int Slots = 4;

        /// <summary>
        /// The power a quick button really casts: the one the player put there, or while that one is locked the first unlocked
        /// power of the same family that sits on no other button, else any unlocked one. -1 when nothing is left.
        /// </summary>
        public static int Resolve(int[] quick, int slot, bool[] unlocked)
        {
            if (quick == null || unlocked == null || slot < 0 || slot >= quick.Length) return -1;
            int want = quick[slot];
            if (want >= 0 && want < unlocked.Length && unlocked[want]) return want;
            int any = -1;
            for (int i = 0; i < unlocked.Length; i++)
            {
                if (!unlocked[i] || Placed(quick, slot, i, unlocked)) continue;
                if (want >= 0 && CrystalPowerRules.FamilyOf(i) == CrystalPowerRules.FamilyOf(want)) return i;
                if (any < 0) any = i;
            }
            return any;
        }

        /// <summary>True when another button (or an earlier stand-in) already casts this power.</summary>
        private static bool Placed(int[] quick, int slot, int power, bool[] unlocked)
        {
            for (int s = 0; s < quick.Length; s++)
            {
                if (s == slot) continue;
                if (quick[s] == power) return true;
                // Buttons before this one chose their stand-in first.
                if (s < slot && (quick[s] < 0 || quick[s] >= unlocked.Length || !unlocked[quick[s]]) && Resolve(quick, s, unlocked) == power) return true;
            }
            return false;
        }

        /// <summary>Puts a power on a button. When it sat on another one the two change places.</summary>
        public static void Put(int[] quick, int slot, int power)
        {
            if (quick == null || slot < 0 || slot >= quick.Length || power < 0) return;
            for (int s = 0; s < quick.Length; s++) if (s != slot && quick[s] == power) quick[s] = quick[slot];
            quick[slot] = power;
        }
    }

    /// <summary>
    /// Where the twelve forms sit in the form wheel, free of the engine: one quarter for each family with its three forms side by
    /// side, the first form in the middle, so the four forms of the story lie up, right, down and left as they always did.
    /// </summary>
    public static class FormWheelRules
    {
        /// <summary>Degrees between two forms.</summary>
        public const float Step = 30f;

        /// <summary>The direction of a form in degrees, clockwise from up.</summary>
        public static float Angle(ArmKind k)
        {
            int family = (int)k % 4, row = (int)k / 4;
            return family * 90f + (row == 0 ? 0f : row == 1 ? -Step : Step);
        }

        /// <summary>The form a direction points at (x right, y up); the old one while the push is too small.</summary>
        public static int Pick(float x, float y, float dead, int now)
        {
            if (x * x + y * y < dead * dead) return now;
            double angle = System.Math.Atan2(x, y) * (180.0 / System.Math.PI);
            int step = (int)System.Math.Round(angle / Step);
            step = ((step % 12) + 12) % 12;
            int family = ((step + 1) / 3) % 4, part = (step + 1) % 3;
            return family + (part == 1 ? 0 : part == 0 ? 4 : 8);
        }
    }
}
