using System.Collections;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>One line each to look at an arm weapon in Play mode without earning it, for captures and checks.</summary>
    public sealed partial class ArmWeapons
    {
        /// <summary>Puts a form into the main hand and plays its far move, without cost: 0 to 11, the cannon fully charged.</summary>
        public static void DebugUse(int kind)
        {
            if (Instance != null) Instance.StartCoroutine(Instance.Demo((ArmKind)Mathf.Clamp(kind, 0, GauntletRules.Forms - 1)));
        }

        /// <summary>Plays the special of a form in the off hand, without cost.</summary>
        public static void DebugSpecial(int kind)
        {
            PlayerController p = Game.Player;
            if (Instance == null || !CanUse(p)) return;
            Instance._free = true;
            Gauntlets.Grant((ArmKind)kind);
            Gauntlets.SetOff((ArmKind)kind);
            Instance._askSpecial = Time.time;
            Instance._debugSpecial = true;
        }

        private bool _debugSpecial;

        /// <summary>Wears a form at once, earned or not: 0 to 11, in the main hand or (off) in the off hand.</summary>
        public static void DebugForm(int kind, bool off)
        {
            ArmKind k = (ArmKind)Mathf.Clamp(kind, 0, GauntletRules.Forms - 1);
            PlayerController p = Game.Player;
            if (p != null && !p.InVehicle) p.PutGunAway();
            Gauntlets.Grant(k);
            if (off) Gauntlets.SetOff(k);
            else Gauntlets.SetMain(k);
            Log.Info("Gauntlets: " + GauntletRules.Names[(int)k] + " in the " + (off ? "off hand" : "main hand") + ", main " + Gauntlets.Main + ", off " + Gauntlets.Off + ".");
        }

        /// <summary>Presses the far move of the main hand once (a tap: the bow and the cannon loose at once), with its cost and cooldown.</summary>
        public static void DebugFar()
        {
            if (Instance == null || !CanUse(Game.Player)) return;
            Instance._askFar = Time.time;
            Instance._held = false;
        }

        /// <summary>Presses the special of the off hand once, with its cost and cooldown.</summary>
        public static void DebugSpecial()
        {
            if (Instance == null || !CanUse(Game.Player)) return;
            Instance._debugSpecial = true;
        }

        /// <summary>
        /// Plays one of the ten hand moves at once and without cost, as if its buttons were pressed (0 to 9, the order of HandMove).
        /// The beam burns for these seconds. 10 is the last hit of the chain and 11 the big end, where the style flashes. False when he cannot now.
        /// </summary>
        public static bool DebugHand(int move, float beamSeconds)
        {
            PlayerController p = Game.Player;
            if (Instance == null || !CanUse(p) || p.Combat == null) return false;
            Instance._free = true;
            if (move >= HandMoveRules.Moves) return p.Combat.DebugStyle(move > HandMoveRules.Moves);
            HandMove m = (HandMove)Mathf.Clamp(move, 0, HandMoveRules.Moves - 1);
            if (m == HandMove.Volley)
            {
                Instance._askVolley = Time.time;
                return true;
            }
            if (m != HandMove.Palm && m != HandMove.Beam) return p.Combat.DebugHand(m);
            if (m == HandMove.Beam) Instance._debugBeamUntil = Time.time + beamSeconds;
            Instance._askPalm = Instance._palmFrom = Time.time;
            return true;
        }

        /// <summary>Unlocks all four without cost or cooldown until the next start.</summary>
        public static void DebugUnlock() { if (Instance != null) Instance._free = true; }

        /// <summary>Puts all four weapons fully grown side by side in front of him for a picture; call it again to take them away.</summary>
        public static void DebugShowAll()
        {
            GameObject old = GameObject.Find("Look arm weapons on show");
            if (old != null) { Destroy(old); return; }
            PlayerController p = Game.Player;
            if (p == null) return;
            Vector3 ahead = Game.Cam != null ? Game.Cam.FlatForward : p.transform.forward;
            LookArms.ShowAll(PedManager.Ground(p.transform.position + ahead * 3.2f + Vector3.up), Quaternion.LookRotation(-ahead));
        }

        private IEnumerator Demo(ArmKind k)
        {
            PlayerController p = Game.Player;
            if (!CanUse(p) || _wheel)
            {
                Log.Info("Gauntlets: he has to stand on his own feet, in play, with no menu open.");
                yield break;
            }
            _free = true;
            p.PutGunAway();
            Gauntlets.Grant(k);
            Gauntlets.SetMain(k);
            yield return new WaitForSeconds(0.45f);
            if (_move != Move.None) StopMove(p);
            _kind = k;
            _held = true;
            StartFar(p);
            yield return new WaitForSeconds(1.35f);
            _held = false;
            _letGo = true;
        }
    }
}
