using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// A Shatter Night from the horn to the chest: a rift tears open before the gate, the dome rises over the yard, five to
    /// eight waves come with short breaks (each paced by the war's own onslaught director), then a boss. The ward at zero
    /// loses the night: a quarter of the stored tribute and dark modules, nothing more.
    /// </summary>
    public sealed partial class HearthSystem
    {
        private enum Part
        {
            None = 0,
            Break = 1,
            Wave = 2,
            Boss = 3
        }

        private const float FirstBreak = 7f, GateZ = -15f;

        private NightFight _fight;
        private Part _part;
        private float _partTime, _away, _hurt;
        private int _wave, _tier, _fallen, _spawned;
        private OnslaughtDirector _pace;
        private WarRandom _dice;
        private RiftTear _rift;
        private HearthDome _dome;
        private NightBoss _boss;
        private CharacterHealth _hooked;
        private HearthPost _gatePost, _corePost;
        private readonly HearthPost[] _turretPosts = new HearthPost[2];
        private readonly List<Transform> _barricade = new List<Transform>();
        private Transform _barricadeRoot;
        private float _barricadeUp;
        private string _hint = "";
        private float _hintUntil;

        /// <summary>Why a night cannot start right now, or null when it can.</summary>
        public string NightProblem()
        {
            if (!_mine) return "Claim Hearthspire first.";
            if (!FirstEcho && !_force) return "Infuse a keep's echo at the core first. Then the nights begin.";
            if (_book.Stage == NightStage.Running) return "The ward is being tested right now.";
            if (!_book.MayCallEarly(Day)) return "The ward was tested today already. It needs a day.";
            if (CrystalWarSystem.StoryMission) return "Finish the current mission or quest first.";
            if (Busy()) return "Not now: another fight or the police want you first.";
            return AtHome ? null : "Be at Hearthspire.";
        }

        /// <summary>When the next night comes, in one plain sentence for the desk.</summary>
        public string NightLine()
        {
            if (_book.Stage == NightStage.Announced || _book.Stage == NightStage.Calling) return "Tonight at nine the ward is tested.";
            int days = ShatterNightRules.NextDay(Day, _book.LastNightDay) - Day;
            return !FirstEcho ? "The nights begin once an echo is infused." : days <= 0 ? "The next night is announced at dawn." : "The next night comes in " + days + (days == 1 ? " day." : " days.");
        }

        /// <summary>Starts the night. Early: he called it himself at the desk, for a quarter more reward.</summary>
        public bool BeginNight(bool early, out string why)
        {
            why = NightProblem();
            if (why != null) return false;
            // The turrets must stand before the attackers look for them.
            FitYard();
            ClearNight();
            if (!_book.Start(Day, early))
            {
                why = "The ward was tested today already.";
                return false;
            }
            _tier = GearScore.Tier;
            _dice = WarRandom.For(Game.Seed, 9000 + Day, _book.NightsWon + _book.NightsLost);
            _fight = new NightFight(HearthCore.Level(), _book.Level(HearthModule.Bulwark), _book.Level(HearthModule.Watchtower), ShatterNightRules.Waves(_tier, HearthCore.Level()));
            _wave = _fallen = _spawned = 0;
            _away = _hurt = 0f;
            _boss = ShatterNightRules.Boss(_book.NightsWon, _tier);
            LocalQuiet.AcquireAdmission(QuietKey, _ground, 95f);
            BuildPosts();
            BuildBarricade();
            if (_dome == null) _dome = HearthDome.Create(transform, At(0f, 0.03f, 0f));
            _dome.transform.position = At(0f, 0.03f, 0f);
            _dome.Show(true);
            OpenRift();
            Hook(Game.Player != null ? Game.Player.Health : null);
            Enter(Part.Break);
            HearthSounds.Play(HearthSounds.Clip.Horn, At(0f, 8f, -20f), 1f, 1f, 260f);
            Banner("SHATTER NIGHT", _fight.Waves + " waves, then " + _boss.Name + ". Keep them from the gate and the core.", Violet, 6f);
            MoveBook.Used("home.night");
            if (_book.Level(HearthModule.Watchtower) > 0) MoveBook.Teach("home.mark");
            Log.Info(LogPrefix + "Shatter Night on day " + Day + (early ? " (called early)" : "") + ": " + _fight.Waves + " waves, tier " + _tier + ", ward " + _fight.WardMax + ", gate " + _fight.GateMax + ".");
            return true;
        }

        private void OpenRift()
        {
            // The rift needs even ground: it moves closer to the gate where the land falls away.
            float z = -37f;
            for (int i = 0; i < 3 && Mathf.Abs(Ground(0f, z).y - _ground.y) > 2.5f; i++) z += 4f;
            _riftZ = z;
            Vector3 p = Ground(0f, z);
            _rift = RiftTear.Create(p, 0f, 1000f, transform);
            _rift.transform.localScale = Vector3.one * 2.2f;
            Collider heart = _rift.GetComponentInChildren<Collider>();
            // Tonight's rift cannot be shot shut: it closes when the night ends.
            if (heart != null) heart.enabled = false;
            if (Game.Fx != null)
            {
                Game.Fx.Flash(p + Vector3.up * 4f, Violet, Calm ? 3f : 8f, 45f, 1.1f);
                Game.Fx.CrystalBurst(p + Vector3.up * 3f, Violet, 36, 3f);
            }
        }

        private float _riftZ = -37f;

        private void Enter(Part part)
        {
            _part = part;
            _partTime = 0f;
        }

        // ================================================================== the frame of a night

        private void TickNight(float dt)
        {
            if (_fight == null)
            {
                // A night that was running when the world was rebuilt: it is announced again.
                _book.Abort();
                return;
            }
            if (CrystalWarSystem.StoryMission || QaTools.Busy)
            {
                StopNight("The night breaks off: something more important calls. It costs you nothing.");
                return;
            }
            Hook(Game.Player != null ? Game.Player.Health : null);
            if (!LocalQuiet.Holds(QuietKey)) LocalQuiet.AcquireAdmission(QuietKey, _ground, 95f);
            _partTime += dt;
            _away = AtHome ? Mathf.Max(0f, _away - dt * 3f) : _away + dt;
            if (_away > ShatterNightRules.AwaySeconds)
            {
                EndNight(false);
                return;
            }
            TickFoes(dt);
            TickSpits(dt);
            TickBarricade(dt);
            if (_dome != null) _dome.Set(_fight.WardShare);
            switch (_part)
            {
                case Part.Break:
                    if (_partTime < (_wave == 0 ? FirstBreak : ShatterNightRules.BreakSeconds)) break;
                    if (_wave < _fight.Waves) StartWave();
                    else StartBoss();
                    break;
                case Part.Wave:
                    TickWave(dt);
                    break;
                case Part.Boss:
                    if (_bossFoe == null || _bossFoe.Gone || _partTime > ShatterNightRules.BossMaxSeconds) EndNight(true);
                    break;
            }
            // A blow in this same frame may have broken the ward.
            if (_fight != null && _fight.Fallen) EndNight(false);
        }

        private void StartWave()
        {
            _pace = new OnslaughtDirector(WarRandom.Hash(Game.Seed, 9000 + _book.NightDay, _wave), OnslaughtRules.CycleBudget(_tier, 1 + _wave / 2, OnslaughtRules.PartyMultiplier));
            Enter(Part.Wave);
            HearthSounds.Play(HearthSounds.Clip.Wave, At(0f, 4f, _riftZ), 0.9f, 1f + 0.03f * _wave, 220f);
            if (Game.Fx != null) Game.Fx.Flash(At(0f, 5f, _riftZ), Violet, Calm ? 2f : 6f, 40f, 0.7f);
            for (int i = 0; i < ShatterNightRules.Roles; i++)
                if (ShatterNightRules.FirstWave((NightRole)i) == _wave) Say(ShatterNightRules.HintOf((NightRole)i), 9f);
        }

        private void TickWave(float dt)
        {
            float alive = AliveBodies();
            OnslaughtInput input = new OnslaughtInput
            {
                Dt = dt,
                DamageTaken = _hurt,
                PlayerMaxHealth = Game.Player != null && Game.Player.Health != null ? Game.Player.Health.MaxHealth : 100f,
                NearbyKills = _fresh,
                AliveBodies = Mathf.CeilToInt(alive),
                BodyCap = Mathf.Min(16f, KeepGarrison.BodyCap() * 0.85f)
            };
            _hurt = 0f;
            _fresh = 0;
            Bring(_pace.Tick(input));
            // Nobody left and more to come: the pause is skipped instead of played out.
            for (int i = 0; i < 8 && _pace.Phase != OnslaughtPhase.Relax && _pace.SpawnedThisCycle > 0 && AliveBodies() < 0.01f; i++)
            {
                input.Dt = 0.25f;
                input.DamageTaken = 0f;
                input.NearbyKills = 0;
                input.AliveBodies = 0;
                Bring(_pace.Tick(input));
            }
            bool beaten = _pace.Phase == OnslaughtPhase.Relax && AliveBodies() < 0.01f;
            if (!beaten && _partTime < ShatterNightRules.WaveMaxSeconds) return;
            _wave++;
            Enter(Part.Break);
            _fight.Mend(ShatterNightRules.MendShare);
            HearthSounds.Play(HearthSounds.Clip.Rise, At(0f, 3f, 2.7f), 0.6f, 1.2f, 90f);
            if (_wave < _fight.Waves) Say("Wave " + _wave + " broken. The ward grows back a little.", 5f);
            else Say(_boss.Name.ToUpperInvariant() + " is coming. " + _boss.Hint, 9f);
        }

        private void Bring(int bodies)
        {
            for (int i = 0; i < bodies; i++)
            {
                ShatterNightRules.Weights(_wave, _weights);
                for (int r = 0; r < _weights.Length; r++) if (AliveOf((NightRole)r) >= ShatterNightRules.MostAlive((NightRole)r, _wave)) _weights[r] = 0;
                int pick = OnslaughtRules.Pick(_dice, _weights);
                if (pick < 0) return;
                SpawnFoe((NightRole)pick, false);
            }
        }

        private readonly int[] _weights = new int[ShatterNightRules.Roles];

        private void StartBoss()
        {
            Enter(Part.Boss);
            _bossFoe = SpawnFoe(_boss.Role, true);
            HearthSounds.Play(HearthSounds.Clip.Horn, At(0f, 6f, _riftZ), 1f, 0.8f, 260f);
            if (!BossShow.Takes(_boss.Name.ToLowerInvariant())) Banner(_boss.Name.ToUpperInvariant(), _boss.Hint, Violet, 5f);
            if (Game.Cam != null) Game.Cam.Shake(0.4f);
        }

        // ================================================================== blows on the ward, the gate and the turrets

        private void BuildPosts()
        {
            _corePost = HearthPost.Create(transform, HearthPostKind.Core, 0, At(0f, 0.07f, 2.9f), 1.5f, 1.2f);
            _corePost.Struck = OnStruck;
            _corePost.LetThrough(Game.Player);
            if (_fight.GateUp)
            {
                _gatePost = HearthPost.Create(transform, HearthPostKind.Gate, 0, At(0f, 0.07f, GateZ), 1.3f, 2.4f);
                _gatePost.Struck = OnStruck;
                _gatePost.LetThrough(Game.Player);
            }
            for (int i = 0; i < _turretPosts.Length; i++)
            {
                if (_turrets[i] == null || !_fight.TurretUp(i)) continue;
                _turretPosts[i] = HearthPost.Create(transform, HearthPostKind.Turret, i, _turrets[i].Feet, 1f, 0.8f);
                _turretPosts[i].Struck = OnStruck;
            }
        }

        private void OnStruck(HearthPost post, float amount, CharacterBase who)
        {
            Foe f = FoeOf(who);
            Strike(post, amount, f != null ? f.Role : NightRole.Breaker);
        }

        private void Strike(HearthPost post, float amount, NightRole by)
        {
            if (_fight == null || post == null || !post.Standing) return;
            Vector3 at = post.ChestPosition;
            Color glass = LookPower.Light("glass");
            switch (post.Kind)
            {
                case HearthPostKind.Gate:
                    bool broken = _fight.HitGate(amount);
                    HearthSounds.Play(HearthSounds.Clip.GateHit, at, 0.8f, Random.Range(0.92f, 1.06f), 80f);
                    if (Game.Fx != null) Game.Fx.CrystalBurst(at + new Vector3(Random.Range(-2f, 2f), 0f, 0.6f), glass, 8, 1.2f);
                    _barricadeShake = 1f;
                    if (!broken) break;
                    post.Standing = false;
                    HearthSounds.Play(HearthSounds.Clip.GateBreak, at, 1f, 1f, 140f);
                    if (Game.Fx != null) for (int i = -2; i <= 2; i++) Game.Fx.CrystalBurst(At(i * 1.3f, 1.2f, -14.2f), glass, 16, 2f);
                    if (Game.Cam != null && Distance < 40f) Game.Cam.Shake(0.3f);
                    Say("The barricade is down. They come for the core.", 6f);
                    break;
                case HearthPostKind.Turret:
                    bool silenced = _fight.HitTurret(post.Index, amount);
                    HearthSounds.Play(HearthSounds.Clip.GateHit, at, 0.6f, 1.3f, 80f);
                    if (Game.Fx != null) Game.Fx.CrystalBurst(at, LookPower.Light("storm"), 6, 1f);
                    if (!silenced) break;
                    post.Standing = false;
                    if (_turrets[post.Index] != null) _turrets[post.Index].SetSilent(true);
                    HearthSounds.Play(HearthSounds.Clip.TurretDown, at, 1f, 1f, 120f);
                    Say("A ward turret is down until morning.", 6f);
                    break;
                default:
                    float hit = ShatterNightRules.WardHit(by, amount);
                    float before = _fight.WardShare;
                    _fight.HitWard(hit);
                    if (_dome != null) _dome.Hit(0.25f + hit / 60f);
                    if (_wardSound <= 0f)
                    {
                        _wardSound = 0.35f;
                        HearthSounds.Play(HearthSounds.Clip.WardHit, at, 0.55f, 1.15f - 0.4f * (1f - _fight.WardShare), 90f);
                    }
                    if (before >= 0.5f && _fight.WardShare < 0.5f) Say("The ward is at half. Clear the core.", 5f);
                    else if (before >= 0.25f && _fight.WardShare < 0.25f) Say("THE WARD IS FAILING. Get to the core.", 6f);
                    break;
            }
        }

        private float _wardSound, _barricadeShake;

        // ================================================================== the barricade in the gate

        private void BuildBarricade()
        {
            if (_barricadeRoot != null) Destroy(_barricadeRoot.gameObject);
            _barricade.Clear();
            _barricadeRoot = null;
            _barricadeUp = 0f;
            if (!_fight.GateUp) return;
            GameObject root = new GameObject("Gate barricade");
            root.transform.SetParent(transform, false);
            root.transform.position = At(0f, 0f, 0f);
            _barricadeRoot = root.transform;
            int level = _book.Level(HearthModule.Bulwark);
            for (int i = 0; i < 7; i++)
            {
                float x = -2.7f + i * 0.9f, tall = (1.25f + 0.35f * level) * (i % 2 == 0 ? 1f : 0.74f);
                _barricade.Add(HearthLook.Crystal(_barricadeRoot, "glass", i, new Vector3(x, 0.05f, -14.1f - 0.35f * (i % 2)), Quaternion.Euler(i % 2 == 0 ? -9f : 7f, i * 67f, (i - 3) * -4f), tall, i % 3 == 1));
            }
            _barricadeSizes = new float[_barricade.Count];
            for (int i = 0; i < _barricade.Count; i++) _barricadeSizes[i] = _barricade[i].localScale.x;
        }

        private float[] _barricadeSizes = new float[0];

        /// <summary>The crystals rise from the ground, shrink as the gate weakens and shake when it is struck.</summary>
        private void TickBarricade(float dt)
        {
            _wardSound -= dt;
            if (_barricadeRoot == null) return;
            _barricadeShake = Mathf.MoveTowards(_barricadeShake, 0f, dt * 3f);
            float want = _fight != null && _fight.GateUp ? 0.35f + 0.65f * _fight.GateShare : 0f;
            _barricadeUp = Mathf.MoveTowards(_barricadeUp, want, dt * (want > 0f ? 0.9f : 4f));
            for (int i = 0; i < _barricade.Count && i < _barricadeSizes.Length; i++)
            {
                Transform t = _barricade[i];
                if (t == null) continue;
                bool see = _barricadeUp > 0.02f;
                if (t.gameObject.activeSelf != see) t.gameObject.SetActive(see);
                if (!see) continue;
                float s = _barricadeSizes[i], shake = _barricadeShake * 0.05f * Mathf.Sin(Time.time * 47f + i * 2f);
                t.localScale = new Vector3(s, s * _barricadeUp, s);
                t.localPosition = new Vector3(-2.7f + i * 0.9f + shake, 0.05f, -14.1f - 0.35f * (i % 2));
            }
        }

        // ================================================================== the end

        private void EndNight(bool held)
        {
            NightFight f = _fight;
            if (f == null) return;
            bool early = _book.Early;
            Vector3 core = At(0f, 2.2f, 2.7f);
            _book.End(held);
            if (held)
            {
                int money = ShatterNightRules.Money(f.Waves, _tier, early);
                if (Game.Economy != null) Game.Economy.Earn(money, "Shatter Night");
                List<string> ids = new List<string>();
                List<int> counts = new List<int>();
                ShatterNightRules.Materials(f.Waves, early, ids, counts);
                // Fighters and beasts of all four families came, so the night pays in all four crystals.
                int each = ShatterNightRules.Crystals(f.Waves, early);
                for (int i = 0; i < FamilyCrystals.Families; i++) FamilyCrystals.Give((WarFamily)i, each, false);
                string got = MathUtil.Money(money) + ", " + each + " crystals of every family";
                for (int i = 0; i < ids.Count; i++)
                {
                    if (Game.Materials != null) Game.Materials.Add(ids[i], counts[i], false);
                    got += ", " + counts[i] + " " + MaterialDb.NameOf(ids[i]);
                }
                HearthSounds.Play(HearthSounds.Clip.Held, core, 1f, 1f, 200f);
                if (Game.Fx != null)
                {
                    Game.Fx.Flash(core, KeepLook.Malik, Calm ? 3f : 7f, 40f, 1.2f);
                    Game.Fx.CrystalBurst(core, KeepLook.Malik, 40, 3f);
                }
                CrystalWarSystem war = CrystalWarSystem.Instance;
                string echo = war != null ? war.BringEcho(null) : null;
                Banner("THE WARD HELD", got + ". The night's chest waits in the yard." + (echo != null ? " You carry the echo of " + echo + ": infuse it at the core." : ""), KeepLook.Malik, 9f);
                Record("Held a Shatter Night: " + MathUtil.Money(money));
            }
            else
            {
                float days = TakeTribute(ShatterNightRules.Loss(false));
                HearthSounds.Play(HearthSounds.Clip.WardFall, core, 1f, 1f, 260f);
                if (_dome != null) _dome.Break();
                if (Game.Fx != null)
                {
                    Game.Fx.Flash(core, new Color(1f, 0.35f, 0.4f), Calm ? 3f : 8f, 45f, 1.2f);
                    for (int i = 0; i < 10; i++)
                    {
                        float a = i * Mathf.PI * 0.2f;
                        Game.Fx.CrystalBurst(At(Mathf.Cos(a) * 15f, 9f + 3f * (i % 3), Mathf.Sin(a) * 15f), LookPower.Light("glass"), 14, 2.5f);
                    }
                }
                if (Game.Cam != null && Distance < 60f) Game.Cam.Shake(0.6f);
                Banner("THE WARD FELL", (days > 0.01f ? Hours(days) + " of stored tribute is lost, never more than a quarter. " : "") +
                       (_book.Offline ? "Your modules are dark until you repair them at the desk." : "Nothing else is broken."), new Color(1f, 0.42f, 0.42f), 9f);
                Record("Lost a Shatter Night");
            }
            Log.Info(LogPrefix + "The night ends: " + (held ? "held" : "lost") + ", wave " + _wave + " of " + f.Waves + ", " + _fallen + " attackers beaten, ward " + Mathf.RoundToInt(f.Ward) + " of " + f.WardMax + ".");
            ClearNight();
            _yardKey = -1;
        }

        /// <summary>Breaks a night off without a result: nothing is lost and it is announced again.</summary>
        private void StopNight(string say)
        {
            _book.Abort();
            ClearNight();
            Note(say, 6f);
        }

        /// <summary>Takes the night out of the world (attackers, rift, posts, dome); the book is not touched.</summary>
        private void ClearNight()
        {
            ClearFoes();
            ClearSpits();
            if (_rift != null)
            {
                _rift.Close();
                Destroy(_rift.gameObject, 1.5f);
                _rift = null;
            }
            if (_dome != null) _dome.Show(false);
            Drop(ref _corePost);
            Drop(ref _gatePost);
            for (int i = 0; i < _turretPosts.Length; i++) Drop(ref _turretPosts[i]);
            if (_barricadeRoot != null) Destroy(_barricadeRoot.gameObject);
            _barricadeRoot = null;
            _barricade.Clear();
            Hook(null);
            LocalQuiet.Release(QuietKey);
            _fight = null;
            _pace = null;
            _bossFoe = null;
            _hint = "";
            Enter(Part.None);
        }

        private static void Drop(ref HearthPost p)
        {
            if (p != null)
            {
                p.Standing = false;
                Destroy(p.gameObject);
            }
            p = null;
        }

        private void Hook(CharacterHealth h)
        {
            if (h == _hooked) return;
            if (_hooked != null) _hooked.Damaged -= OnPlayerHurt;
            _hooked = h;
            if (h != null) h.Damaged += OnPlayerHurt;
        }

        private void OnPlayerHurt(DamageInfo info)
        {
            if (!float.IsNaN(info.Amount) && info.Amount > 0f) _hurt += info.Amount;
        }

        private void Say(string line, float seconds)
        {
            _hint = line;
            _hintUntil = Time.time + seconds;
        }
    }
}
