using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MemPalaceLLM
{
    /// <summary>Research hit testing, independent of word assignment and interaction eligibility.</summary>
    public sealed class FurnitureGazeRaycaster
    {
        private readonly Dictionary<Collider, string> furniture = new();
        private readonly List<Graphic> graphics = new();
        private readonly PhysicsScene physicsScene;
        private RaycastHit[] hits = new RaycastHit[32];

        public FurnitureGazeRaycaster() : this(Physics.defaultPhysicsScene) { }
        public FurnitureGazeRaycaster(PhysicsScene scene) { physicsScene = scene; }

        public void Register(IEnumerable<KeyValuePair<string, Transform>> roots)
        {
            furniture.Clear();
            foreach (var pair in roots)
            {
                if (pair.Value == null || string.IsNullOrWhiteSpace(pair.Key)) continue;
                foreach (var collider in pair.Value.GetComponentsInChildren<Collider>(true))
                    furniture[collider] = pair.Key;
            }
        }

        public string FindTarget(Ray ray, float maxDistance, Transform ignoreRoot, out Vector3 hitPoint)
        {
            int count;
            // NonAlloc results are unordered. Grow/retry a saturated buffer rather than
            // accidentally selecting furniture through an omitted nearer wall.
            while ((count = physicsScene.Raycast(ray.origin, ray.direction, hits, maxDistance,
                       Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide)) == hits.Length)
                Array.Resize(ref hits, hits.Length * 2);

            var nearest = maxDistance;
            string target = null;
            hitPoint = ray.GetPoint(maxDistance);
            for (var i = 0; i < count; i++)
            {
                var hit = hits[i];
                var collider = hit.collider;
                if (collider == null || hit.distance > nearest) continue;
                if (ignoreRoot != null && collider.transform.IsChildOf(ignoreRoot)) continue;
                // UI rectangles are tested against their current transforms below. Button
                // colliders can be stale, invisible, or larger than their rendered graphics.
                if (collider.GetComponentInParent<Canvas>() != null) continue;
                furniture.TryGetValue(collider, out var anchorId);
                if (collider.isTrigger && anchorId == null) continue;
                nearest = hit.distance;
                hitPoint = hit.point;
                target = anchorId;
            }
            return target;
        }

        public bool IsUiBlocking(Ray ray, float distance, Transform root, Camera viewCamera)
        {
            if (root == null || !root.gameObject.activeInHierarchy) return false;
            root.GetComponentsInChildren(false, graphics);
            foreach (var graphic in graphics)
            {
                var canvas = graphic.canvas;
                if (!graphic.isActiveAndEnabled || canvas == null || !canvas.isActiveAndEnabled ||
                    graphic.color.a * graphic.canvasRenderer.GetInheritedAlpha() <= 0.01f) continue;
                if (canvas.renderMode == RenderMode.ScreenSpaceOverlay)
                {
                    if (viewCamera != null && RectTransformUtility.RectangleContainsScreenPoint(
                            graphic.rectTransform, viewCamera.pixelRect.center)) return true;
                }
                else if (IntersectsRect(ray, graphic.rectTransform, distance)) return true;
            }
            return false;
        }

        public static bool IntersectsRect(Ray ray, RectTransform rect, float maxDistance)
        {
            var plane = new Plane(rect.forward, rect.position);
            return plane.Raycast(ray, out var distance) && distance >= 0f && distance <= maxDistance &&
                   rect.rect.Contains(rect.InverseTransformPoint(ray.GetPoint(distance)));
        }
    }
}
