using System;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The Artifacts that do not lie in a place are earned by what he does anyway: gold medals in the Proving Ring, a great
    /// breach, steles, crystal nodes, keeps. Nobody has to call for them; the counts are read twice a second at most, and one is
    /// handed over only when no fight goes on. Steles and nodes belong to the hidden places, which say their number with Told.
    /// </summary>
    public static partial class Artifacts
    {
        /// <summary>Seconds between two looks, seconds between two looks at the keeps, and the pause after one was handed over.</summary>
        private const float LookEvery = 0.5f, KeepsEvery = 2f, Apart = 9f;

        private static BattleSave _counted;
        private static int _steles, _nodes, _keeps, _keepsRevision;
        private static float _lookAt, _keepsAt;

        private static void ResetEarn()
        {
            ForgetCounts();
            _counted = null;
            _lookAt = 0f;
        }

        /// <summary>The numbers told belong to one save: with another one they start at nothing.</summary>
        private static void CountHere()
        {
            if (ReferenceEquals(_counted, Book)) return;
            ForgetCounts();
            _counted = Book;
        }

        private static void ForgetCounts()
        {
            _steles = 0;
            _nodes = 0;
            _keeps = 0;
            _keepsRevision = -1;
            _keepsAt = 0f;
        }

        /// <summary>
        /// The hidden places say how many steles were read ("Steles") or crystal nodes were cut ("NodesCut") in this save: at
        /// load and whenever the number changes. The number is the whole count, never a step.
        /// </summary>
        public static void Told(string what, int count)
        {
            CountHere();
            if (string.IsNullOrEmpty(what)) return;
            if (what.IndexOf("stele", StringComparison.OrdinalIgnoreCase) >= 0) _steles = Mathf.Max(0, count);
            else if (what.IndexOf("node", StringComparison.OrdinalIgnoreCase) >= 0) _nodes = Mathf.Max(0, count);
            else Log.Warn(LogPrefix + "Told: nothing is counted under \"" + what + "\". Use \"Steles\" or \"NodesCut\".");
        }

        /// <summary>Gold medals in the Proving Ring.</summary>
        private static int GoldMedals
        {
            get
            {
                int[] medals = Book.TrialMedal;
                int n = 0;
                for (int i = 0; medals != null && i < medals.Length; i++) if (medals[i] >= 3) n++;
                return n;
            }
        }

        /// <summary>Won breaches of the third tier and above.</summary>
        private static int GreatBreaches
        {
            get
            {
                HordeSave horde = HordeSystem.Book;
                int n = 0;
                for (int i = ArtifactRules.BreachTier - 1; horde != null && horde.WinsByTier != null && i < horde.WinsByTier.Length; i++) n += horde.WinsByTier[i];
                return n;
            }
        }

        /// <summary>Keeps he holds. The book of keeps makes a new record for each question, so it is asked only when it changed.</summary>
        private static int KeepsHeld
        {
            get
            {
                CrystalWarSystem war = CrystalWarSystem.Instance;
                SiegeBook book = war != null ? war.Book : null;
                if (book == null) return 0;
                if (book.Revision == _keepsRevision || Time.unscaledTime < _keepsAt) return _keeps;
                _keepsRevision = book.Revision;
                _keepsAt = Time.unscaledTime + KeepsEvery;
                int n = 0;
                for (int i = 0; i < book.Count; i++)
                {
                    KeepStatus s = book.Status(book.IdAt(i));
                    if (s != null && s.State == SiegeState.Claimed) n++;
                }
                _keeps = n;
                return n;
            }
        }

        /// <summary>How far he is with one that is counted (never more than it asks for), 0 for one that lies in a place.</summary>
        public static int Have(int id)
        {
            CountHere();
            int n;
            switch (id)
            {
                case ArtifactRules.BrannochsKnuckle: n = GoldMedals; break;
                case ArtifactRules.HordeCrown: n = GreatBreaches; break;
                case ArtifactRules.ReadersEye: n = _steles; break;
                case ArtifactRules.HarvestSickle: n = _nodes; break;
                case ArtifactRules.KeepbreakerSigil: n = KeepsHeld; break;
                default: return 0;
            }
            return Mathf.Min(n, ArtifactRules.Needs(id));
        }

        /// <summary>Looks whether one of the counted ones is earned and hands over one at a time. ArtifactEffects calls it while he plays.</summary>
        internal static void Watch()
        {
            float now = Time.unscaledTime;
            if (now < _lookAt) return;
            _lookAt = now + LookEvery;
            CountHere();
            if (Bits == ArtifactRules.All || !MayChange || HordeSystem.InBreach) return;
            int due = ArtifactRules.Earned(GoldMedals, GreatBreaches, _steles, _nodes, KeepsHeld) & ~Bits;
            for (int i = 0; due != 0 && i < ArtifactRules.Count; i++)
            {
                if (!ArtifactRules.Owns(due, i)) continue;
                // One line at a time: the next one waits until this one was read.
                _lookAt = now + Apart;
                Grant(i);
                return;
            }
        }
    }
}
