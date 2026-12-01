using System;
using System.Collections.Generic;
using EchoAfterlight.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EchoAfterlight.EditorTools
{
    [InitializeOnLoad]
    public static class ChampesPlayModeValidator
    {
        private const string PrefabPath = "Assets/Prefabs/Enemies/Melee/BasicEnemy_Melee_Champes.prefab";
        private const string RunningKey = "EchoAfterlight.ChampesValidation.Running";
        private const string ResultKey = "EchoAfterlight.ChampesValidation.Result";
        private const string OriginalSceneKey = "EchoAfterlight.ChampesValidation.OriginalScene";

        private static double startedAt;
        private static float initialRootY;
        private static float runVisualMinY = float.PositiveInfinity;
        private static float runVisualMaxY = float.NegativeInfinity;
        private static int initialPlayerHealth;
        private static bool sawIdle1;
        private static bool sawIdle2;
        private static bool sawIdle1AfterIdle2;
        private static bool sawPatrol;
        private static bool sawRun;
        private static bool sawLeftFacing;
        private static bool movedPlayerToAttack;
        private static bool sawAttack;
        private static bool sawActiveHitbox;
        private static bool sawDamage;
        private static bool requestedHurt;
        private static bool sawHurt;
        private static bool requestedDeath;
        private static bool sawDeath;
        private static bool sawVisualHiddenOnDeath;
        private static readonly List<double> attackStartTimes = new List<double>();
        private static int attackStarts;
        private static int completedAttacks;
        private static int recoveryIdle1Count;
        private static int playerDamageEvents;
        private static int damageEventsAtAttackStart;
        private static bool wasAttacking;
        private static bool recoveryVisualPending;
        private static double recoveryStartedAt;

        static ChampesPlayModeValidator()
        {
            EditorApplication.playModeStateChanged -= HandlePlayModeStateChanged;
            EditorApplication.playModeStateChanged += HandlePlayModeStateChanged;
            EditorApplication.update -= UpdateValidation;
            EditorApplication.update += UpdateValidation;
            EditorApplication.delayCall -= RecoverStaleValidationScene;
            EditorApplication.delayCall += RecoverStaleValidationScene;
        }

        [MenuItem("Echo Afterlight/Enemies/Run Champes Play Mode Validation")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Champes validation cannot start while Play Mode is changing.");
                return;
            }

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null) throw new InvalidOperationException($"Champes prefab is missing: {PrefabPath}");

            for (int index = 0; index < SceneManager.sceneCount; index++)
            {
                if (SceneManager.GetSceneAt(index).isDirty)
                {
                    throw new InvalidOperationException("Save or discard current scene changes before running the isolated Champes validation.");
                }
            }

            string originalScenePath = SceneManager.GetActiveScene().path;
            if (string.IsNullOrEmpty(originalScenePath)) originalScenePath = "Assets/Scenes/Boot.unity";
            SessionState.SetString(OriginalSceneKey, originalScenePath);

            Scene validationScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject floor = new GameObject("Validation Floor");
            SceneManager.MoveGameObjectToScene(floor, validationScene);
            floor.transform.position = new Vector3(0f, -1f, 0f);
            BoxCollider2D floorCollider = floor.AddComponent<BoxCollider2D>();
            floorCollider.size = new Vector2(40f, 1f);

            GameObject champes = (GameObject)PrefabUtility.InstantiatePrefab(prefab, validationScene);
            champes.name = "Validation Champes";
            champes.transform.position = Vector3.zero;

            GameObject player = new GameObject("Validation Player");
            SceneManager.MoveGameObjectToScene(player, validationScene);
            player.tag = "Player";
            player.transform.position = new Vector3(20f, 0f, 0f);
            Rigidbody2D playerBody = player.AddComponent<Rigidbody2D>();
            playerBody.bodyType = RigidbodyType2D.Kinematic;
            playerBody.gravityScale = 0f;
            playerBody.constraints = RigidbodyConstraints2D.FreezeAll;
            BoxCollider2D playerCollider = player.AddComponent<BoxCollider2D>();
            playerCollider.size = new Vector2(0.4f, 0.9f);
            playerCollider.offset = new Vector2(0f, -0.05f);
            player.AddComponent<PlayerHealth>();

            SessionState.SetBool(RunningKey, true);
            SessionState.SetString(ResultKey, string.Empty);
            EditorApplication.isPlaying = true;
        }

        private static void HandlePlayModeStateChanged(PlayModeStateChange change)
        {
            if (!SessionState.GetBool(RunningKey, false)) return;

            if (change == PlayModeStateChange.EnteredPlayMode)
            {
                BeginRuntimeChecks();
            }
            else if (change == PlayModeStateChange.EnteredEditMode)
            {
                FinishAndCleanUp();
            }
        }

        private static void BeginRuntimeChecks()
        {
            startedAt = EditorApplication.timeSinceStartup;
            sawIdle1 = false;
            sawIdle2 = false;
            sawIdle1AfterIdle2 = false;
            sawPatrol = false;
            sawRun = false;
            sawLeftFacing = false;
            movedPlayerToAttack = false;
            sawAttack = false;
            sawActiveHitbox = false;
            sawDamage = false;
            requestedHurt = false;
            sawHurt = false;
            requestedDeath = false;
            sawDeath = false;
            sawVisualHiddenOnDeath = false;
            attackStarts = 0;
            completedAttacks = 0;
            recoveryIdle1Count = 0;
            playerDamageEvents = 0;
            damageEventsAtAttackStart = 0;
            wasAttacking = false;
            recoveryVisualPending = false;
            attackStartTimes.Clear();
            runVisualMinY = float.PositiveInfinity;
            runVisualMaxY = float.NegativeInfinity;

            GameObject champes = GameObject.Find("Validation Champes");
            GameObject player = GameObject.Find("Validation Player");
            if (champes == null || player == null)
            {
                Fail("The temporary validation rig did not enter Play Mode.");
                return;
            }

            initialRootY = champes.transform.position.y;
            PlayerHealth playerHealth = player.GetComponent<PlayerHealth>();
            initialPlayerHealth = playerHealth.CurrentHealth;
            playerHealth.Damaged += CountPlayerDamage;
        }

        private static void UpdateValidation()
        {
            if (!SessionState.GetBool(RunningKey, false) || !EditorApplication.isPlaying) return;

            GameObject champes = GameObject.Find("Validation Champes");
            GameObject player = GameObject.Find("Validation Player");
            if (champes == null || player == null)
            {
                if (EditorApplication.timeSinceStartup - startedAt > 3d)
                {
                    Fail("The isolated validation objects disappeared during Play Mode.");
                }
                return;
            }

            BasicEnemyMeleeAI ai = champes.GetComponent<BasicEnemyMeleeAI>();
            DamageableDummy damageable = champes.GetComponent<DamageableDummy>();
            Animator animator = champes.GetComponentInChildren<Animator>(true);
            SpriteRenderer renderer = champes.GetComponentInChildren<SpriteRenderer>(true);
            BoxCollider2D bodyCollider = champes.GetComponent<BoxCollider2D>();
            MeleeWeaponHitbox spear = champes.GetComponentInChildren<MeleeWeaponHitbox>(true);
            PlayerHealth health = player.GetComponent<PlayerHealth>();
            if (ai == null || damageable == null || animator == null || renderer == null || bodyCollider == null || spear == null || health == null)
            {
                Fail("A required runtime component is missing.");
                return;
            }

            if (!requestedHurt
                && ai.CurrentState == BasicEnemyMeleeAI.MeleeState.Chase
                && Mathf.Abs(champes.transform.position.y - initialRootY) > 0.001f)
            {
                Fail("Champes root moved vertically during Run.");
                return;
            }

            AnimatorStateInfo animation = animator.GetCurrentAnimatorStateInfo(0);
            if (animation.IsName("Idle1"))
            {
                if (sawIdle2) sawIdle1AfterIdle2 = true;
                sawIdle1 = true;
            }
            if (animation.IsName("Idle2")) sawIdle2 = true;

            if (ai.CurrentState == BasicEnemyMeleeAI.MeleeState.Patrol)
            {
                sawPatrol |= animation.IsName("Walk");
                if (sawIdle1 && sawIdle2 && sawIdle1AfterIdle2 && sawPatrol)
                {
                    player.transform.position = champes.transform.position + Vector3.right * 3f;
                }
            }

            if (ai.CurrentState == BasicEnemyMeleeAI.MeleeState.Chase)
            {
                sawRun |= animation.IsName("Run");
                if (animation.IsName("Run"))
                {
                    runVisualMinY = Mathf.Min(runVisualMinY, renderer.bounds.center.y);
                    runVisualMaxY = Mathf.Max(runVisualMaxY, renderer.bounds.center.y);
                }

                if (sawRun && !sawLeftFacing)
                {
                    player.transform.position = champes.transform.position + Vector3.left * 3f;
                    if (renderer.flipX && spear.transform.localPosition.x < 0f) sawLeftFacing = true;
                }
                else if (sawLeftFacing && !movedPlayerToAttack && runVisualMaxY - runVisualMinY > 0.01f)
                {
                    player.transform.position = champes.transform.position + Vector3.right * 0.8f;
                    movedPlayerToAttack = true;
                }
            }

            if (ai.CurrentState == BasicEnemyMeleeAI.MeleeState.Attack)
            {
                sawAttack |= animation.IsName("Attack");
                sawActiveHitbox |= ai.IsSwordHitboxActive;
                if (!wasAttacking)
                {
                    attackStarts++;
                    attackStartTimes.Add(EditorApplication.timeSinceStartup);
                    damageEventsAtAttackStart = playerDamageEvents;
                }
            }

            bool isAttacking = ai.CurrentState == BasicEnemyMeleeAI.MeleeState.Attack;
            if (!isAttacking && wasAttacking)
            {
                completedAttacks++;
                if (playerDamageEvents - damageEventsAtAttackStart != 1)
                {
                    Fail($"Attack {completedAttacks} produced {playerDamageEvents - damageEventsAtAttackStart} damage events instead of exactly one.");
                    return;
                }

                if (ai.CurrentState != BasicEnemyMeleeAI.MeleeState.Recovery)
                {
                    Fail($"Attack {completedAttacks} did not enter Recovery.");
                    return;
                }

                recoveryVisualPending = true;
                recoveryStartedAt = EditorApplication.timeSinceStartup;
            }
            wasAttacking = isAttacking;

            if (recoveryVisualPending && ai.CurrentState == BasicEnemyMeleeAI.MeleeState.Recovery)
            {
                if (animation.IsName("Idle1"))
                {
                    recoveryIdle1Count++;
                    recoveryVisualPending = false;
                }
                else if (EditorApplication.timeSinceStartup - recoveryStartedAt > 0.15d)
                {
                    Fail($"Recovery after attack {completedAttacks} remained on {animation.shortNameHash} instead of Idle1.");
                    return;
                }
            }

            sawDamage |= health.CurrentHealth < initialPlayerHealth;

            if (completedAttacks >= 5 && recoveryIdle1Count >= 5 && !requestedHurt && ai.CurrentState == BasicEnemyMeleeAI.MeleeState.Recovery)
            {
                for (int index = 1; index < attackStartTimes.Count; index++)
                {
                    double interval = attackStartTimes[index] - attackStartTimes[index - 1];
                    if (interval < 1.9d)
                    {
                        Fail($"Attack cooldown was shortened: interval {interval:F3}s before attack {index + 1}.");
                        return;
                    }
                }
                requestedHurt = damageable.TakeDamage(new DamageInfo(1, Vector2.left, 0f, 0.25f, player.transform));
            }

            if (requestedHurt && ai.CurrentState == BasicEnemyMeleeAI.MeleeState.Hurt)
            {
                sawHurt = true;
            }

            if (sawHurt && !requestedDeath && ai.CurrentState != BasicEnemyMeleeAI.MeleeState.Hurt)
            {
                requestedDeath = damageable.TakeDamage(new DamageInfo(1000, Vector2.left, 0f, 0f, player.transform));
            }

            if (requestedDeath && ai.CurrentState == BasicEnemyMeleeAI.MeleeState.Death)
            {
                sawDeath = true;
                Transform visual = champes.transform.Find("Visual");
                sawVisualHiddenOnDeath |= visual != null && !visual.gameObject.activeSelf;
            }

            if (sawDeath && sawVisualHiddenOnDeath && !damageable.IsDead && ai.CurrentState == BasicEnemyMeleeAI.MeleeState.Idle)
            {
                Pass();
                return;
            }

            if (EditorApplication.timeSinceStartup - startedAt > 35d)
            {
                Fail($"Timed out. Attacks={attackStarts}, Completed={completedAttacks}, RecoveryIdle1={recoveryIdle1Count}, DamageEvents={playerDamageEvents}, Hurt={sawHurt}, Death={sawDeath}.");
            }
        }

        private static void Pass()
        {
            SessionState.SetString(ResultKey,
                $"CHAMPES_PLAYMODE_VALIDATION_PASSED: {completedAttacks} consecutive attacks each produced one damage event, entered Recovery with Idle1, preserved >=1.9s attack-start intervals, and retained hurt/death/respawn behavior.");
            EditorApplication.isPlaying = false;
        }

        private static void CountPlayerDamage()
        {
            playerDamageEvents++;
        }

        private static void Fail(string reason)
        {
            SessionState.SetString(ResultKey, "CHAMPES_PLAYMODE_VALIDATION_FAILED: " + reason);
            EditorApplication.isPlaying = false;
        }

        private static void FinishAndCleanUp()
        {
            SessionState.SetBool(RunningKey, false);
            string result = SessionState.GetString(ResultKey, "CHAMPES_PLAYMODE_VALIDATION_FAILED: No result was recorded.");
            string originalScenePath = SessionState.GetString(OriginalSceneKey, "Assets/Scenes/Boot.unity");
            if (!string.IsNullOrEmpty(originalScenePath) && System.IO.File.Exists(originalScenePath))
            {
                EditorSceneManager.OpenScene(originalScenePath, OpenSceneMode.Single);
            }

            if (result.StartsWith("CHAMPES_PLAYMODE_VALIDATION_PASSED", StringComparison.Ordinal))
            {
                Debug.Log(result);
            }
            else
            {
                Debug.LogError(result);
            }
        }

        private static void RecoverStaleValidationScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || GameObject.Find("Validation Champes") == null) return;
            string originalScenePath = SessionState.GetString(OriginalSceneKey, "Assets/Scenes/Boot.unity");
            SessionState.SetBool(RunningKey, false);
            if (!string.IsNullOrEmpty(originalScenePath) && System.IO.File.Exists(originalScenePath))
            {
                EditorSceneManager.OpenScene(originalScenePath, OpenSceneMode.Single);
            }
        }
    }
}
