using System;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The Heartshard chest: a piece of the Titan's heart held by four shells on a foot of bone stone. It grows out of the ground,
    /// waits for a hand, and opens like a flower. Every fighter has one of their own.
    /// </summary>
    public sealed class HeartChest : MonoBehaviour
    {
        private const float GrowFor = 1.1f, OpenFor = 0.9f, OpensBy = 72f;
        private static readonly Color[] Wears = { new Color(0.45f, 0.7f, 1f), new Color(0.72f, 0.42f, 1f), new Color(1f, 0.72f, 0.25f), new Color(1f, 0.35f, 0.3f) };

        private readonly Transform[] _shell = new Transform[4];
        private Transform _heart;
        private Renderer _heartSkin;
        private Light _light;
        private Interactable _hand;
        private Action _opened;
        private Color _tint;
        private float _age, _open = -1f;
        /// <summary>An Echo's chest opens by itself at this time.</summary>
        public float OpensAt = -1f;
        public bool IsOpen { get { return _open >= 0f; } }

        internal static HeartChest Make(Transform parent, Vector3 at, float yaw, BattleFighter whose, Rarity best, Action opened)
        {
            GameObject go = new GameObject("Heartshard chest of " + whose.Name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            HeartChest c = go.AddComponent<HeartChest>();
            c._tint = whose.Mine ? Wears[Mathf.Clamp((int)best - (int)Rarity.Rare, 0, Wears.Length - 1)] : CrystalUi.Family(whose.Family);
            c._opened = opened;
            HeartParts.Make("heart_chest_foot", go.transform, "heart", c._tint, true);
            for (int i = 0; i < 4; i++)
            {
                GameObject s = HeartParts.Make("heart_chest_shell", go.transform, "heart", c._tint, true);
                s.transform.localPosition = Quaternion.Euler(0f, 90f * i, 0f) * new Vector3(0f, 0.22f, 0.56f);
                s.transform.localRotation = Quaternion.Euler(0f, 90f * i, 0f);
                c._shell[i] = s.transform;
            }
            GameObject h = HeartParts.Make("heart_chest_heart", go.transform, "heart", c._tint, false);
            c._heart = h.transform;
            c._heartSkin = h.GetComponent<Renderer>();
            GameObject l = new GameObject("Light");
            l.transform.SetParent(go.transform, false);
            l.transform.localPosition = Vector3.up * 1.1f;
            c._light = l.AddComponent<Light>();
            c._light.type = LightType.Point;
            c._light.range = 9f;
            c._light.color = c._tint;
            c._light.intensity = 0f;
            c._light.shadows = LightShadows.None;
            GameObject wall = new GameObject("Wall") { layer = Layers.World };
            wall.transform.SetParent(go.transform, false);
            BoxCollider box = wall.AddComponent<BoxCollider>();
            box.center = Vector3.up * 0.5f;
            box.size = new Vector3(1.3f, 1f, 1.3f);
            if (whose.Mine)
            {
                c._hand = Interactable.Create("Heartshard", at, 3.2f, "Press E to open the Heartshard", c.Open, go.transform);
                c._hand.Priority = 15;
            }
            go.transform.localScale = Vector3.one * 0.01f;
            BattleFx.Glint(at + Vector3.up, WarFamily.Glass, 9f, 30f, 0.8f);
            BattleSounds.Play(BattleSounds.Clip.Loaded, WarFamily.Glass, at, 1f, 0.7f);
            return c;
        }

        public void Open()
        {
            if (_open >= 0f) return;
            _open = 0f;
            if (_hand != null) Destroy(_hand.gameObject);
            Vector3 at = transform.position + Vector3.up * 0.9f;
            BattleFx.Glint(at, WarFamily.Glass, 14f, 60f, 1f);
            HeartFx.AnchorSong(transform.position, 2.3f);
            BattleSounds.Play(BattleSounds.Clip.ClashWin, WarFamily.Glass, at, 1f, 0.8f);
            if (_opened != null) _opened();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _age += dt;
            float g = Mathf.Clamp01(_age / GrowFor), up = 1f - Mathf.Pow(1f - g, 3f);
            transform.localScale = Vector3.one * Mathf.Max(0.01f, up * 1.15f);
            if (OpensAt > 0f && Time.time >= OpensAt) Open();
            float open = 0f;
            if (_open >= 0f)
            {
                _open += dt;
                float u = Mathf.Clamp01(_open / OpenFor);
                open = 1f - Mathf.Pow(1f - u, 3f) * (1f + 0.35f * Mathf.Sin(u * 9f));
            }
            for (int i = 0; i < 4; i++) if (_shell[i] != null) _shell[i].localRotation = Quaternion.Euler(0f, 90f * i, 0f) * Quaternion.Euler(OpensBy * open, 0f, 0f);
            float beat = HeartFxRules.Beat(_age * 0.9f);
            if (_heart != null)
            {
                _heart.localPosition = Vector3.up * (0.42f * open + 0.05f * Mathf.Sin(_age * 1.6f) * open);
                _heart.localRotation = Quaternion.Euler(0f, _age * 26f * open, 0f);
                _heart.localScale = Vector3.one * (1f + 0.05f * beat);
            }
            HeartParts.Glow(_heartSkin, _tint, 0.7f + 1.2f * beat + 2.2f * open);
            _light.intensity = (6f + 10f * beat + 30f * open) * up;
        }
    }
}
