using System;
using System.Collections.Generic;
using UnityEngine;

namespace MemPalaceLLM
{
    // A rigid tracking-space -> measured-room transform. Never estimate or apply scale.
    [Serializable]
    public sealed class FixedRoomCalibration
    {
        public bool valid;
        public Vector2 size;
        public Vector3 trackingOrigin;
        public Quaternion trackingToRoom = Quaternion.identity;
        public float verificationError;
        public string calibratedAtUtc;

        public Vector3 ToRoom(Vector3 tracked) => trackingToRoom * (tracked - trackingOrigin);

        public bool TryCalibrate(Vector3 a, Vector3 b, Vector3 c, Vector2 dimensions,
            float inset, float tolerance, out string error)
        {
            valid = false;
            error = "";
            if (!Finite(a) || !Finite(b) || !Finite(c) || !float.IsFinite(dimensions.x) ||
                !float.IsFinite(dimensions.y) || !float.IsFinite(inset) || !float.IsFinite(tolerance) ||
                inset < 0 || tolerance <= 0 || dimensions.x - 2 * inset < 1 || dimensions.y - 2 * inset < 1)
            { error = "Invalid room dimensions or tracking samples."; return false; }
            a.y = b.y = c.y = 0; // Requires a validated Floor tracking origin.
            var longEdge = b - a;
            if (Mathf.Abs(longEdge.magnitude - (dimensions.x - 2 * inset)) > tolerance)
            { error = $"A-B measured {longEdge.magnitude:F2} m; expected {dimensions.x - 2 * inset:F2} m (+/-{tolerance:F2} m). Record A and B again."; return false; }
            var yaw = Mathf.Atan2(longEdge.z, longEdge.x) * Mathf.Rad2Deg;
            trackingToRoom = Quaternion.Euler(0, yaw, 0);
            trackingOrigin = a - Quaternion.Inverse(trackingToRoom) * new Vector3(inset, 0, inset);
            verificationError = Vector3.Distance(ToRoom(c), new Vector3(inset, 0, dimensions.y - inset));
            if (verificationError > tolerance)
            { error = "Point C does not match. Facing A toward B, C must be on the left. Check marker distances and order."; return false; }
            size = dimensions;
            valid = true;
            calibratedAtUtc = DateTime.UtcNow.ToString("O");
            return true;
        }

        public static bool Finite(Vector3 p) => float.IsFinite(p.x) && float.IsFinite(p.y) && float.IsFinite(p.z);

        public static bool InsideSafeRoom(Vector2 p, Vector2 size, float clearance) =>
            float.IsFinite(p.x) && float.IsFinite(p.y) && p.x >= clearance && p.y >= clearance &&
            p.x <= size.x - clearance && p.y <= size.y - clearance;

        // Exact coverage of a disk by an axis-aligned rectangle union, including holes and seams.
        // Partition only the tiny neighborhood under the body, not the whole room.
        public static bool FloorCoversBody(IReadOnlyList<Rect> floors, Vector2 point, float radius)
        {
            if (floors == null || floors.Count == 0 || !float.IsFinite(point.x) ||
                !float.IsFinite(point.y) || !float.IsFinite(radius) || radius <= 0) return false;
            var body = Rect.MinMaxRect(point.x - radius, point.y - radius, point.x + radius, point.y + radius);
            var nearby = new List<Rect>();
            var xs = new List<float> { body.xMin, body.xMax };
            var zs = new List<float> { body.yMin, body.yMax };
            foreach (var floor in floors)
            {
                if (!floor.Overlaps(body)) continue;
                nearby.Add(floor);
                xs.Add(Mathf.Clamp(floor.xMin, body.xMin, body.xMax));
                xs.Add(Mathf.Clamp(floor.xMax, body.xMin, body.xMax));
                zs.Add(Mathf.Clamp(floor.yMin, body.yMin, body.yMax));
                zs.Add(Mathf.Clamp(floor.yMax, body.yMin, body.yMax));
            }
            xs.Sort(); zs.Sort();
            for (int x = 1; x < xs.Count; x++)
                for (int z = 1; z < zs.Count; z++)
                {
                    if (xs[x] - xs[x - 1] < 0.00001f || zs[z] - zs[z - 1] < 0.00001f) continue;
                    var cell = Rect.MinMaxRect(xs[x - 1], zs[z - 1], xs[x], zs[z]);
                    var mid = cell.center;
                    var covered = nearby.Exists(f => f.Contains(mid));
                    if (covered) continue;
                    var closest = new Vector2(Mathf.Clamp(point.x, cell.xMin, cell.xMax),
                        Mathf.Clamp(point.y, cell.yMin, cell.yMax));
                    if ((closest - point).sqrMagnitude < radius * radius - 0.000001f) return false;
                }
            return nearby.Count > 0;
        }
    }
}
