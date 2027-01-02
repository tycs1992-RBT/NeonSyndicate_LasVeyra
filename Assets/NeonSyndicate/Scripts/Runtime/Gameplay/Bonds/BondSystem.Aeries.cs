using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The three aeries in the sky (AerieRules): built once when the world loads, seen from far away, solid under his feet. In
    /// the nest a crystal heart floats. When he lays his pet into the nest (or stands in it as one with it) light runs from the
    /// three eggs into the pet, the heart sinks into its chest, and the gift stays with every pet of his (BondSave.Aeries).
    /// </summary>
    public sealed partial class BondSystem
    {
        /// <summary>One island as it hangs in the world.</summary>
        private sealed class Aerie
        {
            public int Index;
            public GameObject Go;
            public Transform Heart;
            public Blip Mark;
            public bool Gold;

            public Vector3 World(Vector3 local) { return Go.transform.TransformPoint(local); }
        }

        /// <summary>The middle of the nest, the place of the pet in it, where he stands before it and where its heart floats (the frame of kit_aerie.py).</summary>
        private static readonly Vector3 NestMiddle = new Vector3(0f, 0.05f, 1.2f), NestPet = new Vector3(0f, 0.08f, 0.9f), NestStand = new Vector3(0f, 0.1f, -5.4f), NestHeart = new Vector3(0f, 3.3f, 4.1f);
        private static readonly Vector3[] NestEggs = { new Vector3(-1.5f, 0.9f, 3.4f), new Vector3(0.2f, 1f, 3.95f), new Vector3(1.75f, 0.85f, 3.2f) };

        private readonly List<Aerie> _aeries = new List<Aerie>(AerieRules.Count);
        private readonly BeamLook[] _giftBeams = new BeamLook[3];
        private Material _duskSkin;
        private Aerie _giftAt;
        private float _giftT;
        private bool _giftIn, _giftTitled;

        /// <summary>The gifts of the aeries he has, one bit for each.</summary>
        public int Aeries { get { return _data != null ? _data.Aeries : 0; } }

        /// <summary>What the gifts are worth now: how fast a pet carries him, how hard it strikes with him, how long they stay one.</summary>
        internal float RidePace { get { return AerieRules.Pace(Aeries); } }
        internal float RideMight { get { return AerieRules.Might(Aeries); } }
        internal float OneLasts { get { return (AerieRules.Lasts(Aeries)) * (HeartfallSystem.Facet(4) ? 1f + 2f / OneRules.FightSeconds : 1f) * HeartfallSystem.OneLonger; } }

        /// <summary>True while a nest gives its gift.</summary>
        public bool GiftOn { get { return _giftAt != null; } }

        // ------------------------------------------------------------------ the islands

        /// <summary>Boot: hangs the three islands into the sky. One that cannot be built is left out.</summary>
        private void BuildAeries()
        {
            for (int i = 0; i < AerieRules.Count; i++)
            {
                try { _aeries.Add(MakeAerie(i)); }
                catch (Exception e) { Log.Exception("Bonds: aerie " + AerieRules.Name(i), e); }
            }
        }

        private Aerie MakeAerie(int i)
        {
            Aerie a = new Aerie { Index = i };
            WarFamily family = AerieRules.Family(i);
            a.Go = new GameObject("Aerie " + AerieRules.Name(i));
            a.Go.transform.SetParent(transform, false);
            a.Go.transform.SetPositionAndRotation(AerieRules.Place(i), Quaternion.Euler(0f, AerieRules.Yaw(i), 0f));
            LookPart part = LookKit.Get(AerieRules.Part(i)), solid = LookKit.Get(AerieRules.Part(i) + "_solid");
            if (part != null)
            {
                float[] from = { 0.30f, 0.085f, 0.006f };
                LOD[] levels = new LOD[part.Levels.Length];
                for (int l = 0; l < part.Levels.Length; l++)
                {
                    GameObject go = Shapes.MeshObject("Level " + l, part.Levels[l], AerieSkins(part.Slots[l], AerieRules.Rock(i), family), a.Go.transform, l < 2);
                    levels[l] = new LOD(from[Mathf.Min(l, from.Length - 1)], new[] { go.GetComponent<Renderer>() });
                }
                LODGroup group = a.Go.AddComponent<LODGroup>();
                group.SetLODs(levels);
                group.RecalculateBounds();
            }
            if (solid != null)
            {
                GameObject floor = new GameObject("Ground");
                floor.layer = Layers.World;
                floor.transform.SetParent(a.Go.transform, false);
                floor.AddComponent<MeshCollider>().sharedMesh = solid.Levels[0];
            }
            LookPart heart = LookKit.Get("aerie_heart");
            if (heart != null)
            {
                a.Heart = Shapes.MeshObject("Heart of the nest", heart.Levels[0], AerieSkins(heart.Slots[0], "", family), a.Go.transform, false).transform;
                a.Heart.localPosition = NestHeart;
            }
            Interactable use = Interactable.Create("Aerie " + AerieRules.Name(i), a.World(NestMiddle + Vector3.up * 0.4f), 8f, AerieRules.Name(i), delegate { UseNest(a); }, a.Go.transform);
            use.HeightTolerance = 3f;
            use.Condition = delegate { return !GiftOn && !RiteOn && !CombatDirector.InCombat && !UnleashOn && !AerieRules.Has(Aeries, a.Index) && Game.Player != null && !Game.Player.Mounted; };
            use.DynamicPrompt = delegate { return NestPrompt(); };
            a.Mark = Blip.Add(BlipKind.Activity, null, a.Go.transform.position, PetHeartRules.Crystal(family), "N", "Aerie " + AerieRules.Name(i) + ": fly up, beat its guardian, and its nest has a gift for your pets", false);
            return a;
        }

        /// <summary>
        /// The dark crystal of the void would be a black shape against the night sky. The Crown of Dusk gets the crust of the ember
        /// crystal, whose cracks glow at night, in violet.
        /// </summary>
        private Material DuskSkin()
        {
            if (_duskSkin != null) return _duskSkin;
            Material crust = LookKit.On ? LookKit.Surface("aerie", "crystal", "ember") : null;
            if (crust == null || !crust.HasProperty("_NightLook")) return BigMats.Lit(WarFamily.Void);
            _duskSkin = new Material(crust) { name = "Crown of Dusk" };
            _duskSkin.SetColor("_BaseColor", new Color(0.075f, 0.03f, 0.15f));
            _duskSkin.SetColor("_DeepColor", new Color(0.014f, 0.006f, 0.032f));
            _duskSkin.SetColor("_EmissionColor", new Color(0.26f, 0.075f, 0.6f));
            _duskSkin.SetColor("_HeartColor", new Color(0.82f, 0.2f, 2.1f, 1f));
            _duskSkin.SetColor("_HotColor", new Color(1.9f, 0.75f, 3.6f, 1f));
            return _duskSkin;
        }

        private Material[] AerieSkins(string[] slots, string rock, WarFamily family)
        {
            Material[] m = new Material[slots.Length];
            for (int s = 0; s < slots.Length; s++)
            {
                bool crystal = slots[s] == "crystal";
                m[s] = crystal && family == WarFamily.Void ? DuskSkin() : LookKit.On ? LookKit.Surface("aerie", slots[s], crystal ? family.ToString().ToLowerInvariant() : slots[s] == "stone" ? "pale" : rock) : null;
                if (m[s] == null) m[s] = crystal ? BigMats.Lit(family) : Mats.Rock;
            }
            return m;
        }

        // ------------------------------------------------------------------ the gift

        private string NestPrompt()
        {
            if (_giftAt == null && !NestOpen(NearestAerie(Game.Player.transform.position))) return SkyHunters.GuardName(NearestAerie(Game.Player.transform.position)) + " keeps this nest";
            CompanionRecord r = Active;
            if (r == null || _loan != null) return "Come back with a pet of yours";
            return _formOn ? "Rest in the nest" : "Lay " + NameOf(r) + " into the nest";
        }

        private void UseNest(Aerie a)
        {
            string why = NestRefuses(a);
            if (why.Length > 0) Say(why, 5f, false);
            else BeginGift(a);
        }

        private string NestRefuses(Aerie a)
        {
            CompanionRecord r = Active;
            if (a == null || GiftOn) return "Wait a moment.";
            if (AerieRules.Has(Aeries, a.Index)) return "The nest of " + AerieRules.Name(a.Index) + " has given its gift.";
            if (r == null || _loan != null) return "The nest waits for a pet of yours.";
            if (!NestOpen(a.Index)) return SkyHunters.GuardName(a.Index) + " keeps this nest. Beat it in the air first.";
            if (r.State == (int)CompanionState.Downed) return NameOf(r) + " is down. Help it up first.";
            if (r.State == (int)CompanionState.Resting) return NameOf(r) + " rests at home. Call it on the BONDS page.";
            if (r.State == (int)CompanionState.Fused) return NameOf(r) + " is part of your car. Part them first.";
            return "";
        }

        private void BeginGift(Aerie a)
        {
            _giftAt = a;
            _giftT = 0f;
            _giftIn = _giftTitled = false;
            // The light lifts a pet up that cannot fly, and lays it into the nest with its face to him.
            if (!_formOn && _body != null && !_body.Hidden)
            {
                Vector3 place = a.World(NestPet);
                _body.Teleport(place, AerieRules.Yaw(a.Index) + 180f);
                _body.WaitPoint = place;
                _body.Glow(1.5f);
            }
            PetSounds.Play(PetSounds.Clip.Link, a.World(NestMiddle), 0.9f, 0.7f);
            Pad.Rumble(0.2f, 0.3f, 0.3f);
        }

        /// <summary>Where the gift goes in: the chest of the pet, or his own while they are one or it is folded.</summary>
        private Vector3 GiftGoal()
        {
            if (!_formOn && _body != null && !_body.Hidden) return _body.ChestPosition;
            PlayerController pl = Game.Player;
            return pl.HeadPosition - Vector3.up * 0.45f * Mathf.Max(1f, pl.Anim != null ? pl.Anim.Grow : 1f);
        }

        /// <summary>The hearts float and turn while he is near, a nest that gave its gift stands without one, and a running gift goes on.</summary>
        private void TickAeries(float dt)
        {
            PlayerController pl = Game.Player;
            if (pl == null || _aeries.Count == 0) return;
            float t = Time.time;
            for (int i = 0; i < _aeries.Count; i++)
            {
                Aerie a = _aeries[i];
                bool has = AerieRules.Has(Aeries, a.Index);
                if (a.Mark != null && a.Gold != has)
                {
                    a.Gold = has;
                    a.Mark.Color = has ? UIKit.Gold : PetHeartRules.Crystal(AerieRules.Family(a.Index));
                    a.Mark.Label = "Aerie " + AerieRules.Name(a.Index) + (has ? ": " + AerieRules.Gift(a.Index) + " is yours" : (NestOpen(a.Index) ? ": its nest is open, fly up and take the gift" : ": fly up, beat its guardian, and its nest has a gift for your pets"));
                }
                if (a.Heart == null) continue;
                bool shown = !has;
                if (a.Heart.gameObject.activeSelf != shown) a.Heart.gameObject.SetActive(shown);
                if (!shown || a == _giftAt || (a.Go.transform.position - pl.transform.position).sqrMagnitude > 260f * 260f) continue;
                a.Heart.localPosition = NestHeart + Vector3.up * (0.22f * Mathf.Sin(t * 1.1f + i));
                a.Heart.localRotation = Quaternion.Euler(0f, t * 24f, 0f);
                a.Heart.localScale = Vector3.one;
            }
            if (_giftAt != null) TickGift(pl, dt);
        }

        private void TickGift(PlayerController pl, float dt)
        {
            Aerie a = _giftAt;
            _giftT += dt;
            if (!_giftIn && ((pl.transform.position - a.World(NestMiddle)).sqrMagnitude > AerieRules.Near * AerieRules.Near || pl.IsDead || CombatDirector.InCombat || Active == null))
            {
                EndGift();
                Say("The heart of the nest went back to its place.", 4f, false);
                return;
            }
            WarFamily family = AerieRules.Family(a.Index);
            Vector3 goal = GiftGoal();
            float way = Mathf.Clamp01(_giftT / AerieRules.Reaches);
            if (!_giftIn)
            {
                for (int i = 0; i < _giftBeams.Length; i++)
                {
                    if (_giftT < 0.25f + 0.3f * i) continue;
                    if (_giftBeams[i] == null) _giftBeams[i] = BattleFx.Beam(family);
                    _giftBeams[i].Set(a.World(NestEggs[i]), goal, 0.05f + 0.05f * way + 0.02f * Mathf.Sin(_giftT * 9f + i * 2f));
                }
                if (a.Heart != null)
                {
                    float s = way * way * (3f - 2f * way);
                    a.Heart.position = Vector3.Lerp(a.World(NestHeart), goal, s) + Vector3.up * (1.1f * Mathf.Sin(s * Mathf.PI));
                    a.Heart.localScale = Vector3.one * Mathf.Lerp(1f, 0.18f, s);
                    a.Heart.localRotation = Quaternion.Euler(0f, _giftT * (60f + 500f * way), 0f);
                }
                if (way >= 1f) TakeGift(a, goal, family);
                return;
            }
            if (!_giftTitled && _giftT > AerieRules.Reaches + 0.35f)
            {
                _giftTitled = true;
                PetTitle.Show(AerieRules.Gift(a.Index), AerieRules.Text(a.Index), PetHeartRules.Ink(family), 5f, false);
            }
            if (_giftT >= AerieRules.Seconds) EndGift();
        }

        private void TakeGift(Aerie a, Vector3 goal, WarFamily family)
        {
            _giftIn = true;
            _data.Aeries = AerieRules.With(_data.Aeries, a.Index);
            _autosaveWanted = true;
            GiftBeams(false);
            if (a.Heart != null) a.Heart.gameObject.SetActive(false);
            PetUnleashFx.Column(family, a.World(NestMiddle), 1.4f, 60f, 0f, 1.6f, 0.6f, false);
            PetSounds.Play2D(PetSounds.Clip.LinkFull, 0.9f, 0.85f);
            BattleSounds.Play(BattleSounds.Clip.WardBreak, family, goal, 0.8f, 0.7f);
            if (_formOn) RoarAsOne(1.2f);
            else if (_body != null && !_body.Hidden)
            {
                _body.PlayAction(CreatureAction.Charge, 2f, 0.4f, 0.8f, null);
                _body.Glow(3f);
            }
            CompanionRecord r = Active;
            if (r != null) r.Health01 = 1f;
            if (Game.Cam != null) Game.Cam.Shake(0.25f);
            Pad.Rumble(0.6f, 0.7f, 0.35f);
            MoveBook.Used("pet.aerie");
            Log.Info("Bonds: the nest of " + AerieRules.Name(a.Index) + " gave " + AerieRules.Gift(a.Index) + " (" + AerieRules.Number(_data.Aeries) + " of " + AerieRules.Count + ").");
        }

        private void EndGift()
        {
            GiftBeams(false);
            _giftAt = null;
            _giftT = 0f;
        }

        private void GiftBeams(bool on)
        {
            for (int i = 0; !on && i < _giftBeams.Length; i++)
            {
                if (_giftBeams[i] != null) _giftBeams[i].Off();
                _giftBeams[i] = null;
            }
        }

        // ------------------------------------------------------------------ the way there

        /// <summary>The nearest aerie whose gift he does not have yet, or -1.</summary>
        public int NearestAerie(Vector3 from)
        {
            int best = -1;
            for (int i = 0; i < _aeries.Count; i++)
                if (!AerieRules.Has(Aeries, _aeries[i].Index) && (best < 0 || MathUtil.FlatDistance(AerieRules.Place(_aeries[i].Index), from) < MathUtil.FlatDistance(AerieRules.Place(best), from))) best = _aeries[i].Index;
            return best;
        }

        /// <summary>Sets the way to the nearest aerie on the map. The message says how far and how high it is.</summary>
        public bool MarkAerie(out string message)
        {
            int i = Game.Player != null ? NearestAerie(Game.Player.transform.position) : -1;
            if (i < 0 || Game.Gps == null)
            {
                message = AerieRules.Number(Aeries) == AerieRules.Count ? "All three nests have given you their gift." : "The aeries are not there yet.";
                return false;
            }
            Vector3 at = AerieRules.Place(i);
            Game.Gps.SetWaypoint(new Vector3(at.x, 0f, at.z));
            message = "Marked: " + AerieRules.Name(i) + ", " + Mathf.RoundToInt(MathUtil.FlatDistance(at, Game.Player.transform.position)) + " m away and " + Mathf.RoundToInt(at.y) + " m high. Fly up.";
            return true;
        }

        /// <summary>For tests and pictures: puts him before a nest, or gives him its gift at once. False when it does not hang there.</summary>
        public bool AerieNow(int i, bool use)
        {
            Aerie a = null;
            for (int k = 0; k < _aeries.Count; k++) if (_aeries[k].Index == i) a = _aeries[k];
            if (a == null || Game.Player == null) return false;
            if (use) { UseNest(a); return GiftOn; }
            Game.Player.Teleport(a.World(NestStand), AerieRules.Yaw(i));
            return true;
        }
    }
}
