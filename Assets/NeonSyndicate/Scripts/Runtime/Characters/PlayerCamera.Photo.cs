using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The camera's side of the photo mode: while time stands still, PhotoMode places the lens by hand.</summary>
    public sealed partial class PlayerCamera
    {
        /// <summary>Puts the camera at a place with this view angle, and focuses the lens on the subject.</summary>
        public void PlacePhoto(Vector3 at, Quaternion turn, float fov, Vector3 subject)
        {
            SetCinematic(at, subject, fov);
            transform.SetPositionAndRotation(at, turn);
            SetFov(fov);
            UpdateOptics();
        }
    }
}
