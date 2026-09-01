using UnityEngine;

namespace EchoAfterlight.Gameplay
{
    public enum EnemyPerceptionState
    {
        None,
        DetectionReaction,
        Suspicious,
        AlertedWithLineOfSight,
        AlertedLastKnownPosition,
        SearchPause
    }

    public sealed class EnemyAlertIndicator : MonoBehaviour
    {
        [SerializeField] private BasicEnemyAI basicEnemy;
        [SerializeField] private RangedEnemyAI rangedEnemy;
        [SerializeField] private FlyingEnemyAI flyingEnemy;
        [SerializeField] private SpriteRenderer indicatorRenderer;
        [SerializeField] private float indicatorSize = 0.3f;

        private void Awake()
        {
            if (indicatorRenderer == null)
            {
                indicatorRenderer = GetComponent<SpriteRenderer>();
            }

            transform.localScale = Vector3.one * indicatorSize;
            SetState(EnemyPerceptionState.None);
        }

        private void LateUpdate()
        {
            EnemyPerceptionState state = basicEnemy != null
                ? basicEnemy.PerceptionState
                : rangedEnemy != null
                    ? rangedEnemy.PerceptionState
                    : flyingEnemy != null
                        ? flyingEnemy.PerceptionState
                        : EnemyPerceptionState.None;

            SetState(state);
        }

        private void SetState(EnemyPerceptionState state)
        {
            if (indicatorRenderer == null)
            {
                return;
            }

            indicatorRenderer.enabled = state != EnemyPerceptionState.None;
            indicatorRenderer.color = state switch
            {
                EnemyPerceptionState.DetectionReaction => Color.yellow,
                EnemyPerceptionState.Suspicious => new Color(0.75f, 0.2f, 1f, 1f),
                EnemyPerceptionState.AlertedWithLineOfSight => Color.red,
                EnemyPerceptionState.AlertedLastKnownPosition => new Color(1f, 0.45f, 0.05f, 1f),
                EnemyPerceptionState.SearchPause => new Color(0.4f, 0.85f, 1f, 1f),
                _ => Color.white
            };
        }
    }
}
