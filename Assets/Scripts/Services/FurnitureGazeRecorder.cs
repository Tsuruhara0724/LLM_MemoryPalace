using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace MemPalaceLLM
{
    /// <summary>One sample-and-hold target at a time; invalid or missing samples never bridge time.</summary>
    [Serializable]
    public sealed class FurnitureGazeRecorder
    {
        public FurnitureGazeRecordingInfo info = new();
        public List<FurnitureGazeSummary> summaries = new();
        public List<FurnitureGazeSegment> segments = new();

        [NonSerialized] private readonly Dictionary<string, FurnitureGazeSummary> byId =
            new(StringComparer.OrdinalIgnoreCase);
        [NonSerialized] private FurnitureGazeSummary current;
        [NonSerialized] private FurnitureGazeSegment segment;
        [NonSerialized] private double startTime;
        [NonSerialized] private double lastSampleTime;
        [NonSerialized] private bool previousValid;
        [NonSerialized] private bool recording;

        public bool IsRecording => recording;
        public string CurrentAnchorId => current?.anchorId;

        public void Reset()
        {
            CloseSegment("reset");
            recording = previousValid = false;
            info = new FurnitureGazeRecordingInfo();
            summaries.Clear();
            segments.Clear();
            byId.Clear();
        }

        public void Begin(IEnumerable<AnchorDefinition> anchors, double now, double maxGap, float maxDistance)
        {
            Reset();
            foreach (var anchor in anchors)
            {
                if (anchor == null || string.IsNullOrWhiteSpace(anchor.id) || byId.ContainsKey(anchor.id)) continue;
                var summary = new FurnitureGazeSummary
                { anchorId = anchor.id, furnitureLabel = anchor.label, modelKey = anchor.modelKey };
                byId.Add(anchor.id, summary);
                summaries.Add(summary);
            }
            startTime = lastSampleTime = now;
            info.started = recording = true;
            info.startedAtUtc = DateTime.UtcNow.ToString("o");
            info.maxSampleGapSeconds = Math.Max(0.001, maxGap);
            info.maxRayDistanceMeters = maxDistance;
        }

        // Attribute [previous sample, this sample) to the previous target. A transition
        // starts the next segment at this sample, so segments cannot overlap.
        public bool Sample(double now, string anchorId, bool valid)
        {
            if (!recording || !double.IsFinite(now) || now < lastSampleTime) return false;
            if (!valid)
            {
                Suspend(now, "tracking_unavailable");
                return false;
            }

            var continuous = Advance(now);
            byId.TryGetValue(anchorId ?? string.Empty, out var next);
            if (current != next)
            {
                CloseSegment(next == null ? "no_furniture" : "target_changed");
                current = next;
                if (current != null)
                {
                    current.isLooking = true;
                    current.lookCount++;
                    segment = new FurnitureGazeSegment
                    {
                        anchorId = current.anchorId, startSeconds = info.elapsedSeconds,
                        endSeconds = info.elapsedSeconds, endReason = "active"
                    };
                    segments.Add(segment);
                }
            }
            previousValid = true;
            lastSampleTime = now;
            return continuous;
        }

        private bool Advance(double now)
        {
            info.elapsedSeconds = Math.Max(info.elapsedSeconds, now - startTime);
            var delta = now - lastSampleTime;
            var continuous = previousValid && delta <= info.maxSampleGapSeconds;
            if (continuous)
            {
                info.validTrackingSeconds += delta;
                if (current != null)
                {
                    current.totalLookingSeconds += delta;
                    segment.endSeconds = info.elapsedSeconds;
                    segment.durationSeconds = segment.endSeconds - segment.startSeconds;
                }
            }
            else if (previousValid) CloseSegment("sample_gap");
            return continuous;
        }

        public void Suspend(double now, string reason)
        {
            if (!recording) return;
            // Close at the last observed valid sample, not the first invalid sample.
            CloseSegment(reason);
            previousValid = false;
            if (double.IsFinite(now))
            {
                lastSampleTime = Math.Max(lastSampleTime, now);
                info.elapsedSeconds = Math.Max(info.elapsedSeconds, now - startTime);
            }
        }

        public void End(double now, bool validTail, bool completed)
        {
            if (!recording) return;
            if (double.IsFinite(now) && now >= lastSampleTime)
            {
                if (validTail) Advance(now);
                info.elapsedSeconds = Math.Max(info.elapsedSeconds, now - startTime);
            }
            CloseSegment(completed ? "learning_ended" : "recording_stopped");
            info.completed = completed;
            recording = previousValid = false;
        }

        private void CloseSegment(string reason)
        {
            if (current != null) current.isLooking = false;
            if (segment != null) segment.endReason = reason;
            current = null;
            segment = null;
        }

        public void CopyTo(ExperimentSessionExport export)
        {
            // Export a detached snapshot; later samples must not mutate an earlier export.
            var copy = JsonUtility.FromJson<FurnitureGazeRecorder>(JsonUtility.ToJson(this));
            export.furnitureGazeRecording = copy.info;
            export.furnitureGazeSummaries = CalculateTotals(copy.summaries, copy.segments);
            export.furnitureGazeSegments = copy.segments;
        }

        // Rebuild totals from the intervals, grouped by stable furniture ID (not label).
        // This also supports loading an older session that only contains intervals.
        public static List<FurnitureGazeSummary> CalculateTotals(IEnumerable<FurnitureGazeSummary> furniture,
            IEnumerable<FurnitureGazeSegment> intervals)
        {
            var rows = new List<FurnitureGazeSummary>();
            var index = new Dictionary<string, FurnitureGazeSummary>(StringComparer.OrdinalIgnoreCase);
            if (furniture != null)
                foreach (var item in furniture)
                {
                    if (item == null || string.IsNullOrWhiteSpace(item.anchorId) || index.ContainsKey(item.anchorId)) continue;
                    var row = new FurnitureGazeSummary { anchorId = item.anchorId, furnitureLabel = item.furnitureLabel,
                        modelKey = item.modelKey, isLooking = item.isLooking };
                    index.Add(row.anchorId, row);
                    rows.Add(row);
                }
            if (intervals != null)
                foreach (var interval in intervals)
                {
                    if (interval == null || string.IsNullOrWhiteSpace(interval.anchorId) ||
                        !double.IsFinite(interval.durationSeconds) || interval.durationSeconds < 0) continue;
                    if (!index.TryGetValue(interval.anchorId, out var row))
                    {
                        row = new FurnitureGazeSummary { anchorId = interval.anchorId, furnitureLabel = interval.anchorId };
                        index.Add(row.anchorId, row);
                        rows.Add(row);
                    }
                    row.totalLookingSeconds += interval.durationSeconds;
                    row.lookCount++;
                }
            return rows;
        }

        public static string BuildSummaryCsv(ExperimentSessionExport export)
        {
            var csv = new StringBuilder("participant_id,session_id,condition,room_id,measurement,anchor_id,furniture_label,model_key,total_looking_seconds,look_count,valid_tracking_seconds,learning_elapsed_seconds,recording_started,recording_completed\n");
            foreach (var row in CalculateTotals(export.furnitureGazeSummaries, export.furnitureGazeSegments))
            {
                Prefix(csv, export);
                csv.Append(Quote(row.anchorId)).Append(',').Append(Quote(row.furnitureLabel)).Append(',')
                    .Append(Quote(row.modelKey)).Append(',').Append(Number(row.totalLookingSeconds)).Append(',')
                    .Append(row.lookCount).Append(',').Append(Number(export.furnitureGazeRecording.validTrackingSeconds)).Append(',')
                    .Append(Number(export.furnitureGazeRecording.elapsedSeconds)).Append(',')
                    .Append(export.furnitureGazeRecording.started ? '1' : '0').Append(',')
                    .Append(export.furnitureGazeRecording.completed ? '1' : '0').Append('\n');
            }
            return csv.ToString();
        }

        public static string BuildSegmentsCsv(ExperimentSessionExport export)
        {
            var csv = new StringBuilder("participant_id,session_id,condition,room_id,measurement,anchor_id,start_seconds,end_seconds,duration_seconds,end_reason\n");
            foreach (var row in export.furnitureGazeSegments)
            {
                Prefix(csv, export);
                csv.Append(Quote(row.anchorId)).Append(',').Append(Number(row.startSeconds)).Append(',')
                    .Append(Number(row.endSeconds)).Append(',').Append(Number(row.durationSeconds)).Append(',')
                    .Append(Quote(row.endReason)).Append('\n');
            }
            return csv.ToString();
        }

        private static void Prefix(StringBuilder csv, ExperimentSessionExport export)
        {
            csv.Append(Quote(export.participantId)).Append(',').Append(Quote(export.sessionId)).Append(',')
                .Append((int)export.condition).Append(',').Append(Quote(export.roomId)).Append(',')
                .Append(Quote(export.furnitureGazeRecording.measurement)).Append(',');
        }

        private static string Quote(string value) => "\"" + (value ?? string.Empty).Replace("\"", "\"\"") + "\"";
        private static string Number(double value) => value.ToString("0.000000", CultureInfo.InvariantCulture);
    }
}
