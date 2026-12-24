using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Splitbolt (Storm, a caught bolt): the bolt in the hand breaks into three splinters of lightning crystal. The first
    /// goes back to whoever threw it, the others to the nearest enemies, each on its own bent path, and each leaves
    /// Stormlit on an enemy without a mark.
    /// </summary>
    public sealed partial class StrainWorks
    {
        /// <summary>One splinter on its way (pooled).</summary>
        private sealed class Third
        {
            public GameObject Go;
            public CharacterBase Target;
            public Vector3 From, Bend, To, At;
            public float T, Seconds, Trail;
            public bool Live;
        }

        private readonly Third[] _thirds = new Third[StrainBattleRules.SplitCount * 2];

        private void WarmThirds()
        {
            for (int i = 0; i < _thirds.Length; i++) if (_thirds[i] == null) _thirds[i] = new Third { Go = BuildThird(i) };
        }

        private GameObject BuildThird(int i)
        {
            Color storm = KeepLook.Glow(WarFamily.Storm);
            MeshBuilder m = new MeshBuilder(1);
            KeepGeometry.Splinter(m, 0.09f, 0.55f, 0.35f, 6);
            GameObject go = Shapes.MeshObject("Splitbolt splinter " + i, m.ToMesh("Splitbolt splinter"), new[] { Mats.Emissive(storm, 3.4f) }, transform, false);
            go.SetActive(false);
            return go;
        }

        /// <summary>Three splinters leave the hand. False when there is no enemy to send them to.</summary>
        private bool SplitBolt(PlayerController p, CharacterBase thrower)
        {
            WarmThirds();
            Vector3 from = p.ChestPosition + p.transform.forward * 0.6f;
            _foes.Clear();
            _foes.AddRange(LootCombat.FoesAround(from, StrainBattleRules.SplitReach, p.gameObject));
            _foes.RemoveAll(NoTarget);
            _foes.Sort((a, b) => (a.ChestPosition - from).sqrMagnitude.CompareTo((b.ChestPosition - from).sqrMagnitude));
            if (thrower != null && !NoTarget(thrower) && LootCombat.IsFoe(thrower, p.gameObject))
            {
                _foes.Remove(thrower);
                _foes.Insert(0, thrower);
            }
            int targets = _foes.Count, sent = 0;
            for (int i = 0; i < _thirds.Length && targets > 0 && sent < StrainBattleRules.SplitCount; i++)
            {
                Third t = _thirds[i];
                if (t == null || t.Live || t.Go == null) continue;
                // Fewer enemies than splinters: they go round again, so all three always fly.
                CharacterBase foe = _foes[sent % targets];
                Vector3 to = foe.ChestPosition, side = Vector3.Cross(Vector3.up, to - from).normalized;
                float far = Vector3.Distance(from, to);
                t.Target = foe;
                t.From = t.At = from;
                t.To = to;
                t.Bend = Vector3.Lerp(from, to, 0.4f) + side * ((sent - 1) * Mathf.Clamp(far * 0.35f, 1.2f, 5f)) + Vector3.up * Mathf.Clamp(far * 0.12f, 0.5f, 2.5f);
                t.T = 0f;
                t.Seconds = Mathf.Clamp(far / StrainBattleRules.SplitSpeed, 0.2f, 0.85f);
                t.Trail = 0f;
                t.Live = true;
                t.Go.transform.position = from;
                t.Go.SetActive(true);
                sent++;
            }
            _foes.Clear();
            if (sent == 0) return false;
            Color storm = KeepLook.Glow(WarFamily.Storm);
            ShapesOf.Glow(WarFamily.Storm, from, 0.5f, 2.6f, 0.2f);
            if (Game.Fx != null)
            {
                Game.Fx.Flash(from, storm, Calm ? 3f : 6f, 6f, 0.18f);
                Game.Fx.CrystalBurst(from, storm, Calm ? 8 : 20, 0.9f);
            }
            StrainSounds.Play(StrainSounds.Clip.SplitThrow, from, 0.9f, UnityEngine.Random.Range(0.96f, 1.06f), 70f);
            return true;
        }

        private static bool NoTarget(CharacterBase c)
        {
            return c == null || c.IsDead || c.NeverHarmed || c.Health == null;
        }

        private void TickThirds(float dt, PlayerController p)
        {
            for (int i = 0; i < _thirds.Length; i++)
            {
                Third t = _thirds[i];
                if (t == null || !t.Live) continue;
                if (!NoTarget(t.Target)) t.To = t.Target.ChestPosition;
                t.T += dt / t.Seconds;
                float u = Mathf.Clamp01(t.T), v = 1f - u;
                Vector3 at = v * v * t.From + 2f * v * u * t.Bend + u * u * t.To, way = at - t.At;
                t.Go.transform.position = at;
                if (way.sqrMagnitude > 0.0001f) t.Go.transform.rotation = QMath.FromTo(Vector3.up, way.normalized);
                t.Trail -= dt;
                if (t.Trail <= 0f)
                {
                    t.Trail = Calm ? 0.08f : 0.045f;
                    ShapesOf.Streak(WarFamily.Storm, t.At, at, 0.1f, 0.16f);
                }
                t.At = at;
                if (t.T >= 1f) LandThird(t, p);
            }
        }

        private void LandThird(Third t, PlayerController p)
        {
            CharacterBase foe = t.Target;
            Vector3 at = t.To;
            Color storm = KeepLook.Glow(WarFamily.Storm);
            t.Live = false;
            t.Target = null;
            t.Go.SetActive(false);
            ShapesOf.Glow(WarFamily.Storm, at, 0.6f, 2f, 0.18f);
            if (Game.Fx != null)
            {
                Game.Fx.Sparks(at, Vector3.up * 3f, Calm ? 8 : 20);
                Game.Fx.CrystalBurst(at, storm, Calm ? 6 : 14, 0.9f);
                Game.Fx.Flash(at, storm, 4.5f, 6f, 0.18f);
            }
            StrainSounds.Play(StrainSounds.Clip.SplitHit, at, 0.8f, UnityEngine.Random.Range(0.94f, 1.08f), 60f);
            if (NoTarget(foe)) return;
            foe.Health.TakeDamage(DamageInfo.Make(Hit(StrainBattleRules.SplitDamage), at, at - t.Bend, p.gameObject, DamageType.Power));
            if (!foe.IsDead) Leave(foe, ResonanceState.Stormlit);
        }
    }
}
