using System;
using UnityEngine;

namespace MemPalaceLLM
{
    [Serializable]
    public sealed class FurnitureGazeSummary
    {
        public string anchorId;
        public string furnitureLabel;
        public string modelKey;
        public bool isLooking;
        public double totalLookingSeconds;
        public int lookCount;
    }

    [Serializable]
    public sealed class FurnitureGazeSegment
    {
        public string anchorId;
        public double startSeconds;
        public double endSeconds;
        public double durationSeconds;
        public string endReason;
    }

    [Serializable]
    public sealed class FurnitureGazeRecordingInfo
    {
        public int schemaVersion = 1;
        public string measurement = "head_camera_forward";
        public string clock = "realtime_seconds_since_learning_start";
        public string startedAtUtc;
        public bool started;
        public bool completed;
        public double elapsedSeconds;
        public double validTrackingSeconds;
        public double maxSampleGapSeconds;
        public float maxRayDistanceMeters;
    }

    /// <summary>
    /// Learning-only sampling events for research subscribers. Coordinates are Unity
    /// world space; never connect a path across !continuous. BirdView stores a wider
    /// VR timeline and its learningStartSeconds offset aligns it with these events.
    /// </summary>
    public readonly struct VrStudyPoseSample
    {
        public readonly double elapsedSeconds;
        public readonly Vector3 position;
        public readonly Vector3 forward;
        public readonly bool trackingValid;
        public readonly bool continuous;
        public readonly string lookingAtAnchorId;

        public VrStudyPoseSample(double elapsed, Vector3 position, Vector3 forward,
            bool valid, bool continuous, string anchorId)
        {
            elapsedSeconds = elapsed;
            this.position = position;
            this.forward = forward;
            trackingValid = valid;
            this.continuous = continuous;
            lookingAtAnchorId = anchorId;
        }
    }
}
