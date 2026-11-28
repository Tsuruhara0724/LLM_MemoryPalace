using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MemPalaceLLM
{
    public sealed partial class MemoryPalaceExperimentController
    {
        private const float FormalPaperReachMeters = 1.5f;
        private const float FormalPaperVerticalRange = 0.45f;
        private const float FormalPaperThrowThreshold = 0.7f;
        private const float FormalPaperMaxThrowSpeed = 4f;
        private const float FormalPaperFlightSeconds = 0.4f;
        private readonly Dictionary<RectTransform, Coroutine> formalPaperFlights = new();
        private VrPanelButtonInteractable heldFormalPaper;
        private Vector3 formalPaperStation;
        private Vector3 formalPaperLastHandPosition;
        private Vector3 formalPaperThrowVelocity;
        private float formalPaperLastHandSampleAt;
        private Vector3 formalPaperGrabOffset;
        private Ray formalPaperGrabRay;
        private float formalPaperGrabDepth;

        private void EnsureFormalPaperBoard()
        {
            if (formalPaperBoard != null || vrWorldUiRoot == null || runtimeCamera == null) return;

            formalPaperBoard = new GameObject("FormalStudyPaperCards", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            var rect = (RectTransform)formalPaperBoard.transform;
            // Keep settled cards in the room's frame if the headset UI is rebuilt.
            rect.SetParent(transform, false);
            rect.sizeDelta = new Vector2(580f, 400f);
            var eye = runtimeCamera.transform;
            formalPaperStation = eye.position;
            var forward = Vector3.ProjectOnPlane(eye.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
            rect.SetPositionAndRotation(eye.position + forward * 1.35f, Quaternion.LookRotation(forward, Vector3.up));
            rect.localScale = Vector3.one * 0.0019f;
            var canvas = formalPaperBoard.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = runtimeCamera;
            canvas.sortingOrder = 1100;
            formalPaperBoard.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 3f;

            var ink = new Color(0.12f, 0.14f, 0.16f);
            for (var i = 0; i < currentItems.Count; i++)
            {
                var item = currentItems[i];
                var paper = CreateVrPanelButton(rect, $"Paper_{i + 1}", string.Empty,
                    new Rect(15 + (i % 4) * 140, -15 - (i / 4) * 190, 130, 175),
                    VrPanelButtonAction.GrabFormalPaper);
                paper.OptionWord = item.word;
                paper.Background.color = PaperColor;
                paper.Label.gameObject.SetActive(false);

                var word = CreateVrPanelText(paper.transform, "Spanish", 15, new Rect(9, -8, 112, 18), ink);
                word.fontStyle = FontStyle.Bold;
                SetPaperText(word, item.word, 8);
                SetPaperText(CreateVrPanelText(paper.transform, "English", 12, new Rect(9, -29, 63, 16), ink),
                    item.meaning, 7);
                var pronounce = CreateVrPanelButton(paper.transform, "PlayWord", "Play word",
                    new Rect(75, -28, 46, 18), VrPanelButtonAction.PronounceWord);
                // The button must win the same raycast against the sheet's grab collider.
                pronounce.transform.localPosition += Vector3.back;
                pronounce.Label.fontSize = 9;
                pronounce.Label.rectTransform.offsetMin = new Vector2(2f, 1f);
                pronounce.Label.rectTransform.offsetMax = new Vector2(-2f, -1f);
                pronounce.Enabled = HasLocalStudyWordPronunciation(item);
                var texture = GetStudyWordImageTexture(item);
                if (texture != null)
                {
                    var scale = Mathf.Min(110f / texture.width, 54f / texture.height);
                    var width = texture.width * scale;
                    var height = texture.height * scale;
                    var image = CreateVrPanelImage(paper.transform, "Picture", new Rect((130f - width) / 2f,
                        -48f - (54f - height) / 2f, width, height), Color.white);
                    image.texture = texture;
                }
                SetPaperText(CreateVrPanelText(paper.transform, "Story", 10, new Rect(9, -108, 112, 60), ink),
                    ResolveVoiceStorySegment(item), 4);
            }
            Physics.SyncTransforms();
        }

        private static void SetPaperText(Text label, string value, int minSize)
        {
            label.text = value;
            label.resizeTextMinSize = minSize;
            label.resizeTextMaxSize = label.fontSize;
            label.resizeTextForBestFit = true;
        }

        private void UpdateFormalPaperDrag(Ray ray, VrPanelButtonInteractable pointedPaper,
            Vector3 hitPoint, bool hasControllerRay, bool gripHeld, bool gripPressed)
        {
            if (!CanInteractInFormalStudy || !UsesFormalPaperCards || !hasControllerRay)
            {
                ReleaseFormalPaper(false);
                return;
            }
            if (!gripHeld)
            {
                if (heldFormalPaper != null) SampleFormalPaperHandVelocity(ray.origin);
                ReleaseFormalPaper(true);
                return;
            }

            if (heldFormalPaper == null)
            {
                if (pointedPaper?.Action == VrPanelButtonAction.PronounceWord)
                    pointedPaper = GetPaperForPronunciationButton(pointedPaper);
                if (!gripPressed || formalPaperBoard == null || pointedPaper == null ||
                    pointedPaper.Action != VrPanelButtonAction.GrabFormalPaper ||
                    !pointedPaper.transform.IsChildOf(formalPaperBoard.transform)) return;
                var item = FindItemByWord(pointedPaper.OptionWord);
                if (item == null) return;

                heldFormalPaper = pointedPaper;
                var rect = (RectTransform)heldFormalPaper.transform;
                if (formalPaperFlights.Remove(rect, out var flight)) StopCoroutine(flight);
                // The shared Canvas paints siblings in order, so the held card must draw last.
                rect.SetAsLastSibling();
                formalPaperGrabRay = ray;
                formalPaperGrabDepth = Vector3.Dot(hitPoint - ray.origin, ray.direction);
                formalPaperGrabOffset = rect.TransformPoint(rect.rect.center) - hitPoint;
                formalPaperLastHandPosition = ray.origin;
                formalPaperLastHandSampleAt = Time.unscaledTime;
                formalPaperThrowVelocity = Vector3.zero;
                viewedWords.Add(item.word);
                PlayFormalStudyStory(item);
                LogInteraction("formal_study_paper_grabbed", item.word, string.Empty, string.Empty);
                return;
            }

            var paper = (RectTransform)heldFormalPaper.transform;
            // Pulling the hand toward the body also shortens the ray, so a distant
            // paper can be brought to reading distance with a natural arm motion.
            var pull = Vector3.Dot(ray.origin - formalPaperGrabRay.origin, formalPaperGrabRay.direction);
            var distance = Mathf.Clamp(formalPaperGrabDepth + pull * 2.8f, 0.35f, VrPointerDistance);
            var center = ray.GetPoint(distance) + formalPaperGrabOffset;
            var eye = runtimeCamera.transform.position;
            var forward = runtimeCamera.transform.forward;
            var clearance = Vector3.Dot(center - eye, forward);
            if (clearance < 0.32f) center += forward * (0.32f - clearance);
            PlaceFormalPaper(paper, ClampFormalPaperCenter(center), eye);
            SampleFormalPaperHandVelocity(ray.origin);
            Physics.SyncTransforms();
        }

        private void SampleFormalPaperHandVelocity(Vector3 handPosition)
        {
            var now = Time.unscaledTime;
            var elapsed = now - formalPaperLastHandSampleAt;
            if (elapsed <= 0f) return;
            var velocity = Vector3.ClampMagnitude((handPosition - formalPaperLastHandPosition) / elapsed,
                FormalPaperMaxThrowSpeed);
            formalPaperThrowVelocity = elapsed <= 0.1f
                ? Vector3.Lerp(formalPaperThrowVelocity, velocity, 1f - Mathf.Exp(-elapsed / 0.035f))
                : Vector3.zero;
            formalPaperLastHandPosition = handPosition;
            formalPaperLastHandSampleAt = now;
        }

        private Vector3 ClampFormalPaperCenter(Vector3 center)
        {
            var offset = center - formalPaperStation;
            var horizontal = Vector3.ClampMagnitude(new Vector3(offset.x, 0f, offset.z), FormalPaperReachMeters);
            return formalPaperStation + horizontal + Vector3.up * Mathf.Clamp(offset.y, -FormalPaperVerticalRange, FormalPaperVerticalRange);
        }

        private static void PlaceFormalPaper(RectTransform paper, Vector3 center, Vector3 eye)
        {
            var away = center - eye;
            if (Vector3.ProjectOnPlane(away, Vector3.up).sqrMagnitude > 0.001f)
                paper.rotation = Quaternion.LookRotation(away, Vector3.up);
            paper.position += center - paper.TransformPoint(paper.rect.center);
        }

        private void ReleaseFormalPaper(bool allowThrow)
        {
            if (heldFormalPaper == null) return;
            var paper = heldFormalPaper;
            var rect = (RectTransform)paper.transform;
            heldFormalPaper = null;
            textToSpeech?.Stop();

            var speed = formalPaperThrowVelocity.magnitude;
            var thrown = allowThrow && speed >= FormalPaperThrowThreshold;
            if (thrown)
            {
                var center = rect.TransformPoint(rect.rect.center);
                var destination = ClampFormalPaperCenter(center + formalPaperThrowVelocity * (FormalPaperFlightSeconds * 0.5f));
                formalPaperFlights[rect] = StartCoroutine(FlyFormalPaper(rect, center, destination));
            }
            LogInteraction(thrown ? "formal_study_paper_thrown" : "formal_study_paper_released",
                paper.OptionWord, string.Empty, string.Empty);
        }

        private IEnumerator FlyFormalPaper(RectTransform paper, Vector3 start, Vector3 destination)
        {
            var startedAt = Time.unscaledTime;
            float progress;
            do
            {
                yield return null;
                if (paper == null) break;
                progress = Mathf.Clamp01((Time.unscaledTime - startedAt) / FormalPaperFlightSeconds);
                var remaining = 1f - progress;
                PlaceFormalPaper(paper, Vector3.Lerp(start, destination, 1f - remaining * remaining), formalPaperStation);
                Physics.SyncTransforms();
            } while (progress < 1f);
            formalPaperFlights.Remove(paper);
        }

        private void SuspendFormalPaperInteraction()
        {
            if (formalPaperBoard == null) return;
            if (heldFormalPaper != null) ReleaseFormalPaper(false);
            else if (formalPaperBoard.activeSelf) textToSpeech?.Stop();
            foreach (var flight in formalPaperFlights.Values) StopCoroutine(flight);
            formalPaperFlights.Clear();
            formalPaperBoard.SetActive(false);
        }

        private void UpdateFormalPaperBoardVisibility()
        {
            if (formalPaperBoard == null) return;
            var visible = UsesFormalPaperCards && !PhysicalRoomHolding && vrHeadTrackingActive;
            if (!visible) SuspendFormalPaperInteraction();
            else if (!formalPaperBoard.activeSelf)
            {
                formalPaperBoard.GetComponent<Canvas>().worldCamera = runtimeCamera;
                formalPaperBoard.SetActive(true);
            }
        }

        private void UpdateFormalPaperHover(VrPanelButtonInteractable hovered)
        {
            if (formalPaperBoard == null || !formalPaperBoard.activeInHierarchy) return;
            var hoveredPaper = GetPaperForPronunciationButton(hovered) ?? hovered;
            foreach (Transform child in formalPaperBoard.transform)
            {
                var paper = child.GetComponent<VrPanelButtonInteractable>();
                paper.Background.color = paper == heldFormalPaper || (heldFormalPaper == null && paper == hoveredPaper)
                    ? Color.white : PaperColor;
                var pronounce = child.Find("PlayWord").GetComponent<VrPanelButtonInteractable>();
                UpdateVrPanelButtonVisual(pronounce, pronounce == hovered);
            }
        }

        private VrPanelButtonInteractable GetPaperForPronunciationButton(VrPanelButtonInteractable button)
        {
            if (button?.Action != VrPanelButtonAction.PronounceWord || formalPaperBoard == null) return null;
            var paper = button.transform.parent;
            return paper != null && paper.parent == formalPaperBoard.transform
                ? paper.GetComponent<VrPanelButtonInteractable>() : null;
        }
    }
}
