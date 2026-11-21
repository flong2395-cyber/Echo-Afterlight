using System.Collections.Generic;
using EchoAfterlight.Player;
using UnityEngine;

namespace EchoAfterlight.World
{
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class MovingPlatform : MonoBehaviour
    {
        public enum MovementMode
        {
            Horizontal,
            Vertical
        }

        public enum StartDirection
        {
            TowardB,
            TowardA
        }

        [SerializeField] private MovementMode movementMode = MovementMode.Horizontal;
        [SerializeField] private float distance = 6f;
        [SerializeField] private float speed = 2f;
        [SerializeField] private float waitTimeAtEnds = 0.4f;
        [SerializeField] private StartDirection startDirection = StartDirection.TowardB;
        [SerializeField] private float startDelay;

        private readonly HashSet<PlayerController> riders = new HashSet<PlayerController>();
        private readonly List<PlayerController> riderBuffer = new List<PlayerController>();

        private Rigidbody2D body;
        private BoxCollider2D platformCollider;
        private Vector2 pointA;
        private Vector2 pointB;
        private bool movingTowardB;
        private float waitUntil;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            platformCollider = GetComponent<BoxCollider2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            platformCollider.isTrigger = false;

            pointA = body.position;
            pointB = pointA + GetTravelDirection() * Mathf.Max(0f, distance);
            movingTowardB = startDirection == StartDirection.TowardB;
            if (!movingTowardB)
            {
                body.position = pointB;
            }

            waitUntil = Time.fixedTime + Mathf.Max(0f, startDelay);
        }

        private void FixedUpdate()
        {
            if (Time.fixedTime < waitUntil)
            {
                return;
            }

            Vector2 target = movingTowardB ? pointB : pointA;
            Vector2 currentPosition = body.position;
            Vector2 nextPosition = Vector2.MoveTowards(
                currentPosition,
                target,
                Mathf.Max(0f, speed) * Time.fixedDeltaTime);
            Vector2 movementDelta = nextPosition - currentPosition;

            MoveRiders(movementDelta);
            body.MovePosition(nextPosition);

            if (nextPosition != target)
            {
                return;
            }

            movingTowardB = !movingTowardB;
            waitUntil = Time.fixedTime + Mathf.Max(0f, waitTimeAtEnds);
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            PlayerController rider = ResolveRider(collision);
            if (rider == null)
            {
                return;
            }

            if (IsStandingOnPlatform(rider))
            {
                riders.Add(rider);
            }
            else
            {
                riders.Remove(rider);
            }
        }

        private void OnCollisionExit2D(Collision2D collision)
        {
            PlayerController rider = ResolveRider(collision);
            if (rider != null)
            {
                riders.Remove(rider);
            }
        }

        private void OnDisable()
        {
            riders.Clear();
        }

        private void MoveRiders(Vector2 movementDelta)
        {
            if (movementDelta.sqrMagnitude <= Mathf.Epsilon || riders.Count == 0)
            {
                return;
            }

            riderBuffer.Clear();
            foreach (PlayerController rider in riders)
            {
                if (rider != null && rider.isActiveAndEnabled && IsStandingOnPlatform(rider))
                {
                    rider.AddExternalMovement(movementDelta);
                    continue;
                }

                riderBuffer.Add(rider);
            }

            for (int i = 0; i < riderBuffer.Count; i++)
            {
                riders.Remove(riderBuffer[i]);
            }
        }

        private bool IsStandingOnPlatform(PlayerController rider)
        {
            Collider2D riderCollider = rider.GetComponent<Collider2D>();
            if (riderCollider == null)
            {
                return false;
            }

            Bounds riderBounds = riderCollider.bounds;
            Bounds platformBounds = platformCollider.bounds;
            float horizontalOverlap = Mathf.Min(riderBounds.max.x, platformBounds.max.x)
                - Mathf.Max(riderBounds.min.x, platformBounds.min.x);
            return horizontalOverlap > 0.01f
                && riderBounds.min.y >= platformBounds.max.y - 0.12f
                && riderBounds.center.y > platformBounds.center.y;
        }

        private static PlayerController ResolveRider(Collision2D collision)
        {
            PlayerController rider = collision.collider != null
                ? collision.collider.GetComponentInParent<PlayerController>()
                : null;
            return rider ?? (collision.otherCollider != null
                ? collision.otherCollider.GetComponentInParent<PlayerController>()
                : null);
        }

        private Vector2 GetTravelDirection()
        {
            return movementMode == MovementMode.Horizontal
                ? Vector2.right
                : Vector2.up;
        }

        private void OnDrawGizmos()
        {
            Vector3 gizmoPointA = Application.isPlaying
                ? (Vector3)pointA
                : transform.position;
            Vector3 gizmoPointB = gizmoPointA + (Vector3)(GetTravelDirection() * Mathf.Max(0f, distance));

            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(gizmoPointA, 0.14f);
            Gizmos.DrawWireSphere(gizmoPointB, 0.14f);
            Gizmos.DrawLine(gizmoPointA, gizmoPointB);
        }
    }
}
