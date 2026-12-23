using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Owns everything seen when a shot goes out and lands: the muzzle stars, burnt out chips, marks on surfaces and plate
    /// chunks, all from fixed pools, moved once per frame here. Hit markers and weak points are HUD overlays it registers.
    /// Look pieces do nothing while the look library is off; the hit markers always work.
    /// </summary>
    public sealed class LookGunFx : MonoBehaviour
    {
        private static LookGunFx _i;
        private static int _failed;
        private static readonly Dictionary<int, Material> _glow = new Dictionary<int, Material>();
        private static readonly Dictionary<int, Material> _chip = new Dictionary<int, Material>();
        private static Mesh _starMesh, _glowMesh, _chipMesh;
        private static Mesh[] _chunkMeshes;

        /// <summary>The muzzle stars and the glow of the beam.</summary>
        public LookFlashPool Stars { get; private set; }
        /// <summary>Burnt out crystal chips.</summary>
        public LookGunDebris Chips { get; private set; }
        /// <summary>Chunks of broken plates and creature parts.</summary>
        public LookGunDebris Chunks { get; private set; }
        /// <summary>Marks on walls and ground.</summary>
        public LookMarkPool Marks { get; private set; }

        /// <summary>Clears every static of the gun effects (from GameExtras.ResetStatics).</summary>
        public static void ResetStatics()
        {
            _i = null;
            _failed = 0;
            _glow.Clear();
            _chip.Clear();
            _starMesh = null;
            _glowMesh = null;
            _chipMesh = null;
            _chunkMeshes = null;
            HitMarks.ResetStatics();
            LookWeakPoint.ResetStatics();
            LookGunSounds.ResetStatics();
            LookGunBlast.ResetStatics();
            GunFlash.ResetStatics();
            GunMarks.ResetStatics();
            PlateShatter.ResetStatics();
        }

        /// <summary>Starts the gun effects (boot step): pools, pictures and sounds are made now, so the first shot never stalls.</summary>
        public static void Init(Transform systems)
        {
            HitMarks.Init();
            LookWeakPoint.Init();
            if (_i != null) return;
            _i = GameExtras.Add<LookGunFx>(systems, "Gun Looks");
            LookGunSounds.Init(_i.transform);
            _i.Build();
        }

        /// <summary>The running effects, started now if the boot step did not run; null when they could not be built.</summary>
        public static LookGunFx Get()
        {
            if (_i == null && Application.isPlaying) Init(null);
            return _i != null && _i.Marks != null ? _i : null;
        }

        /// <summary>A picture must never cost a shot: an error in the effects is logged a few times and the game goes on.</summary>
        internal static void Failed(string what, System.Exception e)
        {
            if (_failed++ < 5) Log.Exception("Gun looks, " + what, e);
        }

        /// <summary>True when the player asked for calmer effects.</summary>
        public static bool Reduced { get { return Game.CrystalCombat != null && Game.CrystalCombat.ReducedEffects; } }

        private void Build()
        {
            Transform t = transform;
            Stars = new LookFlashPool(t);
            Chips = new LookGunDebris(t, "Chip", LookGunRules.ChipPool, new[] { ChipMesh() }, false);
            Chunks = new LookGunDebris(t, "Plate Chunk", LookGunRules.ChunkPool, ChunkMeshes(), true);
            Marks = new LookMarkPool(t);
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime, real = Time.unscaledDeltaTime;
            LookWeakPoint.Tick(real);
            if (Marks == null) return;
            Stars.Tick(real);
            Chips.Tick(dt);
            Chunks.Tick(dt);
            Marks.Tick(dt);
        }

        // ------------------------------------------------------------------ shared materials and meshes

        private static int KeyOf(Color c, int picture)
        {
            return (Mathf.RoundToInt(Mathf.Clamp01(c.r) * 63f) << 18) | (Mathf.RoundToInt(Mathf.Clamp01(c.g) * 63f) << 12) | (Mathf.RoundToInt(Mathf.Clamp01(c.b) * 63f) << 6) | picture;
        }

        /// <summary>A glowing material with a picture (a small number per picture keeps them apart). One per colour, kept for good.</summary>
        public static Material Glow(Color c, int picture, Texture2D tex)
        {
            int key = KeyOf(c, picture);
            Material m;
            if (_glow.TryGetValue(key, out m) && m != null) return m;
            m = Mats.Additive("Look Gun Glow " + key, new Color(c.r, c.g, c.b, 1f), tex);
            _glow[key] = m;
            return m;
        }

        /// <summary>The material of a burnt out chip: dark glass with a last bit of light in it.</summary>
        public static Material ChipMaterial(Color c)
        {
            int key = KeyOf(c, 0);
            Material m;
            if (_chip.TryGetValue(key, out m) && m != null) return m;
            m = Mats.Standard("Look Gun Chip " + key, new Color(0.10f + c.r * 0.22f, 0.10f + c.g * 0.22f, 0.12f + c.b * 0.22f), 0.86f, 0.05f);
            Mats.SetEmission(m, new Color(c.r, c.g, c.b) * 0.42f, null);
            _chip[key] = m;
            return m;
        }

        /// <summary>The muzzle star.</summary>
        public static Mesh StarMesh()
        {
            if (_starMesh == null) _starMesh = LookGunShapes.Star().ToMesh("Look Gun Star");
            return _starMesh;
        }

        /// <summary>The glow around a shot.</summary>
        public static Mesh GlowMesh()
        {
            if (_glowMesh == null) _glowMesh = LookGunShapes.Glow().ToMesh("Look Gun Glow");
            return _glowMesh;
        }

        private static Mesh ChipMesh()
        {
            if (_chipMesh == null) _chipMesh = LookGunShapes.Chip().ToMesh("Look Gun Chip");
            return _chipMesh;
        }

        private static Mesh[] ChunkMeshes()
        {
            if (_chunkMeshes != null && _chunkMeshes[0] != null) return _chunkMeshes;
            _chunkMeshes = new Mesh[LookGunShapes.ChunkKinds];
            for (int i = 0; i < _chunkMeshes.Length; i++) _chunkMeshes[i] = LookGunShapes.Chunk(i).ToMesh("Look Gun Chunk " + i);
            return _chunkMeshes;
        }
    }
}
