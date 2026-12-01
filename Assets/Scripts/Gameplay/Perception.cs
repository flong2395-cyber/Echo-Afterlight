using UnityEngine;

namespace EchoAfterlight.Gameplay
{
    public static class Perception
    {
        public static bool IsWithinInitialDetectionRange(float targetDeltaX, float horizontalDistance, float facingDirection, float detectionRange, float frontMultiplier, float rearMultiplier)
        {
            float multiplier = targetDeltaX * facingDirection >= 0f ? frontMultiplier : rearMultiplier;
            return horizontalDistance <= detectionRange * multiplier;
        }

        public static bool HasLineOfSight(Collider2D bodyCollider, Transform owner, Transform target, LayerMask worldMask, RaycastHit2D[] hits)
        {
            Vector2 origin = bodyCollider.bounds.center;
            Collider2D targetCollider = target.GetComponentInChildren<Collider2D>();
            Vector2 targetPoint = targetCollider != null ? (Vector2)targetCollider.bounds.center : (Vector2)target.position;
            Vector2 offset = targetPoint - origin;
            float distance = offset.magnitude;
            if (distance <= Mathf.Epsilon) return true;
            var filter = new ContactFilter2D { useLayerMask = true, layerMask = worldMask, useTriggers = false };
            int count = Physics2D.Raycast(origin, offset / distance, filter, hits, distance);
            Collider2D nearest = null;
            float nearestDistance = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                RaycastHit2D hit = hits[i];
                Collider2D collider = hit.collider;
                if (collider == null || collider == bodyCollider || collider.transform == owner || collider.transform.IsChildOf(owner)) continue;
                if (collider.GetComponentInParent<DamageableDummy>() != null && !IsTargetCollider(collider, target)) continue;
                if (hit.distance < nearestDistance) { nearestDistance = hit.distance; nearest = collider; }
            }
            return nearest != null && IsTargetCollider(nearest, target);
        }

        public static bool IsNoiseOccluded(Collider2D bodyCollider, Transform owner, Transform target, Vector2 noisePosition, LayerMask worldMask, RaycastHit2D[] hits)
        {
            Vector2 origin = bodyCollider.bounds.center;
            Vector2 offset = noisePosition - origin;
            float distance = offset.magnitude;
            if (Mathf.Approximately(distance, 0f)) return false;
            var filter = new ContactFilter2D { useLayerMask = true, layerMask = worldMask, useTriggers = false };
            int count = Physics2D.Raycast(origin, offset / distance, filter, hits, distance);
            for (int i = 0; i < count; i++)
            {
                Collider2D collider = hits[i].collider;
                if (collider == bodyCollider || collider.transform == owner || collider.transform.IsChildOf(owner) || IsTargetCollider(collider, target)) continue;
                return true;
            }
            return false;
        }

        private static bool IsTargetCollider(Collider2D collider, Transform target)
        {
            return target != null && collider.transform.IsChildOf(target);
        }
    }
}
