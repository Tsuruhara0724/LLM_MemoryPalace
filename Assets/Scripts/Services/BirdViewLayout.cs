using System;
using System.Collections.Generic;
using UnityEngine;

namespace MemPalaceLLM
{
    public static class BirdViewLayout
    {
        public static BirdViewRecording Capture(RoomSpecDefinition room, IReadOnlyDictionary<string, Transform> furniture)
        {
            var result = new BirdViewRecording { roomId = room.roomId, roomName = room.roomName };
            foreach (var primitive in room.environmentPrimitives)
            {
                var text = ((primitive.id ?? "") + " " + (primitive.label ?? "")).ToLowerInvariant();
                if (text.Contains("ceiling") || text.Contains("roof") || text.Contains("cap") || text.Contains("trim")) continue;
                var floor = text.Contains("floor") || text.Contains("slab") || text.Contains("patch");
                var wall = text.Contains("wall") || text.Contains("divider") || text.Contains("partition");
                if (!floor && !wall) continue;
                result.layout.Add(new BirdViewFootprint
                {
                    id = primitive.id, label = primitive.label, kind = floor ? "floor" : "wall",
                    vertices = ProjectBounds(new Bounds(Vector3.zero, Vector3.one),
                        Matrix4x4.TRS(primitive.position, Quaternion.Euler(primitive.rotationEuler), primitive.scale))
                });
            }
            foreach (var anchor in room.anchors)
            {
                Vector2[] footprint = null;
                if (furniture != null && furniture.TryGetValue(anchor.id, out var root) && root != null)
                    footprint = FurnitureFootprint(root);
                // Missing development assets still produce a stable, labelled floor-plan object.
                footprint ??= ProjectBounds(new Bounds(Vector3.zero, Vector3.one),
                    Matrix4x4.TRS(anchor.position, Quaternion.Euler(anchor.rotationEuler), anchor.scale));
                result.layout.Add(new BirdViewFootprint { id = anchor.id, label = anchor.label, kind = "furniture", vertices = footprint });
            }
            return result;
        }

        public static Vector2[] FurnitureFootprint(Transform root)
        {
            var bounds = new Bounds();
            var found = false;
            foreach (var renderer in root.GetComponentsInChildren<Renderer>())
            {
                if (!renderer.enabled || renderer is LineRenderer || renderer is ParticleSystemRenderer ||
                    renderer.name.StartsWith("GazeOutline", StringComparison.Ordinal)) continue;
                var transform = root.worldToLocalMatrix * renderer.localToWorldMatrix;
                foreach (var corner in Corners(renderer.localBounds))
                {
                    var point = transform.MultiplyPoint3x4(corner);
                    if (found) bounds.Encapsulate(point);
                    else { bounds = new Bounds(point, Vector3.zero); found = true; }
                }
            }
            return found ? ProjectBounds(bounds, root.localToWorldMatrix) : null;
        }

        public static Vector2[] ProjectBounds(Bounds bounds, Matrix4x4 transform)
        {
            var points = new List<Vector2>();
            foreach (var corner in Corners(bounds)) points.Add(BirdViewRecorder.Xz(transform.MultiplyPoint3x4(corner)));
            points.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
            var unique = new List<Vector2>();
            foreach (var point in points)
                if (unique.Count == 0 || (unique[unique.Count - 1] - point).sqrMagnitude > 0.00000001f) unique.Add(point);
            if (unique.Count < 3) return unique.ToArray();
            // Convex hull also supports tilted furniture; do not replace rotation with a world AABB.
            var hull = new List<Vector2>();
            foreach (var point in unique)
            {
                while (hull.Count >= 2 && Cross(hull[hull.Count - 1] - hull[hull.Count - 2], point - hull[hull.Count - 1]) <= 0) hull.RemoveAt(hull.Count - 1);
                hull.Add(point);
            }
            var lower = hull.Count;
            for (var i = unique.Count - 2; i >= 0; i--)
            {
                var point = unique[i];
                while (hull.Count > lower && Cross(hull[hull.Count - 1] - hull[hull.Count - 2], point - hull[hull.Count - 1]) <= 0) hull.RemoveAt(hull.Count - 1);
                hull.Add(point);
            }
            hull.RemoveAt(hull.Count - 1);
            return hull.ToArray();
        }

        private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
        private static IEnumerable<Vector3> Corners(Bounds bounds)
        {
            for (var x = 0; x < 2; x++)
                for (var y = 0; y < 2; y++)
                    for (var z = 0; z < 2; z++)
                        yield return new Vector3(x == 0 ? bounds.min.x : bounds.max.x, y == 0 ? bounds.min.y : bounds.max.y, z == 0 ? bounds.min.z : bounds.max.z);
        }
    }
}
