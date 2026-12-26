using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// One tear of a breach. It keeps the few numbers of its state (how far open, how bright, how far the cracks reach,
    /// whether it pours or breathes), eases them, hands them to its four materials once a frame and turns to the viewer.
    /// The shapes move in the shader; nothing here makes garbage. Everything it made goes when it is destroyed.
    /// </summary>
    public sealed class BreachTear : MonoBehaviour
    {
        private WarFamily _family;
        private int _wave = -1, _waves = 1, _top;
        private bool _plain, _built, _pouring, _boss, _folding, _won, _faced;
        private float _open, _openTo, _light, _lightTo, _cracks, _cracksTo, _grown, _grownTo, _pour, _breath, _breathTo;
        private float _flash, _burst = -1f, _bossTime = -1f, _fold, _fade = 1f, _age, _yaw, _volume;
        private Transform _turn;
        private Material _sheetMat, _crystalMat, _crackMat, _moteMat;
        private Mesh _crackMesh;
        private Light _lamp;
        private AudioSource _loop;

        /// <summary>The family of this tear.</summary>
        public WarFamily Family { get { return _family; } }
        /// <summary>The highest wave it has shown.</summary>
        public int TopWave { get { return _top; } }
        /// <summary>True from the moment it has split for the boss.</summary>
        public bool BossOpen { get { return _boss; } }
        /// <summary>True while it folds or goes out; it destroys itself at the end.</summary>
        public bool Folding { get { return _folding; } }

        /// <summary>Makes the parts. ready false gives the plain stand in shape.</summary>
        internal void Build(WarFamily f, int tier, bool ready, int count)
        {
            _family = f;
            _plain = !ready;
            _openTo = BreachShapes.Open(-1);
            _lightTo = 0.35f;
            _grownTo = BreachShapes.Grown(0, 1);
            if (_plain)
            {
                GameObject shape = Shapes.MeshObject("Plain tear", Shapes.CylinderMesh, new[] { Mats.Glow(BattleFx.Tint(f)) }, transform, false);
                shape.transform.localScale = new Vector3(1.2f, 3f, 0.3f);
                return;
            }
            Vector4 half = new Vector4(BreachShapes.SheetHalfX, BreachShapes.SheetHalfY, BreachShapes.TearHeight(tier), BreachShapes.TearWide(tier));
            float seed = (count % 9) * 0.37f, ground = -BreachShapes.MiddleUp;
            GameObject turn = new GameObject("Turn");
            turn.transform.SetParent(transform, false);
            _turn = turn.transform;

            _sheetMat = BreachLook.Make("Breach tear", 0, f, false);
            _sheetMat.SetVector(BreachLook.HalfId, half);
            _sheetMat.SetFloat(BreachLook.SeedId, seed);
            BreachLook.Part(Child("Sheet", _turn), BreachLook.Sheet(), _sheetMat);

            _crystalMat = BreachLook.Make("Breach crystal", 1, f, true);
            _crystalMat.SetFloat(BreachLook.GravId, 0f);
            _crystalMat.SetFloat(BreachLook.SeedId, seed);
            BreachLook.Part(Child("Crystal", _turn), BreachLook.Splinters(f, tier), _crystalMat);

            _moteMat = BreachLook.Make("Breach shards", 3, f, true);
            // The stream is dark: bodies of dull crystal with one lit point, a dim rim.
            Color rim = _moteMat.GetColor(BreachLook.RimId), body = _moteMat.GetColor(BreachLook.BodyId);
            _moteMat.SetColor(BreachLook.RimId, f == WarFamily.Glass ? rim : new Color(rim.r * 0.3f, rim.g * 0.3f, rim.b * 0.3f, 0f));
            _moteMat.SetColor(BreachLook.BodyId, f == WarFamily.Glass ? new Color(body.r * 0.6f, body.g * 0.6f, body.b * 0.6f, 1f) : new Color(body.r * 0.4f, body.g * 0.4f, body.b * 0.4f, 1f));
            _moteMat.SetFloat(BreachLook.VeinId, 0.1f);
            _moteMat.SetVector(BreachLook.HalfId, half);
            _moteMat.SetFloat(BreachLook.FloorId, ground + 0.12f);
            _moteMat.SetFloat(BreachLook.SeedId, seed);
            BreachLook.Part(Child("Shards", _turn), BreachLook.Motes(), _moteMat);

            _crackMat = BreachLook.Make("Breach cracks", 2, f, false);
            _crackMat.SetFloat(BreachLook.SeedId, seed);
            _crackMat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent + 1;
            GameObject cracks = Child("Cracks", transform);
            cracks.transform.localPosition = new Vector3(0f, ground, 0f);
            _crackMesh = CrackMesh(tier, count, transform.position + Vector3.up * ground);
            BreachLook.Part(cracks, _crackMesh, _crackMat);
            BreachFloor.Lay(transform, transform.position + Vector3.up * ground, (int)f, count);

            _loop = BreachSounds.Source(gameObject, true);
            _built = true;
            Face(0f);
            Push();
        }

        private static GameObject Child(string name, Transform parent)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go;
        }

        /// <summary>The cracks of this tear, laid on the ground that is really there (one ray for each point of a crack, once).</summary>
        private static Mesh CrackMesh(int tier, int seed, Vector3 foot)
        {
            BreachMesh d = BreachShapes.Cracks(tier, seed + 1);
            for (int i = 0; i + 1 < d.P.Count; i += 2)
            {
                Vector3 a = d.P[i], b = d.P[i + 1], mid = (a + b) * 0.5f;
                float y = 0.05f;
                RaycastHit hit;
                if (Physics.Raycast(new Vector3(foot.x + mid.x, foot.y + 2f, foot.z + mid.z), Vector3.down, out hit, 5f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) y = hit.point.y - foot.y + 0.05f;
                d.P[i] = new Vector3(a.x, y, a.z);
                d.P[i + 1] = new Vector3(b.x, y, b.z);
            }
            return BreachLook.ToMesh(d, "Breach cracks", 0.5f);
        }

        // ------------------------------------------------------------------ what happens to it

        internal void Stage(int wave, int waves)
        {
            if (_folding) return;
            _waves = Mathf.Max(1, waves);
            _wave = Mathf.Clamp(wave, 0, _waves);
            if (_wave > _top) _top = _wave;
            if (_bossTime < 0f) _openTo = BreachShapes.Open(_wave);
            _lightTo = _boss ? 1.1f : BreachShapes.Light(_wave, _waves);
            _cracksTo = Mathf.Max(_cracksTo, BreachShapes.CrackShare(_top, _waves));
            _grownTo = Mathf.Max(_grownTo, BreachShapes.Grown(_top, _waves));
            _breathTo = _wave == 0 && _bossTime < 0f ? 1f : 0f;
            if (_wave == 0) _pouring = false;
        }

        internal void Pour(bool on)
        {
            if (_folding) return;
            if (on && !_pouring) BreachSounds.Play(BreachSounds.Clip.Roar, _family, transform.position, 0.9f);
            _pouring = on;
        }

        internal void Open()
        {
            if (_folding || _bossTime >= 0f) return;
            _bossTime = 0f;
            _pouring = false;
            _breathTo = 0f;
            _top = Mathf.Max(_top, _waves);
            _cracksTo = 1f;
            _grownTo = BreachShapes.Grown(_waves, _waves);
            BreachSounds.Play(BreachSounds.Clip.Drop, _family, transform.position, 1f);
        }

        internal void Fold(bool won)
        {
            if (_folding) return;
            _folding = true;
            _won = won;
            _fold = 0f;
            _pouring = false;
            _breathTo = 0f;
            if (won) BreachSounds.Play(BreachSounds.Clip.Fold, _family, transform.position, 0.9f);
            if (_plain || !_built) Destroy(gameObject, 0.5f);
        }

        // ------------------------------------------------------------------ every frame

        private void Update()
        {
            if (_plain || !_built) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            bool calm = BattleFx.Calm;
            float speed = calm ? 0.5f : 1f;
            _age += dt;
            if (_bossTime >= 0f && !_folding)
            {
                // The boss moment: it pinches shut and goes dark and silent, then splits wide in one blow.
                _bossTime += dt;
                if (_bossTime < BreachLook.OpenDelay)
                {
                    _openTo = 0.1f;
                    _lightTo = 0.12f;
                }
                else if (!_boss)
                {
                    _boss = true;
                    _burst = 0f;
                    _flash = 1f;
                    _openTo = BreachShapes.BossOpen;
                    _lightTo = 1.1f;
                    Lamp();
                }
            }
            if (_burst >= 0f)
            {
                _burst += dt * speed;
                if (_burst > 1.6f) _burst = -1f;
            }
            _flash = Mathf.MoveTowards(_flash, 0f, dt / 0.7f);
            float breathe = _wave == 0 && _bossTime < 0f && !_folding ? Mathf.Sin(_age * 1.6f * speed) * 0.07f : 0f;
            _open = Ease(_open, _openTo + breathe, _boss ? 9f : 4f, dt);
            _light = Ease(_light, _lightTo, 3f, dt);
            _cracks = Mathf.MoveTowards(_cracks, _cracksTo, dt * 0.35f);
            _grown = Mathf.MoveTowards(_grown, _grownTo, dt * 0.5f);
            _pour = Mathf.MoveTowards(_pour, _pouring ? 1f : 0f, dt * 4f);
            _breath = Mathf.MoveTowards(_breath, _breathTo, dt * 1.5f);
            if (_folding && StepFold(dt)) return;
            Face(dt);
            Push();
            Sound(dt);
            if (_lamp != null)
            {
                _lamp.intensity = (1.4f + 5f * _flash) * (calm ? 0.5f : 1f) * _fade;
                _lamp.enabled = _lamp.intensity > 0.05f;
            }
        }

        private static float Ease(float from, float to, float rate, float dt) { return Mathf.Lerp(from, to, 1f - Mathf.Exp(-rate * dt)); }

        /// <summary>Folds down into the place of the chest (won) or simply goes out. True when it is gone.</summary>
        private bool StepFold(float dt)
        {
            _fold += dt / (_won ? BreachShapes.FoldSeconds : BreachShapes.GoOutSeconds);
            float k = Mathf.Clamp01(_fold), s = k * k * (3f - 2f * k);
            if (_won)
            {
                float small = Mathf.Lerp(1f, 0.06f, s);
                _turn.localPosition = new Vector3(0f, -(BreachShapes.MiddleUp - 0.45f) * k * k, 0f);
                _turn.localScale = new Vector3(small, small, small);
                _lightTo = 1.2f;
                if (k > 0.8f) _flash = Mathf.Max(_flash, (k - 0.8f) / 0.2f);
            }
            else
            {
                _openTo = 0f;
                _lightTo = 0f;
                _grownTo = 0f;
                _grown = Mathf.Min(_grown, 1f - s);
            }
            _fade = 1f - s;
            if (k < 1f) return false;
            Destroy(gameObject);
            return true;
        }

        /// <summary>The tear always shows its face; it turns after the viewer at a calm pace.</summary>
        private void Face(float dt)
        {
            if (_turn == null) return;
            Camera cam = Game.Cam != null ? Game.Cam.Cam : null;
            if (cam == null) cam = Camera.main;
            if (cam == null) return;
            Vector3 to = cam.transform.position - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude < 0.04f) return;
            float want = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            _yaw = _faced ? Mathf.MoveTowardsAngle(_yaw, want, 120f * dt) : want;
            _faced = true;
            _turn.rotation = Quaternion.Euler(0f, _yaw, 0f);
        }

        private void Push()
        {
            float calm = BattleFx.Calm ? 0.5f : 1f;
            _sheetMat.SetFloat(BreachLook.OpenId, _open);
            _sheetMat.SetFloat(BreachLook.LightId, _light);
            _sheetMat.SetFloat(BreachLook.FlashId, _flash);
            _sheetMat.SetFloat(BreachLook.FadeId, _won ? 1f : _fade);
            _sheetMat.SetFloat(BreachLook.CalmId, calm);
            _crystalMat.SetFloat(BreachLook.GrowId, _grown);
            _crystalMat.SetFloat(BreachLook.BurstId, _open - 1f);
            _crystalMat.SetFloat(BreachLook.LightId, Mathf.Max(0.3f, _light) + _flash);
            _crystalMat.SetFloat(BreachLook.CalmId, calm);
            _crackMat.SetFloat(BreachLook.GrowId, _cracks);
            _crackMat.SetFloat(BreachLook.LightId, _light);
            _crackMat.SetFloat(BreachLook.FadeId, _fade);
            _crackMat.SetFloat(BreachLook.CalmId, calm);
            _moteMat.SetFloat(BreachLook.PourId, _pour);
            _moteMat.SetFloat(BreachLook.BreathId, _breath);
            _moteMat.SetFloat(BreachLook.BurstId, _burst);
            _moteMat.SetFloat(BreachLook.LightId, Mathf.Max(0.5f, _light));
            _moteMat.SetFloat(BreachLook.CalmId, calm);
        }

        /// <summary>The torn chord: quiet while it waits, a step higher each wave, silent in the breath before the boss.</summary>
        private void Sound(float dt)
        {
            if (_loop == null) return;
            if (_loop.clip == null)
            {
                AudioClip clip = BreachSounds.Get(BreachSounds.Clip.Loop);
                if (clip == null) return;
                _loop.clip = clip;
                _loop.pitch = BreachSounds.Voice(_family);
                _loop.Play();
            }
            bool silent = _bossTime >= 0f && !_boss;
            float want = _folding || silent ? 0f : _boss ? 0.85f : _wave < 0 ? 0.22f : _wave == 0 ? 0.32f : 0.45f + 0.3f * _light;
            _volume = Mathf.MoveTowards(_volume, want, dt * (silent ? 8f : 1.2f));
            _loop.volume = _volume * Settings.SfxVolume * RecordedSounds.LevelOf(_loop.clip);
            float pitch = BreachSounds.Voice(_family) * BreachShapes.ChordStep(_top + (_boss ? 1 : 0));
            _loop.pitch = Mathf.MoveTowards(_loop.pitch, pitch, dt * 0.6f);
        }

        /// <summary>The one real light of a breach: on the open tear only.</summary>
        private void Lamp()
        {
            if (_lamp != null) return;
            GameObject go = Child("Light", transform);
            _lamp = go.AddComponent<Light>();
            _lamp.type = LightType.Point;
            _lamp.shadows = LightShadows.None;
            _lamp.color = BattleFx.Tint(_family);
            _lamp.range = 16f;
            _lamp.intensity = 0f;
        }

        private void OnDestroy()
        {
            if (_sheetMat != null) Destroy(_sheetMat);
            if (_crystalMat != null) Destroy(_crystalMat);
            if (_crackMat != null) Destroy(_crackMat);
            if (_moteMat != null) Destroy(_moteMat);
            if (_crackMesh != null) Destroy(_crackMesh);
        }
    }
}
