using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace MemPalaceLLM
{
    public interface IRoomAnchorReference : IDisposable
    {
        Guid Id { get; }
        bool TryGetTrackingPosition(out Vector3 position);
    }

    public interface IRoomAnchorBackend
    {
        bool Available { get; }
        Task<IRoomAnchorReference> CreateAsync(Vector3 trackingFloorPosition, CancellationToken cancellation);
        Task<IRoomAnchorReference[]> LoadAsync(Guid[] ids, CancellationToken cancellation);
        Task SaveAsync(IRoomAnchorReference[] anchors, CancellationToken cancellation);
    }

    // Native anchors are queried in tracking space. They never drive a room, rig or furniture Transform.
    // This avoids Camera.main-dependent conversions and automatic world-lock adjustments during learning.
    public sealed class MetaRoomAnchorBackend : IRoomAnchorBackend
    {
        public bool Available => Application.isPlaying && OVRPlugin.initialized;

        private sealed class Reference : IRoomAnchorReference
        {
            internal OVRAnchor anchor;
            public Reference(OVRAnchor value) => anchor = value;
            public Guid Id => anchor.Uuid;
            public bool TryGetTrackingPosition(out Vector3 position)
            {
                position = default;
                if (anchor == OVRAnchor.Null || !OVRPlugin.initialized || !anchor.TryGetComponent<OVRLocatable>(out var locatable) ||
                    !locatable.IsEnabled || !locatable.TryGetSpatialAnchorPose(out var pose) ||
                    !pose.IsPositionTracked || !pose.IsRotationTracked || !pose.Position.HasValue) return false;
                position = pose.Position.Value;
                return FixedRoomCalibration.Finite(position);
            }
            public void Dispose()
            {
                if (anchor != OVRAnchor.Null && OVRPlugin.initialized) anchor.Dispose();
                anchor = OVRAnchor.Null;
            }
        }

        public async Task<IRoomAnchorReference> CreateAsync(Vector3 position, CancellationToken cancellation)
        {
            cancellation.ThrowIfCancellationRequested();
            var native = await Bounded(OVRAnchor.CreateSpatialAnchorAsync(new Pose(position, Quaternion.identity)).ToValueTask().AsTask(),
                cancellation, late => { if (late != OVRAnchor.Null && OVRPlugin.initialized) late.Dispose(); });
            if (native == OVRAnchor.Null) throw new InvalidOperationException("Meta could not create a floor anchor.");
            var reference = new Reference(native);
            try
            {
                cancellation.ThrowIfCancellationRequested();
                await EnableLocalization(native, cancellation);
                if (!native.TryGetComponent<OVRStorable>(out var storable) ||
                    !await Bounded(storable.SetEnabledAsync(true, 10).ToValueTask().AsTask(), cancellation))
                    throw new InvalidOperationException("Meta anchor storage is unavailable.");
                cancellation.ThrowIfCancellationRequested();
                return reference;
            }
            catch { reference.Dispose(); throw; }
        }

        public async Task<IRoomAnchorReference[]> LoadAsync(Guid[] ids, CancellationToken cancellation)
        {
            cancellation.ThrowIfCancellationRequested();
            var fetched = new List<OVRAnchor>();
            Task<OVRResult<List<OVRAnchor>, OVRAnchor.FetchResult>> fetch = null;
            var transferred = false;
            try
            {
                fetch = OVRAnchor.FetchAnchorsAsync(fetched, new OVRAnchor.FetchOptions { Uuids = ids }).ToValueTask().AsTask();
                var result = await Bounded(fetch, cancellation, _ => DisposeNative(fetched));
                cancellation.ThrowIfCancellationRequested();
                if (!result.Success) throw new InvalidOperationException("Meta anchor load failed: " + result.Status);
                if (fetched.Count != 3 || ids.Any(id => fetched.Count(a => a.Uuid == id) != 1))
                    throw new InvalidOperationException("The headset did not return all three saved anchors.");
                foreach (var anchor in fetched) await EnableLocalization(anchor, cancellation);
                cancellation.ThrowIfCancellationRequested();
                var ordered = ids.Select(id => (IRoomAnchorReference)new Reference(fetched.Single(a => a.Uuid == id))).ToArray();
                transferred = true;
                return ordered;
            }
            finally { if (!transferred && (fetch == null || fetch.IsCompleted)) DisposeNative(fetched); }
        }

        public async Task SaveAsync(IRoomAnchorReference[] anchors, CancellationToken cancellation)
        {
            cancellation.ThrowIfCancellationRequested();
            var result = await Bounded(OVRAnchor.SaveAsync(anchors.Cast<Reference>().Select(r => r.anchor)).ToValueTask().AsTask(), cancellation);
            cancellation.ThrowIfCancellationRequested();
            if (!result.Success) throw new InvalidOperationException("Meta anchor save failed: " + result.Status);
        }

        private static async Task EnableLocalization(OVRAnchor anchor, CancellationToken cancellation)
        {
            cancellation.ThrowIfCancellationRequested();
            if (!anchor.TryGetComponent<OVRLocatable>(out var locatable) ||
                !await Bounded(locatable.SetEnabledAsync(true, 10).ToValueTask().AsTask(), cancellation))
                throw new InvalidOperationException("Meta anchor localization failed.");
            cancellation.ThrowIfCancellationRequested();
        }

        private static void DisposeNative(List<OVRAnchor> anchors)
        {
            if (OVRPlugin.initialized) foreach (var anchor in anchors) if (anchor != OVRAnchor.Null) anchor.Dispose();
            anchors.Clear();
        }

        private static async Task<T> Bounded<T>(Task<T> operation, CancellationToken cancellation, Action<T> lateCleanup = null)
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
            var delay = Task.Delay(15000, timeout.Token);
            if (await Task.WhenAny(operation, delay) != operation)
            {
                _ = CleanupLate(operation, lateCleanup);
                cancellation.ThrowIfCancellationRequested();
                throw new TimeoutException("Meta anchor request timed out. Check Spatial Data over Meta Horizon Link.");
            }
            timeout.Cancel();
            return await operation;
        }

        private static async Task CleanupLate<T>(Task<T> operation, Action<T> cleanup)
        {
            try { var result = await operation; cleanup?.Invoke(result); }
            catch (Exception) { /* Observe late failures after timeout/cancellation; caller already received the failure. */ }
        }
    }
}
