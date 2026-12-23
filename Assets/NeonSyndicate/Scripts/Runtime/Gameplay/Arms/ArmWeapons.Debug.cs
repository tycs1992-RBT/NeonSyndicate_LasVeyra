using System.Collections;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>One line each to look at an arm weapon in Play mode without earning it, for captures and checks.</summary>
    public sealed partial class ArmWeapons
    {
        /// <summary>Chooses an arm weapon and uses it in full, without cost: 0 blade (all three cuts), 1 cannon (full charge), 2 fist (punch and slam), 3 shield (up, then thrown).</summary>
        public static void DebugUse(int kind)
        {
            if (Instance != null) Instance.StartCoroutine(Instance.Demo((ArmKind)Mathf.Clamp(kind, 0, ArmRules.Count - 1)));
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
                Log.Info("Arm weapons: he has to stand on his own feet, in play, with no menu open.");
                yield break;
            }
            _free = true;
            if (_out) PutAway(p);
            _kind = k;
            BringOut(p);
            yield return new WaitForSeconds(0.45f);
            Press(p);
            if (k == ArmKind.Ember)
            {
                yield return new WaitForSeconds(0.25f);
                Press(p);
                yield return new WaitForSeconds(0.45f);
                Press(p);
            }
            else if (k == ArmKind.Void)
            {
                yield return new WaitForSeconds(0.75f);
                Press(p);
            }
            else
            {
                yield return new WaitForSeconds(k == ArmKind.Storm ? 1.35f : 1.8f);
                Release();
            }
        }
    }
}
