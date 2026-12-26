using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Taming the wild Neon Jackal and the Violet Wyvern. One that is badly hurt, or that is calmed by crouching close to
    /// it, kneels: its pack runs, its crystal heart shows and the use button offers it a crystal. Three short beats (hold,
    /// let go when the crystal fits the ring) calm it down, then it joins the bonds like a rescued companion and comes
    /// along at once. A failed try costs nothing: it runs off and can be tried again. Never in a mission, never with
    /// elites, bosses, quest or event animals, and only while the player has none of its kind.
    /// </summary>
    public sealed partial class BondSystem
    {
        private readonly TamingRules _tame = new TamingRules();
        private readonly TamingLook _tameLook = new TamingLook();
        private readonly List<Creature> _tameNear = new List<Creature>();
        private Creature _wild, _kneelNext, _calmOne, _shyOne;
        private bool _wildHeld, _taming, _tameDone;
        private Interactable _tamePrompt;
        private CompanionBodyFactory.Job _tameJob;
        private float _tameScan, _kneelUntil, _calm, _tameHealth, _tameDoneAt, _shyUntil, _nameTamedAt;
        private int _nameTamed;
        private string _tameNote = "";
        private float _tameNoteUntil;
        private bool _tameNoteGood;
        private string _tameWordsFor, _tameHold = "", _tameGrow = "";
        private int _tameWordsFed = -1;

        /// <summary>True while a wild animal kneels in front of the player.</summary>
        public bool WildKneels { get { return _wildHeld && _wild != null; } }

        private void InitTaming()
        {
            try { TamingSounds.Init(transform); }
            catch (Exception e) { Log.Exception("Taming sounds", e); }
            HudOverlays.Register("pet_taming", DrawTaming);
            MoveBook.Add("pet.tame", "Pets", "Tame a wild one", "Hold E", "Hold Y", "Hurt a wild Neon Jackal or Violet Wyvern, or crouch close to a calm one. When it kneels, offer it a crystal.");
        }

        private void CloseTaming()
        {
            ClearTaming();
            HudOverlays.Unregister("pet_taming");
            if (_heartIcon != null) Destroy(_heartIcon);
            _heartIcon = null;
        }

        /// <summary>Forgets everything about a wild animal (a new game, a loaded one). Nothing is granted.</summary>
        private void ClearTaming()
        {
            CleanWild();
            ClearDen();
            ClearSmell();
            _kneelNext = _calmOne = _shyOne = null;
            _tameNear.Clear();
            _calm = _shyUntil = _nameTamedAt = _tameNoteUntil = 0f;
            _nameTamed = 0;
            _tameScan = 1f;
        }

        /// <summary>True when the player already has a companion of this kind.</summary>
        public bool HasKind(string archetype)
        {
            for (int i = 0; i < _data.Companions.Count; i++)
                if (_data.Companions[i] != null && _data.Companions[i].Archetype == archetype) return true;
            return false;
        }

        /// <summary>May this animal be tamed now?</summary>
        private bool TamingOpen(Creature c)
        {
            if (c == null || !c.Ready || c.IsDead || c.Species == null || c.Health == null || _rescue != null) return false;
            if (!TamingRules.Free(c.Species.Id, c.Elite, c.IsBossLike, HasKind(c.Species.Id), c.Ambient, c.Tag)) return false;
            if (c.Tag != TamingRules.DebugTag && Game.Missions != null && Game.Missions.Active != null) return false;
            return c != _shyOne || Time.time >= _shyUntil;
        }

        // ------------------------------------------------------------------ one frame

        private void TickTaming(float dt)
        {
            TickDen();
            TickSmell(dt);
            TickTameName();
            PlayerController pl = Game.Player;
            bool live = Game.State == GameState.Playing && pl != null && !pl.IsDead;
            if (_wildHeld)
            {
                bool there = _wild != null && _wild.Kneeling;
                if (!there || !live || (!_tameDone && !TamingOpen(_wild)))
                {
                    // It died, it was cleared away, or the player did: a pause menu alone changes nothing.
                    if (there && live) RunOff("");
                    else if (!there || pl == null || pl.IsDead) CleanWild();
                    return;
                }
                if (dt <= 0f) return;
                TickKneeling(pl, dt);
                return;
            }
            if (!live || dt <= 0f) return;
            if (_kneelNext != null)
            {
                Creature c = _kneelNext;
                _kneelNext = null;
                if (Kneel(c)) return;
            }
            _tameScan -= dt;
            if (_tameScan > 0f) return;
            _tameScan = 0.2f;
            ScanWild(pl, 0.2f);
        }

        /// <summary>Looks at the animals close by: the hurt one kneels, a calm one is won by crouching near it.</summary>
        private void ScanWild(PlayerController pl, float dt)
        {
            if (pl.InVehicle)
            {
                _tameNear.Clear();
                _calm = 0f;
                _calmOne = null;
                return;
            }
            _tameNear.Clear();
            Vector3 pp = pl.transform.position;
            Creature calm = null;
            float near = TamingRules.CalmRange;
            for (int i = 0; i < Creature.All.Count; i++)
            {
                Creature c = Creature.All[i];
                if (c == null || c.Species == null || !PetHeartRules.Tameable(c.Species.Id)) continue;
                float d = Vector3.Distance(c.transform.position, pp);
                if (d > 60f || !TamingOpen(c)) continue;
                if (d < 32f) MoveBook.Teach("pet.tame");
                // The first deadly hit brings it to its knees instead: strong weapons would never leave a hurt one.
                if (c.Health.OnLethal == null) HookDeadlyHit(c);
                if (d < 30f && _tameNear.Count < 6) _tameNear.Add(c);
                float share = c.Health.Health / Mathf.Max(1f, c.Health.MaxHealth);
                if (d < 45f && PetHeartRules.CanTame(c.Species.Id, share, true, false, false, false))
                {
                    if (Kneel(c)) return;
                }
                if (c.Provoked || c.Mode == CreatureMode.Hunt || c.Mode == CreatureMode.Flee || d > near) continue;
                near = d;
                calm = c;
            }
            if (calm != _calmOne)
            {
                _calmOne = calm;
                _calm = 0f;
            }
            if (calm == null) return;
            _calm = TamingRules.CalmStep(_calm, dt, pl.Crouched, calm.Provoked, near);
            if (_calm >= 1f) Kneel(calm);
        }

        // In its own method, so the scan itself allocates nothing.
        private void HookDeadlyHit(Creature c) { c.Health.OnLethal = info => OnDeadlyHit(c, info); }

        /// <summary>A hit that would kill it: it keeps its last breath and kneels, once.</summary>
        private bool OnDeadlyHit(Creature c, DamageInfo info)
        {
            if (_wildHeld || _kneelNext != null || !info.FromPlayer || !TamingOpen(c)) return false;
            _kneelNext = c;
            return true;
        }

        // ------------------------------------------------------------------ it kneels

        private bool Kneel(Creature c)
        {
            if (_wildHeld || !TamingOpen(c) || !c.StartKneel()) return false;
            PlayerController pl = Game.Player;
            _wild = c;
            _wildHeld = true;
            _taming = _tameDone = false;
            _calm = 0f;
            _calmOne = null;
            _kneelUntil = Time.time + TamingRules.KneelSeconds;
            _tame.Begin();
            // The rest of the pack gives up with it: the player needs a quiet moment.
            if (c.Group != null && pl != null)
                for (int i = 0; i < c.Group.Members.Count; i++)
                {
                    Creature m = c.Group.Members[i];
                    if (m != null && m != c && !m.IsDead && !m.Elite && !m.IsBossLike) m.BackOff(pl.transform.position, 10f);
                }
            _tamePrompt = Interactable.Create("Tame a wild one", c.transform.position, PetHeartRules.TameRange + c.Radius, "", OfferCrystal, c.transform);
            _tamePrompt.HeightTolerance = 3f;
            // Below quest prompts, above everything else that stands around.
            _tamePrompt.Priority = Interactable.QuestPriority - 1;
            _tamePrompt.Condition = () => _wildHeld && _wild != null && !_tameDone && _wild.KneelSettled;
            _tamePrompt.DynamicPrompt = TamePrompt;
            TamingSounds.Play(TamingSounds.Clip.Kneel, c.ChestPosition, 0.9f, c.Species.Id == BondIds.VioletWyvern ? 0.8f : 1f);
            if (Game.Fx != null) Game.Fx.CrystalBurst(c.ChestPosition, PetHeartRules.Crystal(PetHeartRules.Natural(c.Species.Id)), ReducedEffectsH8S ? 5 : 14, 0.4f);
            if (Game.Hud != null) Game.Hud.CombatText("The " + c.Species.Name + " kneels", PetHeartRules.Ink(PetHeartRules.Natural(c.Species.Id)));
            MoveBook.Teach("pet.tame");
            return true;
        }

        private static string UseKey() { return Pad.Connected && Pad.LastUsed ? Pad.Tag(PadButton.North) : "E"; }

        private string TamePrompt()
        {
            string key = UseKey();
            if (_tameWordsFor != key || _tameWordsFed != _tame.Fed)
            {
                // The words change with the pad and with every beat only.
                _tameWordsFor = key;
                _tameWordsFed = _tame.Fed;
                _tameHold = "Hold " + key + " to offer it a crystal";
                _tameGrow = "Hold " + key + ": the crystal grows. Let go inside the ring. " + _tame.Fed + " of " + TamingRules.Beats;
            }
            return _taming ? _tameGrow : _tameHold;
        }

        private static bool TameHeld()
        {
            if (GInput.GameplayBlocked || GInput.Broken) return false;
            return GInput.Held(Keys.Interact) || (Pad.Connected && Pad.Held(PadButton.North));
        }

        /// <summary>The use button on a kneeling one: the three beats begin.</summary>
        private void OfferCrystal()
        {
            if (!_wildHeld || _wild == null || _taming || _tameDone) return;
            _taming = true;
            _tame.Begin();
            TamePrompt();
            _wild.HoldKneel(true);
            _tameHealth = Game.Player != null && Game.Player.Health != null ? Game.Player.Health.Health : 0f;
            string id = _wild.Species.Id;
            // Its new body is built while the player feeds it.
            if (_tameJob == null) _tameJob = CompanionBodyFactory.RequestStage(id, _wild.Seed, PetStageRules.Junior, "", CompanionLooks.DetailFor(id, Settings.Graphics));
        }

        private void TickKneeling(PlayerController pl, float dt)
        {
            WarFamily family = PetHeartRules.Natural(_wild.Species.Id);
            float calm = _tameDone ? 1f : (_taming ? _tame.Calm : 0f);
            _tameLook.Tick(_wild, family, calm, _taming && !_tameDone ? _tame.Grow : 0f, dt, ReducedEffectsH8S);
            if (_tameDone)
            {
                // Its wild crystals fall off and it takes the size of the pet: nothing jumps when the new body stands there.
                float k = Mathf.SmoothStep(0f, 1f, (Time.time - _tameDoneAt) / 0.7f);
                _wild.transform.localScale = Vector3.one * Mathf.Lerp(1f, WildPets.SizeChange(_wild.Species.Id, _wild.Seed), k);
                bool built = _tameJob == null || _tameJob.Finished;
                if (Time.time - _tameDoneAt > (built ? 0.7f : 4f)) FinishTaming();
                return;
            }
            float metres = MathUtil.FlatDistance(pl.transform.position, _wild.transform.position) - _wild.Radius;
            if (!_taming)
            {
                if (Time.time > _kneelUntil || metres > 45f) RunOff("It got up and ran off");
                return;
            }
            float health = pl.Health != null ? pl.Health.Health : _tameHealth;
            if (health < _tameHealth - 0.5f)
            {
                // A hit breaks the moment, not the animal's trust: it stays where it is.
                _taming = false;
                _wild.HoldKneel(false);
                _kneelUntil = Time.time + TamingRules.KneelSeconds;
                Note("You were hit. It still waits", false);
                return;
            }
            _tameHealth = health;
            switch (_tame.Tick(TameHeld(), dt, metres))
            {
                case TameEvent.Fed:
                    FeedShow(family);
                    Note(_tame.Fed == 1 ? "It takes it. Again" : "Almost. One more", true);
                    break;
                case TameEvent.Missed:
                    TamingSounds.Play(TamingSounds.Clip.Miss, _wild.ChestPosition, 0.8f, 1f);
                    Note("Not yet. Let go inside the ring", false);
                    break;
                case TameEvent.Lost:
                    RunOff(metres > TamingRules.LeaveAt ? "You walked away. It runs off" : "It shies and runs off. Try again later");
                    break;
                case TameEvent.Tamed:
                    FeedShow(family);
                    _tameDone = true;
                    _tameDoneAt = Time.time;
                    break;
            }
        }

        /// <summary>The crystal flies over to it and its heart flares.</summary>
        private void FeedShow(WarFamily family)
        {
            Vector3 from = _tameLook.OfferPoint, to = _wild.ChestPosition;
            _tameLook.Pulse(1f);
            TamingSounds.Play(TamingSounds.Clip.Feed, to, 0.9f, 1f + 0.12f * (_tame.Fed - 1));
            Streak(from, to, PetHeartRules.Crystal(family));
            if (Game.Fx == null) return;
            Game.Fx.CrystalBurst(to, PetHeartRules.Crystal(family), ReducedEffectsH8S ? 5 : 12, 0.35f);
            if (!ReducedEffectsH8S) Game.Fx.Flash(to, PetHeartRules.Crystal(family), 2.6f, 5f, 0.25f);
        }

        private void Note(string text, bool good)
        {
            _tameNote = text;
            _tameNoteGood = good;
            _tameNoteUntil = Time.unscaledTime + 1.8f;
        }

        /// <summary>The try is over: it gets its breath back and runs. Nothing is lost, another try is possible soon.</summary>
        private void RunOff(string why)
        {
            Creature c = _wild;
            CleanWild();
            if (c == null || c.IsDead) return;
            _shyOne = c;
            _shyUntil = Time.time + TamingRules.Shy;
            if (c.Health != null) c.Health.Health = Mathf.Max(c.Health.Health, c.Health.MaxHealth * 0.55f);
            if (why.Length == 0) return;
            TamingSounds.Play(TamingSounds.Clip.Off, c.ChestPosition, 0.8f, 1f);
            if (Game.Hud != null) Game.Hud.CombatText(why, new Color(1f, 0.78f, 0.5f));
        }

        /// <summary>Ends the moment. An animal that still kneels gets up and goes its way.</summary>
        private void CleanWild()
        {
            _tameLook.Clear();
            if (_wild != null)
            {
                _wild.transform.localScale = Vector3.one;
                if (_wild.Kneeling) _wild.EndKneel(Game.PlayerPosition, 8f);
            }
            if (_tamePrompt != null) Destroy(_tamePrompt.gameObject);
            _tamePrompt = null;
            if (_tameJob != null) _tameJob.Cancelled = true;
            _tameJob = null;
            _wild = null;
            _wildHeld = _taming = _tameDone = false;
        }

        // ------------------------------------------------------------------ it is tame

        /// <summary>The wild one becomes a companion: a roster entry, its own body on the same spot, the banner and its name.</summary>
        private void FinishTaming()
        {
            Creature w = _wild;
            string kind = w.Species.Id;
            WarFamily family = PetHeartRules.Natural(kind);
            Vector3 at = w.transform.position, chest = w.ChestPosition;
            float yaw = w.transform.eulerAngles.y;
            int seed = w.Seed;
            CompanionBodyFactory.Job job = _tameJob;
            _tameJob = null;
            CompanionRecord prev = Active;
            CompanionRecord r = GrantAt(kind, BondIds.DefaultName(kind), "tamed", BondIds.RankBonded);
            if (r == null)
            {
                RunOff("");
                return;
            }
            r.Seed = seed;
            bool fused = prev != null && prev != r && prev.State == (int)CompanionState.Fused;
            if (fused) r.State = (int)CompanionState.Resting;
            else
            {
                EndAssist();
                EndBrace(false);
                if (prev != null && prev != r && prev.State != (int)CompanionState.Downed) prev.State = (int)CompanionState.Resting;
                DespawnBody();
                BondRoster.SetActive(_data, r.Uid);
                r.State = (int)CompanionState.Following;
            }
            _wild = null;
            CleanWild();
            w.transform.localScale = Vector3.one;
            w.Despawn(false);
            if (!fused && job != null && job.Finished && !job.Failed && job.Body != null)
            {
                try
                {
                    CompanionProfile prof = ProfileOf(r);
                    CompanionController b = CompanionController.Create(job.Body, prof, at + Vector3.up * (prof.Locomotion == CompanionLocomotion.Hover ? prof.HoverHeight : 0.02f), yaw, transform);
                    b.Uid = r.Uid;
                    b.BuiltStage = PetStageRules.Junior;
                    b.BuiltSpec = "";
                    b.Trail = _trail;
                    b.DisplayName = NameOf(r);
                    b.WaitPoint = at;
                    b.Mode = CompanionMode.Follow;
                    b.SetAlert(0f);
                    _body = b;
                    _body.Glow(1.6f);
                }
                catch (Exception e) { Log.Exception("Tamed body", e); }
            }
            TameShow(family, at, chest);
            if (Game.Hud != null)
                Game.Hud.Banner("TAMED: " + BondIds.Title(kind).ToUpperInvariant(), fused ? NameOf(r) + " waits at the sanctuary." : NameOf(r) + " sheds its wild crystals and comes with you. " + AssistKeyName() + ": attack or search.", PetHeartRules.Ink(family), 6f);
            if (!fused && prev != null && prev != r) Say(NameOf(prev) + " rests at the sanctuary. Bring it along there or in Pause, BONDS.", 6f, false);
            MoveBook.Used("pet.tame");
            _nameTamed = r.Uid;
            _nameTamedAt = Time.time + 3f;
            _autosaveWanted = true;
            _cardRefreshH8S = 0f;
            ShowControlHint(45f);
            ReportStatus();
            Log.Info("Pets: a wild " + BondIds.Title(kind) + " is tame.");
        }

        /// <summary>The wild crystals burst away in light, the calm ones stay.</summary>
        private void TameShow(WarFamily family, Vector3 feet, Vector3 chest)
        {
            bool calm = ReducedEffectsH8S;
            Color c = PetHeartRules.Crystal(family);
            TamingSounds.Play(TamingSounds.Clip.Tame, chest, 1f, 1f);
            if (_heartLook != null) _heartLook.Flare(2f);
            LookPower.Burst(feet, chest, PetHeartRules.MarkOf(family), 0.8f);
            if (Game.Cam != null && !calm) Game.Cam.Shake(0.10f);
            if (Game.Fx == null) return;
            Game.Fx.CrystalBurst(chest, c, calm ? 12 : 40, 0.9f);
            Game.Fx.Flash(chest, c, calm ? 2f : 5f, 9f, 0.45f);
            Game.Fx.GroundDust(feet, 1.1f, calm ? 6 : 14);
        }

        /// <summary>The name card comes once the banner was read and nothing attacks.</summary>
        private void TickTameName()
        {
            if (_nameTamed == 0 || Time.time < _nameTamedAt || Game.State != GameState.Playing || CombatDirector.InCombat || _naming == null || _naming.IsPending) return;
            int uid = _nameTamed;
            _nameTamed = 0;
            CompanionRecord r = Find(uid);
            if (r == null) return;
            string own = BondIds.DefaultName(r.Archetype);
            _naming.Request("You tamed a " + BondIds.Title(r.Archetype), "It answers to " + own + ". Give it a name of your own, or keep that one.", own, "", n => Rename(uid, n));
        }

        // ------------------------------------------------------------------ shortcuts for tests and pictures

        /// <summary>Tames the kneeling one at once, or the nearest tameable one within 60 metres.</summary>
        public string DebugFinishTaming()
        {
            PlayerController pl = Game.Player;
            if (pl == null) return "Not in the world.";
            if (!_wildHeld)
            {
                Creature best = null;
                float bd = 60f;
                for (int i = 0; i < Creature.All.Count; i++)
                {
                    Creature c = Creature.All[i];
                    if (!TamingOpen(c)) continue;
                    float d = Vector3.Distance(c.transform.position, pl.transform.position);
                    if (d >= bd) continue;
                    bd = d;
                    best = c;
                }
                if (best == null || !Kneel(best)) return "No wild one near that you do not have yet.";
            }
            if (_tameDone) return "It is already coming.";
            OfferCrystal();
            _tameDone = true;
            _tameDoneAt = Time.time;
            return "It is tame.";
        }

        /// <summary>Gives both tamed kinds at once, without the taming.</summary>
        public string DebugGiveBoth()
        {
            for (int i = 0; i < BondIds.Wild.Length; i++)
                if (!HasKind(BondIds.Wild[i])) GrantAt(BondIds.Wild[i], BondIds.DefaultName(BondIds.Wild[i]), "debug", BondIds.RankBonded);
            _autosaveWanted = true;
            return "You have " + _data.Companions.Count + " companions.";
        }

        /// <summary>Makes the companion of this kind the active one.</summary>
        public string DebugBring(string archetype)
        {
            for (int i = 0; i < _data.Companions.Count; i++)
            {
                CompanionRecord r = _data.Companions[i];
                if (r == null || r.Archetype != archetype) continue;
                string said;
                SetActive(r.Uid, out said);
                return said;
            }
            return "You do not have that one.";
        }
    }
}
