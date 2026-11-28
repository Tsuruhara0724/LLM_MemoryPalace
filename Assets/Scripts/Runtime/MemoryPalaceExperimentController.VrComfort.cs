using Oculus.Interaction;
using Oculus.Interaction.Locomotion;
using System.Collections.Generic;
using UnityEngine;

namespace MemPalaceLLM
{
    public sealed partial class MemoryPalaceExperimentController
    {
        private enum VrComfortVignetteMode
        {
            [InspectorName("Opaque Vignette (Original) / 黑色遮罩（原方案）")]
            OpaqueVignette = 0,
            [InspectorName("Blurred Vignette / 外围模糊＋黑边")]
            BlurredVignette = 1
        }

        [Header("VR Comfort Vignette")]
        [Tooltip("When assigned, this scene instance supplies the comfort vignette.")]
        [SerializeField]
        private TunnelingEffect metaComfortVignette;

        [Tooltip("Opaque keeps the original black mask unchanged. Blurred preserves the sharp center and softly blurs and darkens the periphery. Both activate only during joystick translation.")]
        [InspectorName("Vignette Mode")]
        [SerializeField]
        private VrComfortVignetteMode vrComfortVignetteMode = VrComfortVignetteMode.OpaqueVignette;

        [Tooltip("Blurred mode only: radius of the fully sharp center, relative to half the eye image height. Larger values preserve more clear vision.")]
        [InspectorName("Blur: Clear Radius")]
        [SerializeField, Range(0.2f, 0.85f)]
        private float vrPeripheralClearRadius = 0.5f;

        [Tooltip("Blurred mode only: soft transition from the sharp center to the blurred periphery.")]
        [InspectorName("Blur: Transition Width")]
        [SerializeField, Range(0.05f, 0.6f)]
        private float vrPeripheralTransitionWidth = 0.35f;

        [Tooltip("Blurred mode only: Gaussian blur radius in quarter-resolution pixels. Edge darkness is controlled separately.")]
        [InspectorName("Blur: Radius")]
        [SerializeField, Range(0.25f, 4f)]
        private float vrPeripheralBlurRadius = 1.75f;

        [Tooltip("Blurred mode only: black edge strength, using the same soft radial transition as the blur. 0 keeps the original scene colors; 1 makes the outer edge fully black. The sharp center is unaffected.")]
        [InspectorName("Blur: Edge Darkness / 黑边强度")]
        [SerializeField, Range(0f, 1f)]
        private float vrPeripheralDarkness = 1f;

        private VrPeripheralBlur vrPeripheralBlur;
        private readonly List<(Behaviour component, bool enabled)> suppressedMetaVignettes = new();

        private void AcquireExclusiveMetaVignette()
        {
            if (metaComfortVignette == null || metaCameraRig == null || suppressedMetaVignettes.Count > 0)
                return;

            foreach (var other in metaCameraRig.GetComponentsInChildren<TunnelingEffect>(true))
            {
                if (other == metaComfortVignette) continue;
                var originalRendererEnabled = other.enabled;
                // Suppress the SDK mask and its writers, not the Locomotor or controller input.
                foreach (var driver in other.GetComponents<Behaviour>())
                {
                    if (!(driver is LocomotionTunneling) && !(driver is WallPenetrationTunneling)) continue;
                    suppressedMetaVignettes.Add((driver, driver.enabled));
                    driver.enabled = false;
                }
                suppressedMetaVignettes.Add((other, originalRendererEnabled));
                other.enabled = false;
            }
        }

        private void ReleaseExclusiveMetaVignette()
        {
            // Restore renderers before their drivers so the SDK's OnEnable remains authoritative.
            for (var i = suppressedMetaVignettes.Count - 1; i >= 0; i--)
            {
                var state = suppressedMetaVignettes[i];
                if (state.component != null) state.component.enabled = state.enabled;
            }
            suppressedMetaVignettes.Clear();
        }

        private void UpdateMetaComfortVignette(bool isMoving)
        {
            vrComfortVignetteAlpha = isMoving
                ? Mathf.MoveTowards(vrComfortVignetteAlpha, VrComfortVignetteMaxAlpha,
                    Time.unscaledDeltaTime / Mathf.Max(0.001f, VrComfortVignetteFadeInSeconds))
                : 0f;
            metaComfortVignette.AlphaStrength = vrComfortVignetteAlpha;
            metaComfortVignette.gameObject.SetActive(isMoving);
        }

