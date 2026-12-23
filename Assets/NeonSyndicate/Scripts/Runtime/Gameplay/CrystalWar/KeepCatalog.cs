using System;
using System.Collections.Generic;

namespace NeonSyndicate
{
    /// <summary>
    /// The Heartshard keeps, read from Resources/CrystalWar/keeps_catalog.json with the strict reader (a misspelled
    /// field is an error, not a silent default). Keep ids are a save contract: never rename one. Validate checks every
    /// field and the cross references the caller supplies (factions, creature species, materials). Engine-free.
    /// </summary>
    [Serializable]
    public sealed class KeepCatalog
    {
        public const string CatalogVersion = "CW1";
        public const int MaxKeeps = 8;
        public static readonly string[] Roles = { "Rifleman", "Rusher", "Heavy", "Marksman", "Engineer" };

        public string version = "";
        public List<KeepDefinition> keeps = new List<KeepDefinition>();

        /// <summary>Reads catalog text with the strict reader. Null (and errors) when the text is not a catalog.</summary>
        public static KeepCatalog Read(string text, string fileName, List<string> errors)
        {
            return QuestJson.Read<KeepCatalog>(text, fileName, errors, null);
        }

        public KeepDefinition Find(string id)
        {
            if (id == null || keeps == null) return null;
            foreach (KeepDefinition k in keeps) if (k != null && k.id == id) return k;
            return null;
        }

        public int IndexOf(string id)
        {
            if (id == null || keeps == null) return -1;
            for (int i = 0; i < keeps.Count; i++) if (keeps[i] != null && keeps[i].id == id) return i;
            return -1;
        }

        /// <summary>
        /// True when every keep is complete and consistent. Any known set may be null to skip that cross check
        /// (offline tests pass their own sets; the game passes the live databases).
        /// </summary>
        public bool Validate(ICollection<string> factions, ICollection<string> species, ICollection<string> materials, List<string> errors)
        {
            List<string> e = errors ?? new List<string>();
            int before = e.Count;
            if (version != CatalogVersion) e.Add("version must be \"" + CatalogVersion + "\", found \"" + version + "\"");
            if (keeps == null || keeps.Count == 0 || keeps.Count > MaxKeeps) { e.Add("between 1 and " + MaxKeeps + " keeps are needed"); return false; }
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> strains = new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> owners = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < keeps.Count; i++)
            {
                KeepDefinition k = keeps[i];
                string at = "keeps[" + i + "]";
                if (k == null) { e.Add(at + " is empty"); continue; }
                if (!SafeId(k.id)) e.Add(at + ".id must be 1 to 40 of a to z, 0 to 9 and _");
                else if (!ids.Add(k.id)) e.Add(at + ".id \"" + k.id + "\" is used twice");
                at = "keep " + (string.IsNullOrEmpty(k.id) ? i.ToString() : k.id);
                Text(e, at + ".title", k.title, 60);
                Text(e, at + ".power", k.power, 40);
                Text(e, at + ".captain", k.captain, 40);
                if (!string.IsNullOrEmpty(k.taunt)) Text(e, at + ".taunt", k.taunt, 90);
                if (!SafeId(k.faction)) e.Add(at + ".faction must be a faction id");
                else
                {
                    if (factions != null && !factions.Contains(k.faction)) e.Add(at + ".faction \"" + k.faction + "\" is not a known faction");
                    if (!owners.Add(k.faction)) e.Add(at + ".faction \"" + k.faction + "\" already holds a keep");
                }
                WarFamily family;
                if (!WarFamilies.TryParse(k.family, out family)) e.Add(at + ".family must be Ember, Storm, Void or Glass");
                if (!StrainRules.IsKnown(k.strain)) e.Add(at + ".strain \"" + k.strain + "\" is not a reserved Strain id");
                else
                {
                    if (!strains.Add(k.strain)) e.Add(at + ".strain \"" + k.strain + "\" belongs to another keep");
                    if (WarFamilies.TryParse(k.family, out family) && StrainRules.FamilyOf(k.strain) != family)
                        e.Add(at + ".strain " + k.strain + " belongs to the " + StrainRules.FamilyOf(k.strain) + " family, not " + k.family);
                }
                if (k.pylons < 3 || k.pylons > 4) e.Add(at + ".pylons must be 3 or 4");
                if (k.level < 1 || k.level > 5) e.Add(at + ".level must be 1 to 5");
                if (k.turrets < 0 || k.turrets > 4) e.Add(at + ".turrets must be 0 to 4");
                int crew = 0;
                if (k.garrison == null || k.garrison.Count == 0 || k.garrison.Count > 6) e.Add(at + ".garrison needs 1 to 6 rows");
                else
                    foreach (GarrisonEntry g in k.garrison)
                    {
                        if (g == null || Array.IndexOf(Roles, g.role) < 0) { e.Add(at + ".garrison role must be Rifleman, Rusher, Heavy, Marksman or Engineer"); continue; }
                        if (g.count < 1 || g.count > 4) e.Add(at + ".garrison " + g.role + " count must be 1 to 4");
                        crew += Math.Max(0, g.count);
                    }
                if (crew < 3 || crew > 12) e.Add(at + ".garrison must hold 3 to 12 people");
                if (!string.IsNullOrEmpty(k.waveCreature))
                {
                    if (!SafeId(k.waveCreature)) e.Add(at + ".waveCreature must be a creature species id");
                    else if (species != null && !species.Contains(k.waveCreature)) e.Add(at + ".waveCreature \"" + k.waveCreature + "\" is not a known species");
                }
                if (k.tributeMoney < 0 || k.tributeMoney > 2000) e.Add(at + ".tributeMoney must be 0 to 2000 a day");
                if (k.tributeMaterialCount < 0 || k.tributeMaterialCount > 10) e.Add(at + ".tributeMaterialCount must be 0 to 10 a day");
                if (k.tributeMaterialCount > 0)
                {
                    if (!SafeId(k.tributeMaterial)) e.Add(at + ".tributeMaterial must be a material id");
                    else if (materials != null && !materials.Contains(k.tributeMaterial)) e.Add(at + ".tributeMaterial \"" + k.tributeMaterial + "\" is not a known material");
                }
                if (k.anchors == null || k.anchors.Count == 0 || k.anchors.Count > 6) e.Add(at + ".anchors needs 1 to 6 points");
                else
                    foreach (KeepAnchor a in k.anchors)
                    {
                        if (a == null || !Finite(a.x) || !Finite(a.z)) { e.Add(at + ".anchors holds a broken point"); continue; }
                        if (!KeepPlacementRules.InOutskirts(a.x, a.z)) e.Add(at + ".anchors point " + a.x + ", " + a.z + " is not in the outskirts band");
                    }
            }
            return e.Count == before;
        }

