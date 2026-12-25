using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>Malik's own light underground: his crystals brighten the few steps around him, so a dark tunnel is never black.</summary>
    public sealed partial class UnderheartWorld
    {
        private Light _ownLight;

        /// <summary>Keeps the light beside him while he is below the street, and puts it out above.</summary>
        private void OwnLightTick(bool below)
        {
            PlayerController p = Game.Player;
            if (_ownLight == null)
            {
                if (!below || p == null || !LookMats.On) return;
                GameObject go = new GameObject("Underheart own light");
                go.transform.SetParent(p.transform, false);
                // Beside and above him: closer than an arm's length it would burn his coat white.
                go.transform.localPosition = new Vector3(1.1f, 2.7f, 1.2f);
                _ownLight = go.AddComponent<Light>();
                _ownLight.type = LightType.Point;
                _ownLight.color = new Color(0.86f, 0.82f, 1f);
                _ownLight.range = 13f;
                _ownLight.intensity = 0f;
                _ownLight.shadows = LightShadows.None;
            }
            bool on = below && LookMats.On;
            float want = on ? 3.2f : 0f;
            // Right under a sign it would burn the letters white: the nearer the board, the weaker the light.
            if (on && _builder != null)
            {
                float d = _builder.SignDistance(_ownLight.transform.position);
                want = Mathf.Min(want, 0.45f * d * d);
            }
            _ownLight.intensity = Mathf.MoveTowards(_ownLight.intensity, want, Time.unscaledDeltaTime * (want < _ownLight.intensity ? 14f : 2.4f));
            bool shown = _ownLight.intensity > 0.01f;
            if (_ownLight.enabled != shown) _ownLight.enabled = shown;
        }
    }
}
