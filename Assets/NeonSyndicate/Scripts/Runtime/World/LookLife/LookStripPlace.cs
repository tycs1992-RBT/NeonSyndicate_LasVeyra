using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The Strip by night: a club door with a doorman, a moving queue and muffled music, a street musician and a dancer with
    /// a small crowd that claps, a steaming food stand, neon light pools and a few hover cars that cruise by slowly.
    /// </summary>
    public sealed class LookStripPlace : LookPlace
    {
        private static readonly Color Pink = new Color(1f, 0.20f, 0.62f), Cyan = new Color(0.16f, 0.86f, 1f), Violet = new Color(0.58f, 0.30f, 1f);
        private static readonly string[] GuardLines = { "The house is full. It is always full.", "Line starts at the back, friend.", "No blades on the dance floor. The rest I did not see." };
        private static readonly string[] QueueLines = { "I have been in this line since the last moon.", "They say the bass moves the crystals under the floor.", "Do I look like the list? I am on the list.", "My shoes are glowing. Is that normal?" };
        private static readonly string[] CrowdLines = { "She plays like the street belongs to her.", "Shh. This is the good part.", "I came for the tables. I stayed for the song." };
        private static readonly string[] PlayerLines = { "The strings are old cable from the monorail. They sing better than new ones.", "One more song, then my fingers need soup." };
        private static readonly string[] CookLines = { "Hot skewers! Glass noodles! Eat before you lose it all.", "Everyone walks past me hungry and comes back poor. I still feed them.", "Extra ember pepper costs nothing. The water does." };

        private readonly LookStreetPlan.StripPlaces _p;
        private readonly List<LookActor> _queue = new List<LookActor>(), _watchers = new List<LookActor>();
        private LookActor _guard, _player, _dancer, _inside;
        private Transform _curtainL, _curtainR;
        private AudioSource _club, _song;
        private LookCruisers _cars;
        private Vector3 _stage, _steamAt;
        private float _open, _nextIn, _songAt, _steamNext, _soundNext, _insideAt, _tipped = -100f, _applause;
        private bool _playing = true;

        public LookStripPlace(LookStreetPlan.StripPlaces places) { _p = places; }

        public override IEnumerator<int> Build()
        {
            // The space of this place: z leads out of the door to the street.
            Begin("Strip by night", _p.Door, Toward(Vector3.zero, _p.Out));
            _stage = Vector3.Lerp(_p.Player, _p.Dancer, 0.5f);
            Door();
            yield return 0;
            Curtains();
            Lamp(Root.TransformPoint(0f, 2.7f, 2.2f), Pink, 11f, 2.4f, true);
            Pool(Root.TransformPoint(0f, 0.1f, 2.6f), 7.5f, Pink);
            yield return 0;
            Stage();
            yield return 0;
            bool stand = Empty(_p.Stand, 1.5f, 1.6f);
            if (stand) Stand();
            yield return 0;
            // People, the most telling ones first: on a slow machine the budget ends early.
            _guard = Person(LookJob.Stand, _p.Guard, Toward(Vector3.zero, _p.Out), "Doorman", GuardLines);
            yield return 0;
            _player = Person(LookJob.Play, _p.Player, -90f, "Street musician", PlayerLines, LookTool.Lute);
            if (_player != null)
            {
                _player.Asked = Tip;
                Interactable it = _player.GetComponentInChildren<Interactable>();
                if (it != null) it.DynamicPrompt = () => Time.time - _tipped > 40f && Game.Economy != null && Game.Economy.CanAfford(5) ? "Press E to give 5 coins" : "Press E to talk";
            }
            yield return 0;
            for (int i = 0; i < 2; i++) { Watcher(i * 2); yield return 0; }
            for (int i = 0; i < 2; i++) { InLine(i); yield return 0; }
            _dancer = Person(LookJob.Dance, _p.Dancer, -90f, "Dancer", null);
            yield return 0;
            if (stand)
            {
                Person(LookJob.Cook, _p.Stand + Quaternion.Euler(0f, _p.StandYaw, 0f) * new Vector3(0.4f, 0f, -0.35f), _p.StandYaw, "Skewer cook", CookLines, LookTool.Ladle);
                yield return 0;
            }
            for (int i = 2; i < _p.Queue.Length; i++) { InLine(i); yield return 0; }
            for (int i = 0; i < 2; i++) { Watcher(i * 2 + 1); yield return 0; }
            // The cars come last; each is one step because its body is a big mesh.
            GameObject road = new GameObject("Cruisers");
            road.transform.SetParent(Root, false);
            _cars = road.AddComponent<LookCruisers>();
            _cars.Init(_p);
            int cars = Settings.Graphics == GraphicsPreset.Low ? 1 : Settings.Graphics == GraphicsPreset.Medium ? 2 : 3;
            for (int i = 0; i < cars; i++) { _cars.Add(0.05f + i / (float)cars, Rand); yield return 0; }
            _nextIn = Time.time + 12f;
            _songAt = Time.time + 24f;
        }

        // ------------------------------------------------------------------ what stands there

        private void Door()
        {
            MeshBuilder b = LookLifeProps.Builder();
            const int iron = (int)LifeMat.Iron, stone = (int)LifeMat.Stone;
            for (int s = -1; s <= 1; s += 2)
            {
                b.Box(stone, new Vector3(s * 1.52f, 1.6f, 0.25f), new Vector3(0.46f, 3.2f, 1.7f), UVMode.World);
                b.Box(stone, new Vector3(s * 1.52f, 0.18f, 0.27f), new Vector3(0.62f, 0.36f, 1.84f), UVMode.World);
                b.Box(stone, new Vector3(s * 1.52f, 3.12f, 0.27f), new Vector3(0.62f, 0.24f, 1.84f), UVMode.World);
                b.Limb(iron, new Vector3(s * 1.75f, 4.6f, 0.2f), new Vector3(s * 1.75f, 3.5f, 2.0f), 0.028f, 5);
            }
            b.Box(stone, new Vector3(0f, 3.42f, 0.25f), new Vector3(3.6f, 0.44f, 1.75f), UVMode.World);
            // The roof over the waiting guests, and the sign board on it.
            b.Box(iron, new Vector3(0f, 3.52f, 1.55f), new Vector3(3.9f, 0.13f, 1.5f), UVMode.World);
            b.Box(iron, new Vector3(0f, 4.28f, 0.95f), new Vector3(3.7f, 1.05f, 0.14f), UVMode.World);
            b.Box((int)LifeMat.Red, new Vector3(0f, 0.015f, 2.3f), new Vector3(2.0f, 0.03f, 2.7f), UVMode.World);
            // Rope posts on the street side of the queue.
            float sideZ = _p.Queue[0].x - _p.Door.x + 0.75f, first = _p.Door.z - _p.Queue[0].z + 0.5f;
            Vector3 last = Vector3.zero;
            for (int i = 0; i < 5; i++)
            {
                Vector3 post = new Vector3(first - i * 1.25f, 0f, sideZ);
                b.Cylinder(iron, post, 0.17f, 0.15f, 0.04f, 12, Quaternion.identity, true);
                b.Limb((int)LifeMat.Metal, post, post + Vector3.up * 0.95f, 0.022f, 6);
                b.Sphere((int)LifeMat.Metal, post + Vector3.up * 0.98f, Vector3.one * 0.045f, 5, 8, Quaternion.identity);
                if (i > 0)
                    for (int k = 0; k < 4; k++)
                    {
                        float a = k / 4f, c = (k + 1) / 4f;
                        Vector3 from = Vector3.Lerp(last, post, a) + Vector3.up * (0.88f - 0.20f * 4f * a * (1f - a)), to = Vector3.Lerp(last, post, c) + Vector3.up * (0.88f - 0.20f * 4f * c * (1f - c));
                        b.Limb((int)LifeMat.Red, from, to, 0.021f, 5);
                    }
                last = post;
            }
            LookLifeProps.Finish(b, Root, "Club door");
            for (int s = -1; s <= 1; s += 2) LookLifeProps.Solid(Root, new Vector3(s * 1.52f, 1.6f, 0.25f), new Vector3(0.5f, 3.2f, 1.7f));
            // The light behind the curtain and the tubes of the sign.
            Neon(Root, "Hall light", Violet, 1.5f, 0.09f, new Vector3(-1.05f, 0.1f, -0.42f), new Vector3(-1.05f, 3f, -0.42f), new Vector3(-0.35f, 0.1f, -0.42f), new Vector3(-0.35f, 3f, -0.42f),
                new Vector3(0.35f, 0.1f, -0.42f), new Vector3(0.35f, 3f, -0.42f), new Vector3(1.05f, 0.1f, -0.42f), new Vector3(1.05f, 3f, -0.42f));
            Neon(Root, "Pink tubes", Pink, 2.2f, 0.028f,
                new Vector3(-1.32f, 0.4f, 1.13f), new Vector3(-1.32f, 3.0f, 1.13f), new Vector3(1.32f, 0.4f, 1.13f), new Vector3(1.32f, 3.0f, 1.13f), new Vector3(-1.32f, 3.0f, 1.13f), new Vector3(1.32f, 3.0f, 1.13f),
                new Vector3(-1.95f, 3.52f, 2.32f), new Vector3(1.95f, 3.52f, 2.32f), new Vector3(-1.95f, 3.52f, 2.32f), new Vector3(-1.95f, 3.52f, 0.85f), new Vector3(1.95f, 3.52f, 2.32f), new Vector3(1.95f, 3.52f, 0.85f));
            // Falling waves under the name: the note that gave the club its name.
            Vector3[] wave = new Vector3[24];
            for (int i = 0; i < 12; i++)
            {
                float x = -1.5f + i * 0.25f;
                wave[i * 2] = new Vector3(x, 3.98f + 0.07f * Mathf.Sin(i * 1.05f), 1.06f);
                wave[i * 2 + 1] = new Vector3(x + 0.25f, 3.98f + 0.07f * Mathf.Sin((i + 1) * 1.05f), 1.06f);
            }
            Neon(Root, "Cyan wave", Cyan, 2f, 0.020f, wave);
            Words(Root.TransformPoint(0f, 4.42f, 1.05f), Root.eulerAngles.y, 3.3f, "THE UNDERTONE", 0.05f, new Color(1f, 0.72f, 0.90f));
        }

        private void Curtains()
        {
            for (int s = -1; s <= 1; s += 2)
            {
                MeshBuilder b = LookLifeProps.Builder();
                const int folds = 9;
                for (int i = 0; i < folds; i++)
                {
                    float x0 = i * 1.32f / folds, x1 = (i + 1) * 1.32f / folds, z0 = i % 2 == 0 ? -0.05f : 0.05f;
                    LookLifeProps.Both(b, (int)LifeMat.Red, new Vector3(-s * x0, 3.2f, z0), new Vector3(-s * x1, 3.2f, -z0), new Vector3(-s * x1, 0.03f, -z0), new Vector3(-s * x0, 0.03f, z0));
                }
                GameObject go = LookLifeProps.Finish(b, Root, "Curtain");
                go.transform.localPosition = new Vector3(s * 1.30f, 0f, 0.86f);
                if (s < 0) _curtainL = go.transform;
                else _curtainR = go.transform;
            }
        }

        private void Stage()
        {
            Vector3 g;
            if (LookPeople.Ground(_stage, 4f, out g)) _stage = g;
            Transform t = new GameObject("Street stage").transform;
            t.SetParent(Root, false);
            t.SetPositionAndRotation(_stage, Quaternion.Euler(0f, -90f, 0f));
            MeshBuilder b = LookLifeProps.Builder();
            b.Cylinder((int)LifeMat.Teal, Vector3.zero, 2.15f, 2.15f, 0.025f, 28, Quaternion.identity, true);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 box = new Vector3(s * 2.0f, 0f, -1.35f);
                b.Box((int)LifeMat.Iron, box + Vector3.up * 0.55f, new Vector3(0.6f, 1.1f, 0.5f), QMath.AY(-s * 18f), UVMode.World);
                b.Cylinder((int)LifeMat.Metal, box + Vector3.up * 0.36f + QMath.AY(-s * 18f) * new Vector3(0f, 0f, 0.25f), 0.20f, 0.17f, 0.03f, 16, QMath.AY(-s * 18f) * QMath.AX(90f), true);
                b.Cylinder((int)LifeMat.Metal, box + Vector3.up * 0.83f + QMath.AY(-s * 18f) * new Vector3(0f, 0f, 0.25f), 0.12f, 0.10f, 0.03f, 14, QMath.AY(-s * 18f) * QMath.AX(90f), true);
            }
            // The open case for coins.
            b.Box((int)LifeMat.Wood, new Vector3(0.1f, 0.06f, 1.65f), new Vector3(1.05f, 0.10f, 0.42f), QMath.AY(7f), UVMode.World);
            b.Box((int)LifeMat.Red, new Vector3(0.1f, 0.115f, 1.65f), new Vector3(0.95f, 0.012f, 0.33f), QMath.AY(7f), UVMode.World);
            for (int i = 0; i < 9; i++) b.Cylinder((int)LifeMat.Metal, new Vector3(-0.2f + (i * 37 % 60) * 0.01f, 0.122f, 1.58f + (i * 23 % 14) * 0.01f), 0.022f, 0.022f, 0.006f, 8, Quaternion.identity, true);
            LookLifeProps.Finish(b, t, "Street stage");
            Vector3[] ring = new Vector3[56];
            for (int i = 0; i < 28; i++)
            {
                float a = i * Mathf.PI * 2f / 28f, c = (i + 1) * Mathf.PI * 2f / 28f;
                ring[i * 2] = new Vector3(Mathf.Cos(a) * 2.2f, 0.03f, Mathf.Sin(a) * 2.2f);
                ring[i * 2 + 1] = new Vector3(Mathf.Cos(c) * 2.2f, 0.03f, Mathf.Sin(c) * 2.2f);
            }
            Neon(t, "Stage ring", Cyan, 1.8f, 0.022f, ring);
            for (int s = -1; s <= 1; s += 2) LookLifeProps.Solid(t, new Vector3(s * 2f, 0.55f, -1.35f), new Vector3(0.7f, 1.1f, 0.6f));
            Lamp(t.TransformPoint(0f, 2.6f, 1.7f), Cyan, 9f, 1.9f);
            Pool(t.TransformPoint(0f, 0.05f, 0f), 9f, Violet);
        }

        private void Stand()
        {
            Transform t = new GameObject("Strip food stand").transform;
            t.SetParent(Root, false);
            Vector3 at = _p.Stand, g;
            if (LookPeople.Ground(at, 4f, out g)) at = g;
            t.SetPositionAndRotation(at, Quaternion.Euler(0f, _p.StandYaw, 0f));
            MeshBuilder b = LookLifeProps.Builder();
            LookLifeProps.Canopy(b, Vector3.zero, 0f, 3.2f, 2.3f, 2.45f, 2.15f, LifeMat.Teal, LifeMat.Linen);
            b.Box((int)LifeMat.Wood, new Vector3(0f, 0.5f, 0.55f), new Vector3(2.7f, 1f, 0.5f), UVMode.World);
            b.Box((int)LifeMat.Wood, new Vector3(0f, 1.03f, 0.58f), new Vector3(2.9f, 0.06f, 0.66f), UVMode.World);
            LookLifeProps.Both(b, (int)LifeMat.Red, new Vector3(-1.3f, 0.98f, 0.82f), new Vector3(1.3f, 0.98f, 0.82f), new Vector3(1.27f, 0.2f, 0.85f), new Vector3(-1.27f, 0.2f, 0.85f));
            b.Box((int)LifeMat.Iron, new Vector3(-0.75f, 1.12f, 0.55f), new Vector3(0.95f, 0.12f, 0.40f), UVMode.World);
            b.Box((int)LifeMat.Coals, new Vector3(-0.75f, 1.175f, 0.55f), new Vector3(0.85f, 0.05f, 0.32f), UVMode.World);
            for (int i = 0; i < 7; i++)
            {
                Vector3 s = new Vector3(-1.10f + i * 0.115f, 1.235f, 0.34f);
                b.Limb((int)LifeMat.Wood, s, s + new Vector3(0f, 0f, 0.46f), 0.006f, 4);
                for (int k = 0; k < 3; k++) b.Box((int)LifeMat.Rust, s + new Vector3(0f, 0.004f, 0.11f + k * 0.085f), new Vector3(0.045f, 0.035f, 0.06f), UVMode.World);
            }
            b.Cylinder((int)LifeMat.Metal, new Vector3(0.75f, 1.06f, 0.55f), 0.19f, 0.22f, 0.28f, 14, Quaternion.identity, false);
            b.Cylinder((int)LifeMat.Linen, new Vector3(0.75f, 1.28f, 0.55f), 0.20f, 0.20f, 0.01f, 14, Quaternion.identity, true);
            for (int i = 0; i < 5; i++) LookLifeProps.Lantern(b, new Vector3(-1.3f + i * 0.65f, 2.02f + 0.05f * Mathf.Abs(i - 2), 1.05f), 0.19f);
            LookLifeProps.Crate(b, new Vector3(1.9f, 0f, -0.5f), 14f, 0.6f);
            LookLifeProps.Barrel(b, new Vector3(-1.9f, 0f, -0.4f), 0.3f, 0.85f);
            LookLifeProps.Finish(b, t, "Strip food stand");
            LookLifeProps.Solid(t, new Vector3(0f, 0.55f, 0.55f), new Vector3(2.9f, 1.1f, 0.66f));
            LookLifeProps.Solid(t, new Vector3(1.9f, 0.4f, -0.5f), new Vector3(0.7f, 0.8f, 0.7f));
            LookLifeProps.Solid(t, new Vector3(-1.9f, 0.4f, -0.4f), new Vector3(0.6f, 0.8f, 0.6f));
            Lamp(t.TransformPoint(0f, 1.85f, 1.35f), Warm, 9f, 2f);
            Pool(t.TransformPoint(0f, 0.05f, 1.8f), 5.5f, new Color(1f, 0.55f, 0.22f));
            _steamAt = t.TransformPoint(0.75f, 1.4f, 0.55f);
        }

        // ------------------------------------------------------------------ people

        private void Watcher(int i)
        {
            if (i >= _p.Watchers.Length) return;
            LookActor a = Person(LookJob.Clap, _p.Watchers[i], Toward(_p.Watchers[i], _stage), "Listener", CrowdLines);
            if (a == null) return;
            a.Watches = true;
            a.Watch = _p.Player + Vector3.up * 1.5f;
            _watchers.Add(a);
        }

        private void InLine(int i)
        {
            LookActor a = Person(i % 3 == 1 ? LookJob.Talk : LookJob.Stand, _p.Queue[i], _p.QueueYaw, "Guest", QueueLines);
            if (a != null) _queue.Add(a);
        }

        private bool Tip(LookActor who)
        {
            if (Time.time - _tipped < 40f || Game.Economy == null || !Game.Economy.CanAfford(5) || !Game.Economy.Spend(5, "Street music")) return false;
            _tipped = Time.time;
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.CashPickup, 0.5f, 1.1f);
            who.Say("Thank you! This one is for you.", 3.5f);
            _applause = Time.time + 5f;
            return true;
        }

        // ------------------------------------------------------------------ what goes on

        protected override void Live(float dt, Vector3 player)
        {
            float d = MathUtil.FlatDistance(player, _p.Heart);
            Sound(dt);
            Line(dt, player);
            Show();
            if (_steamAt != Vector3.zero && d < 60f && Time.time > _steamNext && Game.Fx != null)
            {
                bool calm = Game.CrystalCombat != null && Game.CrystalCombat.ReducedEffects;
                _steamNext = Time.time + (calm ? 0.8f : 0.28f);
                Game.Fx.Smoke(_steamAt, new Vector3(Random.Range(-0.12f, 0.12f), 0.8f, Random.Range(-0.12f, 0.12f)), 0.36f, 0.02f);
            }
        }

        private void Sound(float dt)
        {
            if ((_club == null || _song == null) && Time.time > _soundNext)
            {
                _soundNext = Time.time + 1f;
                if (_club == null) _club = LookStreetMusic.Play(LookStreetMusic.Tune.Club, Root, Root.TransformPoint(0f, 1.6f, 0.2f), 3f, 38f);
                if (_song == null) _song = LookStreetMusic.Play(LookStreetMusic.Tune.Street, Root, _p.Player + Vector3.up, 2.5f, 30f);
            }
            float level = Settings.MusicVolume;
            if (_club != null) _club.volume = Mathf.MoveTowards(_club.volume, level * (0.55f + 0.35f * _open), dt * 0.8f);
            bool plays = _playing && _player != null && _player.Home;
            if (_song != null) _song.volume = Mathf.MoveTowards(_song.volume, plays ? level * 0.62f : 0f, dt * (plays ? 0.5f : 1.4f));
        }

        /// <summary>The queue: now and then the first guest is let in; later he joins again at the end, out of sight.</summary>
        private void Line(float dt, Vector3 player)
        {
            Vector3 hall = Root.TransformPoint(0f, 0f, 0.1f);
            bool passes = _inside != null && _inside.Free && MathUtil.FlatDistance(_inside.transform.position, Root.TransformPoint(0f, 0f, 0.86f)) < 1.05f && _inside.transform.position.y < Root.position.y + 2f;
            _open = Mathf.MoveTowards(_open, passes ? 1f : 0f, dt * 2.2f);
            float k = Mathf.SmoothStep(0f, 1f, _open);
            if (_curtainL != null) _curtainL.localScale = new Vector3(Mathf.Lerp(1f, 0.38f, k), 1f, 1f + k * 0.8f);
            if (_curtainR != null) _curtainR.localScale = new Vector3(Mathf.Lerp(1f, 0.38f, k), 1f, 1f + k * 0.8f);
            for (int i = _queue.Count - 1; i >= 0; i--) if (_queue[i] == null || _queue[i].Npc == null || _queue[i].Npc.IsDead) _queue.RemoveAt(i);
            if (_inside != null)
            {
                if (_inside.Npc == null || _inside.Npc.IsDead) { _inside = null; return; }
                if (!_inside.Home && Time.time - _insideAt < 14f) return;
                // Behind the closed curtain he waits until nobody can see the far end of the pavement.
                if (_open > 0.05f || Time.time - _insideAt < 9f) return;
                if (Time.time - _insideAt < 90f && Visible(_p.Return, 1f) && MathUtil.FlatDistance(player, _p.Return) < 70f) return;
                Vector3 at = _p.Return, g;
                if (LookPeople.Ground(at, 6f, out g)) at = g;
                _inside.transform.position = at;
                _queue.Add(_inside);
                _inside = null;
                Move();
                return;
            }
            if (_guard == null || _queue.Count < 2 || Time.time < _nextIn) return;
            _nextIn = Time.time + Random.Range(24f, 42f);
            LookActor first = _queue[0];
            if (!first.Home || !_guard.Home || MathUtil.FlatDistance(player, hall) < 2.6f) return;
            if (_guard.Npc.Anim != null) _guard.Npc.Anim.Greet();
            _queue.RemoveAt(0);
            _inside = first;
            _insideAt = Time.time;
            first.Do(LookJob.Stand);
            first.Go(hall, Root.eulerAngles.y + 180f);
            Move();
        }

        /// <summary>Everyone moves up to the next free place.</summary>
        private void Move()
        {
            for (int i = 0; i < _queue.Count && i < _p.Queue.Length; i++)
                if (MathUtil.FlatSqrDistance(_queue[i].Spot, _p.Queue[i]) > 0.01f) _queue[i].Go(_p.Queue[i], _p.QueueYaw);
        }

        /// <summary>The song and the applause after it.</summary>
        private void Show()
        {
            if (Time.time > _songAt)
            {
                _playing = !_playing;
                _songAt = Time.time + (_playing ? Random.Range(22f, 34f) : 6.5f);
                if (!_playing) _applause = _songAt - 0.8f;
                if (_player != null) _player.Do(_playing ? LookJob.Play : LookJob.Stand);
                if (_dancer != null) _dancer.Do(_playing ? LookJob.Dance : LookJob.Stand);
            }
            bool clap = Time.time < _applause;
            for (int i = 0; i < _watchers.Count; i++)
            {
                LookActor a = _watchers[i];
                if (a == null) continue;
                // One of the crowd always claps along with the song.
                a.Do(clap || (_playing && i == 1) ? LookJob.Clap : LookJob.Stand);
            }
        }
    }
}
