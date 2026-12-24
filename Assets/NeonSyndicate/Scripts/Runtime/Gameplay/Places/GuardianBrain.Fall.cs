using System;
using System.Reflection;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// How a guardian falls, and how the Well Warden turns. The last hit does not kill him: his crystal goes out from the
    /// hands inward, he kneels, he breaks into the shards of his family, and a light rises out of him and goes to where
    /// the Artifact waits. Then Fell is raised and nothing of him is left.
    /// </summary>
    public sealed partial class GuardianBrain
    {
        private static MethodInfo _setFamily;

        private Transform _wisp;
        private Vector3 _from;
        private float _mote;
        private int _fallStep;

        /// <summary>The hit that would kill him: he keeps one point of health and the fall begins in the next frame.</summary>
        private bool Lethal(DamageInfo info)
        {
            if (_stage == Stage.Gone || _stage == Stage.Sealed) return false;
            if (_stage != Stage.Fall)
            {
                _stage = Stage.Fall;
                _t = 0f;
                _fallStep = 0;
                if (Npc != null && Npc.Health != null) Npc.Health.Invulnerable = true;
            }
            return true;
        }

        private void TickFall(float dt)
        {
            if (_fallStep == 0)
            {
                _fallStep = 1;
                EndGreat();
                Npc.Hostile = false;
                Npc.HostileUntil = 0f;
                Npc.Target = null;
                Npc.SetState(NpcState.Scripted);
                if (Npc.Ward != null) Npc.Ward.Drop();
                if (_look != null) _look.GoOut(1);
                BattleSounds.Play(BattleSounds.Clip.WardHit, Family, Npc.ChestPosition, 1f, 1f);
                PlaceSounds.Guardian(PlaceSounds.FallDims, Family, Npc.ChestPosition);
                CombatDirector.HitStop(0.1f);
            }
            if (_fallStep < 4 && Npc.State != NpcState.Scripted) Npc.SetState(NpcState.Scripted);
            if (_fallStep == 1 && _t >= GuardianRules.FallDims * 0.5f)
            {
                _fallStep = 2;
                if (_look != null) _look.GoOut(2);
            }
            if (_fallStep < 4 && _t >= GuardianRules.FallDims && Npc.Anim != null) Npc.Anim.CrouchWeight = Mathf.Clamp01((_t - GuardianRules.FallDims) / GuardianRules.FallKneels);
            if (_fallStep == 2 && _t >= GuardianRules.FallDims + GuardianRules.FallKneels * 0.5f)
            {
                _fallStep = 3;
                PlaceSounds.Guardian(PlaceSounds.FallKneels, Family, Npc.ChestPosition);
                if (_look != null) _look.GoOut(3);
            }
            if (_fallStep == 3 && _t >= GuardianRules.FallDims + GuardianRules.FallKneels)
            {
                _fallStep = 4;
                _t = 0f;
                Vector3 chest = _from = Npc.ChestPosition, feet = Npc.transform.position;
                BattleFx.Shatter(Npc, Family, 1.6f, chest, Vector3.zero, ShatterTier.Full);
                PlaceSounds.Guardian(PlaceSounds.FallLight, Family, chest);
                BattleFx.Ring(Family, feet + Vector3.up * 0.1f, Vector3.up, 1f, 8f, 0.3f, 0.7f, true);
                if (_look != null)
                {
                    _look.Hide();
                    _wisp = _look.Wisp(chest);
                }
                Npc.RingRetire(false);
                if (Game.Cam != null) Game.Cam.Shake(0.7f);
                return;
            }
            if (_fallStep != 4) return;
            float u = Mathf.Clamp01(_t / GuardianRules.FallLight), ease = u * u * (3f - 2f * u);
            Vector3 goal = _hasShrine ? _shrine + Vector3.up * 1.2f : _from + Vector3.up * 5f;
            Vector3 at = Vector3.Lerp(_from, goal, ease) + Vector3.up * (Mathf.Sin(u * Mathf.PI) * 2.5f);
            if (_wisp != null) _wisp.position = at;
            _mote -= dt;
            if (_mote <= 0f)
            {
                _mote = 0.08f;
                BattleFx.Motes(Family, at, Vector3.down, 1.5f, 0.4f, 0.1f, 0.5f, 2);
            }
            if (u < 1f) return;
            BattleFx.Glint(goal, Family, 6f, 14f, 0.4f);
            BattleSounds.Play(BattleSounds.Clip.Loaded, Family, goal, 0.9f, 1f);
            Finish();
        }

        /// <summary>He is gone: Fell is raised once, the look and the body leave the world.</summary>
        private void Finish()
        {
            if (_stage == Stage.Gone) return;
            _stage = Stage.Gone;
            Unbind();
            if (_look != null) _look.Remove();
            _look = null;
            _wisp = null;
            if (Fell != null)
            {
                try { Fell(); }
                catch (Exception e) { Log.Exception("Guardian fell", e); }
            }
            if (Npc == null) return;
            if (!Npc.RingRetired) Npc.RingRetire(false);
            Destroy(Npc.gameObject, 0.5f);
        }

        /// <summary>The Well Warden takes another family: his dress, and through CrewTurn his moves and the crystal on his body.</summary>
        private void TurnTo(WarFamily f, bool loud)
        {
            _worn |= 1 << (int)Family;
            Family = f;
            try
            {
                if (CrewTurn != null) CrewTurn(Npc, f);
                else
                {
                    // Until the builder wires CrewTurn: at least his marks, signs and the wheel follow the new family.
                    if (_setFamily == null)
                    {
                        PropertyInfo prop = typeof(NpcController).GetProperty("CrewFamily", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                        _setFamily = prop != null ? prop.GetSetMethod(true) : null;
                    }
                    if (_setFamily != null) _setFamily.Invoke(Npc, new object[] { f });
                }
            }
            catch (Exception e) { Log.Exception("Guardian turns", e); }
            if (_look != null) _look.Turn(f);
            if (!loud) return;
            Vector3 feet = Npc.transform.position, chest = Npc.ChestPosition;
            BattleFx.Inward(f, chest, 3f, 14, 0.16f);
            BattleFx.Ring(f, feet + Vector3.up * 0.1f, Vector3.up, 0.8f, 6f, 0.3f, 0.6f, true);
            BattleSounds.Play(BattleSounds.Clip.Turn, f, chest, 1f, 1f);
        }
    }
}
