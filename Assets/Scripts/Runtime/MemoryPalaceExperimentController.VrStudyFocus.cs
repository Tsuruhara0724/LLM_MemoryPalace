using System;
using UnityEngine;

namespace MemPalaceLLM
{
    public sealed partial class MemoryPalaceExperimentController
    {
        private MnemonicItemData vrFocusedStudyItem;
        private Vector3 vrFocusedStudyPanelPosition;
        // Anchor of the other furniture overlapping or hiding the open card; null while it draws normally.
        private string vrStudyPanelBlockingAnchorId;
        private readonly Vector3[] vrStudyPanelCorners = new Vector3[4];
        private bool vrStudyTriggerWasHeld;
        private bool vrStudyPrimaryWasHeld;
        private bool vrStudyGripWasHeld;
        [Header("VR Furniture Learning Panel")]
        [Tooltip("Prefab view for the focused word/story card. Uses Resources/UI/VrStudyPanel when unassigned.")]
        [SerializeField] private VrStudyPanelView vrStudyPanelPrefab;

        private VrStudyPanelView vrStudyPanel;
        private GameObject vrFocusedStudyHud;
        // Preserve the existing pointer/highlight integration through the view's runtime adapters.
        private VrPanelButtonInteractable vrFocusedStudyReplay => vrStudyPanel != null ? vrStudyPanel.Replay : null;
        private VrPanelButtonInteractable vrFocusedStudyPronounce => vrStudyPanel != null ? vrStudyPanel.Pronounce : null;
        private VrPanelButtonInteractable vrFocusedStudyCapture => vrStudyPanel != null ? vrStudyPanel.Capture : null;
        private VrPanelButtonInteractable vrFocusedStudyNext => vrStudyPanel != null ? vrStudyPanel.Next : null;

        private bool UsesVrClickToStudy()
        {
            return stage == ExperimentStage.Study && enableVrStudyMode &&
                   (vrHeadTrackingActive || vrFocusedStudyItem != null) &&
                   ConditionUsesStoryNarration() && !allPhotoShowcaseActive;
        }

        private bool IsVrStudyFocusActive()
        {
            return UsesVrClickToStudy() && !studyAwaitingParticipantStart && vrFocusedStudyItem != null;
        }

        private bool IsVrStudyFocusItem(MnemonicItemData item)
        {
            return IsVrStudyFocusActive() && item != null &&
                   string.Equals(vrFocusedStudyItem.word, item.word, StringComparison.OrdinalIgnoreCase) &&
                   string.Equals(vrFocusedStudyItem.anchorId, item.anchorId, StringComparison.OrdinalIgnoreCase);
        }

        private bool IsVrStudyFurnitureEligible(MnemonicItemData item)
        {
            if (!UsesVrClickToStudy() || studyAwaitingParticipantStart || item == null || runtimeCamera == null ||
                currentItems == null || !currentItems.Contains(item) ||
                !studyItemRevealPoints.TryGetValue(item.word, out var revealPoint) ||
                !IsWithinStudyMarkerRevealDistance(item, revealPoint)) return false;

            if (InInitialStudy) return !ShowingInitialStudyPanel && item == GetCurrentVoiceRouteItem();
            if (InitialStudyTransitionPending || FormalStudyEndPending || UsesFormalPaperCards) return false;
            if (FormalStudyUsesFurniture)
                return CanInteractInFormalStudy && (voiceRoutePhase == VoiceRoutePhase.Complete || item == GetCurrentVoiceRouteItem());

            // Both required rounds follow the route order. Review and no-voice sessions remain free-choice.
            var routeItem = GetCurrentVoiceRouteItem();
            var routeRequiresTarget = enableVoiceGuidance && voiceRoutePhase != VoiceRoutePhase.Disabled &&
                                      voiceRoutePhase != VoiceRoutePhase.Complete && routeItem != null;
            return !routeRequiresTarget || string.Equals(routeItem.word, item.word, StringComparison.OrdinalIgnoreCase);
        }

        private bool TryEnterVrStudyFocus(MnemonicItemData item, string details)
        {
            if (IsVrStudyFocusActive()) return IsVrStudyFocusItem(item);
            if (!IsVrStudyFurnitureEligible(item)) return false;

            BeginVrStudyFocus(item, GetVrStudyPanelPosition(item), details);
            return true;
        }

