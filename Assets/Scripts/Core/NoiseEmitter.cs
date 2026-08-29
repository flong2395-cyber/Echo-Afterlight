using System;
using UnityEngine;

namespace EchoAfterlight.Core
{
    public readonly struct NoiseEvent
    {
        public NoiseEvent(Vector2 position, float radius)
        {
            Position = position;
            Radius = radius;
        }

        public Vector2 Position { get; }
        public float Radius { get; }
    }

    public static class NoiseEmitter
    {
        public static event Action<NoiseEvent> NoiseEmitted;

        public static void Emit(Vector2 position, float radius)
        {
            NoiseEmitted?.Invoke(new NoiseEvent(position, radius));
        }
    }
}
