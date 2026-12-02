using UnityEngine;

namespace EchoAfterlight.Gameplay
{
    public static class SpatialQueries
    {
        public static int OverlapBox(Vector2 center, Vector2 size, float angle, ContactFilter2D filter, Collider2D[] results)
        {
            return Physics2D.OverlapBox(center, size, angle, filter, results);
        }

        public static int Raycast(Vector2 origin, Vector2 direction, ContactFilter2D filter, RaycastHit2D[] results, float distance)
        {
            return Physics2D.Raycast(origin, direction, filter, results, distance);
        }
    }
}