        private void BeginVrStudyFocus(MnemonicItemData item, Vector3 position, string details)
        {
            vrFocusedStudyItem = item;
            vrFocusedStudyPanelPosition = position;
            ResetVrStudyPanelDrawOnTop();
            LogInteraction("vr_study_focus_enter", item.word, item.anchorId,
                details);
        }

        private Vector3 GetVrStudyPanelPosition(MnemonicItemData item)
        {
            // Open the card 0.5-1 m from the participant's head, on the line toward the furniture and
            // never past its near face, so it is readable without sitting in front of the eyes.
            const float nearestMeters = 0.5f;
            const float farthestMeters = 1f;
            const float furnitureGapMeters = 0.1f;
            var bounds = new Bounds(studyItemRevealPoints[item.word], Vector3.zero);
            if (studyFurnitureRoots.TryGetValue(item.anchorId, out var furniture) && furniture != null)
            {
                bounds.center = furniture.position;
                var hasBounds = false;
                foreach (var renderer in furniture.GetComponentsInChildren<Renderer>())
                {
                    if (!renderer.enabled || (studyFurnitureOutlineRoot != null &&
                        renderer.transform.IsChildOf(studyFurnitureOutlineRoot.transform))) continue;

                    if (hasBounds) bounds.Encapsulate(renderer.bounds);
                    else bounds = renderer.bounds;
                    hasBounds = true;
                }
            }

            var head = runtimeCamera.transform.position;
            var towardFurniture = Vector3.ProjectOnPlane(bounds.center - head, Vector3.up);
            if (towardFurniture.sqrMagnitude < 0.0001f)
                towardFurniture = Vector3.ProjectOnPlane(runtimeCamera.transform.forward, Vector3.up);
            if (towardFurniture.sqrMagnitude < 0.0001f) towardFurniture = Vector3.forward;
            towardFurniture.Normalize();

            // Horizontal distance from the head to the furniture's near face (0 when standing inside it).
            var headAtFurnitureHeight = new Vector3(head.x, bounds.center.y, head.z);
            var toNearFace = bounds.Contains(headAtFurnitureHeight) ? 0f
                : bounds.IntersectRay(new Ray(headAtFurnitureHeight, towardFurniture), out var faceDistance) ? faceDistance
                : Vector3.ProjectOnPlane(bounds.center - head, Vector3.up).magnitude;
            var panelDistance = Mathf.Clamp(toNearFace - furnitureGapMeters, nearestMeters, farthestMeters);
            var position = head + towardFurniture * panelDistance;
            // Sample eye height when opening; keep that world height while the card is open.
            position.y = head.y;
            return position;
        }

        private void EndVrStudyFocus(string reason)
        {
            var item = vrFocusedStudyItem;
            vrFocusedStudyItem = null;
            if (vrFocusedStudyHud != null) vrFocusedStudyHud.SetActive(false);
            if (item == null) return;
            if (IsPreparedStudy && vrFocusedStudyHud != null) vrFocusedStudyHud.SetActive(false);

            selectedStudyItem = null;
            vrFurnitureImageFocusVisible = false;
            vrFurnitureFocusModeActive = false;
            ResetStableStudyWordImageFocus();
            UpdateVrStudyWordImageHud(null, false);
            LogInteraction("vr_study_focus_exit", item.word, item.anchorId, reason);
        }

        private void ReadVrStudyClickEdges(ref bool trigger, ref bool primary, ref bool grip)
        {
            var triggerHeld = trigger;
            var primaryHeld = primary;
            var gripHeld = grip;
            trigger &= !vrStudyTriggerWasHeld;
            primary &= !vrStudyPrimaryWasHeld;
            grip &= !vrStudyGripWasHeld;
            vrStudyTriggerWasHeld = triggerHeld;
            vrStudyPrimaryWasHeld = primaryHeld;
            vrStudyGripWasHeld = gripHeld;
        }

        private enum VrPointerPress { None, Select, Capture, Next }

        private static VrPointerPress ResolveVrPointerPress(bool trigger, bool primary, bool grip, bool editorSelect)
        {
            // A simultaneous press performs only one action, never a capture and advance together.
            if (grip) return VrPointerPress.Capture;
            if (trigger) return VrPointerPress.Next;
            return primary || editorSelect ? VrPointerPress.Select : VrPointerPress.None;
        }

