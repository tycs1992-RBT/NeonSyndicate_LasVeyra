using System;
using System.Collections.Generic;

namespace NeonSyndicate
{
    /// <summary>
    /// How hard each keep is, as one number made from its data: the crew by role, the wall turrets, the captain, the keep's
    /// level and its pylons. The keeps are meant to get harder in the order below, and no keep may bring more people than
    /// the first ones did (the live enemy caps stay as they are; gear score and city tier scale the fighters themselves).
    /// Engine-free and tested offline.
    /// </summary>
    public static class KeepBalance
    {
        /// <summary>The order in which the keeps get harder (faction ids).</summary>
        public static readonly string[] Order =
        {
            "ember_court", "static_saints", "brass_union", "glass_jury", "quartz_kings", "roof_oni", "mirage_lotus", "canal_choir"
        };

        /// <summary>The largest crew a keep may have beside its captain: what the first keeps have.</summary>
        public const int MaxCrew = 6;
        /// <summary>What a captain is worth against a plain rifleman.</summary>
        public const float CaptainWeight = 3f;
        /// <summary>What one wall turret is worth against a plain rifleman.</summary>
        public const float TurretWeight = 0.6f;
        /// <summary>What one pylon that has to be broken is worth against a plain rifleman.</summary>
        public const float PylonWeight = 0.5f;

        /// <summary>What one fighter of a role is worth against a plain rifleman.</summary>
        public static float RoleWeight(string role)
        {
            switch (role)
            {
                case "Rusher": return 1.1f;
                case "Marksman": return 1.3f;
                case "Engineer": return 1.4f;
                case "Heavy": return 2f;
                default: return 1f;
            }
        }

        /// <summary>One number for how hard a keep is.</summary>
        public static float Threat(KeepDefinition k)
        {
            if (k == null) return 0f;
            float people = CaptainWeight;
            if (k.garrison != null)
                foreach (GarrisonEntry g in k.garrison) if (g != null) people += Math.Max(0, g.count) * RoleWeight(g.role);
            return (people + k.turrets * TurretWeight) * OnslaughtRules.LevelFactor(k.level) + k.pylons * PylonWeight;
        }

        /// <summary>Everything wrong with the balance of a catalog, in plain words (empty when it is fine).</summary>
        public static List<string> Problems(KeepCatalog catalog)
        {
            List<string> wrong = new List<string>();
            float last = 0f;
            foreach (string faction in Order)
            {
                KeepDefinition k = null;
                foreach (KeepDefinition d in catalog.keeps) if (d.faction == faction) k = d;
                if (k == null) { wrong.Add(faction + " has no keep"); continue; }
                float threat = Threat(k);
                if (threat <= last + 0.4f) wrong.Add(k.title + " is not clearly harder than the keep before it (" + threat.ToString("0.0") + " after " + last.ToString("0.0") + ")");
                if (k.Crew > MaxCrew) wrong.Add(k.title + " brings " + k.Crew + " people, at most " + MaxCrew + " are allowed");
                last = threat;
            }
            return wrong;
        }
    }
}
