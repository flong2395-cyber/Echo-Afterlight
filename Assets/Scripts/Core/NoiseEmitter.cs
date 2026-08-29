using System;
using UnityEngine;

namespace EchoAfterlight.Core
{
    public enum NoisePriority
    {
        Attack = 1,
        Dash = 2,
        HardLanding = 3
    }

    public readonly struct NoiseEvent
    {
        public NoiseEvent(Vector2 position, float radius, NoisePriority priority)
        {
            Position = position;
            Radius = radius;
            Priority = priority;
        }

        public Vector2 Position { get; }
        public float Radius { get; }
        public NoisePriority Priority { get; }
    }

    public static class NoiseEmitter
    {
        public static event Action<NoiseEvent> NoiseEmitted;

        public static void Emit(Vector2 position, float radius, NoisePriority priority)
        {
            NoiseEmitted?.Invoke(new NoiseEvent(position, radius, priority));
        }
    }
}
