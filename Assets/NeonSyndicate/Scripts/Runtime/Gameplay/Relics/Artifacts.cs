using System;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The twelve Artifacts: which are his for good, the one he wears, and the spark on the newest. All of it lives in the save
    /// block of the crystal battle (BattleSave). One is worn at a time, never changed in a fight, and none is ever lost. What the
    /// worn one does is in ArtifactEffects, and in RelicMods for the numbers that others read. The ones that are earned and
    /// not found are counted in Artifacts.Earn.cs.
    /// </summary>
    public static partial class Artifacts
    {
        public const string LogPrefix = "[ARTIFACT] ";
        /// <summary>Where the page is, in the words he reads.</summary>
        public const string PageWords = "Pause > GAUNTLETS, the ARTIFACT socket";
        /// <summary>Why it cannot be changed now.</summary>
        public const string InAFight = "Not in a fight. Wait until it is over.";

        /// <summary>One was found, put on or taken off, or another save was loaded.</summary>
        public static event Action Changed;

        private static BattleSave _seen;

        private static BattleSave Book { get { return Gauntlets.Save; } }

        /// <summary>Forgets who listens and which save it knows (GameExtras.ResetStatics).</summary>
        public static void ResetStatics()
        {
            Changed = null;
            _seen = null;
            ResetEarn();
        }

        // ================================================================== what is his

        /// <summary>One bit for each he owns.</summary>
        public static int Bits { get { return Book.Artifacts & ArtifactRules.All; } }

        public static int Count { get { return ArtifactRules.CountOf(Bits); } }

        public static bool Owns(int id) { return ArtifactRules.Owns(Bits, id); }

        /// <summary>The one he wears, or -1.</summary>
        public static int Worn
        {
            get
            {
                BattleSave s = Book;
                return ArtifactRules.Owns(s.Artifacts, s.Artifact) ? s.Artifact : -1;
            }
        }

        public static bool Wears(int id) { return id >= 0 && Worn == id; }

        /// <summary>The last one he got, as long as he has not stood before its plinth, or -1.</summary>
        public static int Newest
        {
            get
            {
                BattleSave s = Book;
                return ArtifactRules.Owns(s.Artifacts, s.ArtifactNew) ? s.ArtifactNew : -1;
            }
        }

        /// <summary>An Artifact is never changed in a fight.</summary>
        public static bool MayChange { get { return !CombatDirector.InCombat && !CrewBattle.Clashing && !RingSystem.BoutRunning; } }

        /// <summary>
        /// Gives one for good. False when it is his already. A line on the screen says its name and what it does; the very
        /// first one is worn at once, and the line says where to change it.
        /// </summary>
        public static bool Grant(int id)
        {
            if (!ArtifactRules.Valid(id)) return false;
            BattleSave s = Book;
            if (ArtifactRules.Owns(s.Artifacts, id)) return false;
            bool first = (s.Artifacts & ArtifactRules.All) == 0;
            s.Artifacts = ArtifactRules.With(s.Artifacts, id);
            s.ArtifactNew = id;
            if (first) s.Artifact = id;
            Log.Info(LogPrefix + ArtifactRules.Name(id) + " is his now (" + Count + " of " + ArtifactRules.Count + (first ? ", worn at once)" : ")"));
            RaiseChanged();
            if (first) ArtifactEffects.NoteWorn();
            Announce(id, first);
            return true;
        }

        /// <summary>Puts one on that he owns, or takes it off (-1). False in a fight, for one he does not own, and when nothing changes.</summary>
        public static bool Wear(int id)
        {
            if (!MayChange || !Put(id)) return false;
            if (id >= 0) MoveBook.Used("artifact.wear");
            return true;
        }

        private static bool Put(int id)
        {
            if (id >= 0 && !Owns(id)) return false;
            if (id < 0) id = -1;
            if (Worn == id) return false;
            Book.Artifact = id;
            Log.Info(LogPrefix + (id < 0 ? "none is worn now" : ArtifactRules.Name(id) + " is worn now"));
            RaiseChanged();
            ArtifactEffects.NoteWorn();
            return true;
        }

        /// <summary>He stood before the plinth of the newest one: its spark goes out.</summary>
        internal static void Seen(int id)
        {
            BattleSave s = Book;
            if (id < 0 || s.ArtifactNew != id) return;
            s.ArtifactNew = -1;
            Show();
        }

        // ================================================================== telling others

        /// <summary>Sets the numbers of the worn one, shows the hall and tells everyone who listens.</summary>
        internal static void RaiseChanged()
        {
            _seen = Book;
            RelicMods.Put(Worn);
            Show();
            if (Changed != null) Changed();
        }

        private static void Show() { Reliquary.Refresh(Bits, Worn, Newest); }

        /// <summary>Another save was loaded or a new game began: everything is set again. ArtifactEffects calls it each frame.</summary>
        internal static void Follow()
        {
            if (!ReferenceEquals(_seen, Book)) RaiseChanged();
        }

        private static void Announce(int id, bool worn)
        {
            if (Game.Hud == null) return;
            string head = "ARTIFACT: " + ArtifactRules.Name(id).ToUpperInvariant();
            string text = ArtifactRules.Line(id) + (worn ? " You wear it now. Change it at " + PageWords + "." : " Wear it at " + PageWords + ", or at its plinth at home.");
            if (RingSystem.BoutRunning) Game.Hud.Notify(head + ". " + text, 7f);
            else Game.Hud.Banner(head, text, ArtifactLook.Light((int)ArtifactRules.Family(id)), 8f);
            MoveBook.Teach("artifact.wear");
            if (!worn) MoveBook.Teach("artifact.hall");
            PlayerController p = Game.Player;
            if (p == null) return;
            ArmSounds.Play(ArmSounds.Clip.Grow, p.ChestPosition, 1f, 0.6f, 90f);
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.CrystalChime, 0.6f, 0.8f);
        }
    }
}
