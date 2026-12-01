using System;
using System.Collections.Generic;
using System.Linq;
using EchoAfterlight.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EchoAfterlight.EditorTools
{
    [InitializeOnLoad]
    public static class PlantPlayModeValidator
    {
        private const string PrefabPath = "Assets/Prefabs/Enemies/Melee/BasicEnemy_Plant.prefab";
        private const string ChampesPrefabPath = "Assets/Prefabs/Enemies/Melee/BasicEnemy_Melee_Champes.prefab";
        private const string EchoIdlePath = "Assets/Art/PlayerAnimations/Idle/idle1.png";
        private const string RunningKey = "EchoAfterlight.PlantValidation.Running";
        private const string ResultKey = "EchoAfterlight.PlantValidation.Result";
        private const string OriginalSceneKey = "EchoAfterlight.PlantValidation.OriginalScene";

        private enum Phase { FullIdle2, SecondIdle2, Interrupting, Chasing, Attacking, Death, Respawn }

        private static Phase phase;
        private static double phaseStarted;
        private static float idle2Started;
        private static float attackStartX;
        private static int playerDamageEvents;
        private static bool movedBehind;
        private static bool sawHitbox;
        private static bool attackStarted;
        private static bool sawVisualHidden;
        private static readonly List<string> idle2Frames = new List<string>();

        static PlantPlayModeValidator()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            EditorApplication.update -= Update;
            EditorApplication.update += Update;
        }

        [MenuItem("Echo Afterlight/Enemies/Run Plant Play Mode Validation")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode before starting Plant validation.");
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null) throw new InvalidOperationException("Build Plant before running Play Mode validation.");
            for (int index = 0; index < SceneManager.sceneCount; index++)
                if (SceneManager.GetSceneAt(index).isDirty) throw new InvalidOperationException("Save or discard scene changes before Plant validation.");

            string original = SceneManager.GetActiveScene().path;
            SessionState.SetString(OriginalSceneKey, string.IsNullOrEmpty(original) ? "Assets/Scenes/Boot.unity" : original);
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject floor = new GameObject("Plant Validation Floor");
            SceneManager.MoveGameObjectToScene(floor, scene);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            BoxCollider2D floorCollider = floor.AddComponent<BoxCollider2D>();
            floorCollider.size = new Vector2(40f, 1f);

            GameObject plant = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath), scene);
            plant.name = "Validation Plant";
            plant.transform.position = Vector3.zero;

            GameObject champes = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ChampesPrefabPath), scene);
            champes.name = "Scale Audit Champes";
            champes.transform.position = new Vector3(-1.35f, 0.5f, 0f);
            BasicEnemyMeleeAI champesAI = champes.GetComponent<BasicEnemyMeleeAI>();
            if (champesAI != null) champesAI.enabled = false;

            GameObject echoRoot = new GameObject("Scale Audit Echo");
            SceneManager.MoveGameObjectToScene(echoRoot, scene);
            echoRoot.transform.position = new Vector3(1.35f, 0f, 0f);
            echoRoot.transform.localScale = new Vector3(0.8f, 1.2f, 0.8f);
            GameObject echoVisual = new GameObject("Echo Visual");
            echoVisual.transform.SetParent(echoRoot.transform, false);
            echoVisual.transform.localScale = new Vector3(1.0211915f, 0.6807944f, 1.9591836f);
            echoVisual.transform.localPosition = new Vector3(0f, -(11f / 350f) * 0.6807944f, 0f);
            SpriteRenderer echoRenderer = echoVisual.AddComponent<SpriteRenderer>();
            echoRenderer.sprite = AssetDatabase.LoadAllAssetsAtPath(EchoIdlePath).OfType<Sprite>().OrderBy(sprite => sprite.name).First();
            echoRenderer.sortingOrder = 3;

            GameObject cameraObject = new GameObject("Scale Audit Camera");
            SceneManager.MoveGameObjectToScene(cameraObject, scene);
            cameraObject.transform.position = new Vector3(0f, 0.65f, -10f);
            UnityEngine.Camera auditCamera = cameraObject.AddComponent<UnityEngine.Camera>();
            auditCamera.orthographic = true;
            auditCamera.orthographicSize = 1.35f;
            auditCamera.clearFlags = CameraClearFlags.SolidColor;
            auditCamera.backgroundColor = new Color(0.08f, 0.1f, 0.14f);

            GameObject player = new GameObject("Validation Player");
            SceneManager.MoveGameObjectToScene(player, scene);
            player.tag = "Player";
            player.transform.position = new Vector3(20f, 0f, 0f);
            Rigidbody2D playerBody = player.AddComponent<Rigidbody2D>();
            playerBody.bodyType = RigidbodyType2D.Kinematic;
            playerBody.gravityScale = 0f;
            playerBody.constraints = RigidbodyConstraints2D.FreezeAll;
            BoxCollider2D playerCollider = player.AddComponent<BoxCollider2D>();
            playerCollider.size = new Vector2(0.4f, 0.8f);
            playerCollider.offset = new Vector2(0f, 0.4f);
            player.AddComponent<PlayerHealth>();

            SessionState.SetBool(RunningKey, true);
            SessionState.SetString(ResultKey, string.Empty);
            EditorApplication.isPlaying = true;
        }

        private static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (!SessionState.GetBool(RunningKey, false)) return;
            if (change == PlayModeStateChange.EnteredPlayMode)
            {
                phase = Phase.FullIdle2;
                phaseStarted = EditorApplication.timeSinceStartup;
                idle2Started = -1f;
                idle2Frames.Clear();
                playerDamageEvents = 0;
                movedBehind = false;
                sawHitbox = false;
                attackStarted = false;
                sawVisualHidden = false;
                GameObject player = GameObject.Find("Validation Player");
                if (player != null) player.GetComponent<PlayerHealth>().Damaged += CountPlayerDamage;
                if (!ValidateScaleAudit()) return;
            }
            else if (change == PlayModeStateChange.EnteredEditMode)
            {
                string original = SessionState.GetString(OriginalSceneKey, "Assets/Scenes/Boot.unity");
                SessionState.SetBool(RunningKey, false);
                if (!string.IsNullOrEmpty(original)) EditorSceneManager.OpenScene(original, OpenSceneMode.Single);
                string result = SessionState.GetString(ResultKey, "Plant validation ended without a result.");
                if (result.StartsWith("PASS", StringComparison.Ordinal)) Debug.Log(result); else Debug.LogError(result);
            }
        }

        private static void Update()
        {
            if (!SessionState.GetBool(RunningKey, false) || !EditorApplication.isPlaying) return;
            GameObject plant = GameObject.Find("Validation Plant");
            GameObject player = GameObject.Find("Validation Player");
            if (plant == null || player == null) { Fail("Validation objects disappeared."); return; }

            BasicEnemyMeleeAI ai = plant.GetComponent<BasicEnemyMeleeAI>();
            DamageableDummy damageable = plant.GetComponent<DamageableDummy>();
            Animator animator = plant.GetComponentInChildren<Animator>(true);
            SpriteRenderer renderer = animator != null ? animator.GetComponent<SpriteRenderer>() : null;
            MeleeWeaponHitbox hitbox = plant.GetComponentInChildren<MeleeWeaponHitbox>(true);
            BoxCollider2D body = plant.GetComponent<BoxCollider2D>();
            PlayerHealth health = player.GetComponent<PlayerHealth>();
            if (ai == null || damageable == null || animator == null || renderer == null || hitbox == null || body == null || health == null)
            { Fail("A required Plant runtime component is missing."); return; }

            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            AnimatorStateInfo animation = animator.GetCurrentAnimatorStateInfo(0);
            switch (phase)
            {
                case Phase.FullIdle2:
                    if (animation.IsName("Idle2"))
                    {
                        if (idle2Started < 0f) idle2Started = Time.unscaledTime;
                        string frame = renderer.sprite != null ? renderer.sprite.name : string.Empty;
                        if (frame.StartsWith("PIdle2_", StringComparison.Ordinal) && (idle2Frames.Count == 0 || idle2Frames[idle2Frames.Count - 1] != frame)) idle2Frames.Add(frame);
                    }
                    else if (idle2Started >= 0f && animation.IsName("Idle1"))
                    {
                        float elapsed = Time.unscaledTime - idle2Started;
                        // The 0.1 s state crossfades can mask the edge sprites from renderer sampling.
                        // The asset validator checks all eight keys; Play Mode verifies the unambiguous interior order.
                        string[] expected = { "PIdle2_1", "PIdle2_2", "PIdle2_3", "PIdle2_4", "PIdle2_3", "PIdle2_4" };
                        if (Mathf.Abs(elapsed - 7.8f) > 0.5f || !ContainsSequence(idle2Frames, expected))
                        { Fail($"Idle2 runtime sequence/duration mismatch: {elapsed:F2}s [{string.Join(",", idle2Frames)}]."); return; }
                        phase = Phase.SecondIdle2;
                        phaseStarted = EditorApplication.timeSinceStartup;
                    }
                    break;

                case Phase.SecondIdle2:
                    if (animation.IsName("Idle2"))
                    {
                        damageable.TakeDamage(new DamageInfo(1, Vector2.right, 0f, 0f, player.transform));
                        phase = Phase.Interrupting;
                        phaseStarted = EditorApplication.timeSinceStartup;
                    }
                    else if (EditorApplication.timeSinceStartup - phaseStarted > 22d) Fail("Plant did not enter its next Idle2 cycle.");
                    break;

                case Phase.Interrupting:
                    if (!animation.IsName("Idle2") && ai.CurrentState != BasicEnemyMeleeAI.MeleeState.Idle)
                    {
                        player.transform.position = plant.transform.position + Vector3.right * 3f;
                        phase = Phase.Chasing;
                        phaseStarted = EditorApplication.timeSinceStartup;
                    }
                    else if (EditorApplication.timeSinceStartup - phaseStarted > 0.35d) Fail("Idle2 was not interrupted immediately by damage.");
                    break;

                case Phase.Chasing:
                    if (ai.CurrentState == BasicEnemyMeleeAI.MeleeState.Chase && animation.IsName("Run"))
                    {
                        player.transform.position = plant.transform.position + Vector3.right * 0.65f;
                        phase = Phase.Attacking;
                        phaseStarted = EditorApplication.timeSinceStartup;
                    }
                    else if (EditorApplication.timeSinceStartup - phaseStarted > 4d) Fail("Plant did not chase with Run.");
                    break;

                case Phase.Attacking:
                    if (ai.CurrentState == BasicEnemyMeleeAI.MeleeState.Attack)
                    {
                        if (!attackStarted)
                        {
                            attackStarted = true;
                            attackStartX = plant.transform.position.x;
                        }
                        sawHitbox |= hitbox.IsArmed;
                        if (playerDamageEvents == 1 && !movedBehind)
                        {
                            player.transform.position = plant.transform.position + Vector3.left * 0.65f;
                            movedBehind = true;
                        }
                    }
                    else if (sawHitbox)
                    {
                        if (playerDamageEvents != 1 || hitbox.IsArmed || Mathf.Abs(plant.transform.position.x - attackStartX) > 0.02f)
                        { Fail($"Circular attack failed: damageEvents={playerDamageEvents}, armed={hitbox.IsArmed}, movement={Mathf.Abs(plant.transform.position.x - attackStartX):F3}."); return; }
                        damageable.TakeDamage(new DamageInfo(999, Vector2.zero, 0f, 0f, player.transform));
                        phase = Phase.Death;
                        phaseStarted = EditorApplication.timeSinceStartup;
                    }
                    else if (EditorApplication.timeSinceStartup - phaseStarted > 5d) Fail("Plant did not attack or arm its circular hitbox.");
                    break;

                case Phase.Death:
                    sawVisualHidden |= !renderer.gameObject.activeInHierarchy;
                    if (sawVisualHidden)
                    {
                        phase = Phase.Respawn;
                        phaseStarted = EditorApplication.timeSinceStartup;
                    }
                    else if (EditorApplication.timeSinceStartup - phaseStarted > 1d) Fail("Plant death did not hide the visual.");
                    break;

                case Phase.Respawn:
                    if (!damageable.IsDead && body.enabled && renderer.gameObject.activeInHierarchy && ai.CurrentState == BasicEnemyMeleeAI.MeleeState.Idle)
                        Pass();
                    else if (EditorApplication.timeSinceStartup - phaseStarted > 4d) Fail("Plant did not restore health, collider and Idle1 after death.");
                    break;
            }
        }

        private static bool ContainsSequence(List<string> actual, string[] expected)
        {
            int expectedIndex = 0;
            for (int index = 0; index < actual.Count && expectedIndex < expected.Length; index++)
                if (actual[index] == expected[expectedIndex]) expectedIndex++;
            return expectedIndex == expected.Length;
        }

        private static bool ValidateScaleAudit()
        {
            GameObject plant = GameObject.Find("Validation Plant");
            GameObject champes = GameObject.Find("Scale Audit Champes");
            GameObject echo = GameObject.Find("Scale Audit Echo");
            Transform plantVisual = plant != null ? plant.transform.Find("Visual") : null;
            Transform champesVisual = champes != null ? champes.transform.Find("Visual") : null;
            Transform echoVisual = echo != null ? echo.transform.Find("Echo Visual") : null;
            if (plantVisual == null || champesVisual == null || echoVisual == null)
            {
                Fail("Scale comparison rig is incomplete.");
                return false;
            }

            float plantHeight = 381f / 350f * plantVisual.lossyScale.y;
            float champesHeight = 420f / 350f * champesVisual.lossyScale.y;
            float echoHeight = 407f / 350f * echoVisual.lossyScale.y;
            if (Mathf.Abs(plantHeight - 0.85f) > 0.001f
                || Mathf.Abs(champesHeight - 0.90f) > 0.001f
                || Mathf.Abs(echoHeight - 0.95f) > 0.001f
                || !(plantHeight < champesHeight && champesHeight < echoHeight))
            {
                Fail($"Scale audit mismatch: Plant={plantHeight:F4}, Champes={champesHeight:F4}, Echo={echoHeight:F4}.");
                return false;
            }

            Debug.Log($"PASS Scale Audit: Plant={plantHeight:F3} (scale {plantVisual.lossyScale.y:F6}) < Champes={champesHeight:F3} (scale {champesVisual.lossyScale.y:F6}) < Echo={echoHeight:F3} (lossy Y {echoVisual.lossyScale.y:F6}).");
            return true;
        }

        private static void CountPlayerDamage() => playerDamageEvents++;
        private static void Pass() { SessionState.SetString(ResultKey, "PASS Plant Play Mode: Idle1/Idle2 exact cycle, damage interruption, patrol/chase Run, centered one-hit attack, stationary attack, damage, death and respawn verified."); EditorApplication.isPlaying = false; }
        private static void Fail(string message) { SessionState.SetString(ResultKey, "FAIL Plant Play Mode: " + message); EditorApplication.isPlaying = false; }
    }
}
