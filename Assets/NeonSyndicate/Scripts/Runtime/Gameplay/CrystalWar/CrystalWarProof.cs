using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The scripted proof route of CW1, started by the Editor window "Verify Crystal War" in Play Mode (never by the
    /// game itself). In Free Roam, for every keep that stands in this world, it takes four Game view pictures from a fixed
    /// spot outside the walls: before (ward up), ward down, during the siphon (the HUD shows the bar) and claimed (Malik's
    /// colours and beacon), driving the siege through the war's debug requests. The player is kept unharmed during the
    /// route and every change of camera and health is put back afterwards. The PNGs and proof.json go to
    /// UserCaptures/CrystalWarProof/&lt;timestamp&gt;/. The receipt records only what this run observed; owner acceptance
    /// stays NOT RUN until Tyler looks at the pictures.
    /// </summary>
    public sealed class CrystalWarProof : MonoBehaviour
    {
        [Serializable]
        public sealed class ProofCapture
        {
            public string keep = "", view = "", file = "", state = "";
            public int width, height;
            public float siphon;
        }

        [Serializable]
        public sealed class ProofKeep
        {
            public string id = "", title = "", note = "";
            public bool placed;
            public float x, z;
            public int triangles, colliders, garrisonRaised;
            public List<string> states = new List<string>();
        }

        [Serializable]
        public sealed class ProofReceipt
        {
            public int schemaVersion = 1;
            public string sprint = "CW1 Heartshard Siege";
            public string startedUtc = "", finishedUtc = "", unityVersion = "", commit = "", folder = "";
            public string scope = "Actual Unity Play Mode observations of this run only: the keeps placed in this world, the states the war book reported " +
                                  "after each scripted step, and Game view pictures captured after WaitForEndOfFrame. Debug requests drive the siege; " +
                                  "a picture is not a visual-quality or game-feel acceptance.";
            public string sourceImplemented = "SOURCE IMPLEMENTED", unityPlayed = "NOT RUN", ownerAccepted = "NOT RUN", result = "BLOCKED";
            public string summary = "";
            public List<ProofKeep> keeps = new List<ProofKeep>();
            public List<ProofCapture> captures = new List<ProofCapture>();
            public List<string> blockers = new List<string>();
            public List<string> observedLogs = new List<string>();
        }

        /// <summary>The route running now (the Editor window polls it), or null.</summary>
        public static CrystalWarProof Running { get; private set; }

        public bool Done { get; private set; }
        public string Message { get; private set; }
        public ProofReceipt Receipt { get; private set; }

        private string _folder;
        private bool _wasInvulnerable;
        private bool _hudHidden;
        private bool _changedHealth;
        private bool _changedHud;
        private bool _restored;

        public static void ResetStatics()
        {
            Running = null;
        }

        /// <summary>Starts the route writing into folder (already created). Returns null when the war is not running.</summary>
        public static CrystalWarProof Begin(string folder, string commit, string unityVersion)
        {
            if (Running != null || CrystalWarSystem.Instance == null) return null;
            GameObject go = new GameObject("Crystal War CW1 / proof route");
            CrystalWarProof p = go.AddComponent<CrystalWarProof>();
            p._folder = folder;
            p.Receipt = new ProofReceipt
            {
                startedUtc = DateTime.UtcNow.ToString("o"), commit = commit ?? "", unityVersion = unityVersion ?? Application.unityVersion, folder = folder
            };
            p.Message = "Starting.";
            Running = p;
            Application.logMessageReceived += p.ObserveLog;
            p.StartCoroutine(p.Run());
            return p;
        }

        private void ObserveLog(string message, string stack, LogType type)
        {
            if (Receipt == null || (type != LogType.Error && type != LogType.Exception && type != LogType.Assert)) return;
            Receipt.observedLogs.Add(type + ": " + (message ?? "").Replace('\n', ' '));
            while (Receipt.observedLogs.Count > 100) Receipt.observedLogs.RemoveAt(0);
        }

        private IEnumerator Run()
        {
            CrystalWarSystem war = CrystalWarSystem.Instance;
            float wait = 0f;
            while (war != null && !war.KeepsBuilt && wait < 90f) { wait += Time.unscaledDeltaTime; yield return null; }
            if (war == null || !war.KeepsBuilt || war.Book == null)
            {
                Finish("BLOCKED: the war or its keeps were not ready within 90 seconds.");
                yield break;
            }
            PlayerController player = Game.Player;
            if (player != null && player.Health != null)
            {
                _wasInvulnerable = player.Health.Invulnerable;
                player.Health.Invulnerable = true;
                _changedHealth = true;
            }
            if (Game.Hud != null) { _hudHidden = Game.Hud.Hidden; Game.Hud.Hidden = false; _changedHud = true; }
            foreach (KeepDefinition d in war.Catalog.keeps)
            {
                ProofKeep pk = new ProofKeep { id = d.id, title = d.title, note = war.KeepNote(d.id) };
                Receipt.keeps.Add(pk);
                KeepView v = war.View(d.id);
                if (v == null) { Receipt.blockers.Add(d.title + " was not placed: " + pk.note); continue; }
                pk.placed = true;
                pk.x = v.Origin.x;
                pk.z = v.Origin.z;
                pk.triangles = v.Triangles;
                pk.colliders = v.Colliders;
                string id = d.id;
                Message = d.title + ": before.";
                Step(d.title + " travel", delegate { return war.DebugTravel(id, true); });
                Vantage(v, false);
                yield return Settle(2f);
                yield return Capture(war, id, "before", pk);
                Message = d.title + ": ward down.";
                Step(d.title + " drop the ward", delegate { return war.DebugDropWard(id); });
                if (war.Garrison != null && war.Garrison.View == v) pk.garrisonRaised = war.Garrison.Spawned;
                yield return Settle(1.5f);
                yield return Capture(war, id, "ward_down", pk);
                Message = d.title + ": siphon.";
                Step(d.title + " start the siphon", delegate { return war.DebugStartSiphon(id); });
                Vantage(v, true);
                yield return Settle(5f);
                yield return Capture(war, id, "siphon", pk);
                Message = d.title + ": claimed.";
                Step(d.title + " finish the siege", delegate { return war.DebugFinishSiege(id, false); });
                Step(d.title + " claim", delegate { return war.DebugChoose(id, SiegeChoice.Claim); });
                Vantage(v, false);
                yield return Settle(2f);
                yield return Capture(war, id, "claimed", pk);
            }
            int expected = 0;
            foreach (ProofKeep k in Receipt.keeps) if (k.placed) expected += 4;
            if (expected == 0) Receipt.blockers.Add("No keep stands in this world.");
            if (Receipt.captures.Count < expected) Receipt.blockers.Add("Only " + Receipt.captures.Count + " of " + expected + " pictures were captured.");
            Finish(Receipt.blockers.Count == 0 ? "RUN: " + Receipt.captures.Count + " pictures of " + (expected / 4) + " keeps." : "BLOCKED: " + string.Join(" ", Receipt.blockers.ToArray()));
        }

        /// <summary>One scripted request; a refusal or an error is written down as a blocker and the route goes on.</summary>
        private void Step(string what, Func<bool> request)
        {
            try
            {
                if (!request()) Receipt.blockers.Add(what + ": the war refused it.");
            }
            catch (Exception e)
            {
                Receipt.blockers.Add(what + ": " + e.Message);
                Log.Exception(CrystalWarSystem.LogPrefix + "Proof step " + what, e);
            }
        }

        /// <summary>A fixed camera outside the walls, on the gate's side and a little to the left; closer for the siphon.</summary>
        private static void Vantage(KeepView v, bool close)
        {
            if (Game.Cam == null) return;
            Vector3 local = close ? new Vector3(-9f, 9f, -24f) : new Vector3(-22f, 16f, -58f);
            Game.Cam.SetCinematic(v.World(local), v.Center + Vector3.up * (close ? 2.5f : 4f), close ? 55f : 50f);
        }

        /// <summary>Waits real seconds of play (the world keeps running, so the siphon and the waves move on).</summary>
        private static IEnumerator Settle(float seconds)
        {
            float t = 0f;
            while (t < seconds) { t += Time.unscaledDeltaTime; yield return null; }
        }

        private IEnumerator Capture(CrystalWarSystem war, string id, string view, ProofKeep pk)
        {
            yield return new WaitForEndOfFrame();
            KeepStatus s = war.Book.Status(id);
            string state = s != null ? s.State + (s.Suspended ? " (paused)" : "") + (s.SiphonFull ? " (siphon full)" : "") : "unknown";
            pk.states.Add(view + ": " + state);
            Texture2D tex = null;
            try
            {
                tex = ScreenCapture.CaptureScreenshotAsTexture();
                string file = id + "_" + view + ".png";
                File.WriteAllBytes(Path.Combine(_folder, file), tex.EncodeToPNG());
                Receipt.captures.Add(new ProofCapture { keep = id, view = view, file = file, width = tex.width, height = tex.height, state = state, siphon = s != null ? s.SiphonShare : 0f });
                Log.Info(CrystalWarSystem.LogPrefix + "Proof: " + file + " (" + state + ").");
            }
            catch (Exception e)
            {
                Receipt.blockers.Add(id + " " + view + ": the picture could not be saved (" + e.Message + ").");
                Log.Exception(CrystalWarSystem.LogPrefix + "Proof capture", e);
            }
            finally
            {
                if (tex != null) Destroy(tex);
            }
        }

        /// <summary>Puts back the camera, the player's health rule and the HUD, whatever happened (called once).</summary>
        private void Restore()
        {
            if (_restored) return;
            _restored = true;
            try
            {
                if (Game.Cam != null) Game.Cam.ClearCinematic();
                PlayerController player = Game.Player;
                if (player != null && player.Health != null && _changedHealth) player.Health.Invulnerable = _wasInvulnerable;
                if (Game.Hud != null && _changedHud) Game.Hud.Hidden = _hudHidden;
            }
            catch (Exception e) { Log.Exception(CrystalWarSystem.LogPrefix + "Proof restore", e); }
        }

        private void Finish(string summary)
        {
            Restore();
            Receipt.finishedUtc = DateTime.UtcNow.ToString("o");
            Receipt.summary = summary;
            Receipt.result = Receipt.blockers.Count == 0 ? "RUN" : "BLOCKED";
            Receipt.unityPlayed = Receipt.captures.Count > 0 ? "RUN (this proof route only)" : "NOT RUN";
            try { File.WriteAllText(Path.Combine(_folder, "proof.json"), JsonUtility.ToJson(Receipt, true)); }
            catch (Exception e) { Log.Exception(CrystalWarSystem.LogPrefix + "Proof receipt", e); }
            Message = summary;
            Done = true;
            Log.Info(CrystalWarSystem.LogPrefix + "Proof route finished: " + summary);
        }

        private void OnDestroy()
        {
            // Interrupted (Play Mode stopped, the world reloaded, an error stopped the route): put everything back and say so.
            if (!Done && Receipt != null)
            {
                Receipt.blockers.Add("The route was interrupted before it finished.");
                Finish("BLOCKED: the route was interrupted before it finished.");
            }
            else Restore();
            Application.logMessageReceived -= ObserveLog;
            if (Running == this) Running = null;
        }
    }
}
