using UnityEngine;

namespace EchoAfterlight.Visuals
{
    public sealed class HitImpactTarget : MonoBehaviour
    {
        [Tooltip("Optional world-space anchor used instead of the struck collider center.")]
        [SerializeField] private Transform impactPoint;

        [Tooltip("Local-space adjustment applied after resolving the collider center or anchor.")]
        [SerializeField] private Vector2 localOffset;

        public static Vector2 ResolvePosition(Collider2D hitCollider)
        {
            if (hitCollider == null)
            {
                return Vector2.zero;
            }

            HitImpactTarget target = hitCollider.GetComponent<HitImpactTarget>();
            if (target == null)
            {
                target = hitCollider.GetComponentInParent<HitImpactTarget>();
            }

            return target != null
                ? target.GetPosition(hitCollider)
                : (Vector2)hitCollider.bounds.center;
        }

        private Vector2 GetPosition(Collider2D hitCollider)
        {
            Vector2 basePosition = impactPoint != null
                ? (Vector2)impactPoint.position
                : (Vector2)hitCollider.bounds.center;
            return basePosition + (Vector2)transform.TransformVector(localOffset);
        }
    }
}
