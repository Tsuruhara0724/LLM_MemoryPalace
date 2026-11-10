using UnityEngine;

namespace Utility
{
    [DisallowMultipleComponent]
    public sealed class FloatNearHand : MonoBehaviour
    {
        private Camera targetCamera;
        private Vector3 positionOffset;
        private Vector3 horizontalForward = Vector3.forward;

        public void Attach(Transform trackedHand, Camera camera, Vector3 offset)
        {
            targetCamera = camera;
            positionOffset = offset;
            // Inherit tracking visibility without rotating the offset with the grip.
            transform.SetParent(trackedHand, false);
            UpdatePosition();
        }

        public void UpdatePosition()
        {
            if (targetCamera == null || transform.parent == null) return;

            var projectedForward = Vector3.ProjectOnPlane(targetCamera.transform.forward, Vector3.up);
            if (projectedForward.sqrMagnitude > 0.000001f)
                horizontalForward = projectedForward.normalized;

            var horizontalRight = Vector3.Cross(Vector3.up, horizontalForward);
            transform.position = transform.parent.position +
                                 horizontalRight * positionOffset.x +
                                 Vector3.up * positionOffset.y +
                                 horizontalForward * positionOffset.z;
        }

        private void LateUpdate() => UpdatePosition();
    }
}
