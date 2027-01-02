using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The one object that moves the Heartfall effects and the Heartfall sky along, once a frame, after everybody has moved.</summary>
    public sealed class HeartFxRunner : MonoBehaviour
    {
        private void LateUpdate()
        {
            HeartFx.Step(Time.deltaTime);
        }
    }
}
