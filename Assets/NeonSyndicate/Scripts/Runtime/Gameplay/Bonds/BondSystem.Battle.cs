using UnityEngine;

namespace NeonSyndicate
{
    // The doors a great battle uses: where the Link's line runs, a share for the bond bar, and the pet that stands over him.
    public sealed partial class BondSystem
    {
        /// <summary>How much faster his own blows fill the bond bar now (Rally). 1 normally.</summary>
        public static float BarRate = 1f;

        /// <summary>The line of the Link from his palm to his pet's heart, while it is there and cuts.</summary>
        public bool LineEnds(out Vector3 a, out Vector3 b)
        {
            a = _linePalm;
            b = _lineHeart;
            return _lineOn && _lineAtPlace;
        }

        /// <summary>Puts a share of 0 to 1 into the bond bar.</summary>
        public void AddBond(float share)
        {
            if (share > 0f) FillLink(share / Mathf.Max(0.01f, ResonatorRules.BondRate(HearthCore.Level()) * BarRate));
        }

        /// <summary>
        /// What a beaten swarmer gives back to the bar, times the usual: in a great battle the crowd is so thick that the Link and the one
        /// being would feed on it for ever.
        /// </summary>
        private static float CrowdGives { get { return HeartfallSystem.Running ? HeartfallRules.CrowdGives : 1f; } }

        /// <summary>The facet Long Line of the Heartglass: the Link reaches this much farther before it warns and breaks.</summary>
        private static float LineLonger { get { return HeartfallSystem.Facet(2) ? 2f : 0f; } }

        /// <summary>He is down: his pet stands before him and looks at whoever is nearest. Call it every frame while he lies.</summary>
        internal void StandOver(Vector3 him, Vector3 danger)
        {
            if (_body == null || _lineOn || _formOn) return;
            Vector3 way = MathUtil.Flat(danger - him);
            _body.FightSet = true;
            _body.FightAt = him + (way.sqrMagnitude > 0.01f ? way.normalized : Vector3.forward) * 1.7f;
            _body.FightFace = danger + Vector3.up;
        }

        /// <summary>It snaps at one of them, without leaving him.</summary>
        internal void StandOverStrikes(Vector3 prey)
        {
            if (_body == null || _lineOn || _formOn) return;
            _body.FightFace = prey;
            _body.PlayAction(CreatureAction.Bite, 0.7f, 0.3f, 0.5f, null);
            BattleSounds.Play(BattleSounds.Clip.Swing, WarFamily.Glass, _body.ChestPosition, 0.8f, 0.6f);
        }

        internal void StandOverEnds() { if (_body != null && !_lineOn) _body.FightSet = false; }
    }
}