        public static bool SafeId(string s)
        {
            if (string.IsNullOrEmpty(s) || s.Length > 40) return false;
            foreach (char c in s) if (!(c >= 'a' && c <= 'z') && !(c >= '0' && c <= '9') && c != '_') return false;
            return true;
        }

        private static void Text(List<string> e, string what, string s, int max)
        {
            if (string.IsNullOrEmpty(s) || s.Trim().Length == 0) { e.Add(what + " is missing"); return; }
            if (s.Length > max) e.Add(what + " is longer than " + max + " characters");
            if (s.IndexOf('\n') >= 0 || s.IndexOf('\r') >= 0) e.Add(what + " must be one line");
            if (s.IndexOf('\u2013') >= 0 || s.IndexOf('\u2014') >= 0) e.Add(what + " must not use dash characters");
        }

        private static bool Finite(float f) { return !float.IsNaN(f) && !float.IsInfinity(f); }
    }

    /// <summary>One Heartshard keep: who holds it, its family and Strain, its ward, its garrison, its tribute and where it may stand.</summary>
    [Serializable]
    public sealed class KeepDefinition
    {
        /// <summary>Save contract: never rename.</summary>
        public string id = "";
        public string title = "";
        /// <summary>The syndicate's faction id (FactionDb).</summary>
        public string faction = "";
        /// <summary>Ember, Storm, Void or Glass.</summary>
        public string family = "";
        /// <summary>The syndicate's signature power, as players know it.</summary>
        public string power = "";
        /// <summary>The Strain id an echo of this shard becomes (StrainRules).</summary>
        public string strain = "";
        public int pylons = 3;
        public int level = 1;
        public List<GarrisonEntry> garrison = new List<GarrisonEntry>();
        /// <summary>The champion captain's title (a name is rolled under it).</summary>
        public string captain = "";
        /// <summary>What the captain says once when a siege begins (may be empty).</summary>
        public string taunt = "";
        /// <summary>Turrets on the walls.</summary>
        public int turrets;
        /// <summary>An optional crystal creature species that joins the peaks of the waves.</summary>
        public string waveCreature = "";
        public int tributeMoney;
        public string tributeMaterial = "";
        public int tributeMaterialCount;
        /// <summary>Where the keep may stand, in order of preference; the plot nearest the syndicate's Turf wins.</summary>
        public List<KeepAnchor> anchors = new List<KeepAnchor>();

        public WarFamily Family
        {
            get { WarFamily f; return WarFamilies.TryParse(family, out f) ? f : WarFamily.Ember; }
        }

        public int Crew
        {
            get { int n = 0; if (garrison != null) foreach (GarrisonEntry g in garrison) if (g != null) n += Math.Max(0, g.count); return n; }
        }
    }

    /// <summary>One row of a garrison: a squad role and how many.</summary>
    [Serializable]
    public sealed class GarrisonEntry
    {
        public string role = "";
        public int count;
    }

    /// <summary>A preferred point for a keep on the outskirts (metres, east and north).</summary>
    [Serializable]
    public sealed class KeepAnchor
    {
        public float x;
        public float z;
    }
}
