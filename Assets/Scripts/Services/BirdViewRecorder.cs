using System;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace MemPalaceLLM
{
    /// <summary>Observe every frame to detect tracking breaks; persist at a bounded cadence.</summary>
    public sealed class BirdViewRecorder
    {
        public BirdViewRecording Data { get; private set; } = new();
        public bool IsRecording { get; private set; }
        private double startTime;
        private double previousTime;
        private double pendingElapsed;
        private Vector3 pendingPosition;
        private Vector3 pendingForward;
        private string pendingPhase;
        private string pendingAnchor;
        private int pendingLearningRound;
        private bool previousValid;
        private int segmentId = -1;

        public void Begin(BirdViewRecording layout, double now, double interval, double maxGap, float maxStep, bool recordsLearningRounds = false)
        {
            Data = layout;
            Data.schemaVersion = 2;
            Data.recordsLearningRounds = recordsLearningRounds;
            Data.samples.Clear();
            Data.started = IsRecording = true;
            Data.completed = false;
            Data.startedAtUtc = DateTime.UtcNow.ToString("o");
            Data.sampleIntervalSeconds = Math.Max(0.02, interval);
            Data.maxSampleGapSeconds = Math.Max(Data.sampleIntervalSeconds, maxGap);
            Data.discontinuityDistanceMeters = Mathf.Max(0.1f, maxStep);
            Data.durationSeconds = Data.validTrackingSeconds = Data.totalDistanceMeters = 0;
            Data.learningStartSeconds = Data.learningEndSeconds = -1;
            startTime = previousTime = now;
            previousValid = false;
            segmentId = -1;
            pendingLearningRound = 0;
            pendingPhase = null;
        }

        public void MarkLearningStart(double now)
        {
            if (IsRecording && Data.learningStartSeconds < 0) Data.learningStartSeconds = Math.Max(0, now - startTime);
        }

        public void MarkLearningEnd(double now)
        {
            if (IsRecording && Data.learningStartSeconds >= 0 && Data.learningEndSeconds < 0)
                Data.learningEndSeconds = Math.Max(Data.learningStartSeconds, now - startTime);
        }

        public void Observe(double now, Vector3 position, Vector3 forward, bool valid, string phase, string anchorId, int learningRound = 0)
        {
            if (!IsRecording || !double.IsFinite(now) || now < previousTime) return;
            learningRound = learningRound == 1 || learningRound == 2 ? learningRound : 0;
            if (learningRound > 0) Data.recordsLearningRounds = true;
            Data.durationSeconds = Math.Max(Data.durationSeconds, now - startTime);
            if (!valid || !Finite(position) || !Finite(forward))
            {
                Suspend(now, "tracking_unavailable", phase, learningRound);
                return;
            }

            var gap = now - previousTime;
            var step = Vector2.Distance(Xz(position), Xz(pendingPosition));
            var continuous = previousValid && gap <= Data.maxSampleGapSeconds && step <= Data.discontinuityDistanceMeters;
            var reason = !previousValid ? "tracking_resumed" : gap > Data.maxSampleGapSeconds ? "sample_gap" : "position_jump";
            if (!continuous)
            {
                StorePending();
                segmentId++;
            }
            else Data.validTrackingSeconds += gap;

            var phaseChanged = phase != pendingPhase;
            var roundChanged = learningRound != pendingLearningRound;
            if (roundChanged) StorePending(); // Preserve the end of the previous round between normal sample ticks.
            pendingElapsed = now - startTime;
            pendingPosition = position;
            pendingForward = forward;
            pendingPhase = phase;
            pendingAnchor = anchorId;
            pendingLearningRound = learningRound;
            previousTime = now;
            previousValid = true;
            var last = Data.samples.Count > 0 ? Data.samples[Data.samples.Count - 1] : null;
            if (!continuous || phaseChanged || roundChanged || last == null || pendingElapsed - last.elapsedSeconds >= Data.sampleIntervalSeconds - 0.000001)
                StorePending(!continuous ? (last == null ? "start" : reason) : null);
        }

        public void Suspend(double now, string reason, string phase, int learningRound = 0)
        {
            if (!IsRecording || !double.IsFinite(now) || now < previousTime) return;
            StorePending();
            if (previousValid || Data.samples.Count == 0)
                Data.samples.Add(new BirdViewSample
                {
                    elapsedSeconds = Math.Max(0, now - startTime), trackingValid = false,
                    segmentId = segmentId, phase = phase, breakReason = reason, learningRound = learningRound
                });
            previousValid = false;
            previousTime = now;
            Data.durationSeconds = Math.Max(Data.durationSeconds, now - startTime);
        }

        private void StorePending(string reason = null)
        {
            if (!previousValid) return;
            var last = Data.samples.Count > 0 ? Data.samples[Data.samples.Count - 1] : null;
            if (last != null && last.trackingValid && last.elapsedSeconds == pendingElapsed &&
                last.learningRound == pendingLearningRound && last.phase == pendingPhase) return;
            var movement = Vector2.zero;
            if (last != null && last.trackingValid && last.segmentId == segmentId)
            {
                var displacement = Xz(pendingPosition) - Xz(last.position);
                Data.totalDistanceMeters += displacement.magnitude;
                if (displacement.sqrMagnitude >= 0.0001f) movement = displacement.normalized;
            }
            Data.samples.Add(new BirdViewSample
            {
                elapsedSeconds = pendingElapsed, position = pendingPosition, headForward = pendingForward,
                movementDirection = movement, trackingValid = true, segmentId = segmentId,
                phase = pendingPhase, lookingAtAnchorId = pendingAnchor, breakReason = reason, learningRound = pendingLearningRound
            });
        }

        public void End(double now, bool completed)
        {
            if (!IsRecording) return;
            StorePending();
            if (double.IsFinite(now)) Data.durationSeconds = Math.Max(Data.durationSeconds, now - startTime);
            Data.completed = completed;
            previousValid = IsRecording = false;
        }

        public BirdViewRecording Snapshot()
        {
            StorePending();
            return JsonUtility.FromJson<BirdViewRecording>(JsonUtility.ToJson(Data));
        }

        public static Vector2 Xz(Vector3 point) => new(point.x, point.z);
        private static bool Finite(Vector3 point) => float.IsFinite(point.x) && float.IsFinite(point.y) && float.IsFinite(point.z);

        public static string BuildCsv(ExperimentSessionExport export)
        {
            var csv = new StringBuilder("participant_id,session_id,room_id,elapsed_seconds,phase,tracking_valid,segment_id,x_m,y_m,z_m,head_forward_x,head_forward_y,head_forward_z,movement_x,movement_z,looking_at_anchor_id,break_reason,learning_round\n");
            if (export.birdView?.samples == null) return csv.ToString();
            foreach (var sample in export.birdView.samples)
            {
                csv.Append(Quote(export.participantId)).Append(',').Append(Quote(export.sessionId)).Append(',')
                    .Append(Quote(export.birdView.roomId)).Append(',').Append(Number(sample.elapsedSeconds)).Append(',')
                    .Append(Quote(sample.phase)).Append(',').Append(sample.trackingValid ? '1' : '0').Append(',')
                    .Append(sample.segmentId).Append(',');
                if (sample.trackingValid)
                {
                    csv.Append(Number(sample.position.x)).Append(',').Append(Number(sample.position.y)).Append(',').Append(Number(sample.position.z)).Append(',')
                        .Append(Number(sample.headForward.x)).Append(',').Append(Number(sample.headForward.y)).Append(',').Append(Number(sample.headForward.z)).Append(',')
                        .Append(Number(sample.movementDirection.x)).Append(',').Append(Number(sample.movementDirection.y)).Append(',');
                }
                else csv.Append(",,,,,,,,"); // No fabricated origin during tracking loss.
                csv.Append(Quote(sample.lookingAtAnchorId)).Append(',').Append(Quote(sample.breakReason)).Append(',').Append(sample.learningRound).Append('\n');
            }
            return csv.ToString();
        }

        private static string Quote(string value) => "\"" + (value ?? string.Empty).Replace("\"", "\"\"") + "\"";
        private static string Number(double value) => value.ToString("0.000000", CultureInfo.InvariantCulture);
    }
}
