using System.Collections.Generic;
using EchoAfterlight.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EchoAfterlight.Player
{
    [RequireComponent(typeof(Collider2D))]
    [RequireComponent(typeof(PlayerController))]
    public sealed class PlayerCombat : MonoBehaviour
    {
        [Header("Attack")]
        [SerializeField] private int attackDamage = 1;
        [SerializeField] private float attackCooldown = 0.3f;
        [SerializeField] private float attackActiveTime = 0.1f;
        [SerializeField] private float attackRange = 1.25f;
        [SerializeField] private float attackHeight = 1f;
        [SerializeField] private LayerMask damageLayerMask = ~0;
        [SerializeField] private float hitStopDuration = 0.04f;

        private readonly HashSet<IDamageable> hitTargets = new HashSet<IDamageable>();
        private Collider2D bodyCollider;
        private PlayerController playerController;
        private InputAction attackAction;
        private float nextAttackTime;
        private float attackEndTime;
        private float timeScaleBeforeHitStop = 1f;
        private Coroutine hitStopRoutine;
        private bool isAttacking;
        private bool hitStopAppliedThisAttack;

        private void Awake()
        {
            bodyCollider = GetComponent<Collider2D>();
            playerController = GetComponent<PlayerController>();

            attackAction = new InputAction("Attack", InputActionType.Button);
            attackAction.AddBinding("<Keyboard>/j");
            attackAction.AddBinding("<Gamepad>/buttonWest");
        }

        private void OnEnable()
        {
            attackAction.Enable();
            attackAction.performed += OnAttackPerformed;
        }

        private void OnDisable()
        {
            attackAction.performed -= OnAttackPerformed;
            attackAction.Disable();

            if (hitStopRoutine != null)
            {
                StopCoroutine(hitStopRoutine);
                Time.timeScale = timeScaleBeforeHitStop;
                hitStopRoutine = null;
            }
        }

        private void Update()
        {
            if (!isAttacking)
            {
                return;
            }

            if (Time.time >= attackEndTime)
            {
                isAttacking = false;
                return;
            }

            HitDamageablesInRange();
        }

        private void OnAttackPerformed(InputAction.CallbackContext context)
        {
            if (Time.time < nextAttackTime)
            {
                return;
            }

            isAttacking = true;
            attackEndTime = Time.time + attackActiveTime;
            nextAttackTime = Time.time + attackCooldown;
            hitTargets.Clear();
            hitStopAppliedThisAttack = false;
            HitDamageablesInRange();
        }

        private void HitDamageablesInRange()
        {
            Collider2D[] hits = Physics2D.OverlapBoxAll(GetAttackCenter(), GetAttackSize(), 0f, damageLayerMask);
            bool hitAnyNewTarget = false;

            foreach (Collider2D hit in hits)
            {
                if (hit == bodyCollider)
                {
                    continue;
                }

                IDamageable damageable = hit.GetComponentInParent<IDamageable>();
                if (damageable != null && hitTargets.Add(damageable))
                {
                    damageable.TakeDamage(new DamageInfo(attackDamage, GetAttackDirection()));
                    hitAnyNewTarget = true;
                }
            }

            if (hitAnyNewTarget && !hitStopAppliedThisAttack)
            {
                hitStopAppliedThisAttack = true;
                StartHitStop();
            }
        }

        private Vector2 GetAttackCenter()
        {
            Bounds bounds = bodyCollider.bounds;
            float facingDirection = Mathf.Sign(playerController.FacingDirection);
            float xOffset = facingDirection * (bounds.extents.x + attackRange * 0.5f);
            return new Vector2(bounds.center.x + xOffset, bounds.center.y);
        }

        private Vector2 GetAttackSize()
        {
            return new Vector2(attackRange, attackHeight);
        }

        private Vector2 GetAttackDirection()
        {
            return new Vector2(Mathf.Sign(playerController.FacingDirection), 0f);
        }

        private void StartHitStop()
        {
            if (hitStopDuration <= 0f || hitStopRoutine != null)
            {
                return;
            }

            hitStopRoutine = StartCoroutine(HitStop());
        }

        private System.Collections.IEnumerator HitStop()
        {
            timeScaleBeforeHitStop = Time.timeScale;
            Time.timeScale = 0f;
            yield return new WaitForSecondsRealtime(hitStopDuration);
            Time.timeScale = timeScaleBeforeHitStop;
            hitStopRoutine = null;
        }

        private void OnDrawGizmosSelected()
        {
            Collider2D selectedCollider = bodyCollider != null ? bodyCollider : GetComponent<Collider2D>();
            PlayerController selectedController = playerController != null ? playerController : GetComponent<PlayerController>();

            if (selectedCollider == null || selectedController == null)
            {
                return;
            }

            Bounds bounds = selectedCollider.bounds;
            float facingDirection = Mathf.Sign(selectedController.FacingDirection);
            float xOffset = facingDirection * (bounds.extents.x + attackRange * 0.5f);

            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(
                new Vector3(bounds.center.x + xOffset, bounds.center.y, transform.position.z),
                GetAttackSize());
        }
    }
}