        private bool UpdateVrPeripheralBlur(bool isMoving)
        {
            if (vrComfortVignetteMode != VrComfortVignetteMode.BlurredVignette)
            {
                if (vrPeripheralBlur != null)
                {
                    vrPeripheralBlur.SetBlend(0f, vrPeripheralClearRadius, vrPeripheralTransitionWidth, vrPeripheralBlurRadius, vrPeripheralDarkness);
                    vrPeripheralBlur.enabled = false;
                }
                return false;
            }

            // The original canvas/texture remains intact, ready to switch back to.
            vrComfortVignetteGroup.alpha = 0f;
            vrComfortVignetteAlpha = isMoving
                ? Mathf.MoveTowards(vrComfortVignetteAlpha, VrComfortVignetteMaxAlpha,
                    Time.unscaledDeltaTime / Mathf.Max(0.001f, VrComfortVignetteFadeInSeconds))
                : 0f;

            if (runtimeCamera == null) return true;
            if (vrPeripheralBlur == null || vrPeripheralBlur.gameObject != runtimeCamera.gameObject)
            {
                ReleaseVrPeripheralBlur();
                vrPeripheralBlur = runtimeCamera.GetComponent<VrPeripheralBlur>();
                if (vrPeripheralBlur == null)
                    vrPeripheralBlur = runtimeCamera.gameObject.AddComponent<VrPeripheralBlur>();
            }
            vrPeripheralBlur.enabled = true;
            vrPeripheralBlur.SetBlend(vrComfortVignetteAlpha, vrPeripheralClearRadius, vrPeripheralTransitionWidth, vrPeripheralBlurRadius, vrPeripheralDarkness);
            return true;
        }

        // Meta's interaction rig runs its own stick locomotion (right-stick snap turn, left-stick slide, hand
        // micro-gesture turning) through its FirstPersonLocomotor. In standing mode the room is calibrated to
        // the physical floor, so any artificial turn or slide breaks that alignment. Our own stick code is
        // already off there (HandleVrLocomotion); these SDK interactor groups are switched off too and
        // restored when standing mode ends. Names are the Meta XR SDK 207 prefab names.
        private static readonly string[] MetaStickLocomotionGroupNames =
            { "LocomotionControllerInteractorGroup", "MicroGesturesLocomotionHandInteractorGroup" };
        private readonly List<(GameObject group, bool wasActive)> blockedMetaStickLocomotion = new();
        private readonly List<(Behaviour component, bool wasEnabled)> blockedMetaStickLocomotionComponents = new();
        private bool metaStickLocomotionBlocked;
        private Transform metaStickLocomotionRigRoot;

        private void UpdateMetaStickLocomotionGate()
        {
            SetMetaStickLocomotionBlocked(metaCameraRig != null ? metaCameraRig.transform : null,
                UsesFixedPhysicalRoom || UsesFormalPaperCards || FormalStudyEndPending);
        }

        private void SetMetaStickLocomotionBlocked(Transform rigRoot, bool blocked)
        {
            if (!blocked || metaStickLocomotionRigRoot != rigRoot)
            {
                foreach (var (group, wasActive) in blockedMetaStickLocomotion)
                    if (group != null) group.SetActive(wasActive);
                foreach (var (component, wasEnabled) in blockedMetaStickLocomotionComponents)
                    if (component != null) component.enabled = wasEnabled;
                blockedMetaStickLocomotion.Clear();
                blockedMetaStickLocomotionComponents.Clear();
                metaStickLocomotionBlocked = false;
                metaStickLocomotionRigRoot = null;
            }

            if (!blocked || rigRoot == null) return;
            if (!metaStickLocomotionBlocked)
            {
                foreach (var child in rigRoot.GetComponentsInChildren<Transform>(true))
                {
                    if (System.Array.IndexOf(MetaStickLocomotionGroupNames, child.name) < 0) continue;
                    blockedMetaStickLocomotion.Add((child.gameObject, child.gameObject.activeSelf));
                    foreach (var component in child.GetComponents<Behaviour>())
                    {
                        // ScrollLocomotionGate's ActiveStateTrackers run after this controller and can
                        // reactivate the GameObject. Keep the interactor and its event connection off
                        // even in that interval: the latter rejects locomotion while disabled. Leave
                        // ray/scroll gates, input references, tracking and FirstPersonLocomotor alone.
                        if (component is InteractorGroup || component is LocomotionEventsConnection)
                            blockedMetaStickLocomotionComponents.Add((component, component.enabled));
                    }
                }
                if (blockedMetaStickLocomotion.Count == 0) return; // Rig may still be initializing.
                metaStickLocomotionRigRoot = rigRoot;
                metaStickLocomotionBlocked = true;
            }

            // Reassert without overwriting the original states; restoration must work after many frames.
            foreach (var (component, _) in blockedMetaStickLocomotionComponents)
                if (component != null && component.enabled) component.enabled = false;
            foreach (var (group, _) in blockedMetaStickLocomotion)
                if (group != null && group.activeSelf) group.SetActive(false);
        }

        private void ReleaseVrPeripheralBlur()
        {
            if (vrPeripheralBlur == null) return;
            vrPeripheralBlur.SetBlend(0f, vrPeripheralClearRadius, vrPeripheralTransitionWidth, vrPeripheralBlurRadius, vrPeripheralDarkness);
            vrPeripheralBlur.enabled = false;
            Destroy(vrPeripheralBlur);
            vrPeripheralBlur = null;
        }
    }
}
