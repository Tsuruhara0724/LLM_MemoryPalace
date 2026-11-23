using System;
using System.Collections.Generic;

namespace MemPalaceLLM
{
    public enum VignetteSweepDirection { Narrowing, Widening }
    public enum VignetteTestPhase { Ready, Running, Paused, Complete, Aborted }

    /// <summary>Two continuous sweeps; every accepted level is retained, without ranking.</summary>
    public sealed class VignetteTestSession
    {
        public const int LevelCount = 10;
        public const int RoundCount = 2;
        public const float SecondsPerLevel = 15f;
        public readonly string id = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss") + "_" + Guid.NewGuid().ToString("N").Substring(0, 8);
        public readonly VignetteSweepDirection direction;
        public readonly float[] fovLevels = new float[LevelCount];
        public readonly List<int>[] selectedLevels = { new(), new() };
        public VignetteTestPhase State { get; private set; } = VignetteTestPhase.Ready;
        public bool Started { get; private set; }
        public int round { get; private set; } = 1;
        public int step { get; private set; }
        public float levelSeconds { get; private set; }

        public int Level => direction == VignetteSweepDirection.Narrowing ? step + 1 : LevelCount - step;
        public float CurrentFov => fovLevels[Level - 1];

        public VignetteTestSession(VignetteSweepDirection order, float maximumFov, float minimumFov)
        {
            if (!float.IsFinite(maximumFov) || !float.IsFinite(minimumFov) ||
                minimumFov <= 0f || maximumFov <= minimumFov)
                throw new ArgumentOutOfRangeException(nameof(maximumFov));
            direction = order;
            for (var i = 0; i < LevelCount; i++)
                fovLevels[i] = maximumFov + (minimumFov - maximumFov) * i / (LevelCount - 1);
        }

        public void Start()
        {
            if (State != VignetteTestPhase.Ready) return;
            Started = true;
            State = VignetteTestPhase.Running;
        }

        public void Pause()
        {
            if (State != VignetteTestPhase.Running) return;
            State = VignetteTestPhase.Paused;
        }

        public void Resume()
        {
            if (State == VignetteTestPhase.Paused) State = VignetteTestPhase.Running;
        }

        public void Tick(float seconds)
        {
            if (!float.IsFinite(seconds) || seconds < 0f) return;
            if (State != VignetteTestPhase.Running) return;
            levelSeconds += seconds;
            if (levelSeconds < SecondsPerLevel) return;
            // Advance once per rendered frame, so a stall cannot silently skip a level.
            levelSeconds = 0f;
            step++;
            if (step < LevelCount) return;
            if (round == RoundCount)
            {
                State = VignetteTestPhase.Complete;
                // Retain a valid final level for the result view.
                step = LevelCount - 1;
            }
            else
            {
                round++;
                step = 0;
            }
        }

        public bool Mark()
        {
            if (State != VignetteTestPhase.Running) return false;
            var choices = selectedLevels[round - 1];
            if (!choices.Contains(Level)) choices.Add(Level);
            return true;
        }

        public void Abort()
        {
            if (State == VignetteTestPhase.Complete || State == VignetteTestPhase.Aborted) return;
            State = VignetteTestPhase.Aborted;
        }
    }
}