        private MnemonicItemData FindVrStudyFurniture(Ray ray, float maxDistance, out Vector3 hitPoint)
        {
            hitPoint = ray.GetPoint(maxDistance);
            if (!UsesVrClickToStudy() || IsVrStudyFocusActive() || UsesFormalPaperCards || FormalStudyEndPending) return null;
            var hits = Physics.RaycastAll(ray, maxDistance, ~0, QueryTriggerInteraction.Ignore);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var hit in hits)
            {
                var hitTransform = hit.collider.transform;
                if (hit.collider.GetComponentInParent<VrPanelButtonInteractable>() != null ||
                    hit.collider.GetComponentInParent<VrAudioProgressInteractable>() != null) continue;

                foreach (var pair in studyFurnitureRoots)
                {
                    if (pair.Value == null || (hitTransform != pair.Value && !hitTransform.IsChildOf(pair.Value))) continue;
                    hitPoint = hit.point;
                    foreach (var item in currentItems)
                    {
                        if (string.Equals(item.anchorId, pair.Key, StringComparison.OrdinalIgnoreCase) &&
                            IsVrStudyFurnitureEligible(item)) return item;
                    }
                    return null; // The nearest furniture occludes furniture behind it, even if unassigned.
                }
                // A wall/other solid object blocks selection; do not click through it.
                hitPoint = hit.point;
                return null;
            }
            return null;
        }

        private void UpdateVrClickStudyMarkers()
        {
            // Only the existing proximity/gaze highlight is automatic. No world word/image markers.
            foreach (var marker in studyItemTargets.Values)
                if (marker != null && marker.gameObject.activeSelf) marker.gameObject.SetActive(false);
            UpdateVrStudyWordImageHud(null, false);

            var routeItem = GetCurrentVoiceRouteItem();
            var routeIsActive = routeItem != null && (InInitialStudy ||
                (enableVoiceGuidance && voiceRoutePhase != VoiceRoutePhase.Disabled &&
                 voiceRoutePhase != VoiceRoutePhase.Complete));
            var item = IsVrStudyFocusActive() ? vrFocusedStudyItem :
                routeIsActive ? routeItem : ResolveVisibleStudyMarkerCandidate();
            if (!IsVrStudyFocusActive()) selectedStudyItem = null;
            var highlight = IsVrStudyFocusActive() ||
                            (item != null && IsVrStudyFurnitureEligible(item) &&
                             studyItemRevealPoints.TryGetValue(item.word, out var point) &&
                             IsLookingAtStudyRevealTarget(item, point));
            UpdateStudyFurnitureGazeHighlight(highlight ? item : null);
            vrFurnitureImageFocusVisible = IsVrStudyFocusActive();
        }

        private bool CanLeaveVrStudyFocus()
        {
            return !IsPreparedStudy && IsVrStudyFocusActive() && !isCapturingSnapshot &&
                   (!enableVoiceGuidance || voiceRoutePhase == VoiceRoutePhase.Disabled ||
                    voiceRoutePhase == VoiceRoutePhase.Complete || voiceRoutePhase == VoiceRoutePhase.Error ||
                    voiceRoutePhase == VoiceRoutePhase.WaitingForStoryAdvance);
        }

        private void ContinueFromVrStudyFocus()
        {
            if (InFormalStudy)
            {
                if (CanInteractInFormalStudy && !isCapturingSnapshot) CloseFormalStudyPanel();
                return;
            }
            if (!CanLeaveVrStudyFocus()) return;
            if (voiceRoutePhase == VoiceRoutePhase.WaitingForStoryAdvance &&
                IsVrStudyFocusItem(GetCurrentVoiceRouteItem()))
            {
                AdvanceVoiceRouteAfterStorySegment(true);
                return;
            }
            EndVrStudyFocus("Participant returned to the room from review/no-voice/error mode.");
        }

        private void ReplayVrStudyFocusVoice()
        {
            if (!IsVrStudyFocusActive() || !enableVoiceGuidance || debugSkipVoiceAudioForCurrentStudy) return;
            if (voiceRoutePhase == VoiceRoutePhase.Complete || voiceRoutePhase == VoiceRoutePhase.Disabled ||
                voiceRoutePhase == VoiceRoutePhase.Error)
            {
                // In review replay the clicked word, rather than restarting at furniture one.
                voiceRouteIndex = currentItems.IndexOf(vrFocusedStudyItem);
                SpeakCurrentWordPronunciation(false);
                return;
            }
            ReplayCurrentVoiceStep();
        }

