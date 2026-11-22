using UnityEngine;

namespace Utility
{
    /// <summary>
    /// Locks a general VR panel to a tracked controller (VR-03). Position and rotation are fixed in the
    /// controller's local space, so moving or turning the hand carries the panel and turning the head
    /// does not. Replaces FloatNearHand (head-yaw offset) and FaceCamera (turn toward the viewer).
    /// The values below apply every frame, so they can be tuned live in Play Mode; copy the result to
    /// the controller's vrGeneralUiHandOffset / vrGeneralUiHandRotation to keep it.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AnchorAtHand : MonoBehaviour
    {
        [Tooltip("Panel position in the controller's space (x right, y up, z forward), in meters. Includes any per-panel extra height.")]
        [SerializeField] private Vector3 localOffset;
        [Tooltip("Panel rotation relative to the controller. Positive X tilts the panel's face up toward the eyes when the controller points forward.")]
        [SerializeField] private Vector3 localEulerAngles;

        public Transform Hand => transform.parent;
        public Vector3 LocalOffset => localOffset;
        public Quaternion LocalRotation => Quaternion.Euler(localEulerAngles);

        /// <param name="hand">Tracked controller anchor; the panel becomes its child and shares its tracking visibility.</param>
        /// <param name="offset">Panel position in the controller's space (x right, y up, z forward), in meters.</param>
        /// <param name="eulerAngles">Panel rotation relative to the controller. A world-space canvas is read from its -Z side.</param>
        public void Attach(Transform hand, Vector3 offset, Vector3 eulerAngles)
        {
            localOffset = offset;
            localEulerAngles = eulerAngles;
            transform.SetParent(hand, false);
            Apply();
        }

        /// <summary>Reapply the hand-locked pose (also undoes any other script moving the panel).</summary>
        public void Apply()
        {
            if (transform.parent == null) return;
            transform.localPosition = localOffset;
            transform.localRotation = LocalRotation;
        }

        private void LateUpdate() => Apply();
    }
}
