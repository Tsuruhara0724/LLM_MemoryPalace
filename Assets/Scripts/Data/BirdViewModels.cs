using System;
using System.Collections.Generic;
using UnityEngine;

namespace MemPalaceLLM
{
    [Serializable]
    public sealed class BirdViewFootprint
    {
        public string id;
        public string label;
        public string kind; // floor, wall, furniture
        public Vector2[] vertices; // World X/Z, in metres; includes furniture rotation.
    }

    [Serializable]
    public sealed class BirdViewSample
    {
        public double elapsedSeconds;
        public Vector3 position;
        public Vector3 headForward;
        public Vector2 movementDirection; // From displacement, never inferred from head direction.
        public bool trackingValid;
        public int segmentId;
        public string phase;
        public int learningRound; // 1: furniture cue, 2: Spanish-word cue, 0: other/legacy-unclassified.
        public string lookingAtAnchorId;
        public string breakReason;
    }

    [Serializable]
    public sealed class BirdViewRecording
    {
        public int schemaVersion = 2;
        public bool recordsLearningRounds; // False for archives that predate round labels.
        public string coordinateSystem = "unity_world_xz_meters";
        public string clock = "realtime_seconds_since_vr_room_entry";
        public string startedAtUtc;
        public string roomId;
        public string roomName;
        public bool started;
        public bool completed;
        public double durationSeconds;
        public double validTrackingSeconds;
        public double learningStartSeconds = -1;
        public double learningEndSeconds = -1;
        public double sampleIntervalSeconds;
        public double maxSampleGapSeconds;
        public float discontinuityDistanceMeters;
        public double totalDistanceMeters;
        public List<BirdViewFootprint> layout = new();
        public List<BirdViewSample> samples = new();
    }
}
