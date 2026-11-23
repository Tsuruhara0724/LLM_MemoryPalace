using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace MemPalaceLLM.Editor
{
    public static class PhysicalRoomPersistenceChecks
    {
        private static int checks;
        private static void Expect(bool condition, string message)
        { checks++; if (!condition) throw new InvalidOperationException(message); }

        [MenuItem("Tools/Memory Palace/Check Saved Room Profile")]
        public static void Run()
        {
            checks = 0;
            var size = new Vector2(12, 6);
            var floor = new[] { new Vector3(.5f, 0, .5f), new Vector3(11.5f, 0, .5f), new Vector3(.5f, 0, 5.5f) };
            foreach (var yaw in new[] { 0, 37, -92, 179 })
            {
                var rotation = Quaternion.Euler(0, yaw, 0);
                var offset = new Vector3(-9, .7f, 13);
                var recovered = floor.Select(p => offset + rotation * p).ToArray();
                Expect(SavedPhysicalRoom.TryResolve(recovered, size, .5f, .15f, out var calibration, out _), "A new tracking origin must resolve from the saved physical points.");
                foreach (var user in new[] { new Vector3(2, 1.4f, 2), new Vector3(9, 1.8f, 4) })
                    Expect(Vector3.Distance(calibration.ToRoom(offset + rotation * user), user) < .0001f, "Different participant positions and heights use the same room frame.");
                Expect(SavedPhysicalRoom.ReferenceError(calibration, recovered, .5f) < .0001f, "Valid references must agree with the resolved frame.");
                recovered[2] += Vector3.right * .4f;
                Expect(SavedPhysicalRoom.ReferenceError(calibration, recovered, .5f) > .15f, "Reference drift must be detected without moving the rig.");
            }
            var uneven = floor.ToArray(); uneven[2].y = .3f;
            Expect(!SavedPhysicalRoom.TryResolve(uneven, size, .5f, .15f, out _, out _), "Inconsistent ground height must block restore.");
            var wrong = floor.ToArray(); wrong[1].x = 9;
            Expect(!SavedPhysicalRoom.TryResolve(wrong, size, .5f, .15f, out _, out _), "Restoration cannot fit an incorrect anchor distance by changing scale.");
            wrong[1].x = float.NaN;
            Expect(!SavedPhysicalRoom.TryResolve(wrong, size, .5f, .15f, out _, out _), "Malformed poses cannot restore.");
            Expect(!SavedPhysicalRoom.TryResolve(floor.Take(2).ToArray(), size, .5f, .15f, out _, out _), "Partial localization cannot restore.");

            var folder = Path.Combine(Path.GetTempPath(), "MemPalaceRoomProfileChecks_" + Guid.NewGuid().ToString("N"));
            var path = Path.Combine(folder, "classroom.json");
            try
            {
                var first = Profile();
                Expect(!SavedPhysicalRoom.TryRead(path, size, .5f, out _, out _), "A missing profile cannot silently enable entry.");
                SavedPhysicalRoom.WriteAtomic(path, first);
                Expect(SavedPhysicalRoom.TryRead(path, size, .5f, out var loaded, out _) && loaded.anchorIds.SequenceEqual(first.anchorIds), "All three IDs must survive a disk round trip.");
                Expect(!SavedPhysicalRoom.TryRead(path, new Vector2(10, 6), .5f, out _, out _), "Changed classroom dimensions require recalibration.");
                Expect(!SavedPhysicalRoom.TryRead(path, size, .7f, out _, out _), "Changed marker placement cannot use the old profile.");
                var next = Profile(); SavedPhysicalRoom.WriteAtomic(path, next);
                Expect(SavedPhysicalRoom.TryRead(path, size, .5f, out loaded, out _) && loaded.anchorIds.SequenceEqual(next.anchorIds), "An atomic replacement must publish the new complete set.");
                Expect(SavedPhysicalRoom.TryRead(path + ".bak", size, .5f, out var backup, out _) && backup.anchorIds.SequenceEqual(first.anchorIds), "Replacement retains the prior file as a backup.");
                var duplicate = Profile(); duplicate.anchorIds[1] = duplicate.anchorIds[0];
                Expect(!duplicate.Matches(size, .5f, out _), "Duplicated IDs cannot represent three independent points.");
                try { SavedPhysicalRoom.WriteAtomic(path, duplicate); throw new InvalidOperationException("Invalid profile unexpectedly written."); }
                catch (ArgumentException) { }
                Expect(SavedPhysicalRoom.TryRead(path, size, .5f, out loaded, out _) && loaded.anchorIds.SequenceEqual(next.anchorIds), "Rejected updates must preserve the working profile.");
                File.WriteAllText(path, "{broken-json");
                Expect(!SavedPhysicalRoom.TryRead(path, size, .5f, out _, out _), "Corrupt profiles must fail closed, not guess an old transform.");
                Expect(!next.Matches(new Vector2(float.NaN, 6), .5f, out _), "Invalid requested dimensions must fail validation.");
            }
            finally
            {
                // Only this fixture's explicit files are removed; no recursive directory deletion.
                if (File.Exists(path)) File.Delete(path);
                if (File.Exists(path + ".bak")) File.Delete(path + ".bak");
                if (Directory.Exists(folder)) Directory.Delete(folder, false);
            }
            Debug.Log($"SAVED ROOM PROFILE CHECKS PASSED: {checks}. Persistence/geometry checks only; native Quest Link localization requires device acceptance testing.");
        }

        private static SavedPhysicalRoom Profile() => new()
        {
            roomSize = new Vector2(12, 6), markerInset = .5f, savedAtUtc = DateTime.UtcNow.ToString("O"),
            anchorIds = Enumerable.Range(0, 3).Select(_ => Guid.NewGuid().ToString("D")).ToArray()
        };
    }
}
