using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The keeps in the world: placed and built after the boot (current world only), shown from the book's state, their
    /// pylons broken through the book, and the keep the player stands at.
    /// </summary>
    public sealed partial class CrystalWarSystem
    {
        /// <summary>The player is at a keep inside this distance of its centre (the book's presence).</summary>
        public const float WarRadius = 70f;
        /// <summary>The keep being fought keeps the player present this much farther out, and at any height a jump or flight reaches.</summary>
        public const float FightMargin = 25f;
        public const float FightHeight = 120f;

        private KeepLook _look;
        private readonly List<KeepView> _views = new List<KeepView>();
        private readonly Dictionary<string, string> _keepNotes = new Dictionary<string, string>(StringComparer.Ordinal);
        private bool _keepsBuilt;
        private int _shownRevision = -1;

        public IList<KeepView> Views { get { return _views; } }
        public bool KeepsBuilt { get { return _keepsBuilt; } }

        public string KeepNote(string id)
        {
            string note;
            return id != null && _keepNotes.TryGetValue(id, out note) ? note : "Waiting for placement.";
        }

        public KeepView View(string id)
        {
            foreach (KeepView v in _views) if (v.Definition.id == id) return v;
            return null;
        }

        private void InitKeeps()
        {
            try { CrystalWarSounds.Init(transform); }
            catch (Exception e) { Log.Exception(LogPrefix + "Sounds", e); }
            _look = new KeepLook();
            foreach (KeepDefinition k in Catalog.keeps) _keepNotes[k.id] = "Waiting for placement.";
            StartCoroutine(BuildKeeps());
        }

        /// <summary>Places and builds every keep (spread over frames), then shows the book's state on them.</summary>
        private IEnumerator BuildKeeps()
        {
            yield return null;
            if (_layout == null || !_layout.GothicCivicH5)
            {
                foreach (KeepDefinition k in Catalog.keeps) _keepNotes[k.id] = "This session is not the current world (Gothic Civic H5); keeps stand only there.";
                Log.Info(LogPrefix + "Keeps are built only in the current world (Gothic Civic H5, revision 10). None this session.");
                _keepsBuilt = true;
                yield break;
            }
            List<Vector3> placed = new List<Vector3>();
            for (int i = 0; i < Catalog.keeps.Count; i++)
            {
                KeepDefinition def = Catalog.keeps[i];
                KeepPlot plot = new KeepPlot();
                yield return KeepPlacement.Find(_layout, def, placed, plot);
                if (!plot.Found)
                {
                    _keepNotes[def.id] = "Skipped: " + plot.Note;
                    Log.Warn(LogPrefix + def.title + " was not placed. " + plot.Note);
                    continue;
                }
                try
                {
                    KeepView view = new KeepView(def, i, plot.Point, plot.Yaw, this, _look);
                    _views.Add(view);
                    placed.Add(plot.Point);
                    _keepNotes[def.id] = "Stands at " + Mathf.RoundToInt(plot.Point.x) + ", " + Mathf.RoundToInt(plot.Point.z) + " (" + plot.Note + ")";
                    Log.Info(LogPrefix + def.title + " (" + def.faction + ", " + def.family + ") placed at " + Mathf.RoundToInt(plot.Point.x) + ", " +
                             Mathf.RoundToInt(plot.Point.z) + ", gate yaw " + Mathf.RoundToInt(plot.Yaw) + ": " + view.Triangles + " triangles, " + view.Colliders +
                             " colliders, " + plot.Cleared + " wild pieces cleared.");
                }
                catch (Exception e)
                {
                    _keepNotes[def.id] = "The keep's art failed to build; nothing of the world was changed.";
                    if (Game.Wilds != null) Game.Wilds.RestoreLandmark(KeepPlacement.LeaseOwner(def));
                    Log.Exception(LogPrefix + "Keep build " + def.id, e);
                }
                yield return null;
            }
            _keepsBuilt = true;
            RefreshViews(true);
            Log.Info(LogPrefix + "Keeps ready: " + _views.Count + " of " + Catalog.keeps.Count + " placed. H marks them on the map.");
        }

        private void RefreshViews(bool force)
        {
            if (Book == null) return;
            if (!force && Book.Revision == _shownRevision) return;
            _shownRevision = Book.Revision;
            foreach (KeepView v in _views) v.Refresh(Book.Status(v.Definition.id));
        }

        private void TickViews(float dt)
        {
            RefreshViews(false);
            Transform viewer = Game.Cam != null ? Game.Cam.transform : null;
            bool visible = Game.Inner == null || !Game.Inner.IsInner;
            Vector3 player = Game.PlayerPosition;
            foreach (KeepView v in _views) v.Tick(dt, viewer, player, visible);
        }

        /// <summary>The keep the player stands at (within its war radius, alive, outside the Veil, on its level of the world), or null.</summary>
        private string PresentAt()
        {
            if (Game.Player == null || Game.Player.IsDead || (Game.Inner != null && Game.Inner.IsInner)) return null;
            Vector3 p = Game.PlayerPosition;
            string fight = Book != null ? (Book.ActiveSiege ?? Book.ActiveAttack) : null;
            foreach (KeepView v in _views)
            {
                // Hysteresis: chasing an attacker a little past the radius, or flying over the keep, does not leave the fight.
                bool fought = fight != null && v.Definition.id == fight;
                float r = fought ? WarRadius + FightMargin : WarRadius;
                if (MathUtil.FlatSqrDistance(p, v.Origin) < r * r && Mathf.Abs(p.y - v.Origin.y) < (fought ? FightHeight : 40f)) return v.Definition.id;
            }
            return null;
        }

        private void DisposeKeeps()
        {
            foreach (KeepView v in _views)
            {
                if (Game.Wilds != null) Game.Wilds.RestoreLandmark(KeepPlacement.LeaseOwner(v.Definition));
                v.Dispose();
            }
            _views.Clear();
            if (_look != null) { _look.Dispose(); _look = null; }
        }

        // ================================================================== pylons

        /// <summary>A pylon's health at this keep: higher keep levels, city tiers and difficulties make it tougher.</summary>
        public float PylonHealth(KeepDefinition def)
        {
            float difficulty = Settings.Difficulty == DifficultyLevel.Story ? 0.7f : (Settings.Difficulty == DifficultyLevel.Veteran ? 1.25f : 1f);
            return 600f * OnslaughtRules.LevelFactor(def.level) * GearScoreRules.EnemyHealthScale(GearScore.Tier) * difficulty;
        }

        /// <summary>A pylon may break only during its keep's siege; a hit on a dormant keep begins the siege when allowed.</summary>
        public bool MayBreakPylon(WardPylon pylon)
        {
            if (Book == null || pylon == null || pylon.Keep == null) return false;
            string id = pylon.Keep.Definition.id;
            // Only a player at the keep (inside its war radius) can break its ward; a shot from afar just sparks.
            if (_presentAt != id) return false;
            KeepStatus s = Book.Status(id);
            if (s.State == SiegeState.Dormant || (s.Suspended && SiegeBook.IsOpenState(s.State, s.SiphonFull)))
            {
                if (!TryBeginSiege(pylon.Keep)) return false;
                s = Book.Status(id);
            }
            return s.State == SiegeState.Alerted && !s.Suspended && !s.PylonDown(pylon.Index);
        }

        /// <summary>A pylon's health ran out: the book records it, and the last one brings the ward down.</summary>
        public void OnPylonBroken(WardPylon pylon)
        {
            if (Book == null || pylon == null || pylon.Keep == null) return;
            KeepView view = pylon.Keep;
            string id = view.Definition.id;
            if (!Book.DestroyPylon(id, pylon.Index))
            {
                view.Refresh(Book.Status(id));
                return;
            }
            Vector3 at = pylon.transform.position + Vector3.up * KeepGeometry.WeakPointHeight;
            Color glow = KeepLook.Glow(view.Family);
            if (Game.Fx != null)
            {
                Game.Fx.CrystalBurst(at, glow, 40, 1.6f);
                Game.Fx.GlassBurst(at, glow, 30);
                Game.Fx.Flash(at, glow, 6f, 10f, 0.3f);
            }
            CrystalWarSounds.Play(CrystalWarSounds.Clip.PylonBreak, at, 1f, 1f, 140f);
            if (Game.Cam != null) Game.Cam.Shake(0.25f);
            KeepStatus s = Book.Status(id);
            if (s.State == SiegeState.WardDown)
            {
                Vector3 dome = view.Center + Vector3.up * 4f;
                if (Game.Fx != null)
                {
                    Game.Fx.GlassBurst(dome, glow, 80);
                    Game.Fx.Flash(dome, glow, 10f, 26f, 0.6f);
                }
                CrystalWarSounds.Play(CrystalWarSounds.Clip.DomeShatter, dome, 1f, 1f, 220f);
                if (Game.Cam != null) Game.Cam.Shake(0.5f);
                Banner("THE WARD IS DOWN", "Stand in the shard ring around the Heartshard to siphon its echo. Waves will come.", glow, 6f);
                Log.Info(LogPrefix + view.Definition.title + ": ward down.");
            }
            else Note((s.Pylons - s.PylonsDown) + " ward " + (s.Pylons - s.PylonsDown == 1 ? "pylon stands" : "pylons stand") + ". Aim for the glowing weak points.", 3f);
            RefreshViews(true);
        }
    }
}
