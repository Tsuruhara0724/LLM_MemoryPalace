using System;
using System.IO;
using UnityEngine;

namespace MemPalaceLLM
{
    [Serializable]
    public sealed class SavedPhysicalRoom
    {
        public int version = 1;
        public Vector2 roomSize;
        public float markerInset;
        public string savedAtUtc;
        public string[] anchorIds; // A/B/C; native device anchors, never raw poses from an old tracking origin.

        public bool Matches(Vector2 size, float inset, out string error)
        {
            error = "Saved classroom profile is incompatible. Recalibrate A/B/C.";
            if (version != 1 || !float.IsFinite(size.x) || !float.IsFinite(size.y) || !float.IsFinite(inset) ||
                !float.IsFinite(roomSize.x) || !float.IsFinite(roomSize.y) ||
                !float.IsFinite(markerInset) || markerInset <= 0 || roomSize.x - 2 * markerInset < 1 ||
                roomSize.y - 2 * markerInset < 1 || (roomSize - size).sqrMagnitude > .000001f ||
                Mathf.Abs(markerInset - inset) > .0001f || anchorIds == null || anchorIds.Length != 3) return false;
            var ids = new System.Collections.Generic.HashSet<Guid>();
            foreach (var id in anchorIds)
                if (!Guid.TryParse(id, out var parsed) || parsed == Guid.Empty || !ids.Add(parsed)) return false;
            error = "";
            return true;
        }

        public static bool TryRead(string path, Vector2 size, float inset, out SavedPhysicalRoom room, out string error)
        {
            room = null;
            error = "No saved classroom. Record A/B/C once.";
            if (!File.Exists(path)) return false;
            try
            {
                var candidate = JsonUtility.FromJson<SavedPhysicalRoom>(File.ReadAllText(path));
                if (candidate == null || !candidate.Matches(size, inset, out error)) return false;
                room = candidate;
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException)
            { error = "Cannot read saved classroom: " + ex.Message; return false; }
        }

        public static void WriteAtomic(string path, SavedPhysicalRoom room)
        {
            if (room == null || !room.Matches(room.roomSize, room.markerInset, out _))
                throw new ArgumentException("A complete, valid set of three anchor IDs is required.");
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(temporary, JsonUtility.ToJson(room, true));
                if (File.Exists(path)) File.Replace(temporary, path, path + ".bak");
                else File.Move(temporary, path);
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
        }

        public static bool TryResolve(Vector3[] floorPoints, Vector2 size, float inset, float tolerance,
            out FixedRoomCalibration calibration, out string error)
        {
            calibration = new FixedRoomCalibration();
            error = "All three saved floor anchors must be tracked.";
            if (floorPoints == null || floorPoints.Length != 3) return false;
            foreach (var p in floorPoints) if (!FixedRoomCalibration.Finite(p)) return false;
            var minY = Mathf.Min(floorPoints[0].y, floorPoints[1].y, floorPoints[2].y);
            var maxY = Mathf.Max(floorPoints[0].y, floorPoints[1].y, floorPoints[2].y);
            if (maxY - minY > Mathf.Min(tolerance, .1f))
            { error = "Saved floor anchors disagree on ground height. Retry or recalibrate."; return false; }
            if (!calibration.TryCalibrate(floorPoints[0], floorPoints[1], floorPoints[2], size, inset, tolerance, out error)) return false;
            // The persistent anchors retain the measured ground even when a new Floor origin has a different Y offset.
            calibration.trackingOrigin.y = (floorPoints[0].y + floorPoints[1].y + floorPoints[2].y) / 3f;
            return true;
        }

        public static float ReferenceError(FixedRoomCalibration calibration, Vector3[] floorPoints, float inset)
        {
            if (calibration == null || floorPoints == null || floorPoints.Length != 3) return float.PositiveInfinity;
            var expected = new[] { new Vector3(inset, 0, inset), new Vector3(calibration.size.x - inset, 0, inset),
                new Vector3(inset, 0, calibration.size.y - inset) };
            var error = 0f;
            for (var i = 0; i < 3; i++)
            {
                if (!FixedRoomCalibration.Finite(floorPoints[i])) return float.PositiveInfinity;
                error = Mathf.Max(error, Vector3.Distance(calibration.ToRoom(floorPoints[i]), expected[i]));
            }
            return error;
        }
    }
}
