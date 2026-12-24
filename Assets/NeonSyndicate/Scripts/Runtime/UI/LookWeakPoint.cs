using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Shows where to shoot: while the player aims a gun at a foe within 40 m, a thin pulsing diamond sits on each weak
    /// point that is in the open (a bare head, a creature's core, the open part of a boss). Only for the target under the
    /// crosshair. Settings > General > Weak points turns it off. Creatures the player has scanned keep their gold rings.
    /// </summary>
    public static class LookWeakPoint
    {
        private const int Most = 4;
        private static readonly List<Vector3> _points = new List<Vector3>();
        private static readonly bool[] _open = new bool[Most];
        private static readonly float[] _show = new float[Most];
        private static CharacterBase _target;
        private static UnderBossFight _boss;
        private static float _checkAt;
        private static float _debugUntil = -99f;

        /// <summary>Clears everything (chained from LookGunFx.ResetStatics).</summary>
        public static void ResetStatics()
        {
            _points.Clear();
            for (int i = 0; i < Most; i++)
            {
                _open[i] = false;
                _show[i] = 0f;
            }
            _target = null;
            _boss = null;
            _checkAt = 0f;
            _debugUntil = -99f;
        }

        /// <summary>Shows the diamonds on the nearest creature or person ahead without aiming, for a picture.</summary>
        public static void DebugShow(float seconds)
        {
            _debugUntil = Time.unscaledTime + seconds;
        }

        private static CharacterBase NearestAhead()
        {
            if (Game.Cam == null) return null;
            Transform cam = Game.Cam.transform;
            CharacterBase best = null;
            float least = LookGunRules.WeakPointRange;
            for (int i = 0; i < Creature.All.Count; i++) Nearer(Creature.All[i], cam, ref best, ref least);
            for (int i = 0; i < NpcController.All.Count; i++) Nearer(NpcController.All[i], cam, ref best, ref least);
            return best;
        }

        private static void Nearer(CharacterBase c, Transform cam, ref CharacterBase best, ref float least)
        {
            if (c == null || c.IsDead || c.Health == null || Creature.InSwarm(c) || WeaponController.CrystalProtected(c)) return;
            Vector3 to = c.transform.position + Vector3.up - cam.position;
            if (to.magnitude >= least || Vector3.Angle(cam.forward, to) > 28f) return;
            least = to.magnitude;
            best = c;
        }

        /// <summary>Puts the diamonds on the HUD (from LookGunFx.Init).</summary>
        public static void Init()
        {
            HudOverlays.Register("weak points", Draw);
        }

        /// <summary>Follows the target once per frame; whether a point is in the open is looked up eight times a second.</summary>
        public static void Tick(float dt)
        {
            CharacterBase target = Wanted();
            UnderBossFight boss = target == null ? WantedBoss() : null;
            if (target != _target || boss != _boss)
            {
                _target = target;
                _boss = boss;
                _checkAt = 0f;
                for (int i = 0; i < Most; i++)
                {
                    _open[i] = false;
                    _show[i] = 0f;
                }
            }
            _points.Clear();
            if (_target == null && _boss == null) return;
            Collect();
            bool look = Time.unscaledTime >= _checkAt;
            if (look) _checkAt = Time.unscaledTime + 0.125f;
            int n = Mathf.Min(_points.Count, Most);
            for (int i = 0; i < Most; i++)
            {
                if (look) _open[i] = i < n && InTheOpen(_points[i]);
                _show[i] = Mathf.MoveTowards(_show[i], i < n && _open[i] ? 1f : 0f, dt * 7f);
            }
        }

        private static bool Aiming(out PlayerController p)
        {
            p = Game.Player;
            if (!Settings.WeakPointMarks || p == null || p.IsDead || !(p.Aiming || p.AimingDownSights) || p.Weapons == null) return false;
            WeaponDef d = p.Weapons.Current;
            return d != null && d.IsGun;
        }

        private static CharacterBase Wanted()
        {
            PlayerController p;
            if (Time.unscaledTime < _debugUntil) return NearestAhead();
            if (!Aiming(out p)) return null;
            CharacterBase t = p.AimTarget;
            if (t == null || t.IsDead || t.Health == null || t is UBossLockProxy04E || WeaponController.CrystalProtected(t)) return null;
            if ((t.transform.position - p.transform.position).sqrMagnitude > LookGunRules.WeakPointRange * LookGunRules.WeakPointRange) return null;
            Creature c = t as Creature;
            if (c != null) return c.Targetable && c.FoeOfPlayerH8S && c.IsHostileToPlayer && Time.time >= c.HighlightUntil ? t : null;
            NpcController n = t as NpcController;
            return n != null && n.FoeOfPlayerH8S && n.IsHostileToPlayer && Time.time >= n.CreatureHighlightUntil ? t : null;
        }

        /// <summary>The Underheart boss whose open part lies near the crosshair.</summary>
        private static UnderBossFight WantedBoss()
        {
            PlayerController p;
            if (!Aiming(out p) || Game.Cam == null || Game.Cam.Cam == null) return null;
            UBossLockProxy04E proxy = UBossLockProxy04E.Active;
            if (proxy == null || proxy.Fight == null || proxy.Fight.LockPart == null) return null;
            Transform cam = Game.Cam.Cam.transform;
            Vector3 to = PartCenter(proxy.Fight) - cam.position;
            float far = LookGunRules.WeakPointRange + 10f;
            return to.sqrMagnitude < far * far && Vector3.Angle(cam.forward, to) < 24f ? proxy.Fight : null;
        }

        private static Vector3 PartCenter(UnderBossFight f)
        {
            Collider c = f.LockPart != null ? f.LockPart.Collider : null;
            return c != null ? c.bounds.center : Vector3.zero;
        }

        private static void Collect()
        {
            if (_boss != null)
            {
                if (_boss.LockPart != null) _points.Add(PartCenter(_boss));
                return;
            }
            Creature c = _target as Creature;
            if (c != null)
            {
                if (c.CRig == null || c.CRig.WeakVolumes == null) return;
                for (int i = 0; i < c.CRig.WeakVolumes.Length && _points.Count < Most; i++) _points.Add(c.CRig.VolumeCenter(c.CRig.WeakVolumes[i]));
                return;
            }
            NpcController n = _target as NpcController;
            if (n == null) return;
            if (n.IsCreature) _points.Add(n.CreatureWeakPoint);
            else if (n.Health.Plates == null || !n.Health.Plates.Intact(ArmorPiece.Helmet)) _points.Add(n.HeadPosition);
        }

        /// <summary>Nothing stands between the camera and the point: no wall, no car and not the target's own body.</summary>
        private static bool InTheOpen(Vector3 at)
        {
            if (Game.Cam == null || Game.Cam.Cam == null || Game.Player == null) return false;
            Vector3 eye = Game.Cam.Cam.transform.position;
            Vector3 to = at - eye;
            float dist = to.magnitude;
            if (dist < 0.5f) return false;
            // Start past the player's own body, which stands between the camera and everything else.
            float skip = Mathf.Min((Game.Player.transform.position - eye).magnitude + 0.5f, dist * 0.5f);
            Vector3 dir = to / dist;
            RaycastHit hit;
            int mask = (1 << Layers.World) | (1 << Layers.Vehicles) | (1 << Layers.Characters);
            if (!Physics.Raycast(eye + dir * skip, dir, out hit, dist - skip, mask, QueryTriggerInteraction.Ignore)) return true;
            Creature c = _target as Creature;
            float room = 0.45f + (c != null ? c.Radius * 0.35f : (_boss != null ? 1.2f : 0f));
            return dist - skip - hit.distance <= room && hit.collider.gameObject.layer != Layers.World;
        }

        private static void Draw(float w, float h)
        {
            if (Event.current == null || Event.current.type != EventType.Repaint || Game.Cam == null || Game.Cam.Cam == null) return;
            int n = Mathf.Min(_points.Count, Most);
            if (n == 0) return;
            Camera cam = Game.Cam.Cam;
            float s = UIKit.Scale, pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6.5f);
            Color col = LookGunRules.MarkColor(HitMarkKind.Weak);
            for (int i = 0; i < n; i++)
            {
                if (_show[i] <= 0.01f) continue;
                Vector3 sp = cam.WorldToScreenPoint(_points[i]);
                if (sp.z <= 0.3f) continue;
                Vector2 at = new Vector2(sp.x / s, (Screen.height - sp.y) / s);
                float size = Mathf.Lerp(11f, 6.5f, sp.z / LookGunRules.WeakPointRange) + 1.6f * pulse;
                HitMarks.Diamond(at, size, 1.8f, col, _show[i] * Mathf.Lerp(0.45f, 0.85f, pulse));
            }
        }
    }
}
