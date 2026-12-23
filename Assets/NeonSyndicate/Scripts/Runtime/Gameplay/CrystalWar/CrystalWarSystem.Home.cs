using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Carrying an echo home. The first siphon at a keep gives its Strain echo (the book keeps it pending); at
    /// Hearthspire's core the war adds its own prompt, "Infuse the Crystal War echo", which turns every carried echo into
    /// an owned Strain (InfuseEcho; a free socket takes it at once). The prompt shows only when Hearthspire is claimed and
    /// the stronghold has no echo of its own waiting, and it obeys the stronghold core's safety rule (on foot, no
    /// pursuit, no fresh damage). If this world has no Hearthspire at all, Pause > WAR offers the infusion instead, so
    /// an echo can never be stranded.
    /// </summary>
    public sealed partial class CrystalWarSystem
    {
        private Interactable _homePrompt;
        private bool _homeSearched;
        private bool _homeMissing;

        /// <summary>True once the world was checked and has no Hearthspire (Pause > WAR then infuses).</summary>
        public bool HomeMissing { get { return _homeMissing; } }
        /// <summary>True once the search for Hearthspire's core has finished (found or not).</summary>
        public bool HomeSearched { get { return _homeSearched; } }

        private void InitHome()
        {
            StartCoroutine(FindHome());
        }

        /// <summary>Waits for the strongholds to build (they build during boot), then adds the prompt at the core.</summary>
        private IEnumerator FindHome()
        {
            float waited = 0f;
            Vector3 core = Vector3.zero;
            while (waited < 120f)
            {
                if (Game.Strongholds != null && Game.Strongholds.CrystalWarHomeCore(out core)) break;
                waited += 1f;
                yield return new WaitForSecondsRealtime(1f);
            }
            _homeSearched = true;
            if (Game.Strongholds == null || !Game.Strongholds.CrystalWarHomeCore(out core))
            {
                _homeMissing = true;
                Log.Info(LogPrefix + "Hearthspire is not in this world; Pause > WAR infuses carried echoes instead.");
                yield break;
            }
            _homePrompt = Interactable.Create("CW1 / Hearthspire / infuse", core, 2.6f, "Infuse the Crystal War echo", InfuseAtHome, transform);
            _homePrompt.HeightTolerance = 2f;
            // The stronghold core's own prompt keeps the press whenever it has something to do (see the Condition).
            _homePrompt.Priority = 1;
            _homePrompt.Condition = delegate
            {
                return Book != null && Book.PendingEchoes.Count > 0 && Game.Strongholds != null && Game.Strongholds.CrystalWarHomeFree;
            };
            _homePrompt.DynamicPrompt = delegate { return "Infuse the Crystal War echo: " + EchoNames(); };
            AddCorePrompt(core);
            Log.Info(LogPrefix + "Hearthspire core found: carried echoes are infused there.");
        }

        private string EchoNames()
        {
            List<string> names = new List<string>();
            if (Book != null) foreach (string s in Book.PendingEchoes) names.Add(StrainRules.NameOf(s));
            return string.Join(", ", names.ToArray());
        }

        private void InfuseAtHome()
        {
            string blocked = Game.Strongholds != null ? Game.Strongholds.CrystalWarHomeBlocked() : "Hearthspire is not ready.";
            if (blocked != null)
            {
                Note(blocked, 4f);
                return;
            }
            Vector3 core;
            Vector3 at = Game.Strongholds != null && Game.Strongholds.CrystalWarHomeCore(out core) ? core : Game.PlayerPosition;
            InfuseEchoes(at);
        }

        /// <summary>Every carried echo becomes an owned Strain (the book decides). Returns how many were infused.</summary>
        public int InfuseEchoes(Vector3 at)
        {
            if (Book == null) return 0;
            List<string> carried = new List<string>(Book.PendingEchoes);
            int done = 0;
            foreach (string strain in carried)
            {
                if (!Book.InfuseEcho(strain, true)) continue;
                done++;
                Color glow = KeepLook.Glow(StrainRules.FamilyOf(strain));
                if (Game.Fx != null)
                {
                    Game.Fx.CrystalBurst(at + Vector3.up * 1.2f, glow, 50, 1.6f);
                    Game.Fx.Flash(at + Vector3.up * 1.5f, glow, 7f, 10f, 0.5f);
                }
                CrystalWarSounds.Play(CrystalWarSounds.Clip.Chime, at + Vector3.up, 1f, 1f, 60f);
                Banner("STRAIN INFUSED: " + StrainRules.NameOf(strain).ToUpperInvariant(),
                       StrainRules.Describe(strain) + (Book.IsSocketed(strain) ? " It sits in a socket now." : " Socket it in Pause > WAR."), glow, 7f);
                Log.Info(LogPrefix + "Strain infused: " + strain + (Book.IsSocketed(strain) ? " (socketed)." : "."));
            }
            return done;
        }
    }
}