        private void EnsureVrStudyFocusHud()
        {
            if (vrFocusedStudyHud != null || runtimeCamera == null) return;
            var prefab = vrStudyPanelPrefab != null
                ? vrStudyPanelPrefab
                : Resources.Load<VrStudyPanelView>("UI/VrStudyPanel");
            if (prefab == null)
            {
                Debug.LogError("Missing furniture learning panel prefab: Resources/UI/VrStudyPanel.");
                return;
            }
            vrStudyPanel = Instantiate(prefab);
            vrFocusedStudyHud = vrStudyPanel.gameObject;
            vrFocusedStudyHud.name = "VRFocusedStudyHUD";
            vrFocusedStudyHud.SetActive(false);
            vrStudyPanel.Initialize(runtimeCamera, HandleVrPanelButtonPress);
        }

        private void UpdateVrStudyFocusHud()
        {
            var visible = IsVrStudyFocusActive() && vrHeadTrackingActive && !PhysicalRoomHolding && runtimeCamera != null;
            if (!visible)
            {
                if (vrFocusedStudyHud != null) vrFocusedStudyHud.SetActive(false);
                return;
            }
            EnsureVrStudyFocusHud();
            if (vrStudyPanel == null) return;
            vrStudyPanel.PlaceAt(vrFocusedStudyPanelPosition, runtimeCamera.transform.position);
            if (vrStudyHudRoot != null) vrStudyHudRoot.SetActive(false);
            vrFocusedStudyHud.SetActive(true);
            var item = vrFocusedStudyItem;
            if (!UsesFormalPaperCards) UpdateVrStudyPanelDrawOnTop(item);
            if (InFormalStudy)
            {
                var full = condition != ExperimentCondition.StudyA;
                vrStudyPanel.SetContent(item.word, item.meaning, full ? ResolveVoiceStorySegment(item) : string.Empty,
                    full ? GetStudyWordImageTexture(item) : null, GetFormalCardStatus(item));
                vrStudyPanel.SetFormalPresentation(full,
                    GetCurrentVoiceRouteItem() == item ? "Next furniture" : "Back to room", !isCapturingSnapshot,
                    !full && CanInteractInFormalStudy && HasLocalStudyWordPronunciation(item));
                return;
            }
            if (ShowingInitialStudyPanel)
            {
                vrStudyPanel.SetContent(item.word, item.meaning, ResolveVoiceStorySegment(item),
                    GetStudyWordImageTexture(item), $"Initial Study  |  {Mathf.CeilToInt(initialStudyPanelRemaining)} s");
                vrStudyPanel.HideControls();
                return;
            }

            var canLeave = CanLeaveVrStudyFocus();
            var advanceRoute = voiceRoutePhase == VoiceRoutePhase.WaitingForStoryAdvance;
            var hasSnapshot = HasSavedSnapshot(item);
            var status = voiceRoutePhase == VoiceRoutePhase.Error
                ? "Audio unavailable. Use A to replay or return to the room."
                : canLeave && advanceRoute
                    ? (hasSnapshot ? "View saved. Trigger: Next. A: select a button." : "Grip: capture. Trigger: Next. A: select a button.")
                    : canLeave ? "Grip: capture. Use A to go back to the room."
                    : "Listen to the word and story. Grip: capture. A: select a button.";
            vrStudyPanel.SetContent(item.word, item.meaning + "  ·  " + item.anchorLabel,
                ResolveVoiceStorySegment(item), GetStudyWordImageTexture(item), status);
            vrStudyPanel.SetControls(enableVoiceGuidance && !debugSkipVoiceAudioForCurrentStudy,
                CanPlayStudyWordPronunciation(item), isCapturingSnapshot, canLeave, hasSnapshot, advanceRoute);
        }

        // Marker stored in vrStudyPanelBlockingAnchorId while the card is on top only because the viewer is close.
        private const string VrStudyPanelViewerCloseKey = "(viewer within 0.5 m)";

