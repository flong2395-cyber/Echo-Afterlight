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
        [System.Serializable]
        private struct SwordAttackStep
        {
            public int damage;
            public float activeTime;
            public float recoveryTime;
            public float knockbackMultiplier;
            public float hitStopDuration;
            public Vector2 visualLocalPosition;
            public Vector2 visualLocalScale;
            public float visualRotationDegrees;
        }

        [Header("Attack")]
        [SerializeField] private Transform swordSwingVisual;
        [SerializeField] private float attackRange = 1.25f;
        [SerializeField] private float attackHeight = 1f;
        [SerializeField] private LayerMask damageLayerMask = ~0;

        [Header("Combo")]
        [SerializeField] private float comboResetTime = 0.55f;
        [SerializeField] private SwordAttackStep attack1 = new SwordAttackStep
        {
            damage = 1,
            activeTime = 0.08f,
            recoveryTime = 0.2f,
            knockbackMultiplier = 0.8f,
            hitStopDuration = 0.025f,
            visualLocalPosition = new Vector2(0.95f, 0.05f),
            visualLocalScale = new Vector2(1.55f, 0.18f),
            visualRotationDegrees = -25f
        };
        [SerializeField] private SwordAttackStep attack2 = new SwordAttackStep
        {
            damage = 1,
            activeTime = 0.09f,
            recoveryTime = 0.22f,
            knockbackMultiplier = 1f,
            hitStopDuration = 0.03f,
            visualLocalPosition = new Vector2(1f, 0.05f),
            visualLocalScale = new Vector2(1.55f, 0.2f),
            visualRotationDegrees = 0f
        };
        [SerializeField] private SwordAttackStep attack3 = new SwordAttackStep
        {
            damage = 1,
            activeTime = 0.12f,
            recoveryTime = 0.3f,
            knockbackMultiplier = 1.4f,
            hitStopDuration = 0.05f,
            visualLocalPosition = new Vector2(1.05f, 0.15f),
            visualLocalScale = new Vector2(1.7f, 0.22f),
            visualRotationDegrees = 25f
        };

        private readonly HashSet<IDamageable> hitTargets = new HashSet<IDamageable>();
        private Collider2D bodyCollider;
        private PlayerController playerController;
        private InputAction attackAction;
        private SwordAttackStep currentAttack;
        private float nextAttackTime;
        private float attackEndTime;
        private float swordSwingVisualEndTime;
        private float comboResetAt;
        private float timeScaleBeforeHitStop = 1f;
        private Coroutine hitStopRoutine;
        private int nextComboIndex;
        private bool isAttacking;
        private bool hitStopAppliedThisAttack;
        private bool resetComboWhenAttackEnds;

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

            ResetCombo();
            HideSwordSwingVisual();
        }

        private void Update()
        {
            ResetComboIfExpired();
            UpdateSwordSwingVisual();

            if (!isAttacking)
            {
                return;
            }

            if (Time.time >= attackEndTime)
            {
                isAttacking = false;
                HideSwordSwingVisual();
                if (resetComboWhenAttackEnds)
                {
                    ResetCombo();
                }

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

            ResetComboIfExpired();
            SwordAttackStep attack = GetNextAttack();
            isAttacking = true;
            currentAttack = attack;
            attackEndTime = Time.time + attack.activeTime;
            nextAttackTime = Time.time + attack.recoveryTime;
            comboResetAt = Time.time + comboResetTime;
            resetComboWhenAttackEnds = nextComboIndex == 2;
            nextComboIndex++;
            hitTargets.Clear();
            hitStopAppliedThisAttack = false;
            ShowSwordSwingVisual(attack);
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
                    damageable.TakeDamage(new DamageInfo(
                        currentAttack.damage,
                        GetAttackDirection(),
                        currentAttack.knockbackMultiplier));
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
            if (currentAttack.hitStopDuration <= 0f || hitStopRoutine != null)
            {
                return;
            }

            hitStopRoutine = StartCoroutine(HitStop());
        }

        private System.Collections.IEnumerator HitStop()
        {
            timeScaleBeforeHitStop = Time.timeScale;
            Time.timeScale = 0f;
            yield return new WaitForSecondsRealtime(currentAttack.hitStopDuration);
            Time.timeScale = timeScaleBeforeHitStop;
            hitStopRoutine = null;
        }

        private SwordAttackStep GetNextAttack()
        {
            if (nextComboIndex == 1)
            {
                return attack2;
            }

            return nextComboIndex == 2 ? attack3 : attack1;
        }

        private void ResetComboIfExpired()
        {
            if (nextComboIndex > 0 && Time.time >= comboResetAt)
            {
                ResetCombo();
            }
        }

        private void ResetCombo()
        {
            nextComboIndex = 0;
            comboResetAt = 0f;
            resetComboWhenAttackEnds = false;
        }

        private void ShowSwordSwingVisual(SwordAttackStep attack)
        {
            if (swordSwingVisual == null)
            {
                return;
            }

            float facingDirection = Mathf.Sign(playerController.FacingDirection);
            Vector2 visualPosition = attack.visualLocalPosition;
            Vector2 visualScale = attack.visualLocalScale;

            swordSwingVisual.localPosition = new Vector3(
                Mathf.Abs(visualPosition.x) * facingDirection,
                visualPosition.y,
                0f);
            swordSwingVisual.localScale = new Vector3(
                Mathf.Abs(visualScale.x),
                visualScale.y,
                1f);
            swordSwingVisual.localRotation = Quaternion.Euler(
                0f,
                0f,
                attack.visualRotationDegrees * facingDirection);
            swordSwingVisualEndTime = Time.time + attack.activeTime;
            swordSwingVisual.gameObject.SetActive(true);
        }

        private void UpdateSwordSwingVisual()
        {
            if (swordSwingVisual != null
                && swordSwingVisual.gameObject.activeSelf
                && Time.time >= swordSwingVisualEndTime)
            {
                HideSwordSwingVisual();
            }
        }

        private void HideSwordSwingVisual()
        {
            if (swordSwingVisual != null)
            {
                swordSwingVisual.gameObject.SetActive(false);
            }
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
