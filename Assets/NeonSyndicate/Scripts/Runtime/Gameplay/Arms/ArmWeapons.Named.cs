using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What loot gauntlets do by themselves: a far move that answers a parry or a double kill, a special that strikes a second
    /// time, a dash that throws the crowd aside, and the one rule of each of the twelve named ones. A kill, a parry or a guard
    /// may happen inside anybody's loop, so here it only leaves a wish (the Note calls); what comes of it happens once a frame
    /// in TickNamed. Everything that goes by itself ends when he is hurt, dodges, falls, drives or opens a menu.
    /// </summary>
    public sealed partial class ArmWeapons
    {
        private const float RiposteWorth = 0.7f, RiposteGap = 0.8f, RiposteKeeps = 0.4f, PounceWindow = 2f, PounceGap = 1.5f, PounceKeeps = 0.6f;
        private const float EchoAfter = 0.8f, EchoWorth = 0.5f, EchoCue = 0.22f, PloughLong = 6f, PloughHalf = 1.3f, PloughWorth = 0.8f;
        private const float PaneReach = 5f, PaneDamage = 22f, PaneGap = 1f, WellReach = 5f, WellSeconds = 2f, SickleSeconds = 0.35f;
        private const float KilnReach = 2.6f, KilnSeconds = 4f, KilnEvery = 0.5f, KilnDamage = 10f, NineReach = 16f, NineDamage = 24f;
        private const float IceLong = 14f, IceHalf = 0.75f, IceSeconds = 3f, IceDamage = 14f, IceHolds = 2f, IceAgain = 6f, IceTall = 1.6f;
        private const float MirageSeconds = 5f, MirageReach = 3.2f, MirageWorth = 0.5f, MirageSwing = 0.3f;
        /// <summary>Blocks of an ice wall, bolts at once, and how many of a hit crowd show a burst of glass (the damage reaches all).</summary>
        private const int IceBodies = 12, NineMost = 9, BurstsMost = 12;

        /// <summary>A place that goes on working for a while after the hit that made it.</summary>
        private struct Zone
        {
            public Vector3 At, End;
            public float From, Until, Next, Look;
        }

        /// <summary>A special that struck and will strike once more, where and how it did.</summary>
        private struct Echo
        {
            public float At, Yaw, Weak;
            public ArmKind Kind;
            public HandSpecial Row;
            public CharacterBase Aimed;
            public Vector3 Feet, Chest;
        }

        /// <summary>Above 0 while a far move runs that went off by itself: the share of its strength. It costs nothing.</summary>
        private float _gift;
        /// <summary>That move leads him until it lands (the pounce of Cinder Kin); any other gift leaves him his hands.</summary>
        private bool _giftHolds;
        private CharacterBase _giftWho, _riposteWho;
        private float _riposteAsk = -9f, _riposteNext, _pounceAsk = -9f, _pounceNext, _lastKill = -9f, _paneAsk = -9f, _paneNext;
        private bool _hurt, _guardWas, _echoing, _echoCue, _iceShown, _mirageShown;
        private Echo _echo;
        private int _lights, _iceCount;
        private Zone _well, _kiln, _ice, _nine;
        /// <summary>Whom this wall has met, whom the ice has held in the last seconds, and whom the lightning of this spear has struck.</summary>
        private readonly List<CharacterBase> _iceMet = new List<CharacterBase>(64), _iceHeld = new List<CharacterBase>(32), _nineMet = new List<CharacterBase>(32);
        private float _iceFresh = -9f;
        private readonly GameObject[] _iceBody = new GameObject[IceBodies], _mirageFan = new GameObject[2];
        private readonly float[] _iceSize = new float[IceBodies];
        private float _iceTop = 1f;
        private Vector3 _rodPlace, _rainPlace, _mirageWay;
        private float _mirageUntil = -9f, _mirageFrom = -9f, _mirageHit, _mirageDamage;
        private ArmKind _mirageKind;
        private LookArms _shellLook;
        private LootGauntletSave _shellMain, _shellOff;
        private int _shellForms = -1;
        private float _shellAgain;

        // ================================================================== what the fight tells (these only remember)

        /// <summary>He parried a blow or turned a bullet back.</summary>
        internal void NoteParry(CharacterBase attacker)
        {
            NoteGuard();
            ArtifactEffects.NoteParry(attacker);
            if (Time.time < _riposteNext || !LootGauntlets.Active(LootGauntletRules.Riposte)) return;
            _riposteAsk = Time.time;
            _riposteWho = attacker;
        }

        /// <summary>His guard was up just in time.</summary>
        internal void NoteGuard()
        {
            if ((Gauntlets.Main == ArmKind.Glass || Gauntlets.Off == ArmKind.Glass) && LootGauntlets.Named(ArmKind.Glass)) _paneAsk = Time.time;
        }

        /// <summary>Something hostile fell to him.</summary>
        internal void NoteKill()
        {
            if (Time.time - _lastKill <= PounceWindow && Time.time >= _pounceNext && Gauntlets.Main == ArmKind.EmberClaws && LootGauntlets.Named(ArmKind.EmberClaws)) _pounceAsk = Time.time;
            _lastKill = Time.time;
        }

        /// <summary>A real hit reached him: whatever goes by itself ends.</summary>
        internal void NoteHurt() { _hurt = true; }

        /// <summary>A swing of the main gauntlet hit somebody: who holds everybody it hit so far, the new ones begin at from.</summary>
        internal void Landed(PlayerController p, ArmKind form, GauntletHit hit, List<CharacterBase> who, int from)
        {
            Vector3 ahead = Quaternion.Euler(0f, p.Combat.Facing, 0f) * Vector3.forward;
            if (hit == GauntletHit.Dash && LootGauntlets.Has(form, LootGauntletRules.Juggernaut)) for (int i = from; i < who.Count; i++) Aside(p, who[i], ahead);
            if (from > 0 || !LootGauntlets.Named(form)) return;
            if (form == ArmKind.Ember && hit == GauntletHit.Light)
            {
                // Dawnsplitter. While his last wave still runs the next one waits for the next hit.
                _lights = Mathf.Min(4, _lights + 1);
                if (_lights < 4 || _waveLeft > 0f) return;
                _lights = 0;
                Vector3 feet = p.transform.position + ahead * 1.2f;
                ThrowFire(p, form, feet, ahead, ArmRules.WaveDamage, ArmRules.WaveRange);
                RuleLight(form, feet, ahead, 4.5f, 0.6f);
            }
            else if (form == ArmKind.Void && (hit == GauntletHit.Heavy || hit == GauntletHit.Charged || hit == GauntletHit.Launcher)) OpenWell(who[from].transform.position);
        }

        // ================================================================== once a frame

        private void TickNamed(PlayerController p, float dt)
        {
            bool gone = p.IsDead || p.InVehicle, thrown = p.Combat != null && (p.Combat.State == PlayerCombat.Phase.Dodging || p.Combat.State == PlayerCombat.Phase.Staggered);
            if (_hurt || gone || thrown)
            {
                _hurt = false;
                if (_gift > 0f) StopMove(p);
                DropGifts();
            }
            if (gone || dt <= 0f) return;
            if (_gift > 0f && _giftHolds)
            {
                // A fresh guard breaks the pounce off, and once the first rake is out his hands are his own again.
                bool guard = GuardHeld;
                if (guard && !_guardWas) StopMove(p);
                else if (_ownStep > 0)
                {
                    _giftHolds = false;
                    p.Combat.HandsTaken = false;
                }
                _guardWas = guard;
            }
            TickPanes(p);
            TickEcho(p);
            TickWell(p);
            TickKiln(p);
            TickIce(p);
            TickNine(p);
            TickMirage(p);
        }

        /// <summary>Forgets everything that was about to go by itself.</summary>
        private void DropGifts()
        {
            _riposteAsk = _pounceAsk = _paneAsk = -9f;
            _riposteWho = null;
            _echo.At = 0f;
            _mirageHit = 0f;
            if (_move != Move.None) return;
            _gift = 0f;
            _giftHolds = false;
            _giftWho = null;
        }

        /// <summary>Takes everything of the named ones out of the world (he died or drives).</summary>
        private void EndNamed()
        {
            DropGifts();
            _well.Until = _kiln.Until = _ice.Until = _nine.Until = 0f;
            _mirageUntil = _mirageFrom = -9f;
            _lights = 0;
            if (_iceShown) HideIce();
            if (!_mirageShown) return;
            _mirageShown = false;
            for (int i = 0; i < _mirageFan.Length; i++) if (_mirageFan[i] != null) _mirageFan[i].SetActive(false);
        }

        // ================================================================== small helpers

        private static bool GuardHeld { get { return Act.PadGuardHeld || GInput.GameMouse(1); } }

        /// <summary>Where the special strikes from: his feet and chest, or for an Aftershock where he stood when it struck first.</summary>
        private Vector3 Feet(PlayerController p) { return _echoing ? _echo.Feet : p.transform.position; }
        private Vector3 Chest(PlayerController p) { return _echoing ? _echo.Chest : p.ChestPosition; }

        /// <summary>True for the enemy who is open to his counter now.</summary>
        private static bool Countered(PlayerController p, CharacterBase c) { return p.Combat != null && ReferenceEquals(p.Combat.CounterTarget, c); }

        /// <summary>What goes by itself never throws or drags away the one he may counter.</summary>
        private bool Spare(PlayerController p, CharacterBase c) { return (_gift > 0f || _echoing) && Countered(p, c); }

        /// <summary>Small enough to be dragged or thrown.</summary>
        private static bool LightOne(CharacterBase c) { return FormMoveRules.WhipDrags(Girth(c), ResonanceSystem.IsBossLike(c)); }

        /// <summary>A charge that goes by itself looks at the one it answers, his own looks where the camera does.</summary>
        private float GiftYaw(PlayerController p) { return _gift > 0f && Fair(_giftWho) ? YawTo(p, _giftWho) : CameraYaw(p); }

        /// <summary>
        /// The light of a named rule. At is where it starts (his chest or hand for a flash, the floor for the ice and the molten
        /// stone, the middle of the well), way where it goes, size how many metres it reaches.
        /// </summary>
        private static void RuleLight(ArmKind k, Vector3 at, Vector3 way, float size, float seconds) { LookArmNamed.Rule((int)k, at, way, size, seconds); }

        /// <summary>The ground below a point, looked for from this far above it, so that a ceiling or the roof over him never counts. False when there is none.</summary>
        private static bool Under(Vector3 at, float above, float below, out Vector3 ground)
        {
            RaycastHit hit;
            bool there = Physics.Raycast(at + Vector3.up * above, Vector3.down, out hit, above + below, Layers.WorldMask, QueryTriggerInteraction.Ignore);
            ground = there ? hit.point : at;
            return there;
        }

        /// <summary>The nearest enemy around a point this move has not touched yet, in sight of that point. Light: only one that can be dragged.</summary>
        private CharacterBase Nearest(PlayerController p, Vector3 at, float reach, bool light)
        {
            CharacterBase best = null;
            float least = float.MaxValue;
            List<CharacterBase> foes = Foes(p, at, reach);
            for (int i = 0; i < foes.Count; i++)
            {
                float far = (foes[i].ChestPosition - at).sqrMagnitude;
                if (far >= least || _hit.Contains(foes[i]) || (light && !LightOne(foes[i])) || !Seen(at, foes[i])) continue;
                least = far;
                best = foes[i];
            }
            return best;
        }

        /// <summary>Damage of something that stands on the ground: with the strength of its form, but it fills no mark and earns no mastery.</summary>
        private static void Sear(PlayerController p, CharacterBase c, ArmKind kind, float damage, Vector3 direction, DamageType type)
        {
            if (!Fair(c)) return;
            bool boss = ResonanceSystem.IsBossLike(c);
            float worth = damage * (1f + 0.05f * (Gauntlets.Level(kind) - 1)) * PlayerCombat.CoreBonus * LootGauntlets.Worth(kind) * BondSystem.NearWorth(kind);
            DamageInfo info = DamageInfo.Make(worth * Abilities.PowerScale, c.ChestPosition, direction, p.gameObject, type);
            info.Force = boss ? 0f : 1f;
            info.Poise = boss ? 0f : 6f;
            info.HasFamily = true;
            info.Family = GauntletRules.Family(kind);
            c.Health.TakeDamage(info);
            CombatDirector.MarkCombat();
        }

        // ================================================================== far moves that go by themselves

        /// <summary>How far the far move of a form looks for somebody.</summary>
        private static float FarLook(ArmKind k)
        {
            if (FormMoveRules.Has(k)) return FormMoveRules.Of(k).Reach;
            return k == ArmKind.Ember ? ArmRules.WaveRange : k == ArmKind.Storm ? ArmRules.BoltRange : k == ArmKind.Void ? ArmRules.LungeLook : ArmRules.DiscRange;
        }

        /// <summary>He walks away from that enemy: then nothing pulls him back to it.</summary>
        private static bool Leaves(PlayerController p, CharacterBase c)
        {
            Vector3 go = Flat(p.FlatVelocity);
            return go.sqrMagnitude > 4f && Vector3.Angle(go, Flat(c.transform.position - p.transform.position)) > 100f;
        }

        /// <summary>Riposte and Cinder Kin: starts what was wished for as soon as his arm is free. His own buttons were read before.</summary>
        private void ReadGifts(PlayerController p)
        {
            if (_move != Move.None || p.Combat.Finishing || CrewBattle.Clashing) return;
            ArmKind k = Gauntlets.Main;
            if (Time.time - _riposteAsk < RiposteKeeps && p.Combat.State == PlayerCombat.Phase.Free)
            {
                // The one he answered, or the best one in front of him; with nobody there nothing flies.
                float look = FarLook(k);
                CharacterBase who = _riposteWho;
                if (!Fair(who) || Flat(who.transform.position - p.transform.position).magnitude > look + Girth(who) || !Seen(p.ChestPosition, who)) who = Best(p, look, 60f);
                bool leaps = k == ArmKind.Void || k == ArmKind.EmberClaws || k == ArmKind.EmberMaul;
                if (who != null && !(leaps && Leaves(p, who)) && ThrowFar(p, RiposteWorth, false, who))
                {
                    _riposteAsk = -9f;
                    _riposteNext = Time.time + RiposteGap;
                    return;
                }
            }
            if (Time.time - _pounceAsk >= PounceKeeps || k != ArmKind.EmberClaws || p.Combat.CounterTarget != null || !p.IsGroundedPublic) return;
            CharacterBase next = Best(p, FarLook(k), 75f);
            if (next == null || Leaves(p, next) || !p.Combat.MakeRoom() || !ThrowFar(p, 1f, true, next)) return;
            _pounceAsk = _lastKill = -9f;
            _pounceNext = Time.time + PounceGap;
            RuleLight(k, p.ChestPosition, next.transform.position - p.transform.position, 2.2f, 0.5f);
        }

        /// <summary>
        /// The far move of the main hand goes off at once, for free and at this share of its strength. Holds: it leads him until it
        /// lands; otherwise he keeps his guard, his counter and his feet, and his next attack ends it. False when it could not start.
        /// </summary>
        private bool ThrowFar(PlayerController p, float worth, bool holds, CharacterBase who)
        {
            if (!p.Combat.GauntletsOn || p.Combat.State != PlayerCombat.Phase.Free) return false;
            bool held = _held;
            _held = false;
            _kind = Gauntlets.Main;
            _gift = worth;
            _giftHolds = holds;
            _giftWho = who;
            _guardWas = GuardHeld;
            if (_kind == ArmKind.Glass && _discOn)
            {
                // His pane is still in the air: it breaks there and a new one flies from his arm.
                Land();
                Shatter(_discAt);
            }
            StartFar(p);
            _held = held;
            if (_move == Move.None)
            {
                _gift = 0f;
                _giftHolds = false;
                return false;
            }
            // Nobody holds the button, so the cannon and the bow go off half full.
            if (_kind == ArmKind.Storm || _kind == ArmKind.GlassBow) _charge = 0.6f;
            return true;
        }

        // ================================================================== Aftershock

        /// <summary>The special just struck: the mirror fans copy it, and with Aftershock it will strike here once more.</summary>
        private void RememberStrike(PlayerController p)
        {
            CopyMove(_kind, _row.Damage, Quaternion.Euler(0f, _wantYaw, 0f) * Vector3.forward);
            if (!LootGauntlets.Active(LootGauntletRules.Aftershock)) return;
            _echo = new Echo { At = Time.time + EchoAfter, Yaw = _wantYaw, Weak = _weak * EchoWorth, Kind = _kind, Row = _row, Aimed = _aimed, Feet = p.transform.position, Chest = p.ChestPosition };
            _echoCue = false;
        }

        private void TickEcho(PlayerController p)
        {
            if (_echo.At <= 0f) return;
            if (!_echoCue && Time.time >= _echo.At - EchoCue)
            {
                // The ground trembles a moment before, so the second strike is no surprise to him.
                _echoCue = true;
                if (Game.Fx != null) Game.Fx.CrystalDust(GauntletRules.Family(_kind), _echo.Feet, 1.2f, Calm ? 3 : 8);
                ArmSounds.Play(ArmSounds.Clip.Wall, _echo.Feet, 0.45f, 0.6f, 40f);
            }
            // The lunge of the fist counts whom it hit in the same list: it ends first.
            if (Time.time < _echo.At || _move == Move.Punch) return;
            _echo.At = 0f;
            ArmKind kind = _kind;
            HandSpecial row = _row;
            CharacterBase aimed = _aimed;
            float yaw = _wantYaw, weak = _weak;
            int setOffs = _setOffs;
            _kind = _echo.Kind;
            _row = _echo.Row;
            _aimed = Fair(_echo.Aimed) ? _echo.Aimed : null;
            _wantYaw = _echo.Yaw;
            _weak = _echo.Weak;
            _setOffs = 0;
            _echoing = true;
            try { StrikeSpecial(p); }
            finally
            {
                _echoing = false;
                _kind = kind;
                _row = row;
                _aimed = aimed;
                _wantYaw = yaw;
                _weak = weak;
                // A special he began meanwhile keeps its own two set offs.
                if (_move == Move.Special && !_struck) _setOffs = setOffs;
            }
        }

        // ================================================================== the swing itself (Wide Arc, Juggernaut, Mirage Wings)

        /// <summary>A swing of the main gauntlet begins to cut: what the shell on it adds. Called from Strikes.</summary>
        private void ShellSwing(PlayerController p, ArmKind form, MeleeMove m, GauntletHit hit, Vector3 ahead)
        {
            float more = LootGauntlets.Reach(form, m.Kind);
            if (more > 1.01f)
            {
                // Wide Arc: splinters fly where the longer reach ends, so the eye sees how far the hit goes.
                float edge = (m.Range + 0.45f) * more - 0.6f, half = Mathf.Min(m.Arc, 160f) * 0.5f;
                int n = Calm ? 3 : 5;
                for (int i = 0; i < n; i++)
                {
                    Vector3 way = Quaternion.Euler(0f, Mathf.Lerp(-half, half, (i + 0.5f) / n), 0f) * ahead;
                    BattleFx.Shards(GauntletRules.Family(form), p.ChestPosition + way * edge, way, 6f, 0.1f, 0.22f, 0.16f, 2);
                }
            }
            if (hit == GauntletHit.Dash && LootGauntlets.Has(form, LootGauntletRules.Juggernaut)) Plough(p, form, m, ahead);
            CopyMove(form, GauntletMoves.BaseDamage(form) * m.Damage, ahead);
        }

        /// <summary>Juggernaut: the dash hit opens a lane through the crowd. Those at arm's length are left to the blow itself.</summary>
        private void Plough(PlayerController p, ArmKind form, MeleeMove m, Vector3 ahead)
        {
            Vector3 from = p.ChestPosition, side = Vector3.Cross(Vector3.up, ahead);
            Foes(p, from + ahead * (PloughLong * 0.5f), PloughLong * 0.5f + 1.5f);
            _fan.Clear();
            _fan.AddRange(_near);
            float was = _weak;
            _weak = 1f;
            for (int i = 0; i < _fan.Count; i++)
            {
                CharacterBase c = _fan[i];
                Vector3 to = Flat(c.transform.position - p.transform.position);
                float far = Vector3.Dot(to, ahead);
                if (far <= m.Range + 0.45f || far > PloughLong + Girth(c) || Mathf.Abs(Vector3.Dot(to, side)) > PloughHalf + Girth(c) || !Seen(from, c)) continue;
                Hit(p, c, form, GauntletMoves.BaseDamage(form) * m.Damage * PloughWorth, ahead, DamageType.Melee, 40f, GauntletHit.Dash);
                Aside(p, c, ahead);
            }
            _weak = was;
            if (Game.Fx != null) Game.Fx.CrystalDust(GauntletRules.Family(_kind), p.transform.position + ahead * 1.5f, 1f, Calm ? 3 : 8);
            Jolt(0.25f, 0.7f, 0.3f, 0.14f);
        }

        /// <summary>Throws one of them out of his lane, to the side it stands on. Leaders, big ones and the one he may counter keep their feet.</summary>
        private static void Aside(PlayerController p, CharacterBase c, Vector3 ahead)
        {
            if (!Fair(c) || !LightOne(c) || CombatDirector.Ranked(c) || Countered(p, c)) return;
            Vector3 side = Vector3.Cross(Vector3.up, ahead);
            float left = Vector3.Dot(c.transform.position - p.transform.position, side) < 0f ? -1f : 1f;
            c.Knockdown(side * (7.5f * left) + ahead * 2f + Vector3.up * 3f, c.ChestPosition, 1.2f);
        }

        // ------------------------------------------------------------------ Mirage Wings

        /// <summary>The fans left his hands: two mirror fans stay at his shoulders.</summary>
        private void SetMirage(PlayerController p)
        {
            _mirageUntil = Time.time + MirageSeconds;
            RuleLight(ArmKind.GlassFans, p.ChestPosition, p.transform.forward, 1.2f, 0.5f);
        }

        /// <summary>True once when the mirror fans are there: they go with the move that asks.</summary>
        private bool TakeMirage()
        {
            if (Time.time >= _mirageUntil || _mirageHit > 0f) return false;
            _mirageUntil = -9f;
            return true;
        }

        /// <summary>The mirror fans copy a swing or a special of his: a moment later, in front of him, at half its damage.</summary>
        private void CopyMove(ArmKind kind, float damage, Vector3 ahead)
        {
            if (!TakeMirage()) return;
            _mirageFrom = Time.time;
            _mirageHit = Time.time + 0.12f;
            _mirageKind = kind;
            _mirageDamage = damage * MirageWorth;
            _mirageWay = ahead;
        }

        private void TickMirage(PlayerController p)
        {
            if (_mirageHit > 0f && Time.time >= _mirageHit)
            {
                _mirageHit = 0f;
                Vector3 chest = p.ChestPosition, side = Vector3.Cross(Vector3.up, _mirageWay);
                Foes(p, chest + _mirageWay * (MirageReach * 0.5f), MirageReach * 0.5f + 1f);
                _fan.Clear();
                _fan.AddRange(_near);
                float was = _weak;
                _weak = 1f;
                for (int i = 0; i < _fan.Count; i++)
                {
                    CharacterBase c = _fan[i];
                    Vector3 to = Flat(c.ChestPosition - chest);
                    if (Vector3.Dot(to, _mirageWay) < -0.3f || to.magnitude > MirageReach + Girth(c) || !Seen(chest, c)) continue;
                    Hit(p, c, _mirageKind, _mirageDamage, _mirageWay, DamageType.Power, 18f, GauntletHit.Light);
                    if (Game.Fx != null && i < BurstsMost) Game.Fx.GlassBurst(c.ChestPosition, LookPower.Light("glass"), Calm ? 2 : 6);
                }
                _weak = was;
                BattleFx.Shards(WarFamily.Glass, chest + side * 0.6f + _mirageWay, _mirageWay - side * 0.4f, 11f, 0.25f, 0.24f, 0.25f, Calm ? 3 : 6);
                BattleFx.Shards(WarFamily.Glass, chest - side * 0.6f + _mirageWay, _mirageWay + side * 0.4f, 11f, 0.25f, 0.24f, 0.25f, Calm ? 3 : 6);
                ArmSounds.Play(ArmSounds.Clip.Shatter, chest + _mirageWay, 0.5f, 1.35f, 50f);
            }
            // They hang at his shoulders; with his move both fly ahead of him and are gone.
            float swing = (Time.time - _mirageFrom) / MirageSwing;
            bool copies = swing < 1f, on = copies || Time.time < _mirageUntil;
            if (!on && !_mirageShown) return;
            _mirageShown = on;
            Vector3 ahead = copies ? _mirageWay : p.transform.forward, right = Vector3.Cross(Vector3.up, ahead);
            float fly = copies ? Mathf.Sin(swing * Mathf.PI) : 0f;
            for (int i = 0; i < _mirageFan.Length; i++)
            {
                if (_mirageFan[i] == null)
                {
                    if (!on) continue;
                    _mirageFan[i] = LookArmShape.Hang(LookArmRules.FanLoose, transform, false);
                    if (_mirageFan[i] == null) continue;
                    _mirageFan[i].transform.localScale = Vector3.one * BodyScale(p);
                }
                if (_mirageFan[i].activeSelf != on) _mirageFan[i].SetActive(on);
                if (!on) continue;
                float left = i == 0 ? 1f : -1f, bob = Mathf.Sin(Time.time * 2.6f + i * 2f) * 0.05f;
                Vector3 at = p.ChestPosition + right * (left * Mathf.Lerp(0.85f, 0.4f, fly)) + Vector3.up * (0.35f + bob) + ahead * (MirageReach * 0.8f * fly - 0.2f);
                _mirageFan[i].transform.SetPositionAndRotation(at, Quaternion.LookRotation(ahead, Vector3.up) * Quaternion.Euler(0f, 0f, left * (fly * 200f - 12f)));
            }
        }

        // ================================================================== the rules that act at once

        /// <summary>Thunderhead: beside the full bolt two more fly, each to somebody of its own; with nobody there they bend into the first.</summary>
        private void SplitBolts(PlayerController p, Vector3 muzzle, Vector3 end, CharacterBase first)
        {
            Vector3 way = (end - muzzle).normalized;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 to = Quaternion.AngleAxis(11f * side, Vector3.up) * way;
                CharacterBase c = Beside(p, to, 9f);
                float share = 0.65f;
                if (c == null && Fair(first))
                {
                    c = first;
                    share = 0.35f;
                }
                Vector3 at;
                RaycastHit wall;
                if (c != null) at = c.ChestPosition;
                else at = Physics.Raycast(muzzle, to, out wall, ArmRules.BoltRange, Layers.WorldMask, QueryTriggerInteraction.Ignore) ? wall.point : muzzle + to * ArmRules.BoltRange;
                Vector3 bend = c == first && c != null ? muzzle + to * ((at - muzzle).magnitude * 0.55f) : Vector3.Lerp(muzzle, at, 0.5f);
                LookArmFx.Strike(muzzle, bend, 0.18f, 0.36f);
                LookArmFx.Strike(bend, at, 0.18f, 0.36f);
                if (c == null) continue;
                if (c != first) _hit.Add(c);
                Hit(p, c, _kind, ArmRules.BoltDamage(1f) * share, at - muzzle, DamageType.Power, 40f);
                if (Game.Fx != null) Game.Fx.Sparks(at, Vector3.up * 3f, Calm ? 4 : 10);
            }
            RuleLight(ArmKind.Storm, muzzle, way, Mathf.Clamp(Flat(end - muzzle).magnitude, 2f, 9f), 0.4f);
        }

        /// <summary>The enemy closest to a line from his chest that no bolt has touched yet, or null.</summary>
        private CharacterBase Beside(PlayerController p, Vector3 way, float help)
        {
            Vector3 chest = p.ChestPosition;
            CharacterBase best = null;
            float least = help;
            List<CharacterBase> foes = Foes(p, chest, ArmRules.BoltRange);
            for (int i = 0; i < foes.Count; i++)
            {
                Vector3 to = foes[i].ChestPosition - chest;
                float off = Vector3.Angle(way, to) - Mathf.Atan2(Girth(foes[i]) + 0.15f, Mathf.Max(0.5f, to.magnitude)) * Mathf.Rad2Deg;
                if (off >= least || _hit.Contains(foes[i]) || !Seen(chest, foes[i])) continue;
                least = off;
                best = foes[i];
            }
            return best;
        }

        /// <summary>Skein's Tongue: from the last one it struck the lash forks to two more and drags them as well.</summary>
        private void Fork(PlayerController p, Vector3 from)
        {
            bool any = false;
            for (int n = 0; n < 2; n++)
            {
                CharacterBase c = Nearest(p, from, 6f, false);
                if (c == null) break;
                any = true;
                _hit.Add(c);
                Vector3 at = c.ChestPosition, to = Flat(c.transform.position - p.transform.position);
                LookArmFx.Strike(from, at, 0.09f, 0.28f);
                Hit(p, c, _kind, _far.Damage * 0.8f, at - from, DamageType.Power, _far.Poise);
                if (Game.Fx != null) Game.Fx.Sparks(at, Vector3.up * 3f, Calm ? 4 : 9);
                float far = to.magnitude - 1.4f - Girth(c);
                if (far > 0.1f && !c.IsDead && LightOne(c) && !Spare(p, c)) Drag(c, -to.normalized * Mathf.Min(FormMoveRules.WhipDrag, far));
            }
            if (!any) return;
            // The braid runs from him to the one it forks at; its knot lies at six tenths of the light, the two ends go on from there.
            Vector3 braid = Flat(from - p.ChestPosition);
            RuleLight(ArmKind.StormWhip, p.ChestPosition, braid, Mathf.Clamp(braid.magnitude / 0.58f, 3f, 10f), 0.4f);
        }

        /// <summary>Undertow: the chain drags the two nearest along with the one it bit.</summary>
        private void BringMore(PlayerController p, CharacterBase first)
        {
            _hit.Clear();
            _hit.Add(first);
            Vector3 from = first.ChestPosition;
            for (int n = 0; n < 2; n++)
            {
                CharacterBase c = Nearest(p, from, 4.5f, true);
                if (c == null) break;
                _hit.Add(c);
                Vector3 at = c.ChestPosition, to = Flat(c.transform.position - p.transform.position);
                float far = to.magnitude;
                BattleFx.Shards(WarFamily.Void, from, at - from, 14f, 0.06f, 0.22f, 0.25f, Calm ? 2 : 4);
                if (Game.Fx != null) Game.Fx.ShadowBurst(at, LookPower.Light("void"), Calm ? 4 : 9, 0.8f);
                Hit(p, c, _kind, _far.Damage * 0.6f, to, DamageType.Melee, _far.Poise);
                if (far <= 2.2f || c.IsDead || Spare(p, c)) continue;
                // One lands left of the first and one right of it.
                Vector3 side = Vector3.Cross(Vector3.up, to.normalized) * (n == 0 ? 1.6f : -1.6f);
                c.Knockdown(-to.normalized * Mathf.Clamp(far * 2.4f, 5f, 22f) + side + Vector3.up * 3.2f, at, 1.1f);
            }
            Vector3 chains = Flat(from - p.ChestPosition);
            RuleLight(ArmKind.VoidHook, p.ChestPosition, chains, Mathf.Clamp(chains.magnitude, 2f, 12f), 0.5f);
        }

        /// <summary>Pale Aegis: a guard just in time throws a ring of panes back at everybody around him.</summary>
        private void TickPanes(PlayerController p)
        {
            if (Time.time - _paneAsk > 0.3f || Time.time < _paneNext) return;
            _paneAsk = -9f;
            _paneNext = Time.time + PaneGap;
            Vector3 chest = p.ChestPosition;
            Foes(p, chest, PaneReach);
            _fan.Clear();
            _fan.AddRange(_near);
            for (int i = 0; i < _fan.Count; i++)
            {
                CharacterBase c = _fan[i];
                if (!Seen(chest, c)) continue;
                Vector3 away = Flat(c.transform.position - p.transform.position);
                away = away.sqrMagnitude > 0.01f ? away.normalized : p.transform.forward;
                Late(p, c, ArmKind.Glass, PaneDamage, away, DamageType.Power, 45f, false, 1f);
                if (Game.Fx != null && i < BurstsMost) Game.Fx.GlassBurst(c.ChestPosition, LookPower.Light("glass"), Calm ? 2 : 6);
                if (!c.IsDead && LightOne(c) && !CombatDirector.Ranked(c) && !Countered(p, c)) c.Knockdown(away * 7.5f + Vector3.up * 2.6f, c.ChestPosition, 1.2f);
            }
            int n = Calm ? 5 : 9;
            for (int i = 0; i < n; i++)
            {
                Vector3 way = Quaternion.Euler(0f, i * 360f / n, 0f) * Vector3.forward;
                BattleFx.Shards(WarFamily.Glass, chest + way * 0.7f, way, 16f, 0.04f, 0.42f, 0.32f, 1);
            }
            ArmSounds.Play(ArmSounds.Clip.Reflect, chest, 0.9f, 0.9f, 80f);
            Jolt(0.3f, 0.6f, 0.5f, 0.14f);
            RuleLight(ArmKind.Glass, chest, Vector3.up, PaneReach, 0.4f);
        }

        // ------------------------------------------------------------------ Harrow

        /// <summary>The crescent of Harrow is at the end of its way: it turns there and comes back. False for every other one.</summary>
        private bool TurnHome(PlayerController p, Flyer f)
        {
            if (f.Phase != 0 || !LootGauntlets.Named(ArmKind.VoidScythe)) return false;
            f.Phase = 2;
            f.Gone = 0f;
            f.Next = 0f;
            f.Range = 40f;
            f.Damage *= 0.8f;
            f.Hit.Clear();
            ArmSounds.Play(ArmSounds.Clip.Lunge, f.At, 0.6f, 0.8f, 70f);
            Vector3 home = Flat(p.transform.position - f.At);
            Sickle(f, home, home.magnitude);
            return true;
        }

        /// <summary>The light that rides with the crescent for its first moment, on its way out and on its way home.</summary>
        private static void Sickle(Flyer f, Vector3 way, float most) { RuleLight(ArmKind.VoidScythe, f.At, way, Mathf.Min(f.Speed * SickleSeconds, most), SickleSeconds); }

        /// <summary>Points the returning crescent at him. False when it is home (or was on its way for too long): then it is gone.</summary>
        private bool Homeward(PlayerController p, Flyer f, float dt)
        {
            Vector3 home = Flat(p.transform.position - f.At);
            if (home.magnitude < 1.1f + f.Speed * dt || f.Age > 4f)
            {
                End(f);
                ArmSounds.Play(ArmSounds.Clip.Catch, p.ChestPosition, 0.6f, 0.8f);
                Pad.Rumble(0.2f, 0.4f, 0.08f);
                LookArms look = LookArms.Of(p);
                if (look != null) look.Kick(0.6f);
                return false;
            }
            f.Way = home.normalized;
            f.Right = Vector3.Cross(Vector3.up, f.Way);
            return true;
        }

        // ================================================================== places that go on working

        /// <summary>Null Anvil: a well opens in the ground where the heavy hit landed.</summary>
        private void OpenWell(Vector3 at)
        {
            Under(at, 0.8f, 4f, out at);
            _well = new Zone { At = at, Until = Time.time + WellSeconds, Next = Time.time };
            LookPower.Burst(at, at + Vector3.up * 0.9f, ResonanceState.Unmoored, 0.9f);
            BattleFx.Trace(WarFamily.Void, at, Vector3.forward, WellReach * 0.4f);
            ArmSounds.Play(ArmSounds.Clip.Slam, at, 0.8f, 0.75f, 80f);
            RuleLight(ArmKind.Void, at + Vector3.up * 1.2f, Vector3.up, WellReach * 0.8f, WellSeconds);
        }

        /// <summary>The well drags everybody near it to its middle, four times a second.</summary>
        private void TickWell(PlayerController p)
        {
            if (Time.time >= _well.Until || Time.time < _well.Next) return;
            _well.Next = Time.time + 0.25f;
            Vector3 middle = _well.At + Vector3.up * 0.7f;
            BattleFx.Inward(WarFamily.Void, middle, WellReach * 0.8f, Calm ? 4 : 9, 0.4f);
            if (HordeSwarm.Instance != null) HordeSwarm.Instance.PullIn(_well.At, WellReach, 9f, 0.35f);
            List<CharacterBase> foes = Foes(p, middle, WellReach);
            for (int i = 0; i < foes.Count; i++)
            {
                CharacterBase c = foes[i];
                Vector3 to = Flat(_well.At - c.transform.position);
                if (to.magnitude < 0.9f || Creature.InSwarm(c) || !LightOne(c) || Countered(p, c)) continue;
                Drag(c, Vector3.ClampMagnitude(to, 1.4f));
            }
        }

        /// <summary>Kiln Heart: the ground under the slam stays molten.</summary>
        private void Melt(Vector3 centre)
        {
            _kiln = new Zone { At = centre, Until = Time.time + KilnSeconds, Next = Time.time + KilnEvery, Look = Time.time };
            RuleLight(ArmKind.EmberMaul, centre, Vector3.up, KilnReach, KilnSeconds);
        }

        private void TickKiln(PlayerController p)
        {
            if (Time.time >= _kiln.Until) return;
            if (Time.time >= _kiln.Look)
            {
                _kiln.Look = Time.time + 2.2f;
                BattleFx.Trace(WarFamily.Ember, _kiln.At, Quaternion.Euler(0f, Random.value * 360f, 0f) * Vector3.forward, KilnReach * 0.8f);
            }
            if (Time.time < _kiln.Next) return;
            _kiln.Next = Time.time + KilnEvery;
            Vector3 middle = _kiln.At + Vector3.up * 0.9f;
            Foes(p, middle, KilnReach);
            _fan.Clear();
            _fan.AddRange(_near);
            for (int i = 0; i < _fan.Count; i++)
                if (Mathf.Abs(_fan[i].transform.position.y - _kiln.At.y) < 1.5f) Sear(p, _fan[i], ArmKind.EmberMaul, KilnDamage, Vector3.up, DamageType.Fire);
            for (int i = 0; i < (Calm ? 2 : 4) && Game.Fx != null; i++)
            {
                Vector2 off = Random.insideUnitCircle * (KilnReach * 0.8f);
                Game.Fx.FirePuff(_kiln.At + new Vector3(off.x, 0.2f, off.y), Random.Range(0.4f, 0.8f));
            }
            ArmSounds.Play(ArmSounds.Clip.Burn, _kiln.At, 0.35f, 0.7f, 40f);
        }

        /// <summary>Long Winter: along the way of a full arrow ice breaks out of the ground and stands for a while.</summary>
        private void RaiseIce(PlayerController p, Vector3 way)
        {
            Vector3 flat = Flat(way), chest = p.ChestPosition;
            if (flat.sqrMagnitude < 0.04f) return;
            flat.Normalize();
            RaycastHit wall;
            float reach = Physics.Raycast(chest, flat, out wall, IceLong + 1.8f, Layers.WorldMask, QueryTriggerInteraction.Ignore) ? wall.distance - 0.4f : IceLong + 1.8f, step = (reach - 1.8f) / IceBodies;
            HideIce();
            _ice.Until = 0f;
            if (step < 0.15f) return;
            _iceCount = Mathf.Clamp(Mathf.CeilToInt((reach - 1.8f) / 1.1f), 2, IceBodies);
            step = (reach - 1.8f) / _iceCount;
            Vector3 feet = p.transform.position;
            float level = feet.y;
            for (int i = 0; i < _iceCount; i++)
            {
                Vector3 at = feet + flat * (1.8f + step * (i + 0.5f));
                at.y = level;
                // It follows the ground from block to block. An edge or a high step ends the wall.
                if (!Under(at, 1.4f, 1.6f, out at))
                {
                    _iceCount = i;
                    break;
                }
                level = at.y;
                if (i == 0) _ice.At = at;
                _ice.End = at;
                _iceSize[i] = IceTall * Random.Range(0.8f, 1.2f);
                GameObject go = IceBody(i);
                if (go == null)
                {
                    if (Game.Fx != null) Game.Fx.GlassBurst(at + Vector3.up * 0.5f, LookPower.Light("glass"), Calm ? 3 : 6);
                    continue;
                }
                Vector3 lean = flat * 0.18f + Vector3.Cross(Vector3.up, flat) * ((i & 1) == 0 ? 0.16f : -0.16f);
                go.transform.SetPositionAndRotation(at - Vector3.up * 0.05f, Quaternion.FromToRotation(Vector3.up, (Vector3.up + lean).normalized) * Quaternion.Euler(0f, i * 77f, 0f));
            }
            if (_iceCount == 0) return;
            _ice.From = Time.time;
            _ice.Until = Time.time + IceSeconds;
            _ice.Next = Time.time;
            _iceShown = true;
            _iceMet.Clear();
            // Full arrows follow each other faster than the ice lets go: nobody is held by wall after wall.
            if (Time.time >= _iceFresh)
            {
                _iceHeld.Clear();
                _iceFresh = Time.time + IceAgain;
            }
            ArmSounds.Play(ArmSounds.Clip.ShieldUp, _ice.At, 0.8f, 0.8f, 80f);
            RuleLight(ArmKind.GlassBow, _ice.At - flat * (step * 0.5f), flat, step * _iceCount, IceSeconds);
        }

        /// <summary>One block of the ice wall, made on its first use and kept. Null when the part is missing.</summary>
        private GameObject IceBody(int i)
        {
            if (_iceBody[i] != null) return _iceBody[i];
            const string name = "solo_6";
            LookPart part = LookMats.On ? LookKit.Get(name) : null;
            if (part == null || part.Levels.Length == 0) return null;
            int level = Mathf.Min(1, part.Levels.Length - 1);
            Material[] skins = new Material[part.Slots[level].Length];
            for (int s = 0; s < skins.Length; s++) skins[s] = LookKit.Surface(name, part.Slots[level][s], "glass");
            GameObject go = new GameObject("Ice wall " + i);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = part.Levels[level];
            go.AddComponent<MeshRenderer>().sharedMaterials = skins;
            go.SetActive(false);
            _iceTop = Mathf.Max(0.05f, part.Bounds.max.y);
            _iceBody[i] = go;
            return go;
        }

        private void HideIce()
        {
            _iceShown = false;
            for (int i = 0; i < _iceBody.Length; i++) if (_iceBody[i] != null && _iceBody[i].activeSelf) _iceBody[i].SetActive(false);
        }

        /// <summary>The wall grows from him outward, freezes whoever touches it once, and melts.</summary>
        private void TickIce(PlayerController p)
        {
            if (Time.time >= _ice.Until)
            {
                if (_iceShown) HideIce();
                return;
            }
            float age = Time.time - _ice.From, melt = Mathf.Clamp01((_ice.Until - Time.time) / 0.25f);
            for (int i = 0; i < _iceCount; i++)
            {
                if (_iceBody[i] == null) continue;
                float size = _iceSize[i] / _iceTop * ArmRules.Piece(age, i * 0.035f, i * 0.035f + 0.12f) * melt;
                bool on = size > 0.001f;
                if (_iceBody[i].activeSelf != on) _iceBody[i].SetActive(on);
                // Broader than it is tall, so the blocks close up to a wall.
                if (on) _iceBody[i].transform.localScale = new Vector3(size * 1.6f, size, size * 1.6f);
            }
            if (Time.time < _ice.Next) return;
            _ice.Next = Time.time + 0.1f;
            Vector3 a = _ice.At + Vector3.up * 0.8f, b = _ice.End + Vector3.up * 0.8f;
            Foes(p, (a + b) * 0.5f, (b - a).magnitude * 0.5f + 1.5f);
            _fan.Clear();
            _fan.AddRange(_near);
            for (int i = 0; i < _fan.Count; i++)
            {
                CharacterBase c = _fan[i];
                if (_iceMet.Contains(c) || Off(a, b, c.ChestPosition) > IceHalf + Girth(c)) continue;
                _iceMet.Add(c);
                Creature beast = c as Creature;
                if (Game.Fx != null && i < BurstsMost) Game.Fx.GlassBurst(c.ChestPosition, LookPower.Light("glass"), Calm ? 2 : 6);
                if (beast != null && beast.Swarm != null)
                {
                    beast.Swarm.Chill(beast.SwarmIndex, IceHolds + 0.5f);
                    continue;
                }
                Sear(p, c, ArmKind.GlassBow, IceDamage, _ice.End - _ice.At, DamageType.Power);
                if (_iceHeld.Contains(c)) continue;
                _iceHeld.Add(c);
                Tie(c, IceHolds);
                LookPower.Burst(c.transform.position, c.ChestPosition, ResonanceState.Glassbound, 0.55f);
            }
        }

        /// <summary>Rod of Nine: while the spear stands, lightning falls on every marked enemy around it, once on each.</summary>
        private void CallNine(Vector3 place)
        {
            if (!_echoing) _nineMet.Clear();
            _nine = new Zone { At = place, Until = _rodUntil, Next = Time.time + 0.15f };
            RuleLight(ArmKind.StormSpear, place, Vector3.up, 2f, 0.35f);
        }

        private void TickNine(PlayerController p)
        {
            if (Time.time >= _nine.Until || Time.time < _nine.Next) return;
            _nine.Next = Time.time + 0.4f;
            Foes(p, _nine.At + Vector3.up, NineReach);
            _fan.Clear();
            for (int i = 0; i < _near.Count && _fan.Count < NineMost; i++)
                if (ResonanceSystem.StateOf(_near[i]) != ResonanceState.None && !_nineMet.Contains(_near[i])) _fan.Add(_near[i]);
            if (_fan.Count == 0) return;
            Vector3 heard = _fan[0].ChestPosition;
            for (int i = 0; i < _fan.Count; i++)
            {
                CharacterBase c = _fan[i];
                Vector3 chest = c.ChestPosition;
                _nineMet.Add(c);
                LookArmFx.Strike(chest + Vector3.up * 9f, chest, 0.14f, 0.3f);
                RuleLight(ArmKind.StormSpear, chest, Vector3.up, 1.5f, 0.35f);
                Late(p, c, ArmKind.StormSpear, NineDamage, Vector3.down, DamageType.Power, 30f, true, 1f);
                if (Game.Fx != null) Game.Fx.Sparks(chest, Vector3.up * 3f, Calm ? 4 : 9);
            }
            ArmSounds.Play(ArmSounds.Clip.BigBolt, heard, 0.8f, 1.25f, 110f);
            Jolt(0.3f, 0.6f, 0.5f, 0.12f);
        }

        // ================================================================== the look on his arms, and the debug call

        /// <summary>
        /// Tells the look what shells he wears: when one changes, and twice a second for an arm that was built since. A form
        /// without a shell is told so once, before the others, and the main hand comes last: a look that keeps one shell for
        /// both arms then keeps the one he strikes with.
        /// </summary>
        private void DressShells(LookArms look, ArmKind main, ArmKind off)
        {
            // Reaper and Tide Caller: the stronger his blows are right now, the brighter the crystal on that arm burns.
            float strong = LootGauntlets.Fury(main), other = off != main ? LootGauntlets.Fury(off) : 0f, most = Calm ? 0.35f : 0.7f;
            if (strong > 0.05f) look.Kick(most * strong);
            if (other > 0.05f) look.Kick(most * other, true);
            LootGauntletSave m = LootGauntlets.WornOf(main), o = LootGauntlets.WornOf(off);
            int forms = (int)main * 16 + (int)off;
            bool changed = forms != _shellForms || !ReferenceEquals(look, _shellLook) || !ReferenceEquals(m, _shellMain) || !ReferenceEquals(o, _shellOff);
            if (!changed && Time.unscaledTime < _shellAgain) return;
            _shellAgain = Time.unscaledTime + 0.5f;
            _shellForms = forms;
            _shellLook = look;
            _shellMain = m;
            _shellOff = o;
            if (changed && m == null) LookArmNamed.Dress(look, main, -1, -1);
            if (changed && o == null && off != main) LookArmNamed.Dress(look, off, -1, -1);
            if (o != null && off != main) LookArmNamed.Dress(look, off, o.Named, o.Rarity);
            if (m != null) LookArmNamed.Dress(look, main, m.Named, m.Rarity);
        }

        /// <summary>Gives him the named one of a form and puts it on at once: 0 Dawnsplitter to 11 Mirage Wings. The planted spear lives in the off hand.</summary>
        public static string DebugNamed(int form)
        {
            int k = Mathf.Clamp(form, 0, GauntletRules.Forms - 1);
            string line = LootGauntlets.DebugGive(k, (int)Rarity.Legendary, true);
            DebugForm(k, k == (int)ArmKind.StormSpear);
            Log.Info("Loot gauntlets: " + line + ". " + LootGauntletRules.Named[k].Rule);
            return line;
        }
    }
}
