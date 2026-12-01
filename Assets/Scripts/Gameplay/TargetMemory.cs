using UnityEngine;

namespace EchoAfterlight.Gameplay
{
    public sealed class TargetMemory
    {
        public bool HasPosition { get; private set; }
        public Vector2 Position { get; private set; }

        public void Remember(Vector2 position)
        {
            Position = position;
            HasPosition = true;
        }

        public void Clear()
        {
            HasPosition = false;
            Position = Vector2.zero;
        }
    }
}