        private void UpdateVrStudyPanelDrawOnTop(MnemonicItemData item)
        {
            var blocker = FindFurnitureObscuringVrStudyPanel(item, out var reason);
            // Within 0.5 m nearby geometry can cut into the card while it fades, so it also draws on top
            // then. The fade (hidden by 0.35 m) is unchanged.
            var viewerClose = vrStudyPanel.ViewerDistance < VrStudyPanelView.FadeStartMeters;
            var state = blocker ?? (viewerClose ? VrStudyPanelViewerCloseKey : null);
            if (string.Equals(state, vrStudyPanelBlockingAnchorId, StringComparison.OrdinalIgnoreCase)) return;
            vrStudyPanelBlockingAnchorId = state;
            vrStudyPanel.SetDrawOnTop(state != null);
            LogInteraction(state != null ? "vr_study_panel_draw_on_top" : "vr_study_panel_draw_normal",
                item.word, item.anchorId,
                blocker != null ? "Card " + reason + " by furniture " + blocker + "; drawn over the room."
                : viewerClose ? "Viewer within 0.5 m of the card; drawn over the room."
                : "No other furniture overlaps or hides the card and the viewer is not within 0.5 m; depth-tested drawing restored.");
        }

        private void ResetVrStudyPanelDrawOnTop()
        {
            vrStudyPanelBlockingAnchorId = null;
            if (vrStudyPanel != null) vrStudyPanel.SetDrawOnTop(false);
        }

        /// <summary>
        /// Anchor ID of another furniture piece that overlaps the open card or sits between the head and
        /// it, or null. Walls, the clicked furniture and UI colliders do not count.
        /// </summary>
        private string FindFurnitureObscuringVrStudyPanel(MnemonicItemData item, out string reason)
        {
            reason = null;
            if (vrStudyPanel == null || runtimeCamera == null || item == null ||
                !vrStudyPanel.TryGetWorldCorners(vrStudyPanelCorners)) return null;

            var c = vrStudyPanelCorners; // bottom-left, top-left, top-right, bottom-right
            var center = (c[0] + c[2]) * 0.5f;
            var halfExtents = new Vector3((c[3] - c[0]).magnitude * 0.5f, (c[1] - c[0]).magnitude * 0.5f, 0.005f);
            foreach (var collider in Physics.OverlapBox(center, halfExtents, vrStudyPanel.transform.rotation,
                         ~0, QueryTriggerInteraction.Ignore))
            {
                var anchorId = FindOtherStudyFurnitureAnchor(collider, item);
                if (anchorId == null) continue;
                reason = "overlapped";
                return anchorId;
            }

            var head = runtimeCamera.transform.position;
            var targets = new[] { center, c[0], c[1], c[2], c[3] };
            foreach (var target in targets)
            {
                var toTarget = target - head;
                var distance = toTarget.magnitude;
                if (distance < 0.0001f) continue;
                foreach (var hit in Physics.RaycastAll(head, toTarget / distance, distance, ~0,
                             QueryTriggerInteraction.Ignore))
                {
                    var anchorId = FindOtherStudyFurnitureAnchor(hit.collider, item);
                    if (anchorId == null) continue;
                    reason = "hidden";
                    return anchorId;
                }
            }
            return null;
        }

        private string FindOtherStudyFurnitureAnchor(Collider collider, MnemonicItemData item)
        {
            if (collider == null || collider.GetComponentInParent<VrPanelButtonInteractable>() != null ||
                collider.GetComponentInParent<VrAudioProgressInteractable>() != null) return null;
            var hitTransform = collider.transform;
            foreach (var pair in studyFurnitureRoots)
            {
                if (pair.Value == null || (hitTransform != pair.Value && !hitTransform.IsChildOf(pair.Value))) continue;
                return string.Equals(pair.Key, item.anchorId, StringComparison.OrdinalIgnoreCase) ? null : pair.Key;
            }
            return null; // Walls and other non-furniture colliders keep normal depth.
        }

        private void ClearVrStudyFocusRuntime()
        {
            if (ShowingInitialStudyPanel)
            {
                voiceRoutePhase = VoiceRoutePhase.WaitingForTargetView;
                initialStudyLastVisibleAt = -1f;
            }
            EndVrStudyFocus("VR study runtime cleared.");
            vrStudyPanelBlockingAnchorId = null;
            vrStudyTriggerWasHeld = vrStudyPrimaryWasHeld = vrStudyGripWasHeld = false;
            if (vrFocusedStudyHud != null) Destroy(vrFocusedStudyHud);
            vrFocusedStudyHud = null;
            vrStudyPanel = null;
        }
    }
}
