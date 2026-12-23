using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The Crystal War (sprint CW1, Heartshard Siege), live side. It reads the keep catalog, owns the SiegeBook (where every
    /// rule lives), saves it through IWorldSystem (SaveData.CrystalWar), and drives the keeps, garrisons, sieges, Strains
    /// and the War Clock in its partials. The book decides; this class and its views only display and forward requests.
    /// Game.cs is byte-frozen, so the system keeps its own static Instance (like StarterHabitat). If the catalog cannot be
    /// read the war stays off for the session and a save keeps its block exactly as it was loaded.
    /// </summary>
    public sealed partial class CrystalWarSystem : MonoBehaviour, IWorldSystem
    {
        /// <summary>Every Console line of the war starts with this.</summary>
        public const string LogPrefix = "[CW1] ";
        public const string CatalogResource = "CrystalWar/keeps_catalog";

        public static CrystalWarSystem Instance { get; private set; }

        public SiegeBook Book { get; private set; }
        public KeepCatalog Catalog { get; private set; }
        /// <summary>Why the war is off this session, or null while it runs.</summary>
        public string Problem { get; private set; }

        private CityLayout _layout;
        private CrystalWarSave _held;
        private readonly List<WarEvent> _events = new List<WarEvent>();

        public static void ResetStatics()
        {
            Instance = null;
        }

        /// <summary>Boot step "Crystal war": reads and checks the catalog, creates the book, registers the save block.</summary>
        public void Init(CityLayout layout)
        {
            Instance = this;
            _layout = layout;
            WorldSystems.Register(this);
            GameExtras.Boot(transform.parent, layout);
            try
            {
                Catalog = LoadCatalog();
                Book = new SiegeBook(Catalog, Game.Seed);
                Log.Info(LogPrefix + "Crystal War ready: " + Catalog.keeps.Count + " Heartshard keeps (" + KeepNames() + ").");
            }
            catch (Exception e)
            {
                Book = null;
                Problem = "The keep catalog could not be used: " + e.Message;
                Log.Warn(LogPrefix + Problem + " The war is off this session; saves keep its block unchanged.");
                return;
            }
            InitParts();
        }

        /// <summary>Reads Resources/CrystalWar/keeps_catalog.json strictly and checks it against the live databases.</summary>
        private static KeepCatalog LoadCatalog()
        {
            TextAsset source = Resources.Load<TextAsset>(CatalogResource);
            if (source == null) throw new InvalidOperationException("Resources/" + CatalogResource + ".json is missing.");
            List<string> errors = new List<string>();
            KeepCatalog catalog = KeepCatalog.Read(source.text, "keeps_catalog.json", errors);
            if (catalog == null || errors.Count > 0) throw new InvalidOperationException(string.Join("; ", errors.ToArray()));
            List<string> factions = new List<string>(), species = new List<string>(), materials = new List<string>();
            foreach (FactionDef f in FactionDb.All) factions.Add(f.Id);
            foreach (CreatureSpecies s in CreatureSpeciesDb.All) if (!s.Boss) species.Add(s.Id);
            foreach (MaterialDef m in MaterialDb.All) materials.Add(m.Id);
            if (!catalog.Validate(factions, species, materials, errors)) throw new InvalidOperationException(string.Join("; ", errors.ToArray()));
            foreach (KeepDefinition k in catalog.keeps)
            {
                FactionDef f = FactionDb.Get(k.faction);
                if (f == null || f.Kind != FactionKind.Syndicate || Gangs.Get(f.GangId) == null)
                    throw new InvalidOperationException(k.id + " must belong to a syndicate with a street gang.");
            }
            return catalog;
        }

        private string KeepNames()
        {
            List<string> names = new List<string>();
            foreach (KeepDefinition k in Catalog.keeps) names.Add(k.title);
            return string.Join(", ", names.ToArray());
        }

        // ================================================================== saves (IWorldSystem)

        public void ResetAll()
        {
            _held = null;
            if (Book == null) return;
            Book.Reset();
            OnWarReplaced();
        }

        public void Capture(SaveData d)
        {
            if (d == null) return;
            if (Book != null) d.CrystalWar = Book.Capture();
            else if (_held != null) d.CrystalWar = _held;
        }

        public void Restore(SaveData d)
        {
            CrystalWarSave block = d != null ? d.CrystalWar : null;
            if (Book == null)
            {
                _held = block;
                return;
            }
            Book.Restore(block);
            OnWarReplaced();
            Log.Info(LogPrefix + "War restored: " + Summary());
        }

        // ================================================================== the game's state, as the war sees it

        /// <summary>The absolute in-game hour (day one starts at 0; one in-game hour is two real minutes).</summary>
        public static float NowHours
        {
            get { return Game.Atmo != null ? WarClockRules.AbsoluteHours(Game.Atmo.Day, Game.Atmo.Hours) : 0f; }
        }

        /// <summary>A story mission (or anything run as one) is playing: the war never starts or fights then.</summary>
        public static bool StoryMission
        {
            get { return Game.Missions != null && Game.Missions.Active != null; }
        }

        /// <summary>The war is open in Free Roam at once and in the story after the prologue.</summary>
        public static bool WarOpen
        {
            get { return Game.Root != null && (Game.Root.FreeRoam || (Game.Missions != null && Game.Missions.StoryProgress >= 1)); }
        }

        /// <summary>One line on the whole war, for the Console and the debug page.</summary>
        public string Summary()
        {
            if (Book == null) return Problem ?? "off";
            List<string> parts = new List<string>();
            for (int i = 0; i < Book.Count; i++)
            {
                KeepStatus s = Book.Status(Book.IdAt(i));
                parts.Add(Catalog.keeps[i].title + " " + s.State);
            }
            return string.Join(", ", parts.ToArray()) + "; Strains " + Book.StrainsOwned.Count + ", echoes " + Book.PendingEchoes.Count;
        }

        private void Note(string text, float seconds = 5f)
        {
            if (Game.Hud != null) Game.Hud.Notify(text, seconds);
        }

        private void Banner(string title, string text, Color color, float seconds = 5f)
        {
            if (Game.Hud != null) Game.Hud.Banner(title, text, color, seconds);
        }

        private void OnDestroy()
        {
            DisposeParts();
            WorldSystems.All.Remove(this);
            if (Instance == this) Instance = null;
        }
    }
}
