using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace MemPalaceLLM
{
    public sealed partial class MemoryPalaceExperimentController
    {
        [Tooltip("Optional: enable only after Quest Link save/load acceptance testing. Saves A/B/C as local Meta anchors for the same headset/account. Requires Spatial Data over Meta Horizon Link.")]
        [SerializeField] private bool persistPhysicalRoomCalibration = false;
        private IRoomAnchorBackend physicalAnchorBackend;
        private readonly IRoomAnchorReference[] physicalAnchorReferences = new IRoomAnchorReference[3];
        private SavedPhysicalRoom savedPhysicalRoom;
        private string physicalRoomProfilePath;
        private CancellationTokenSource physicalAnchorCancellation;
        private int physicalAnchorEpoch;
        private bool physicalAnchorManual = true;
        private bool physicalAnchorBusy;
        private bool physicalAnchorRestoreAttempted;
        private float physicalAnchorRestoreUntil;
        private float physicalAnchorStableSince = -1;
        private Vector3[] physicalAnchorStablePoints;
        private FixedRoomCalibration physicalAnchorCandidate;
        private string physicalAnchorStatus = "";
        private float physicalAnchorNextMonitor;

        private string PhysicalRoomProfilePath => physicalRoomProfilePath ??=
            Path.Combine(Application.persistentDataPath, "PhysicalRoomCalibration", "classroom.json");
        private IRoomAnchorBackend PhysicalAnchorBackend => physicalAnchorBackend ??= new MetaRoomAnchorBackend();
        private bool HasPhysicalAnchorReferences => physicalAnchorReferences.All(a => a != null);
        private bool PhysicalAnchorWorkCurrent(int epoch) => this != null && epoch == physicalAnchorEpoch && UsesFixedPhysicalFrame;

        private void PreparePhysicalAnchorSession()
        {
            CancelPhysicalAnchorWork(true);
            physicalAnchorManual = true;
            savedPhysicalRoom = null;
            if (!persistPhysicalRoomCalibration) { physicalAnchorStatus = "Room saving is disabled."; return; }
            if (SavedPhysicalRoom.TryRead(PhysicalRoomProfilePath, PhysicalRoomSize, physicalMarkerInset, out savedPhysicalRoom, out var error))
            {
                physicalAnchorManual = false;
                physicalAnchorStatus = "Saved classroom found. Waiting for headset tracking to restore it.";
            }
            else physicalAnchorStatus = error;
        }

        private void CancelPhysicalAnchorWork(bool releaseReferences)
        {
            physicalAnchorEpoch++;
            physicalAnchorCancellation?.Cancel();
            physicalAnchorCancellation?.Dispose();
            physicalAnchorCancellation = new CancellationTokenSource();
            physicalAnchorBusy = false;
            physicalAnchorRestoreAttempted = false;
            physicalAnchorCandidate = null;
            physicalAnchorStableSince = -1;
            physicalAnchorStablePoints = null;
            physicalAnchorRestoreUntil = 0;
            if (!releaseReferences) return;
            for (var i = 0; i < physicalAnchorReferences.Length; i++)
            {
                physicalAnchorReferences[i]?.Dispose();
                physicalAnchorReferences[i] = null;
            }
        }

        private void ReleasePhysicalRoomAnchors()
        {
            CancelPhysicalAnchorWork(true);
            physicalAnchorCancellation.Dispose();
            physicalAnchorCancellation = null;
        }

        private void PreparePhysicalAnchorRecovery(bool partialManualCalibration)
        {
            CancelPhysicalAnchorWork(partialManualCalibration);
            physicalAnchorManual = !persistPhysicalRoomCalibration || partialManualCalibration ||
                (!HasPhysicalAnchorReferences && savedPhysicalRoom == null);
            physicalAnchorStatus = physicalAnchorManual ? "Record A/B/C to establish the room reference."
                : "Tracking interrupted. The saved room will be checked again; no automatic repositioning.";
        }

        private void BeginManualPhysicalCalibration()
        {
            CancelPhysicalAnchorWork(true);
            physicalAnchorManual = true;
            physicalAnchorStatus = persistPhysicalRoomCalibration ? "A new room profile replaces the previous one only after all three anchors are saved."
                : "Room saving is disabled.";
        }

        private async Task CapturePhysicalFloorAnchor(int index, Vector3 raw, int epoch)
        {
            if (!persistPhysicalRoomCalibration) return;
            if (!PhysicalAnchorBackend.Available)
            { physicalAnchorStatus = "Meta anchors unavailable. This calibration works for this run only."; return; }
            physicalAnchorBusy = true;
            physicalAnchorStatus = $"Saving reference {(char)('A' + index)}. Stay near this marker until ready.";
            try
            {
                var floor = new Vector3(raw.x, 0, raw.z);
                var reference = await PhysicalAnchorBackend.CreateAsync(floor, physicalAnchorCancellation.Token);
                if (!PhysicalAnchorWorkCurrent(epoch)) { reference?.Dispose(); return; }
                physicalAnchorReferences[index]?.Dispose();
                physicalAnchorReferences[index] = reference;
                physicalAnchorStatus = reference != null ? $"Reference {(char)('A' + index)} created. Continue to the next marker."
                    : "Anchor creation failed. This calibration works for this run only.";
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                if (PhysicalAnchorWorkCurrent(epoch))
                {
                    physicalAnchorStatus = "Cannot save this reference. Check Link spatial data; this run can use manual calibration.";
                    LogInteraction("physical_room_anchor_create_failed", "", "", ex.Message);
                }
            }
            finally { if (PhysicalAnchorWorkCurrent(epoch)) physicalAnchorBusy = false; }
        }

        private async Task SavePhysicalAnchorProfile(int epoch)
        {
            if (!persistPhysicalRoomCalibration) return;
            if (!HasPhysicalAnchorReferences)
            { physicalAnchorStatus = "Room NOT saved: a reference is missing. Manual calibration is valid for this run only."; return; }
            physicalAnchorBusy = true;
            physicalAnchorStatus = "Saving classroom to the headset and PC. Please wait before START.";
            try
            {
                var references = physicalAnchorReferences.ToArray();
                await PhysicalAnchorBackend.SaveAsync(references, physicalAnchorCancellation.Token);
                if (!PhysicalAnchorWorkCurrent(epoch) || !physicalCalibration.valid) return;
                var profile = new SavedPhysicalRoom
                {
                    roomSize = PhysicalRoomSize, markerInset = physicalMarkerInset,
                    savedAtUtc = DateTime.UtcNow.ToString("O"), anchorIds = references.Select(a => a.Id.ToString("D")).ToArray()
                };
                SavedPhysicalRoom.WriteAtomic(PhysicalRoomProfilePath, profile);
                savedPhysicalRoom = profile;
                physicalAnchorStatus = "Classroom saved. The next participant can restore it without walking A/B/C.";
                LogInteraction("physical_room_anchors_saved", "", "", JsonUtility.ToJson(profile));
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                if (PhysicalAnchorWorkCurrent(epoch))
                {
                    physicalAnchorStatus = "Room NOT saved. This run is calibrated; check Link spatial data and retry calibration to save.";
                    LogInteraction("physical_room_anchor_save_failed", "", "", ex.Message);
                }
            }
            finally { if (PhysicalAnchorWorkCurrent(epoch)) physicalAnchorBusy = false; }
        }

        private async Task LoadPhysicalAnchorProfile()
        {
            var epoch = physicalAnchorEpoch;
            physicalAnchorRestoreAttempted = true;
            physicalAnchorBusy = true;
            physicalAnchorStatus = "Restoring the saved classroom. Look around the real room; remain in place.";
            try
            {
                if (!PhysicalAnchorBackend.Available) throw new InvalidOperationException("Meta runtime unavailable; connect Quest Link.");
                if (savedPhysicalRoom == null || !savedPhysicalRoom.Matches(PhysicalRoomSize, physicalMarkerInset, out _))
                    throw new InvalidOperationException("Saved classroom dimensions or marker settings have changed.");
                var references = await PhysicalAnchorBackend.LoadAsync(savedPhysicalRoom.anchorIds.Select(Guid.Parse).ToArray(),
                    physicalAnchorCancellation.Token);
                if (!PhysicalAnchorWorkCurrent(epoch)) { foreach (var reference in references) reference?.Dispose(); return; }
                if (references.Length != 3 || references.Any(a => a == null))
                { foreach (var reference in references) reference?.Dispose(); throw new InvalidOperationException("Three references are required."); }
                for (var i = 0; i < 3; i++) physicalAnchorReferences[i] = references[i];
                physicalAnchorRestoreUntil = Time.unscaledTime + 20;
                physicalAnchorStatus = "References loaded. Look around until all three are located and stable.";
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                if (PhysicalAnchorWorkCurrent(epoch))
                {
                    physicalAnchorStatus = "Restore failed. Check Link spatial data; Retry restore or Recalibrate room.";
                    LogInteraction("physical_room_anchor_restore_failed", "", "", ex.Message);
                }
            }
            finally { if (PhysicalAnchorWorkCurrent(epoch)) physicalAnchorBusy = false; }
        }

        private bool TryReadPhysicalAnchorPoints(out Vector3[] points)
        {
            points = new Vector3[3];
            for (var i = 0; i < 3; i++)
                if (physicalAnchorReferences[i] == null || !physicalAnchorReferences[i].TryGetTrackingPosition(out points[i])) return false;
            return true;
        }

        private void TickPhysicalRoomAnchors(float now)
        {
            if (!persistPhysicalRoomCalibration || !physicalTrackingReady || vrRigRoot == null) return;
            if (physicalCalibration.valid)
            {
                if (now < physicalAnchorNextMonitor || physicalAnchorBusy) return;
                physicalAnchorNextMonitor = now + .2f;
                // Keep one immutable rig mapping. Observe anchors for drift; never attach the room to their moving transforms.
                var expected = new[] { new Vector3(physicalMarkerInset, 0, physicalMarkerInset),
                    new Vector3(PhysicalRoomSize.x - physicalMarkerInset, 0, physicalMarkerInset),
                    new Vector3(physicalMarkerInset, 0, PhysicalRoomSize.y - physicalMarkerInset) };
                for (var i = 0; i < 3; i++)
                    if (physicalAnchorReferences[i] != null && physicalAnchorReferences[i].TryGetTrackingPosition(out var point) &&
                        Vector3.Distance(physicalCalibration.ToRoom(point), expected[i]) > physicalCalibrationTolerance)
                    { InvalidatePhysicalCalibration("Room reference moved. Stop and verify the saved classroom again."); break; }
                return;
            }
            if (physicalAnchorManual || physicalAnchorBusy) return;
            if (!HasPhysicalAnchorReferences)
            {
                if (!physicalAnchorRestoreAttempted) _ = LoadPhysicalAnchorProfile();
                return;
            }
            if (physicalAnchorRestoreUntil <= 0) physicalAnchorRestoreUntil = now + 20;
            if (now > physicalAnchorRestoreUntil && physicalAnchorCandidate == null)
            { physicalAnchorStatus = "References are not stable/tracked. Look around and Retry restore, or Recalibrate room."; return; }
            if (!TryReadPhysicalAnchorPoints(out var points) ||
                !SavedPhysicalRoom.TryResolve(points, PhysicalRoomSize, physicalMarkerInset, physicalCalibrationTolerance, out var candidate, out var error))
            {
                physicalAnchorCandidate = null; physicalAnchorStableSince = -1;
                physicalAnchorStatus = "Waiting for three consistent, tracked floor references. Look around or retry.";
                return;
            }
            if (physicalAnchorStableSince < 0 || physicalAnchorStablePoints == null ||
                points.Where((p, i) => Vector3.Distance(p, physicalAnchorStablePoints[i]) > .025f).Any())
            { physicalAnchorStableSince = now; physicalAnchorStablePoints = points; physicalAnchorCandidate = null; }
            if (now - physicalAnchorStableSince >= .6f)
            {
                physicalAnchorCandidate = candidate;
                physicalAnchorStatus = "Room reference verified. Press Use saved room to align the room, then enter Ghost.";
            }
        }

        private void HandleSavedPhysicalRoomButton()
        {
            if (!PhysicalRoomHolding || physicalAnchorBusy) return;
            if (physicalAnchorCandidate == null)
            {
                CancelPhysicalAnchorWork(true);
                physicalAnchorManual = false;
                physicalAnchorStatus = "Retrying saved classroom restoration.";
                return;
            }
            if (!PhysicalPoseAvailable(out _, out _) || !UnitTrackingScale() || !TryReadPhysicalAnchorPoints(out var points) ||
                !SavedPhysicalRoom.TryResolve(points, PhysicalRoomSize, physicalMarkerInset, physicalCalibrationTolerance, out var fresh, out _) ||
                SavedPhysicalRoom.ReferenceError(physicalAnchorCandidate, points, physicalMarkerInset) > .04f)
            { physicalAnchorCandidate = null; physicalAnchorStableSince = -1; physicalAnchorRestoreUntil = Time.unscaledTime + 20; return; }
            EnsurePhysicalRoomGeometry();
            if (!string.IsNullOrEmpty(physicalGeometryError)) { physicalEntryStatus = physicalGeometryError; return; }
            physicalCalibration = fresh;
            ApplyPhysicalRoomMapping(); // Explicit restore button only; never called by native anchor updates.
            physicalAnchorCandidate = null;
            physicalEntryValidSince = -1;
            physicalRawPoseSeen = false;
            physicalAnchorStatus = "Saved room restored. Walk physically to a clear position and press START/RESUME.";
            SuspendVrStudyRecording("fixed_room_restored");
            LogInteraction("fixed_room_restored", "", "", JsonUtility.ToJson(new PhysicalRoomCalibrationAudit
            {
                calibration = physicalCalibration, virtualFloorOrigin = physicalVirtualOrigin,
                markerInsetMeters = physicalMarkerInset, bodyRadiusMeters = physicalBodyRadius, boundaryMarginMeters = physicalBoundaryMargin
            }));
        }

        private bool PhysicalRestoreButtonEnabled => !physicalAnchorBusy && physicalTrackingReady &&
            (physicalAnchorCandidate != null || !HasPhysicalAnchorReferences && physicalAnchorRestoreAttempted ||
             HasPhysicalAnchorReferences && Time.unscaledTime > physicalAnchorRestoreUntil);
    }
}
