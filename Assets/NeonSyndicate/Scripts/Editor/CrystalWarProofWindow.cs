#if UNITY_EDITOR
using System;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NeonSyndicate.Editor
{
    /// <summary>
    /// The Crystal War proof route (CW1 step 9), in the Fantasy acceptance pattern. Neon Syndicate > Acceptance > Verify
    /// Crystal War (or VerifyCrystalWar.cmd at the repository root, which calls OpenFromCommandLine) backs up the saves,
    /// opens the game scene, enters Play Mode, starts Free Roam, and runs CrystalWarProof: every keep in this world is
    /// visited and sieged through debug requests, with Game view pictures before, ward down, during the siphon and
    /// claimed, plus proof.json, in UserCaptures/CrystalWarProof/&lt;timestamp&gt;/ (git-ignored). Play Mode stops when it
    /// finishes. Running it is not acceptance: Tyler still looks at the pictures and plays.
    /// </summary>
    public sealed class CrystalWarProofWindow : EditorWindow
    {
        private const string Key = "NSLV.CrystalWarProof.";
        /// <summary>The whole route (boot, Free Roam, three keeps) must finish within this many seconds.</summary>
        private const double Deadline = 600d;

        private string _message = "Not run yet. Press Run: Unity enters Play Mode, starts Free Roam and sieges every keep with debug requests.";

        private static string ProjectRoot { get { return Path.GetDirectoryName(Application.dataPath); } }

        [MenuItem("Neon Syndicate/Acceptance/Verify Crystal War", false, 3410)]
        public static void Open()
        {
            CrystalWarProofWindow w = GetWindow<CrystalWarProofWindow>("Crystal War Proof");
            w.minSize = new Vector2(520f, 300f);
            w.Show();
        }

        /// <summary>The command line entry (VerifyCrystalWar.cmd): opens the window and starts the route once Unity is ready.</summary>
        public static void OpenFromCommandLine()
        {
            // Kept in the session, so a script reload while Unity finishes importing does not lose the request.
            SessionState.SetBool(Key + "Auto", true);
            Open();
        }

        private void OnEnable()
        {
            _message = SessionState.GetString(Key + "Message", _message);
            EditorApplication.update += Tick;
        }

        private void OnDisable()
        {
            EditorApplication.update -= Tick;
        }

        private static bool Awaiting
        {
            get { return SessionState.GetBool(Key + "Await", false); }
            set { SessionState.SetBool(Key + "Await", value); }
        }

        private void Say(string message)
        {
            _message = message;
            SessionState.SetString(Key + "Message", message);
            Repaint();
        }

        /// <summary>Backs up the saves, opens the game scene and enters Play Mode; Tick does the rest.</summary>
        private void Begin()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Say("Stop Play Mode first, then press Run."); return; }
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) { Say("Wait for Unity to finish compiling and importing, then press Run."); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) { Say("Cancelled; the open scene was kept."); return; }
            string stamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
            string folder = Path.Combine(ProjectRoot, "UserCaptures/CrystalWarProof", stamp);
            Directory.CreateDirectory(folder);
            int saves = BackupSaves(Path.Combine(ProjectRoot, "UserBackups/CrystalWarProof", stamp));
            string sha, branch, reason;
            string commit = GitRefReader04E.TryRead(ProjectRoot, out sha, out branch, out reason) ? sha + " (" + branch + ")" : "unknown: " + reason;
            SessionState.SetString(Key + "Folder", folder);
            SessionState.SetString(Key + "Commit", commit);
            SessionState.SetBool(Key + "Issued", false);
            SessionState.SetBool(Key + "Started", false);
            SessionState.SetString(Key + "Deadline", (EditorApplication.timeSinceStartup + Deadline).ToString(CultureInfo.InvariantCulture));
            global::NeonSyndicate.EditorTools.NeonSyndicateSetup.RunSetup(false);
            EditorSceneManager.OpenScene(global::NeonSyndicate.EditorTools.NeonSyndicateSetup.ScenePath, OpenSceneMode.Single);
            Awaiting = true;
            Say("Starting the game (" + saves + " save files backed up to UserBackups/CrystalWarProof/" + stamp + "). Nothing has been observed yet.");
            EditorApplication.isPlaying = true;
        }

        private static int BackupSaves(string folder)
        {
            int copied = 0;
            Directory.CreateDirectory(folder);
            foreach (int revision in new[] { 0, 2, 3, 4, 5, 6, 7, 8, 9, 10 })
                for (int slot = 0; slot <= SaveSystem.Slots; slot++)
                {
                    string path = SaveSystem.PathFor(slot, revision);
                    foreach (string source in new[] { path, SaveFileTransaction.BackupPath(path), SaveFileTransaction.TempPath(path) })
                        if (File.Exists(source)) { File.Copy(source, Path.Combine(folder, Path.GetFileName(source)), false); copied++; }
                }
            return copied;
        }

        private void Tick()
        {
            if (SessionState.GetBool(Key + "Auto", false) && !EditorApplication.isCompiling && !EditorApplication.isUpdating && !EditorApplication.isPlayingOrWillChangePlaymode)
            {
                SessionState.SetBool(Key + "Auto", false);
                Begin();
            }
            if (Awaiting && !EditorApplication.isPlayingOrWillChangePlaymode)
            {
                // Play Mode ended before the route did: never resume an old route in a later, ordinary Play session.
                Awaiting = false;
                Say("Stopped: Play Mode ended before the route finished. Press Run to start again.");
                return;
            }
            if (!Awaiting || !EditorApplication.isPlaying) return;
            double deadline;
            if (double.TryParse(SessionState.GetString(Key + "Deadline", "0"), NumberStyles.Float, CultureInfo.InvariantCulture, out deadline) &&
                EditorApplication.timeSinceStartup > deadline)
            {
                Awaiting = false;
                Say("BLOCKED: the route did not finish within ten minutes. Keep the first red Console error.");
                EditorApplication.isPlaying = false;
                return;
            }
            if (!SessionState.GetBool(Key + "Issued", false) && Game.State == GameState.Title && Game.Root != null)
            {
                SessionState.SetBool(Key + "Issued", true);
                Game.Root.NewGame(true);
                Say("Free Roam requested. Waiting for the world.");
                return;
            }
            bool ready = Game.State == GameState.Playing && Game.Root != null && Game.Root.FreeRoam && Game.Player != null && CrystalWarSystem.Instance != null;
            if (ready && !SessionState.GetBool(Key + "Started", false))
            {
                CrystalWarProof p = CrystalWarProof.Begin(SessionState.GetString(Key + "Folder", ""), SessionState.GetString(Key + "Commit", ""), Application.unityVersion);
                if (p != null)
                {
                    SessionState.SetBool(Key + "Started", true);
                    Say("Free Roam observed. The proof route is running; keep the Game view visible.");
                }
                return;
            }
            CrystalWarProof running = CrystalWarProof.Running;
            if (SessionState.GetBool(Key + "Started", false) && running == null)
            {
                Awaiting = false;
                Say("BLOCKED: the proof route stopped before it finished (see proof.json and the first red Console line).");
                EditorApplication.isPlaying = false;
                return;
            }
            if (SessionState.GetBool(Key + "Started", false) && running != null)
            {
                if (!running.Done) { if (_message != running.Message) Say("Running: " + running.Message); return; }
                Awaiting = false;
                Say(running.Message + " Pictures and proof.json: " + SessionState.GetString(Key + "Folder", "") + ". Look at them before calling anything accepted.");
                EditorApplication.isPlaying = false;
            }
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Crystal War proof route (CW1)", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Enters Play Mode in Free Roam and sieges every keep with debug requests: before, ward down, siphon and claimed " +
                                    "pictures plus proof.json in UserCaptures/CrystalWarProof. Your saves are backed up first; the route does not save the game. " +
                                    "A finished route is evidence for Tyler to look at, not acceptance.", MessageType.Info);
            EditorGUILayout.HelpBox(_message, MessageType.None);
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
                if (GUILayout.Button("Run the Crystal War proof", GUILayout.Height(34f))) Begin();
            string folder = SessionState.GetString(Key + "Folder", "");
            if (folder.Length > 0 && Directory.Exists(folder) && GUILayout.Button("Show the last proof folder")) EditorUtility.RevealInFinder(folder);
        }
    }
}
#endif
