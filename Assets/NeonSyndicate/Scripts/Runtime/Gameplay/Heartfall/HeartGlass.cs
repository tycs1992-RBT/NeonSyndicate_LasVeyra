using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Heartglass on his hands: five narrow petals round a small heart on the back of each gauntlet, one for each facet he owns. Only a
    /// Heartfall gives them. All five close into one burning heart.
    /// </summary>
    public sealed class HeartGlass : MonoBehaviour
    {
        private const float Lift = 0.052f, Petal = 0.8f;
        private static HeartGlass _here;
        private readonly Transform[] _hand = new Transform[2];
        private readonly GameObject[] _rose = new GameObject[2];
        private int _shown = -1;
        private float _next;

        internal static void ResetStatics() { _here = null; }

        internal static void Make(Transform parent)
        {
            if (_here != null) return;
            GameObject go = new GameObject("Heartglass");
            go.transform.SetParent(parent, false);
            _here = go.AddComponent<HeartGlass>();
        }

        /// <summary>The count changed.</summary>
        internal static void Refresh() { if (_here != null) { _here._shown = -1; _here._next = 0f; } }

        private void LateUpdate()
        {
            if (Time.unscaledTime >= _next)
            {
                _next = Time.unscaledTime + 1f;
                Look();
            }
            if (_rose[0] == null || Game.Player == null) return;
            bool on = HandGearShows();
            for (int i = 0; i < 2; i++)
            {
                if (_rose[i] == null || _hand[i] == null) continue;
                if (_rose[i].activeSelf != on) _rose[i].SetActive(on);
                if (!on) continue;
                Transform h = _hand[i];
                // The back of the hand, a little towards the wrist.
                Vector3 back = BackOf(h, i == 0), along = h.up;
                _rose[i].transform.SetPositionAndRotation(h.position + along * 0.05f + back * Lift, Quaternion.LookRotation(along, back));
            }
        }

        private static Vector3 BackOf(Transform hand, bool left) { return left ? -hand.right : hand.right; }

        private static bool HandGearShows() { return Game.Player.Rig != null && Game.Player.gameObject.activeInHierarchy && !(Game.Bonds != null && Game.Bonds.Whole); }

        private void Look()
        {
            int glass = HeartfallSystem.Save.Glass;
            PlayerController p = Game.Player;
            if (p == null || p.Rig == null) return;
            if (glass == _shown && (glass == 0 || (_hand[0] != null && _rose[0] != null))) return;
            _shown = glass;
            for (int i = 0; i < 2; i++) if (_rose[i] != null) Destroy(_rose[i]);
            _hand[0] = p.Rig.HandL;
            _hand[1] = p.Rig.HandR;
            if (glass == 0) return;
            bool whole = (glass & 0x1f) == 0x1f;
            for (int i = 0; i < 2; i++)
            {
                GameObject rose = new GameObject("Heartglass rose");
                rose.transform.SetParent(transform, false);
                for (int k = 0; k < 5; k++)
                {
                    if ((glass & (1 << k)) == 0) continue;
                    GameObject petal = HeartParts.Make("heart_petal", rose.transform, "heart", HeartParts.Gold, false);
                    petal.transform.localRotation = Quaternion.Euler(whole ? -18f : 6f, 72f * k, 0f);
                    petal.transform.localScale = Vector3.one * Petal;
                }
                GameObject core = HeartParts.Make("heart_core", rose.transform, "heart", HeartParts.White, false);
                core.transform.localScale = Vector3.one * (whole ? 1.15f : 0.8f);
                _rose[i] = rose;
            }
        }
    }
}
