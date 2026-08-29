using System.Collections.Generic;
using EchoAfterlight.Camera;
using EchoAfterlight.Core;
using EchoAfterlight.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EchoAfterlight.Player
{
    [RequireComponent(typeof(Collider2D))]
    [RequireComponent(typeof(PlayerController))]
    [RequireComponent(typeof(PlayerEnergy))]
    public sealed class PlayerCombat : MonoBehaviour
    {
        private enum AttackDirection
        {
            Horizontal,
            Up,
            Down
        }

        private enum ChargedSlashState
        {
            None,
            Charging,
            FullyCharged
        }

        [System.Serializable]
        private struct SwordAttackStep
        {
            public int damage;
            public float activeTime;
            public float recoveryTime;
            public float knockbackMultiplier;
            public float hitStopDuration;
            public float staggerDuration;
            public float cameraShakeIntensity;
            public float cameraShakeDuration;
            public Vector2 visualLocalPosition;
            public Vector2 visualLocalScale;
            public float visualRotationDegrees;
        }

        [Header("Attack")]
        [SerializeField] private CameraFollow cameraFollow;
        [SerializeField] private Transform swordSwingVisual;
        [SerializeField] private float attackRange = 1.25f;
        [SerializeField] private float attackHeight = 1f;
        [SerializeField] private float verticalInputThreshold = 0.5f;
        [SerializeField] private float groundCheckDistance = 0.08f;
        [SerializeField] private float attackBufferTime = 0.12f;
        [SerializeField] private float hitConfirmFlashDuration = 0.05f;
        [SerializeField] private float attackNoiseRadius = 4f;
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
            staggerDuration = 0f,
            cameraShakeIntensity = 0.012f,
            cameraShakeDuration = 0.035f,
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
            staggerDuration = 0.08f,
            cameraShakeIntensity = 0.018f,
            cameraShakeDuration = 0.04f,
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
            staggerDuration = 0.22f,
            cameraShakeIntensity = 0.03f,
            cameraShakeDuration = 0.05f,
            visualLocalPosition = new Vector2(1.05f, 0.15f),
            visualLocalScale = new Vector2(1.7f, 0.22f),
            visualRotationDegrees = 25f
        };

        [Header("Directional Attacks")]
        [SerializeField] private SwordAttackStep upAttack = new SwordAttackStep
        {
            damage = 1,
            activeTime = 0.1f,
            recoveryTime = 0.24f,
            knockbackMultiplier = 1f,
            hitStopDuration = 0.03f,
            staggerDuration = 0.1f,
            cameraShakeIntensity = 0.015f,
            cameraShakeDuration = 0.04f,
            visualLocalPosition = new Vector2(0.1f, 0.9f),
            visualLocalScale = new Vector2(0.22f, 1.05f),
            visualRotationDegrees = -10f
        };
        [SerializeField] private SwordAttackStep downAttack = new SwordAttackStep
        {
            damage = 1,
            activeTime = 0.12f,
            recoveryTime = 0.26f,
            knockbackMultiplier = 1f,
            hitStopDuration = 0.03f,
            staggerDuration = 0.1f,
            cameraShakeIntensity = 0.02f,
            cameraShakeDuration = 0.04f,
            visualLocalPosition = new Vector2(0.1f, -0.9f),
            visualLocalScale = new Vector2(0.22f, 1.05f),
            visualRotationDegrees = 10f
        };

        [Header("Pogo")]
        [SerializeField] private float pogoVelocity = 10f;

        [Header("Energy Gain")]
        [SerializeField] private float energyGainA1 = 6f;
        [SerializeField] private float energyGainA2 = 8f;
        [SerializeField] private float energyGainA3 = 12f;
        [SerializeField] private float energyGainUp = 8f;
        [SerializeField] private float energyGainDown = 8f;

        [Header("Energy Slash")]
        [SerializeField] private float energySlashCost = 25f;
        [SerializeField] private int energySlashDamage = 2;
        [SerializeField] private float energySlashRange = 2f;
        [SerializeField] private float energySlashHeight = 1.2f;
        [SerializeField] private float energySlashActiveTime = 0.15f;
        [SerializeField] private float energySlashRecoveryTime = 0.35f;
        [SerializeField] private float energySlashCooldown = 0.5f;
        [SerializeField] private float energySlashKnockbackMultiplier = 1.5f;
        [SerializeField] private float energySlashStaggerDuration = 0.2f;
        [SerializeField] private Vector2 energySlashVisualLocalPosition = new Vector2(1.35f, 0.05f);
        [SerializeField] private Vector2 energySlashVisualLocalScale = new Vector2(2.6f, 0.35f);
        [SerializeField] private Color energySlashColor = new Color(0.15f, 0.9f, 1f, 1f);

        [Header("Charged Slash")]
        [SerializeField] private float chargedSlashChargeTime = 0.65f;
        [SerializeField] private float chargedSlashCost = 35f;
        [SerializeField] private int chargedSlashDamage = 3;
        [SerializeField] private float chargedSlashRange = 1.8f;
        [SerializeField] private float chargedSlashHeight = 1.3f;
        [SerializeField] private float chargedSlashActiveTime = 0.18f;
        [SerializeField] private float chargedSlashRecoveryTime = 0.45f;
        [SerializeField] private float chargedSlashCooldown = 0.6f;
        [SerializeField] private float chargedSlashKnockbackMultiplier = 2f;
        [SerializeField] private float chargedSlashStaggerDuration = 0.3f;
        [SerializeField] private Vector2 chargedSlashVisualLocalPosition = new Vector2(1.25f, 0.05f);
        [SerializeField] private Vector2 chargedSlashVisualLocalScale = new Vector2(3.1f, 0.42f);
        [SerializeField] private Color chargedSlashChargeColor = new Color(0.15f, 0.75f, 0.9f, 0.45f);
        [SerializeField] private Color chargedSlashFullChargeColor = new Color(0.65f, 1f, 1f, 1f);

        private readonly HashSet<IDamageable> hitTargets = new HashSet<IDamageable>();
        private readonly RaycastHit2D[] groundHits = new RaycastHit2D[4];
        private Collider2D bodyCollider;
        private PlayerController playerController;
        private PlayerHealth playerHealth;
        private PlayerEnergy playerEnergy;
        private SpriteRenderer swordSwingRenderer;
        private InputAction attackAction;
        private InputAction attackDirectionAction;
        private InputAction energySlashAction;
        private InputAction chargedSlashAction;
        private SwordAttackStep currentAttack;
        private AttackDirection currentAttackDirection;
        private AttackDirection bufferedAttackDirection;
        private float nextAttackTime;
        private float nextEnergySlashTime;
        private float nextChargedSlashTime;
        private float attackEndTime;
        private float swordSwingVisualEndTime;
        private float comboResetAt;
        private float attackBufferExpiresAt;
        private float hitConfirmFlashEndsAt;
        private float currentEnergyGain;
        private float currentAttackRange;
        private float currentAttackHeight;
        private float chargedSlashChargeElapsed;
        private float timeScaleBeforeHitStop = 1f;
        private Color swordSwingNormalColor;
        private Color currentAttackVisualColor;
        private Coroutine hitStopRoutine;
        private int nextComboIndex;
        private bool isAttacking;
        private bool hitConfirmAppliedThisAttack;
        private bool hitStopAppliedThisAttack;
        private bool pogoAppliedThisAttack;
        private bool currentAttackGeneratesEnergy;
        private bool resetComboWhenAttackEnds;
        private bool hasBufferedAttack;
        private ChargedSlashState chargedSlashState;

        private void Awake()
        {
            bodyCollider = GetComponent<Collider2D>();
            playerController = GetComponent<PlayerController>();
            playerHealth = GetComponent<PlayerHealth>();
            playerEnergy = GetComponent<PlayerEnergy>();

            if (swordSwingVisual != null)
            {
                swordSwingRenderer = swordSwingVisual.GetComponent<SpriteRenderer>();
                if (swordSwingRenderer != null)
                {
                    swordSwingNormalColor = swordSwingRenderer.color;
                }
            }

            attackAction = new InputAction("Attack", InputActionType.Button);
            attackAction.AddBinding("<Keyboard>/j");
            attackAction.AddBinding("<Gamepad>/buttonWest");

            energySlashAction = new InputAction("Energy Slash", InputActionType.Button);
            energySlashAction.AddBinding("<Keyboard>/k");
            energySlashAction.AddBinding("<Gamepad>/buttonNorth");

            chargedSlashAction = new InputAction("Charged Slash", InputActionType.Button);
            chargedSlashAction.AddBinding("<Keyboard>/l");
            chargedSlashAction.AddBinding("<Gamepad>/rightShoulder");

            attackDirectionAction = new InputAction(
                "Attack Direction",
                InputActionType.Value,
                expectedControlType: "Axis");
            attackDirectionAction.AddCompositeBinding("1DAxis")
                .With("Negative", "<Keyboard>/s")
                .With("Negative", "<Keyboard>/downArrow")
                .With("Positive", "<Keyboard>/w")
                .With("Positive", "<Keyboard>/upArrow");
            attackDirectionAction.AddBinding("<Gamepad>/leftStick/y");
        }

        private void OnEnable()
        {
            attackDirectionAction.Enable();
            attackAction.Enable();
            energySlashAction.Enable();
            chargedSlashAction.Enable();
            attackAction.performed += OnAttackPerformed;
            energySlashAction.performed += OnEnergySlashPerformed;
            chargedSlashAction.started += OnChargedSlashStarted;
            chargedSlashAction.canceled += OnChargedSlashCanceled;
            if (playerHealth != null)
            {
                playerHealth.Damaged += HandlePlayerDamaged;
            }
        }

        private void OnDisable()
        {
            attackAction.performed -= OnAttackPerformed;
            energySlashAction.performed -= OnEnergySlashPerformed;
            chargedSlashAction.started -= OnChargedSlashStarted;
            chargedSlashAction.canceled -= OnChargedSlashCanceled;
            attackAction.Disable();
            attackDirectionAction.Disable();
            energySlashAction.Disable();
            chargedSlashAction.Disable();
            if (playerHealth != null)
            {
                playerHealth.Damaged -= HandlePlayerDamaged;
            }

            if (hitStopRoutine != null)
            {
                StopCoroutine(hitStopRoutine);
                Time.timeScale = timeScaleBeforeHitStop;
                hitStopRoutine = null;
            }

            ResetCombo();
            ClearAttackBuffer();
            CancelChargedSlashCharge();
            HideSwordSwingVisual();
        }

        private void Update()
        {
            ResetComboIfExpired();
            UpdateAttackBuffer();
            UpdateHitConfirmFlash();
            UpdateSwordSwingVisual();
            UpdateChargedSlashCharge();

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
            if (chargedSlashState != ChargedSlashState.None)
            {
                return;
            }

            AttackDirection requestedDirection = ReadRequestedAttackDirection();

            if (Time.time < nextAttackTime)
            {
                BufferAttack(requestedDirection);
                return;
            }

            ClearAttackBuffer();
            ExecuteRequestedAttack(requestedDirection);
        }

        private void OnEnergySlashPerformed(InputAction.CallbackContext context)
        {
            if (chargedSlashState != ChargedSlashState.None)
            {
                return;
            }

            if (Time.time < nextAttackTime || Time.time < nextEnergySlashTime)
            {
                return;
            }

            if (!playerEnergy.TrySpendEnergy(energySlashCost))
            {
                return;
            }

            ClearAttackBuffer();
            nextEnergySlashTime = Time.time + energySlashCooldown;
            SwordAttackStep energySlash = new SwordAttackStep
            {
                damage = energySlashDamage,
                activeTime = energySlashActiveTime,
                recoveryTime = energySlashRecoveryTime,
                knockbackMultiplier = energySlashKnockbackMultiplier,
                hitStopDuration = 0f,
                staggerDuration = energySlashStaggerDuration,
                cameraShakeIntensity = 0f,
                cameraShakeDuration = 0f,
                visualLocalPosition = energySlashVisualLocalPosition,
                visualLocalScale = energySlashVisualLocalScale,
                visualRotationDegrees = 0f
            };
            BeginAttack(
                energySlash,
                AttackDirection.Horizontal,
                0f,
                energySlashRange,
                energySlashHeight,
                false,
                false,
                energySlashColor);
        }

        private void OnChargedSlashStarted(InputAction.CallbackContext context)
        {
            if (chargedSlashState != ChargedSlashState.None
                || isAttacking
                || Time.time < nextAttackTime
                || Time.time < nextChargedSlashTime)
            {
                return;
            }

            chargedSlashState = ChargedSlashState.Charging;
            chargedSlashChargeElapsed = 0f;
            ShowChargedSlashChargeVisual(0f);
        }

        private void OnChargedSlashCanceled(InputAction.CallbackContext context)
        {
            if (chargedSlashState == ChargedSlashState.Charging)
            {
                CancelChargedSlashCharge();
                return;
            }

            if (chargedSlashState != ChargedSlashState.FullyCharged)
            {
                return;
            }

            if (!playerEnergy.TrySpendEnergy(chargedSlashCost))
            {
                CancelChargedSlashCharge();
                return;
            }

            ClearAttackBuffer();
            nextChargedSlashTime = Time.time + chargedSlashCooldown;
            chargedSlashState = ChargedSlashState.None;
            SwordAttackStep chargedSlash = new SwordAttackStep
            {
                damage = chargedSlashDamage,
                activeTime = chargedSlashActiveTime,
                recoveryTime = chargedSlashRecoveryTime,
                knockbackMultiplier = chargedSlashKnockbackMultiplier,
                hitStopDuration = 0f,
                staggerDuration = chargedSlashStaggerDuration,
                cameraShakeIntensity = 0f,
                cameraShakeDuration = 0f,
                visualLocalPosition = chargedSlashVisualLocalPosition,
                visualLocalScale = chargedSlashVisualLocalScale,
                visualRotationDegrees = 0f
            };
            BeginAttack(
                chargedSlash,
                AttackDirection.Horizontal,
                0f,
                chargedSlashRange,
                chargedSlashHeight,
                false,
                false,
                chargedSlashFullChargeColor);
        }

        private AttackDirection ReadRequestedAttackDirection()
        {
            float verticalInput = attackDirectionAction.ReadValue<float>();
            if (verticalInput >= verticalInputThreshold)
            {
                return AttackDirection.Up;
            }

            return verticalInput <= -verticalInputThreshold
                ? AttackDirection.Down
                : AttackDirection.Horizontal;
        }

        private void ExecuteRequestedAttack(AttackDirection requestedDirection)
        {
            if (requestedDirection == AttackDirection.Up)
            {
                StartDirectionalAttack(upAttack, AttackDirection.Up);
                return;
            }

            if (requestedDirection == AttackDirection.Down && !IsGrounded())
            {
                StartDirectionalAttack(downAttack, AttackDirection.Down);
                return;
            }

            StartHorizontalAttack();
        }

        private void BufferAttack(AttackDirection requestedDirection)
        {
            if (attackBufferTime <= 0f)
            {
                return;
            }

            bufferedAttackDirection = requestedDirection;
            attackBufferExpiresAt = Time.time + attackBufferTime;
            hasBufferedAttack = true;
        }

        private void UpdateAttackBuffer()
        {
            if (chargedSlashState != ChargedSlashState.None)
            {
                return;
            }

            if (!hasBufferedAttack)
            {
                return;
            }

            if (Time.time > attackBufferExpiresAt)
            {
                ClearAttackBuffer();
                return;
            }

            if (Time.time < nextAttackTime)
            {
                return;
            }

            AttackDirection requestedDirection = bufferedAttackDirection;
            ClearAttackBuffer();
            ExecuteRequestedAttack(requestedDirection);
        }

        private void ClearAttackBuffer()
        {
            hasBufferedAttack = false;
            attackBufferExpiresAt = 0f;
        }

        private void StartHorizontalAttack()
        {
            ResetComboIfExpired();
            SwordAttackStep attack = GetNextAttack();
            BeginAttack(
                attack,
                AttackDirection.Horizontal,
                GetHorizontalAttackEnergyGain(),
                attackRange,
                attackHeight,
                true,
                true,
                swordSwingNormalColor);
            comboResetAt = Time.time + comboResetTime;
            resetComboWhenAttackEnds = nextComboIndex == 2;
            nextComboIndex++;
        }

        private void StartDirectionalAttack(SwordAttackStep attack, AttackDirection direction)
        {
            ResetCombo();
            float energyGain = direction == AttackDirection.Up
                ? energyGainUp
                : energyGainDown;
            BeginAttack(
                attack,
                direction,
                energyGain,
                attackRange,
                attackHeight,
                true,
                true,
                swordSwingNormalColor);
        }

        private void BeginAttack(
            SwordAttackStep attack,
            AttackDirection direction,
            float energyGain,
            float range,
            float height,
            bool generatesEnergy,
            bool emitsNoise,
            Color visualColor)
        {
            isAttacking = true;
            currentAttack = attack;
            currentAttackDirection = direction;
            currentEnergyGain = energyGain;
            currentAttackRange = range;
            currentAttackHeight = height;
            currentAttackGeneratesEnergy = generatesEnergy;
            currentAttackVisualColor = visualColor;
            attackEndTime = Time.time + attack.activeTime;
            nextAttackTime = Time.time + attack.recoveryTime;
            hitTargets.Clear();
            hitConfirmAppliedThisAttack = false;
            hitStopAppliedThisAttack = false;
            pogoAppliedThisAttack = false;
            if (emitsNoise)
            {
                NoiseEmitter.Emit(transform.position, attackNoiseRadius, NoisePriority.Attack);
            }
            ShowSwordSwingVisual(attack);
            HitDamageablesInRange();
        }

        private void UpdateChargedSlashCharge()
        {
            if (chargedSlashState == ChargedSlashState.None)
            {
                return;
            }

            if (playerController.IsDashing)
            {
                CancelChargedSlashCharge();
                return;
            }

            if (chargedSlashState == ChargedSlashState.Charging)
            {
                chargedSlashChargeElapsed += Time.unscaledDeltaTime;
                float normalizedCharge = chargedSlashChargeTime > 0f
                    ? Mathf.Clamp01(chargedSlashChargeElapsed / chargedSlashChargeTime)
                    : 1f;
                ShowChargedSlashChargeVisual(normalizedCharge);
                if (normalizedCharge >= 1f)
                {
                    chargedSlashState = ChargedSlashState.FullyCharged;
                    ShowChargedSlashChargeVisual(1f);
                }
            }
        }

        private void CancelChargedSlashCharge()
        {
            chargedSlashState = ChargedSlashState.None;
            chargedSlashChargeElapsed = 0f;
            HideSwordSwingVisual();
        }

        private void HandlePlayerDamaged()
        {
            if (chargedSlashState != ChargedSlashState.None)
            {
                CancelChargedSlashCharge();
            }
        }

        private void ShowChargedSlashChargeVisual(float normalizedCharge)
        {
            if (swordSwingVisual == null)
            {
                return;
            }

            float facingDirection = Mathf.Sign(playerController.FacingDirection);
            float sizeMultiplier = Mathf.Lerp(0.65f, 1f, normalizedCharge);
            Vector2 visualPosition = chargedSlashVisualLocalPosition;
            Vector2 visualScale = chargedSlashVisualLocalScale * sizeMultiplier;
            swordSwingVisual.localPosition = new Vector3(
                Mathf.Abs(visualPosition.x) * facingDirection,
                visualPosition.y,
                0f);
            swordSwingVisual.localScale = new Vector3(
                Mathf.Abs(visualScale.x),
                visualScale.y,
                1f);
            swordSwingVisual.localRotation = Quaternion.identity;
            swordSwingVisualEndTime = float.PositiveInfinity;
            RestoreSwordSwingColor();
            if (swordSwingRenderer != null)
            {
                swordSwingRenderer.color = Color.Lerp(
                    chargedSlashChargeColor,
                    chargedSlashFullChargeColor,
                    normalizedCharge);
            }

            swordSwingVisual.gameObject.SetActive(true);
        }

        private void HitDamageablesInRange()
        {
            Collider2D[] hits = Physics2D.OverlapBoxAll(
                GetAttackCenter(currentAttackDirection, currentAttackRange),
                GetAttackSize(currentAttackDirection, currentAttackRange, currentAttackHeight),
                0f,
                damageLayerMask);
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
                    bool damageApplied = damageable.TakeDamage(new DamageInfo(
                        currentAttack.damage,
                        GetAttackDirection(),
                        currentAttack.knockbackMultiplier,
                        currentAttack.staggerDuration,
                        transform));
                    hitAnyNewTarget = true;
                    if (damageApplied && currentAttackGeneratesEnergy)
                    {
                        playerEnergy.RestoreEnergy(currentEnergyGain);
                    }
                }
            }

            if (hitAnyNewTarget)
            {
                ShowHitConfirmFlash();

                if (!hitStopAppliedThisAttack)
                {
                    hitStopAppliedThisAttack = true;
                    StartHitStop();
                }

                TryApplyPogoBounce();
            }
        }

        private float GetHorizontalAttackEnergyGain()
        {
            return nextComboIndex switch
            {
                0 => energyGainA1,
                1 => energyGainA2,
                _ => energyGainA3
            };
        }

        private void ShowHitConfirmFlash()
        {
            if (hitConfirmAppliedThisAttack)
            {
                return;
            }

            hitConfirmAppliedThisAttack = true;
            if (cameraFollow != null)
            {
                cameraFollow.Shake(
                    currentAttack.cameraShakeIntensity,
                    currentAttack.cameraShakeDuration);
            }

            if (swordSwingRenderer == null || hitConfirmFlashDuration <= 0f)
            {
                return;
            }

            swordSwingRenderer.color = Color.white;
            hitConfirmFlashEndsAt = Time.unscaledTime + hitConfirmFlashDuration;
        }

        private void UpdateHitConfirmFlash()
        {
            if (hitConfirmFlashEndsAt <= 0f || Time.unscaledTime < hitConfirmFlashEndsAt)
            {
                return;
            }

            hitConfirmFlashEndsAt = 0f;
            if (swordSwingRenderer != null
                && swordSwingVisual != null
                && swordSwingVisual.gameObject.activeSelf)
            {
                swordSwingRenderer.color = currentAttackVisualColor;
            }
        }

        private void TryApplyPogoBounce()
        {
            if (pogoAppliedThisAttack
                || currentAttackDirection != AttackDirection.Down
                || IsGrounded())
            {
                return;
            }

            pogoAppliedThisAttack = true;
            playerController.ApplyPogoBounce(pogoVelocity);
        }

        private Vector2 GetAttackCenter(AttackDirection direction, float range)
        {
            Bounds bounds = bodyCollider.bounds;

            if (direction == AttackDirection.Up || direction == AttackDirection.Down)
            {
                float verticalDirection = direction == AttackDirection.Up ? 1f : -1f;
                float yOffset = verticalDirection * (bounds.extents.y + range * 0.5f);
                return new Vector2(bounds.center.x, bounds.center.y + yOffset);
            }

            float facingDirection = Mathf.Sign(playerController.FacingDirection);
            float xOffset = facingDirection * (bounds.extents.x + range * 0.5f);
            return new Vector2(bounds.center.x + xOffset, bounds.center.y);
        }

        private static Vector2 GetAttackSize(
            AttackDirection direction,
            float range,
            float height)
        {
            return direction == AttackDirection.Horizontal
                ? new Vector2(range, height)
                : new Vector2(height, range);
        }

        private Vector2 GetAttackDirection()
        {
            float facingDirection = Mathf.Sign(playerController.FacingDirection);

            if (currentAttackDirection == AttackDirection.Up)
            {
                return new Vector2(facingDirection, 1f).normalized;
            }

            if (currentAttackDirection == AttackDirection.Down)
            {
                return new Vector2(facingDirection, -1f).normalized;
            }

            return new Vector2(facingDirection, 0f);
        }

        private bool IsGrounded()
        {
            ContactFilter2D filter = new ContactFilter2D
            {
                useTriggers = false
            };

            int hitCount = bodyCollider.Cast(Vector2.down, filter, groundHits, groundCheckDistance);
            for (int i = 0; i < hitCount; i++)
            {
                if (groundHits[i].collider != bodyCollider)
                {
                    return true;
                }
            }

            return false;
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
            RestoreSwordSwingColor();
            if (swordSwingRenderer != null)
            {
                swordSwingRenderer.color = currentAttackVisualColor;
            }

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
            RestoreSwordSwingColor();

            if (swordSwingVisual != null)
            {
                swordSwingVisual.gameObject.SetActive(false);
            }
        }

        private void RestoreSwordSwingColor()
        {
            hitConfirmFlashEndsAt = 0f;
            if (swordSwingRenderer != null)
            {
                swordSwingRenderer.color = swordSwingNormalColor;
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
            float yOffset = bounds.extents.y + attackRange * 0.5f;

            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(
                new Vector3(bounds.center.x + xOffset, bounds.center.y, transform.position.z),
                GetAttackSize(AttackDirection.Horizontal, attackRange, attackHeight));
            Gizmos.DrawWireCube(
                new Vector3(bounds.center.x, bounds.center.y + yOffset, transform.position.z),
                GetAttackSize(AttackDirection.Up, attackRange, attackHeight));
            Gizmos.DrawWireCube(
                new Vector3(bounds.center.x, bounds.center.y - yOffset, transform.position.z),
                GetAttackSize(AttackDirection.Down, attackRange, attackHeight));
        }
    }
}
