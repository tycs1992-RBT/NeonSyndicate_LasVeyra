using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What the worn Artifact does in a fight, and everything of the Artifacts that needs a frame: the look at what he has earned,
    /// the prompt and the line at the plinths (Hall) and the small one at his wrist (Charm). A blow, a parry or a kill may happen
    /// inside anybody's loop, so the hooks here only leave a wish; what comes of it happens once a frame. The effects that
    /// answer his blows are in Blows, those that answer an attack or a Fusion in Answers. Numbers that others read are in RelicMods.
    /// </summary>
    [DefaultExecutionOrder(110)]
    public sealed partial class ArtifactEffects : MonoBehaviour
    {
        private const string HookName = "artifact";
        /// <summary>Seconds between two times the name of the Artifact stands on the screen.</summary>
        private const float SaysEvery = 14f;

        /// <summary>The live system, or null before the game has started.</summary>
        public static ArtifactEffects Instance { get; private set; }

        private readonly List<CharacterBase> _near = new List<CharacterBase>(64);
        /// <summary>The one he wears (kept here because every hit asks).</summary>
        private int _worn = -1;
        private float _saysNext, _failNext;

        public static void ResetStatics() { Instance = null; }

        public void Init()
        {
            Instance = this;
            for (int i = 0; i < _paid.Length; i++) _paid[i] = -99f;
            BattleHooks.Hit += OnHit;
            BattleHooks.Swapped += OnSwapped;
            BattleHooks.Answered += OnAnswered;
            BattleHooks.SetOff += OnSetOff;
            BattleHooks.PetTagged += OnPetTagged;
            PlayerDamageHooks.Register(HookName, 200, OnHurt);
            Artifacts.Changed += OnChanged;
            HudOverlays.Register(HookName, DrawOnHud);
            Artifacts.AddDebugPage();
            AddLessons();
        }

        private void OnDestroy()
        {
            BattleHooks.Hit -= OnHit;
            BattleHooks.Swapped -= OnSwapped;
            BattleHooks.Answered -= OnAnswered;
            BattleHooks.SetOff -= OnSetOff;
            BattleHooks.PetTagged -= OnPetTagged;
            Artifacts.Changed -= OnChanged;
            HideThings();
            DropCharm();
            if (!ReferenceEquals(Instance, this)) return;
            PlayerDamageHooks.Unregister(HookName);
            HudOverlays.Unregister(HookName);
            Instance = null;
        }

        /// <summary>The lines in Pause > MOVES.</summary>
        private static void AddLessons()
        {
            const string group = "Artifacts";
            MoveBook.Add("artifact.wear", group, "Wear an Artifact", "Esc, GAUNTLETS, then R", "Start, GAUNTLETS, then X",
                "Twelve Artifacts lie in the world. Each changes how you fight. You keep all you find and wear one, never changed in a fight.");
            MoveBook.Add("artifact.hall", group, "The Reliquary", "At home, E at a plinth", "At home, Y at a plinth",
                "The small round hall at Hearthspire shows what you found. An empty plinth says where its Artifact is said to lie.");
        }

        // ================================================================== what the fight tells (these only remember)

        private void OnChanged()
        {
            if (_worn == Artifacts.Worn) return;
            DropAll();
            _worn = Artifacts.Worn;
            _trialUntil = 0f;
        }

        private void OnHit(CharacterBase target, ArmKind form, GauntletHit kind, bool killed)
        {
            if (_worn < 0 || target == null) return;
            if (_worn == ArtifactRules.KilnHeart) NoteHeavy(target, kind);
            else if (_worn == ArtifactRules.StormcageKey) NoteBlow(target, kind);
            else if (_worn == ArtifactRules.KeepbreakerSigil && kind == GauntletHit.Far && killed) _farKills++;
        }

        private void OnSwapped(ArmKind main, ArmKind off)
        {
            if (_worn == ArtifactRules.StormcageKey) _keyUntil = Time.time + LootGauntlets.SwapWindow;
        }

        private void OnAnswered(BattleAnswer answer, CharacterBase attacker, WarFamily family)
        {
            if (_worn == ArtifactRules.TideKnot && answer == BattleAnswer.Slip) _knotAsk = true;
            else if (_worn == ArtifactRules.BrannochsKnuckle && answer == BattleAnswer.Clash) _clashAsk = true;
        }

        private void OnSetOff(CharacterBase target, WarFamily mark, WarFamily by, BattleSource source)
        {
            if (mark == by || target == null) return;
            if (_worn == ArtifactRules.VeilCompass)
            {
                _tearAsk = true;
                _tearSpot = target.transform.position;
            }
            else if (_worn == ArtifactRules.HarvestSickle)
            {
                _fusedBy = by;
                if (target.IsDead) NoteFell(target);
            }
        }

        private void OnPetTagged(CharacterBase target)
        {
            if (_worn == ArtifactRules.DeepcoilScale) _tagAsk = true;
        }

        /// <summary>A blow reached him, after dodge, guard and parry had their say. It is never changed here.</summary>
        private bool OnHurt(ref DamageInfo info)
        {
            if (_row > 0 && info.Amount > 0f) _hurtBy += HordeSwarm.Biting ? BiteCosts : 99;
            return true;
        }

        /// <summary>He caught a bolt or a beam with his off hand (PlayerCombat.Answers).</summary>
        internal static void NoteCatch(CharacterBase attacker, DamageInfo info)
        {
            ArtifactEffects e = Instance;
            if (e != null && e._worn == ArtifactRules.ChoirLens) e.SendHome(attacker, info.Point, info.Amount, info.Family);
        }

        /// <summary>He parried somebody's blow (ArmWeapons.NoteParry).</summary>
        internal static void NoteParry(CharacterBase attacker)
        {
            ArtifactEffects e = Instance;
            if (e == null || e._worn != ArtifactRules.RimeMirror || Time.time < e._glassNext || !ArmWeapons.MayHit(attacker)) return;
            e._glassAsk = attacker;
            e._glassAt = Time.time + GlassAfter;
        }

        /// <summary>Something hostile fell to him (LootGauntlets.Killed). Sixty may fall in two seconds: this only counts.</summary>
        internal static void NoteKill(CharacterBase who)
        {
            ArtifactEffects e = Instance;
            if (e == null || e._worn < 0) return;
            if (e._worn == ArtifactRules.HordeCrown) e.OneMore();
            else if (e._worn == ArtifactRules.HarvestSickle && MarkFusionSystem.Striking) e.NoteFell(who);
        }

        // ================================================================== once a frame

        private void Update()
        {
            try { Step(Time.deltaTime); }
            catch (Exception e)
            {
                if (Time.unscaledTime < _failNext) return;
                _failNext = Time.unscaledTime + 10f;
                Log.Exception(Artifacts.LogPrefix + "One frame", e);
            }
        }

        private void Step(float dt)
        {
            Artifacts.Follow();
            PlayerController p = Game.Player;
            if (p == null || p.Combat == null || !Game.IsPlaying)
            {
                LeaveHall();
                return;
            }
            Artifacts.Watch();
            StepHall(p);
            StepThings();
            StepTrial();
            StepCharm(p, dt);
            if (p.IsDead || p.InVehicle)
            {
                DropAll();
                return;
            }
            // Where he stood before a dodge began: there the Tide Knot pulls them.
            if (p.Combat.State != PlayerCombat.Phase.Dodging) _stood = p.transform.position;
            if (dt <= 0f || ArmWeapons.Instance == null) return;
            StepBlows(p);
            StepAnswers(p, dt);
        }

        /// <summary>Forgets every wish and takes everything out of the world: another one is worn, he died, or he drives.</summary>
        private void DropAll()
        {
            DropBlows();
            DropAnswers();
        }

        // ================================================================== small helpers

        /// <summary>One hit of an Artifact. It carries its crystal, fills no mark by itself, sets none off and throws nobody.</summary>
        private static void Strike(PlayerController p, CharacterBase c, WarFamily f, float damage, Vector3 direction)
        {
            if (!ArmWeapons.MayHit(c) || damage <= 0f) return;
            bool boss = ResonanceSystem.IsBossLike(c);
            if (direction.sqrMagnitude < 0.0001f) direction = Vector3.up;
            DamageInfo info = DamageInfo.Make(damage * Abilities.PowerScale, c.ChestPosition, direction, p.gameObject, ResonanceSystem.IsUnderBoss(c) ? DamageType.Explosion : DamageType.Power);
            info.Force = boss ? 0f : 3f;
            info.Poise = boss ? 0f : 10f;
            info.HasFamily = true;
            info.Family = f;
            bool was = RelicMods.Striking;
            RelicMods.Striking = true;
            try { c.Health.TakeDamage(info); }
            finally { RelicMods.Striking = was; }
            CombatDirector.MarkCombat();
        }

        /// <summary>The Artifact at his wrist lights up and, now and then, its name stands on the screen, so that he knows who did it.</summary>
        private void Acts(int id, float power, bool says)
        {
            Pulse(power);
            if (!says || Time.unscaledTime < _saysNext || Game.Hud == null) return;
            _saysNext = Time.unscaledTime + SaysEvery;
            Game.Hud.CombatText(ArtifactRules.Name(id).ToUpperInvariant(), ArtifactLook.Light((int)ArtifactRules.Family(id)));
        }

        /// <summary>The name the crystal parts know a family by.</summary>
        private static string FamilyWord(WarFamily f) { return ArmRules.Family((ArmKind)(int)f); }

        private static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        /// <summary>Crystals of a family break out of the ground around a point, each leaning its own way. Uneven on purpose: an even ring is an enemy's sign.</summary>
        private static void Crystals(Vector3 ground, WarFamily f, int count, float reach, float size, float seconds)
        {
            if (BattleFx.Calm) count = (count + 1) / 2;
            string family = FamilyWord(f);
            float turn = UnityEngine.Random.value * Mathf.PI * 2f;
            for (int i = 0; i < count; i++)
            {
                float a = turn + (i + UnityEngine.Random.value * 0.7f) * Mathf.PI * 2f / count;
                Vector3 away = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 at;
                if (!ArmWeapons.Floor(ground + away * (reach * UnityEngine.Random.Range(0.5f, 1f)), out at)) continue;
                LookArmFx.Rise(at, away * 0.45f, family, size * UnityEngine.Random.Range(0.65f, 1.15f), seconds);
            }
        }
    }
}
