using UnityEngine;

namespace Utility
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(1)]
    public sealed class FaceCamera : MonoBehaviour
    {
        private Camera targetCamera;

        public void SetCamera(Camera camera)
        {
            targetCamera = camera;
            UpdateFacing();
        }

        public void UpdateFacing()
        {
            if (targetCamera == null) targetCamera = Camera.main;
            if (targetCamera == null) return;

            // A world-space Canvas is viewed from its local negative Z side.
            var forward = transform.position - targetCamera.transform.position;
            if (forward.sqrMagnitude < 0.000001f)
            {
                return;
            }

            var direction = forward.normalized;
            var up = Vector3.up;
            if (Vector3.Cross(direction, up).sqrMagnitude < 0.000001f)
                up = transform.up;
            if (Vector3.Cross(direction, up).sqrMagnitude < 0.000001f)
                up = Vector3.forward;
            transform.rotation = Quaternion.LookRotation(forward, up);
        }

        private void LateUpdate() => UpdateFacing();
    }
}
