using System;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The five answers to an enemy's crystal attack.</summary>
    public enum BattleAnswer { None, Guard, Parry, Catch, Slip, Clash }

    /// <summary>What set a crystal mark off.</summary>
    public enum BattleSource { MainHand, OffHand, Swap, Power, Pet, Gun, BondForm }

    /// <summary>The kinds of hits the two gauntlets land.</summary>
    public enum GauntletHit { Light, Heavy, Charged, Launcher, Air, Dash, Far, Special, Swap, Riposte }

    /// <summary>
    /// The one place where the crystal battle tells the rest of the game what just happened: a gauntlet hit, a swap of hands,
    /// an answer to an attack, a mark set off, a pet move, the Bond Form. Strains, facets, mastery, the Bond bar, lessons and
    /// the fight tester all listen here. A listener that fails is logged and never stops the fight.
    /// </summary>
    public static class BattleHooks
    {
        /// <summary>A gauntlet hit landed on this target with this form; the last value is true when it was beaten by it.</summary>
        public static event Action<CharacterBase, ArmKind, GauntletHit, bool> Hit;
        /// <summary>The hands were swapped: the new main form and the new off form.</summary>
        public static event Action<ArmKind, ArmKind> Swapped;
        /// <summary>The player answered an attack of this family. The attacker may be null.</summary>
        public static event Action<BattleAnswer, CharacterBase, WarFamily> Answered;
        /// <summary>A mark on this target was set off: the family of the mark, the family that set it off, and by what.</summary>
        public static event Action<CharacterBase, WarFamily, WarFamily, BattleSource> SetOff;
        /// <summary>The pet did its tag move on this target (null for a move around the player).</summary>
        public static event Action<CharacterBase> PetTagged;
        /// <summary>The Bond Form began (true) or ended (false).</summary>
        public static event Action<bool> BondForm;
        /// <summary>A gauntlet move struck, also when it hit nobody: the form, the kind of hit, where it lands (for a far move or a special the end of its way) and how wide it is.</summary>
        public static event Action<ArmKind, GauntletHit, Vector3, float> Swung;
        /// <summary>A crystal power was cast: its family, where it goes and how wide it is.</summary>
        public static event Action<WarFamily, Vector3, float> Cast;

        /// <summary>Drops every listener (Enter Play Mode without domain reload). Called through ArmWeapons.ResetStatics.</summary>
        public static void ResetStatics()
        {
            Hit = null;
            Swapped = null;
            Answered = null;
            SetOff = null;
            PetTagged = null;
            BondForm = null;
            Swung = null;
            Cast = null;
        }

        public static void RaiseHit(CharacterBase target, ArmKind form, GauntletHit kind, bool killed)
        {
            if (Hit == null) return;
            foreach (Delegate d in Hit.GetInvocationList())
                try { ((Action<CharacterBase, ArmKind, GauntletHit, bool>)d)(target, form, kind, killed); } catch (Exception e) { Log.Exception("Battle hooks", e); }
        }

        public static void RaiseSwapped(ArmKind main, ArmKind off)
        {
            if (Swapped == null) return;
            foreach (Delegate d in Swapped.GetInvocationList())
                try { ((Action<ArmKind, ArmKind>)d)(main, off); } catch (Exception e) { Log.Exception("Battle hooks", e); }
        }

        public static void RaiseAnswered(BattleAnswer answer, CharacterBase attacker, WarFamily family)
        {
            if (Answered == null || answer == BattleAnswer.None) return;
            foreach (Delegate d in Answered.GetInvocationList())
                try { ((Action<BattleAnswer, CharacterBase, WarFamily>)d)(answer, attacker, family); } catch (Exception e) { Log.Exception("Battle hooks", e); }
        }

        public static void RaiseSetOff(CharacterBase target, WarFamily mark, WarFamily by, BattleSource source)
        {
            if (SetOff == null) return;
            foreach (Delegate d in SetOff.GetInvocationList())
                try { ((Action<CharacterBase, WarFamily, WarFamily, BattleSource>)d)(target, mark, by, source); } catch (Exception e) { Log.Exception("Battle hooks", e); }
        }

        public static void RaisePetTagged(CharacterBase target)
        {
            if (PetTagged == null) return;
            foreach (Delegate d in PetTagged.GetInvocationList())
                try { ((Action<CharacterBase>)d)(target); } catch (Exception e) { Log.Exception("Battle hooks", e); }
        }

        public static void RaiseBondForm(bool on)
        {
            if (BondForm == null) return;
            foreach (Delegate d in BondForm.GetInvocationList())
                try { ((Action<bool>)d)(on); } catch (Exception e) { Log.Exception("Battle hooks", e); }
        }

        public static void RaiseSwung(ArmKind form, GauntletHit kind, Vector3 at, float reach)
        {
            if (Swung == null) return;
            foreach (Delegate d in Swung.GetInvocationList())
                try { ((Action<ArmKind, GauntletHit, Vector3, float>)d)(form, kind, at, reach); } catch (Exception e) { Log.Exception("Battle hooks", e); }
        }

        public static void RaiseCast(WarFamily family, Vector3 at, float reach)
        {
            if (Cast == null) return;
            foreach (Delegate d in Cast.GetInvocationList())
                try { ((Action<WarFamily, Vector3, float>)d)(family, at, reach); } catch (Exception e) { Log.Exception("Battle hooks", e); }
        }
    }
}
