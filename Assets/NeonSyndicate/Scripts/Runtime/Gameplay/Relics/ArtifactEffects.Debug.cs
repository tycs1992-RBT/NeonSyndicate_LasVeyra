using UnityEngine;

namespace NeonSyndicate
{
    // The effects one by one for F2 > Artifacts and the test bot, whatever he wears.
    public sealed partial class ArtifactEffects
    {
        /// <summary>How long the ones that only change a number stay on for a look, and the blow the others start from.</summary>
        private const float TrialSeconds = 10f, TrialBlow = 60f;

        private float _trialUntil;

        /// <summary>What waits, stands or counts now.</summary>
        internal string State
        {
            get
            {
                return "heavies " + _heavies + ", row " + _row + ", glass " + (ReferenceEquals(_glassWho, null) ? "none" : Mathf.Max(0f, _glassUntil - Time.time).ToString("0.0") + " s") +
                    ", glass rests " + Mathf.Max(0f, _glassNext - Time.time).ToString("0.0") + " s, tear " + Mathf.Max(0f, _tearUntil - Time.time).ToString("0.0") + " s, bolts home " + _homingCount +
                    ", hidden shown " + _shown.Count + ", charm " + (_charm != null ? "on" : "off") + ", plinth " + _at;
            }
        }

        /// <summary>One effect, once, on the nearest enemy within 25 m.</summary>
        internal string Fire(int id)
        {
            PlayerController p = Game.Player;
            if (p == null || p.Combat == null || ArmWeapons.Instance == null) return "he is not in the world";
            Vector3 chest = p.ChestPosition;
            ArmWeapons.Instance.FoesNear(p, chest, 25f, _near);
            CharacterBase foe = null;
            float least = float.MaxValue;
            for (int i = 0; i < _near.Count; i++)
            {
                float d = (_near[i].ChestPosition - chest).sqrMagnitude;
                if (d >= least || !ArmWeapons.MayHit(_near[i])) continue;
                least = d;
                foe = _near[i];
            }
            _near.Clear();
            string on = foe != null ? foe.name + " at " + Mathf.Sqrt(least).ToString("0.0") + " m" : "";
            bool needs = id == ArtifactRules.KilnHeart || id == ArtifactRules.ChoirLens || id == ArtifactRules.StormcageKey || id == ArtifactRules.RimeMirror || id == ArtifactRules.VeilCompass || id == ArtifactRules.HarvestSickle;
            if (needs && foe == null) return "no enemy within 25 m";
            switch (id)
            {
                case ArtifactRules.KilnHeart:
                    Erupt(p, foe, foe.ChestPosition, foe.transform.position, TrialBlow);
                    return "burst on " + on + " for " + (TrialBlow * ArtifactRules.KilnShare).ToString("0");
                case ArtifactRules.ChoirLens:
                    SendHome(foe, chest + p.transform.forward * 0.6f, 24f, WarFamily.Storm);
                    return "a bolt of " + ArtifactRules.Returned(24f).ToString("0") + " flies to " + on;
                case ArtifactRules.TideKnot:
                    PullTogether(p, p.transform.position);
                    return "pulled toward him";
                case ArtifactRules.StormcageKey:
                    _met.Clear();
                    _met.Add(foe);
                    Leap(p, foe.ChestPosition, TrialBlow);
                    int leaps = _met.Count - 1;
                    _met.Clear();
                    return "leapt from " + on + " to " + leaps + " more (it needs others within 8 m of it)";
                case ArtifactRules.RimeMirror:
                    Encase(foe);
                    return "glass on " + on;
                case ArtifactRules.VeilCompass:
                    Tear(foe.transform.position);
                    return "a tear at " + on + ", " + _shown.Count + " hidden things on the map";
                case ArtifactRules.BrannochsKnuckle:
                    FeedBond(p);
                    return "35 percent for the Bond bar (it fills only while a pet is out)";
                case ArtifactRules.HordeCrown:
                    for (int i = 0; i < 5; i++) OneMore();
                    return "five kills in a row: x" + RelicMods.Worth.ToString("0.00");
                case ArtifactRules.HarvestSickle:
                    Harvest(foe.ChestPosition, foe.transform.position, GauntletRules.Family(Gauntlets.Main));
                    return "one crystal from " + on;
                case ArtifactRules.DeepcoilScale:
                    _tagAsk = true;
                    break;
                case ArtifactRules.KeepbreakerSigil:
                    _farKills++;
                    break;
            }
            // The ones that only change a number: on for a while, then back to what he wears.
            RelicMods.Put(id);
            _trialUntil = Time.time + TrialSeconds;
            return "its numbers are on for " + TrialSeconds.ToString("0") + " seconds" + (id == ArtifactRules.ReadersEye ? ": look at an enemy far away" : "");
        }

        private void StepTrial()
        {
            if (_trialUntil <= 0f || Time.time < _trialUntil) return;
            _trialUntil = 0f;
            RelicMods.Put(Artifacts.Worn);
        }
    }
}
