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

        // Marker C is the third reference. It is required for saved anchor profiles and optional
        // as a side/distance check after a two-point (A, B) calibration.
        public static Vector3 MarkerC(Vector2 dimensions, float inset) => new(inset, 0, dimensions.y - inset);

        public bool TryCalibrate(Vector3 a, Vector3 b, Vector3 c, Vector2 dimensions,
            float inset, float tolerance, out string error)
        {
            if (!Finite(c)) { valid = false; error = "Invalid room dimensions or tracking samples."; return false; }
            return TryCalibrate(a, b, dimensions, inset, tolerance, out error) &&
                   TryVerifyMarkerC(c, dimensions, inset, tolerance, out error);
        }

        // Rigid two-point calibration: A sets the origin and A->B the +X direction. The room lies on
        // the left of A->B (+Z); a mirrored room cannot be expressed by a rigid transform.
        public bool TryCalibrate(Vector3 a, Vector3 b, Vector2 dimensions,
            float inset, float tolerance, out string error)
        {
            valid = false;
            error = "";
            verificationError = -1; // -1: marker C not checked.
            if (!Finite(a) || !Finite(b) || !float.IsFinite(dimensions.x) ||
                !float.IsFinite(dimensions.y) || !float.IsFinite(inset) || !float.IsFinite(tolerance) ||
                inset <= 0 || tolerance <= 0 || dimensions.x - 2 * inset < 1 || dimensions.y - 2 * inset < 1)
            { error = "Invalid room dimensions or tracking samples."; return false; }
            a.y = b.y = 0; // Requires a validated Floor tracking origin.
            var longEdge = b - a;
            var expectedLongEdge = dimensions.x - 2 * inset;
            if (Mathf.Abs(longEdge.magnitude - expectedLongEdge) > tolerance)
            {
                error = $"A-B distance does not match the floor markers (measured {longEdge.magnitude:F2} m, " +
                        $"expected {expectedLongEdge:F2} m). Record A and B again.";
                return false;
            }
            var yaw = Mathf.Atan2(longEdge.z, longEdge.x) * Mathf.Rad2Deg;
            trackingToRoom = Quaternion.Euler(0, yaw, 0);
            trackingOrigin = a - Quaternion.Inverse(trackingToRoom) * new Vector3(inset, 0, inset);
            size = dimensions;
            valid = true;
            calibratedAtUtc = DateTime.UtcNow.ToString("O");
            return true;
        }

        // Checks marker C against a valid calibration. A mismatch invalidates the calibration,
        // because it usually means the markers are on the wrong side of A->B.
        public bool TryVerifyMarkerC(Vector3 c, Vector2 dimensions, float inset, float tolerance, out string error)
        {
            error = "";
            if (!valid) { error = "Calibrate A and B before checking C."; return false; }
            if (!Finite(c)) { valid = false; error = "Invalid room dimensions or tracking samples."; return false; }
            c.y = 0;
            var expected = MarkerC(dimensions, inset);
            var roomC = ToRoom(c);
            verificationError = Vector3.Distance(roomC, expected);
            if (verificationError <= tolerance) return true;
            valid = false;
            var a = trackingOrigin + Quaternion.Inverse(trackingToRoom) * new Vector3(inset, 0, inset);
            error = $"Point C does not match (off by {verificationError:F2} m; A-C measured " +
                    $"{Vector3.Distance(a, c):F2} m, expected {dimensions.y - 2 * inset:F2} m). " +
                    "Facing A toward B, C must be on the left. Check marker distances and order.";
            return false;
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
