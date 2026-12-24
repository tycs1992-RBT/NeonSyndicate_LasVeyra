using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The crystals of the boss show: they burst out of a beaten boss and fall, or shoot up out of the ground where a strike
    /// lands. All pieces are pooled and made a few at a time while a fight begins. They follow game time, so they hang in the
    /// air during the slow motion of the last blow. No colliders.
    /// </summary>
    public sealed class BossShards : MonoBehaviour
    {
        /// <summary>The most crystals that exist at once.</summary>
        public const int Most = 132;
        private const float Gravity = 15f, SpikeRise = 0.08f, SpikeStay = 0.34f, SpikeEnd = 0.62f;

        private sealed class Piece
        {
            public Transform Body;
            public WarFamily Family;
            public float Unit;
            public bool Live, Flies;
            public float Age, Life, Wait, Tall, Floor;
            public Vector3 Speed, Axis;
            public float Spin;
        }

        private readonly List<Piece> _all = new List<Piece>();
        private WarFamily _warm;
        private int _warmLeft;
        private int _live;

        private static bool Calm { get { return Game.CrystalCombat != null && Game.CrystalCombat.ReducedEffects; } }

        /// <summary>Crystals on screen now.</summary>
        public int Live { get { return _live; } }

        /// <summary>Makes sure that crystals of this family are ready, two per frame.</summary>
        public void Warm(WarFamily family)
        {
            int have = 0;
            for (int i = 0; i < _all.Count; i++) if (_all[i].Family == family) have++;
            _warm = family;
            _warmLeft = Mathf.Max(0, 44 - have);
        }

        /// <summary>Crystals fly out of a body that stands on feet and is tall metres high.</summary>
        public void Fly(Vector3 feet, float tall, WarFamily family, int count, float power)
        {
            float g;
            float floor = CreatureDirector.GroundAt(feet + Vector3.up, 2f, out g) ? g : feet.y;
            if (Calm) count = Mathf.Max(6, count / 2);
            for (int i = 0; i < count; i++)
            {
                Piece p = Take(family);
                if (p == null) return;
                Vector3 round = Random.insideUnitSphere;
                Vector3 at = feet + Vector3.up * (tall * Random.Range(0.15f, 0.95f)) + new Vector3(round.x, 0f, round.z) * (tall * 0.16f);
                Vector3 away = new Vector3(round.x, 0.35f + 0.6f * Random.value, round.z).normalized;
                p.Flies = true;
                p.Wait = 0f;
                p.Life = Random.Range(1.7f, 2.7f);
                p.Tall = Mathf.Clamp(tall * Random.Range(0.1f, 0.26f), 0.22f, 1.5f);
                p.Floor = Mathf.Min(floor, feet.y + 0.4f);
                p.Speed = away * (power * Random.Range(0.55f, 1.25f));
                p.Axis = Random.onUnitSphere;
                p.Spin = Random.Range(160f, 620f);
                p.Body.SetPositionAndRotation(at, Random.rotation);
                Begin(p);
            }
        }

        /// <summary>One crystal shoots up out of the ground, stands for a moment and sinks back.</summary>
        public void Spike(Vector3 ground, WarFamily family, float tall, float wait, Vector3 lean)
        {
            Piece p = Take(family);
            if (p == null) return;
            p.Flies = false;
            p.Wait = wait;
            p.Life = SpikeEnd;
            p.Tall = tall;
            Vector3 up = (Vector3.up + lean).normalized;
            p.Body.SetPositionAndRotation(ground - up * 0.05f, Quaternion.AngleAxis(Random.value * 360f, up) * Quaternion.FromToRotation(Vector3.up, up));
            Begin(p);
        }

        /// <summary>A crown of crystals around a point (a strike or a broken phase).</summary>
        public void Crown(Vector3 ground, WarFamily family, float radius, float tall, int count, float wait)
        {
            if (Calm) count = Mathf.Max(3, count / 2);
            float turn = Random.value * 360f;
            for (int i = 0; i < count; i++)
            {
                Vector3 d = BossPatterns.Turn(Vector3.forward, turn + i * 360f / count);
                Spike(ground + d * radius, family, tall * Random.Range(0.7f, 1.15f), wait, d * 0.45f);
            }
        }

        /// <summary>Puts every crystal away.</summary>
        public void HideAll()
        {
            for (int i = 0; i < _all.Count; i++) End(_all[i]);
            _live = 0;
            _warmLeft = 0;
        }

        // ================================================================== pool

        private void Begin(Piece p)
        {
            p.Age = 0f;
            p.Live = true;
            p.Body.localScale = Vector3.one * 0.001f;
            p.Body.gameObject.SetActive(true);
            _live++;
        }

        private void End(Piece p)
        {
            if (p.Live) _live--;
            p.Live = false;
            if (p.Body != null) p.Body.gameObject.SetActive(false);
        }

        private Piece Take(WarFamily family)
        {
            Piece oldest = null;
            for (int i = _all.Count - 1; i >= 0; i--)
            {
                Piece p = _all[i];
                if (p.Body == null)
                {
                    if (p.Live) _live--;
                    _all.RemoveAt(i);
                    continue;
                }
                if (p.Family != family) continue;
                if (!p.Live) return p;
                if (oldest == null || p.Age / p.Life > oldest.Age / oldest.Life) oldest = p;
            }
            if (_all.Count < Most) return Make(family);
            // Another family fills the pool: its oldest idle piece makes room.
            for (int i = 0; i < _all.Count; i++)
                if (!_all[i].Live && _all[i].Family != family)
                {
                    Destroy(_all[i].Body.gameObject);
                    _all.RemoveAt(i);
                    return Make(family);
                }
            if (oldest != null) End(oldest);
            return oldest;
        }

        private Piece Make(WarFamily family)
        {
            Piece p = new Piece { Family = family, Unit = 1f };
            string style = MarkFusionRules.StyleOf(family);
            int first = family == WarFamily.Ember ? 8 : family == WarFamily.Storm ? 4 : family == WarFamily.Glass ? 6 : 1, kinds = family == WarFamily.Void ? 3 : 2;
            string name = "solo_" + (first + _all.Count % kinds);
            LookPart part = LookMats.On ? LookKit.Get(name) : null;
            GameObject go;
            if (part != null && part.Levels.Length > 0)
            {
                int level = Mathf.Min(1, part.Levels.Length - 1);
                string[] slots = part.Slots[level];
                Material[] mats = new Material[slots.Length];
                for (int i = 0; i < mats.Length; i++) mats[i] = LookKit.Surface(name, slots[i], style);
                go = Shapes.MeshObject("Boss shard", part.Levels[level], mats, transform, false);
                p.Unit = 1f / Mathf.Max(0.05f, part.Bounds.max.y);
            }
            else go = Shapes.MeshObject("Boss shard", ShrineMeshes.Crystal, new[] { Mats.Emissive(MarkFusionRules.FamilyColor(family), 2.2f) }, transform, false);
            go.SetActive(false);
            p.Body = go.transform;
            _all.Add(p);
            return p;
        }

        private void Update()
        {
            for (int i = 0; i < 2 && _warmLeft > 0; i++, _warmLeft--)
                if (_all.Count < Most) Make(_warm);
            if (_live <= 0) return;
            float dt = Time.deltaTime;
            for (int i = 0; i < _all.Count; i++)
            {
                Piece p = _all[i];
                if (!p.Live) continue;
                if (p.Body == null)
                {
                    p.Live = false;
                    _live--;
                    continue;
                }
                if (p.Wait > 0f)
                {
                    p.Wait -= dt;
                    continue;
                }
                p.Age += dt;
                if (p.Age >= p.Life)
                {
                    End(p);
                    continue;
                }
                if (p.Flies) MoveFlying(p, dt);
                else MoveSpike(p);
            }
        }

        private static void MoveFlying(Piece p, float dt)
        {
            p.Speed.y -= Gravity * dt;
            Vector3 at = p.Body.position + p.Speed * dt;
            if (at.y < p.Floor + 0.05f && p.Speed.y < 0f)
            {
                at.y = p.Floor + 0.05f;
                p.Speed = new Vector3(p.Speed.x * 0.5f, -p.Speed.y * 0.32f, p.Speed.z * 0.5f);
                p.Spin *= 0.45f;
            }
            p.Body.SetPositionAndRotation(at, Quaternion.AngleAxis(p.Spin * dt, p.Axis) * p.Body.rotation);
            float size = Mathf.Clamp01(p.Age / 0.06f) * Mathf.Clamp01((p.Life - p.Age) / 0.6f);
            p.Body.localScale = Vector3.one * Mathf.Max(0.001f, p.Tall * p.Unit * size);
        }

        private static void MoveSpike(Piece p)
        {
            float up = Mathf.Clamp01(p.Age / SpikeRise), gone = Mathf.Clamp01((p.Age - SpikeStay) / (SpikeEnd - SpikeStay));
            float size = (1f - (1f - up) * (1f - up)) * (1f - gone * gone);
            p.Body.localScale = Vector3.one * Mathf.Max(0.001f, p.Tall * p.Unit * size);
        }
    }
}
