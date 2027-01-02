using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Anything the player can use with a key press (shops, ATMs, payphones, safehouse doors, mission contacts) or
    /// trigger by walking or driving into it (drive-in respray, mission markers).
    /// </summary>
    public sealed class Interactable : MonoBehaviour
    {
        public static readonly List<Interactable> All = new List<Interactable>();

        public string Prompt = "Press E to interact";
        public float Radius = 1.8f;
        public bool OnFoot = true;
        public bool InVehicle;
        /// <summary>Fires automatically when the player enters the radius (re-arms after leaving).</summary>
        public bool AutoTrigger;
        public Func<bool> Condition;
        public Func<string> DynamicPrompt;
        /// <summary>Why the prompt cannot be used right now, in a few words, or "" when that is nobody's business. Shown while the player stands in reach.</summary>
        public Func<string> Blocked;
        public Action Use;
        public float HeightTolerance = 2.5f;
        /// <summary>
        /// Which prompt wins when several are in range: the highest priority first, then the nearest. 0 for ordinary
        /// world prompts; QuestPriority for prompts a running quest puts down (they sit on top of rest points, care
        /// stations, gates and people, and the quest must get the press).
        /// </summary>
        public int Priority;
        /// <summary>The priority of prompts created by a quest step, the quest resume point and quest talk prompts.</summary>
        public const int QuestPriority = 10;

        /// <summary>Prompts of a Heartfall carry this or more: while one is fought, no door, guide or flag may take the button.</summary>
        public const int BattlePriority = 12;
        /// <summary>In a fight a held Y on a controller uses this before it makes the pet and him one (his pet's back, when the battle wants him up).</summary>
        public bool FirstInFight;
        private bool _inside;
        private float _cooldown;

        public static void ResetStatics()
        {
            All.Clear();
        }

        private void OnEnable()
        {
            if (!All.Contains(this)) All.Add(this);
        }

        private void OnDisable()
        {
            All.Remove(this);
        }

        private bool InReach(Vector3 playerPos, bool inVehicle)
        {
            if (!isActiveAndEnabled) return false;
            if (inVehicle && !InVehicle) return false;
            if (!inVehicle && !OnFoot) return false;
            if (Mathf.Abs(playerPos.y - transform.position.y) > HeightTolerance) return false;
            return MathUtil.FlatSqrDistance(playerPos, transform.position) <= Radius * Radius;
        }

        /// <summary>The reason a place in reach gives for being closed right now, or "" (only places that know one answer).</summary>
        public static string ReasonNear(Vector3 pos, bool inVehicle)
        {
            for (int i = 0; i < All.Count; i++)
            {
                Interactable it = All[i];
                if (it == null || it.Blocked == null || !it.InReach(pos, inVehicle)) continue;
                try
                {
                    string why = it.Blocked();
                    if (!string.IsNullOrEmpty(why)) return why;
                }
                catch (Exception e) { Log.Exception("Interactable reason " + it.name, e); it.Blocked = null; }
            }
            return "";
        }

        public bool Available(Vector3 playerPos, bool inVehicle)
        {
            if (!InReach(playerPos, inVehicle)) return false;
            if (Condition != null)
            {
                try { if (!Condition()) return false; }
                catch (Exception e) { Log.Exception("Interactable condition " + name, e); return false; }
            }
            return true;
        }

        public string CurrentPrompt
        {
            get
            {
                if (DynamicPrompt != null)
                {
                    try { return DynamicPrompt(); }
                    catch (Exception e) { Log.Exception("Interactable prompt " + name, e); }
                }
                return Prompt;
            }
        }

        public void Activate()
        {
            if (_cooldown > 0f || Use == null) return;
            _cooldown = 0.4f;
            try { Use(); }
            catch (Exception e) { Log.Exception("Interactable " + name, e); }
        }

        private bool _waitForLeave;

        /// <summary>A trigger made under the player's feet waits until the player has walked out of it once.</summary>
        public void WaitForLeave() { _waitForLeave = true; }

        private void Update()
        {
            if (_cooldown > 0f) _cooldown -= Time.unscaledDeltaTime;
            if (!AutoTrigger || Game.Player == null || !Game.IsPlaying) return;
            if (_waitForLeave)
            {
                if (InReach(Game.PlayerPosition, Game.Player.InVehicle)) return;
                _waitForLeave = false;
            }
            bool now = Available(Game.PlayerPosition, Game.Player.InVehicle);
            if (now && !_inside) Activate();
            _inside = now;
        }

        /// <summary>
        /// The key-press interactable the player would use: among the available ones in range, the highest Priority wins,
        /// then the nearest (the first one found keeps a tie). Null when none.
        /// </summary>
        public static Interactable Nearest(Vector3 pos, bool inVehicle)
        {
            Interactable best = null;
            float bd = float.MaxValue;
            int bp = int.MinValue;
            for (int i = 0; i < All.Count; i++)
            {
                Interactable it = All[i];
                if (it == null || it.AutoTrigger) continue;
                // In a Heartfall only the battle's own hands (an anchor, a fallen friend, the chest) and the pet's back ask for the button.
                if (it.Priority >= 0 && it.Priority < BattlePriority && HeartfallSystem.Running) continue;
                if (!it.Available(pos, inVehicle)) continue;
                float d = MathUtil.FlatSqrDistance(pos, it.transform.position);
                if (best != null && !InteractRules.Prefer(it.Priority, d, bp, bd)) continue;
                bd = d;
                bp = it.Priority;
                best = it;
            }
            return best;
        }

        public static Interactable Create(string name, Vector3 pos, float radius, string prompt, Action use, Transform parent)
        {
            GameObject go = new GameObject(name);
            go.transform.position = pos;
            if (parent != null) go.transform.SetParent(parent, true);
            Interactable it = go.AddComponent<Interactable>();
            it.Radius = radius;
            it.Prompt = prompt;
            it.Use = use;
            return it;
        }
    }

    /// <summary>The pure choice rule behind Interactable.Nearest (engine-free, tested offline).</summary>
    public static class InteractRules
    {
        /// <summary>
        /// True when a candidate (its priority and squared distance) beats the current best: a higher priority always
        /// wins, an equal priority wins only when strictly nearer, so the first of two equal candidates keeps the press.
        /// </summary>
        public static bool Prefer(int priority, float sqrDistance, int bestPriority, float bestSqrDistance)
        {
            if (priority != bestPriority) return priority > bestPriority;
            return sqrDistance < bestSqrDistance;
        }
    }

    /// <summary>A world marker: a hanging cut stone over a thin ring of light (the old cylinder of light with a bobbing chevron when the look is off).</summary>
    public sealed class WorldMarker : MonoBehaviour
    {
        private Transform _chevron;
        private Transform _ring;
        private float _phase;
        private bool _look;
        public Color Color;

        public static WorldMarker Create(Vector3 groundPos, Color color, float radius, Transform parent, bool chevron = true)
        {
            GameObject go = new GameObject("Marker");
            go.transform.position = groundPos;
            if (parent != null) go.transform.SetParent(parent, true);
            WorldMarker m = go.AddComponent<WorldMarker>();
            m.Color = color;
            // Fable F4 wayside: a hanging cut stone in the marker's colour and a thin ring of light on the ground (LookMarker).
            if (LookMarker.Build(go.transform, color, radius, chevron, out m._chevron, out m._ring))
            {
                m._look = true;
                return m;
            }
            // A light veil, not a wall: the player and the NPC inside must stay clearly visible.
            Color c = new Color(color.r, color.g, color.b, 0.18f);
            GameObject ring = Shapes.MeshObject("Glow", Shapes.CylinderMesh, new[] { Mats.Marker(c) }, go.transform, false);
            ring.transform.localPosition = new Vector3(0f, 0.6f, 0f);
            ring.transform.localScale = new Vector3(radius * 2f, 1.2f, radius * 2f);
            m._ring = ring.transform;
            if (chevron)
            {
                GameObject chev = Shapes.MeshObject("Chevron", Shapes.ChevronMesh, new[] { Mats.Marker(new Color(color.r, color.g, color.b, 0.85f)) }, go.transform, false);
                chev.transform.localPosition = new Vector3(0f, 2.4f, 0f);
                m._chevron = chev.transform;
            }
            return m;
        }

        /// <summary>In a breach no shop, door or practice marker stands in the picture.</summary>
        private void Quiet(bool quiet)
        {
            if (_ring != null && _ring.gameObject.activeSelf == quiet) _ring.gameObject.SetActive(!quiet);
            if (_chevron != null && _chevron.gameObject.activeSelf == quiet) _chevron.gameObject.SetActive(!quiet);
        }

        private void Update()
        {
            Quiet(HordeSystem.InBreach);
            if (HordeSystem.InBreach) return;
            _phase += Time.deltaTime;
            if (_look)
            {
                if (_chevron == null) return;
                // The stone turns slowly, grows with the distance so it is known from far, and is gone before it could cover the picture.
                Vector3 eye;
                float size = LookMarker.Eye(out eye) ? LookWaysideRules.MarkSize(Vector3.Distance(eye, _chevron.position)) : 1f;
                _chevron.localPosition = new Vector3(0f, LookMarker.Hang + Mathf.Sin(_phase * 1.3f) * 0.07f, 0f);
                _chevron.localRotation = Quaternion.Euler(0f, _phase * 40f, 0f);
                _chevron.localScale = new Vector3(size, size, size) * LookMarker.Length;
                return;
            }
            if (_chevron != null)
            {
                _chevron.localPosition = new Vector3(0f, 2.4f + Mathf.Sin(_phase * 2.2f) * 0.18f, 0f);
                _chevron.localRotation = Quaternion.Euler(0f, _phase * 90f, 0f);
            }
            if (_ring != null)
            {
                float s = 1f + Mathf.Sin(_phase * 3f) * 0.03f;
                _ring.localScale = new Vector3(_ring.localScale.x, 1.2f * s, _ring.localScale.z);
            }
        }
    }
}
