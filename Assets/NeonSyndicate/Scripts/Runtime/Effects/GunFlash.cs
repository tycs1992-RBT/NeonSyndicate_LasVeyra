using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What happens at the muzzle: a star of crystal light for two or three frames in the colour of the gun's element, a
    /// short real light on Malik and the walls, a few sparks and a breath of smoke, and burnt out crystal chips that jump
    /// out to the right. The beam gets a flickering glow and light instead. Works in third and first person.
    /// </summary>
    public static class GunFlash
    {
        private static CrystalFocusRig _viewRig;
        private static Transform _viewMuzzle;
        private static float _beamChipAt;
        private static float _beamSeen = -9f;

        /// <summary>Clears everything (chained from LookGunFx.ResetStatics).</summary>
        public static void ResetStatics()
        {
            _viewRig = null;
            _viewMuzzle = null;
            _beamChipAt = 0f;
            _beamSeen = -9f;
        }

        /// <summary>One crystal shot left a gun. Called right before the shot sound plays, for the player and for others.</summary>
        public static void OnShot(WeaponController wc, WeaponDef d, CrystalBehavior b, Vector3 muzzle, Vector3 dir, Vector3 end, float heat)
        {
            try { Shot(wc, d, b, muzzle, dir, heat); }
            catch (System.Exception e) { LookGunFx.Failed("a muzzle flash", e); }
        }

        private static void Shot(WeaponController wc, WeaponDef d, CrystalBehavior b, Vector3 muzzle, Vector3 dir, float heat)
        {
            if (wc == null || d == null) return;
            CrystalProfile p = CrystalFocusDb.Get(b);
            bool charged = p != null && heat > p.Heat + 0.0001f;
            LookGunFx fx = LookGunFx.Get();
            LookGunSounds.Shot(d, b, charged, muzzle, wc.IsPlayer);
            if (fx == null || !LookMats.On)
            {
                if (b == CrystalBehavior.Mirrorwake && Game.Fx != null) Game.Fx.Flash(muzzle, new Color(0.75f, 0.85f, 1f), 2f, 4f, 0.08f);
                return;
            }
            if (b == CrystalBehavior.PrismThread) return;
            Transform at = wc.IsPlayer ? ViewMuzzle() : null;
            bool first = at != null;
            if (at == null) at = wc.Muzzle;
            Burst(fx, at, at != null ? at.position : muzzle, dir, b, LookGunRules.ShotColor(d.Element, b), charged, first, wc.IsPlayer);
        }

        /// <summary>The beam burns this frame (dir may have any length).</summary>
        public static void OnBeam(WeaponController wc, Vector3 muzzle, Vector3 dir, float ramp)
        {
            try { Beam(wc, muzzle, dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.forward, ramp); }
            catch (System.Exception e) { LookGunFx.Failed("the beam's glow", e); }
        }

        private static void Beam(WeaponController wc, Vector3 muzzle, Vector3 dir, float ramp)
        {
            WeaponDef d = wc != null ? wc.Current : null;
            if (d == null) return;
            LookGunFx fx = LookGunFx.Get();
            if (wc.IsPlayer)
            {
                // The maker's layer and the tail belong to the start of a beam, not to every frame of it.
                if (Time.time - _beamSeen > 0.25f) LookGunSounds.Shot(d, CrystalBehavior.PrismThread, false, muzzle, true);
                _beamSeen = Time.time;
            }
            if (fx == null || !LookMats.On) return;
            Color c = LookGunRules.ShotColor(d.Element, CrystalBehavior.PrismThread);
            Transform view = wc.IsPlayer ? ViewMuzzle() : null;
            Vector3 at = view != null ? view.position : muzzle;
            bool hide = view != null && Game.Cam != null && Game.Cam.ScopeActive;
            fx.Stars.Beam(at, dir, c, Mathf.Clamp01(ramp), (view != null ? 0.5f : 1f) * (hide ? 0f : 1f));
            if (!wc.IsPlayer || LookGunFx.Reduced || Time.time < _beamChipAt) return;
            _beamChipAt = Time.time + 0.32f;
            Eject(fx, at, dir, c, 1, view != null);
        }

        private static void Burst(LookGunFx fx, Transform follow, Vector3 at, Vector3 dir, CrystalBehavior b, Color c, bool charged, bool first, bool player)
        {
            bool reduced = LookGunFx.Reduced;
            float size = LookGunRules.FlashSize(b, charged);
            bool scoped = first && Game.Cam != null && Game.Cam.ScopeActive;
            if (!scoped) fx.Stars.Fire(follow, at, dir, size * (first ? 0.42f : 1f) * (reduced ? 0.6f : 1f), c);
            if (Game.Fx != null)
            {
                bool near = player || Game.Cam == null || (Game.Cam.transform.position - at).sqrMagnitude < 3600f;
                if (near) Game.Fx.Flash(at - dir * 0.12f + Vector3.up * 0.12f, c, LookGunRules.FlashPower(b, charged), LookGunRules.FlashRange(b, charged), 0.075f);
                if (near && !reduced && !scoped)
                {
                    Game.Fx.GunSparks(at + dir * 0.05f, dir * 5.5f + Vector3.up * 0.7f, c, charged ? 7 : (size > 0.5f ? 5 : 3), first ? 0.014f : 0.032f, 2.3f);
                    Game.Fx.GunBreath(at, dir, size * (first ? 1f : 2.1f));
                }
            }
            if (player) Eject(fx, at, dir, c, LookGunRules.ChipCount(b, charged, reduced), first);
        }

        /// <summary>Burnt out chips jump out to the right of the gun.</summary>
        private static void Eject(LookGunFx fx, Vector3 at, Vector3 dir, Color c, int count, bool first)
        {
            if (count <= 0) return;
            Vector3 right = Vector3.Cross(Vector3.up, dir);
            right = right.sqrMagnitude > 0.001f ? right.normalized : Vector3.right;
            Material m = LookGunFx.ChipMaterial(c);
            Vector3 from = at - dir * (first ? 0.16f : 0.24f) + right * 0.05f;
            for (int i = 0; i < count; i++)
            {
                Vector3 v = right * Random.Range(1.5f, 2.5f) + Vector3.up * Random.Range(1.7f, 2.7f) - dir * Random.Range(0f, 0.7f);
                fx.Chips.Throw(from, v, Random.Range(0.045f, 0.075f) * (first ? 0.7f : 1f), LookGunRules.ChipLife, 1, m);
            }
        }

        /// <summary>The muzzle of the gun in the player's own eyes; null in third person.</summary>
        private static Transform ViewMuzzle()
        {
            if (Game.Cam == null || !Game.Cam.IsFirstPerson || Game.Cam.Cam == null) return null;
            if (_viewRig == null || !_viewRig.isActiveAndEnabled)
            {
                _viewRig = Game.Cam.Cam.GetComponentInChildren<CrystalFocusRig>(false);
                _viewMuzzle = _viewRig != null ? _viewRig.transform.Find("Muzzle") : null;
            }
            return _viewRig != null ? _viewMuzzle : null;
        }

        /// <summary>Holds all ten flashes (six crystals, then the four elements) side by side in front of the player for a picture.</summary>
        public static void DebugRow(float seconds)
        {
            LookGunFx fx = LookGunFx.Get();
            if (fx == null || Game.Cam == null) return;
            Transform cam = Game.Cam.transform;
            for (int i = 0; i < 10; i++)
            {
                CrystalBehavior b = i < 6 ? (CrystalBehavior)(i + 1) : CrystalBehavior.Sunderheart;
                Color c = i < 6 ? LookGunRules.ShotColor(Element.None, b) : LookGunRules.ElementColor((Element)(i - 5));
                Vector3 at = cam.position + cam.forward * 5f + cam.right * ((i % 5 - 2) * 1.15f) + cam.up * (i < 5 ? 0.9f : -0.25f);
                fx.Stars.Hold(at, (cam.forward + cam.right * 0.55f).normalized, LookGunRules.FlashSize(b, false), c, seconds);
            }
            DebugShot(CrystalBehavior.Sunderheart, Element.None);
        }

        /// <summary>One real flash with light, sparks, smoke and chips at the player's gun.</summary>
        public static void DebugShot(CrystalBehavior b, Element e)
        {
            LookGunFx fx = LookGunFx.Get();
            PlayerController p = Game.Player;
            if (fx == null || p == null || p.Weapons == null) return;
            Transform view = ViewMuzzle();
            Transform at = view != null ? view : p.Weapons.Muzzle;
            Vector3 dir = Game.Cam != null ? Game.Cam.transform.forward : p.transform.forward;
            Burst(fx, at, at != null ? at.position : p.ChestPosition + dir * 0.6f, dir, b, LookGunRules.ShotColor(e, b), true, view != null, true);
        }
    }

    /// <summary>The pooled muzzle stars, plus one steady star with its own small light for the beam.</summary>
    public sealed class LookFlashPool
    {
        private struct Star
        {
            public GameObject Go;
            public Transform T;
            public MeshRenderer R;
            public Transform Follow;
            public float Size;
            public float Age;
            public float Life;
            public bool Live;
        }

        private readonly Star[] _stars = new Star[LookGunRules.StarPool];
        private int _next;
        private readonly Star _beam;
        private readonly Light _light;
        private float _beamAt = -9f;
        private float _beamSize;
        private float _beamRamp;

        /// <summary>Builds the pool, hidden.</summary>
        public LookFlashPool(Transform parent)
        {
            for (int i = 0; i < _stars.Length; i++) _stars[i] = Make(parent, "Muzzle Star " + i);
            _beam = Make(parent, "Beam Star");
            GameObject go = new GameObject("Beam Light");
            go.transform.SetParent(parent, false);
            _light = go.AddComponent<Light>();
            _light.type = LightType.Point;
            _light.shadows = LightShadows.None;
            _light.enabled = false;
        }

        private static Star Make(Transform parent, string name)
        {
            GameObject go = Shapes.MeshObject(name, LookGunFx.StarMesh(), new[] { Picture(Color.white) }, parent, false);
            MeshRenderer r = go.GetComponent<MeshRenderer>();
            r.receiveShadows = false;
            go.SetActive(false);
            return new Star { Go = go, T = go.transform, R = r };
        }

        private static Material Picture(Color c)
        {
            return LookGunFx.Glow(Color.Lerp(c, Color.white, 0.18f), 1, Tex.LookGunStar());
        }

        /// <summary>One star at the muzzle; it stays on the muzzle while the gun kicks.</summary>
        public void Fire(Transform follow, Vector3 at, Vector3 dir, float size, Color c)
        {
            Put(follow, at, dir, size, c, LookGunRules.StarLife);
        }

        /// <summary>A star that stays for a while (for pictures).</summary>
        public void Hold(Vector3 at, Vector3 dir, float size, Color c, float seconds)
        {
            Put(null, at, dir, size, c, seconds);
        }

        private void Put(Transform follow, Vector3 at, Vector3 dir, float size, Color c, float life)
        {
            int i = _next;
            _next = (_next + 1) % _stars.Length;
            if (_stars[i].Go == null) return;
            _stars[i].Follow = follow;
            _stars[i].Size = size * Random.Range(0.88f, 1.14f);
            _stars[i].Age = 0f;
            _stars[i].Life = life;
            _stars[i].Live = true;
            _stars[i].R.sharedMaterial = Picture(c);
            _stars[i].T.SetPositionAndRotation(at, Facing(dir) * Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)));
            float s = _stars[i].Size;
            _stars[i].T.localScale = new Vector3(s, s, s);
            _stars[i].Go.SetActive(true);
        }

        /// <summary>The beam burns this frame: strength 0 to 1, size 0 hides the star but keeps the light.</summary>
        public void Beam(Vector3 at, Vector3 dir, Color c, float ramp, float size)
        {
            if (_beam.Go == null) return;
            if (Time.unscaledTime - _beamAt > 0.1f) _beam.R.sharedMaterial = Picture(c);
            _beamAt = Time.unscaledTime;
            _beamRamp = ramp;
            _beamSize = size;
            _beam.T.SetPositionAndRotation(at, Facing(dir) * Quaternion.Euler(0f, 0f, Time.unscaledTime * 190f));
            _light.transform.position = at + Vector3.up * 0.1f;
            _light.color = c;
        }

        private static Quaternion Facing(Vector3 dir)
        {
            return dir.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(dir) : Quaternion.identity;
        }

        /// <summary>Shrinks and ends the stars; lets the beam's glow flicker.</summary>
        public void Tick(float real)
        {
            for (int i = 0; i < _stars.Length; i++)
            {
                if (!_stars[i].Live) continue;
                if (_stars[i].Go == null)
                {
                    _stars[i].Live = false;
                    continue;
                }
                // The first frame shows the full star, however long that frame was.
                float t = _stars[i].Age / _stars[i].Life;
                _stars[i].Age += Mathf.Min(real, 0.02f);
                if (t >= 1f)
                {
                    _stars[i].Live = false;
                    _stars[i].Go.SetActive(false);
                    continue;
                }
                if (_stars[i].Follow != null) _stars[i].T.position = _stars[i].Follow.position;
                float s = _stars[i].Size * (_stars[i].Life > 0.5f ? 1f : LookGunRules.FlashScale(t));
                _stars[i].T.localScale = new Vector3(s, s, s);
            }
            bool on = Time.unscaledTime - _beamAt < 0.06f;
            if (_beam.Go == null) return;
            if (_beam.Go.activeSelf != (on && _beamSize > 0f)) _beam.Go.SetActive(on && _beamSize > 0f);
            if (_light.enabled != on) _light.enabled = on;
            if (!on) return;
            float flicker = 0.72f + 0.56f * Mathf.PerlinNoise(Time.unscaledTime * 21f, 0.37f);
            float b = LookGunRules.FlashSize(CrystalBehavior.PrismThread, false) * (0.85f + 0.5f * _beamRamp) * flicker * _beamSize;
            _beam.T.localScale = new Vector3(b, b, b * 0.7f);
            _light.intensity = (LookGunFx.Reduced ? 0.4f : 1.3f + 0.8f * _beamRamp) * flicker;
            _light.range = 4.6f;
        }
    }
}
