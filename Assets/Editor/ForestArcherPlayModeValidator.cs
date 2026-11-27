using System;
using System.Collections.Generic;
using EchoAfterlight.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EchoAfterlight.EditorTools
{
    // Runs in a temporary scene so it exercises animation events and physics in actual Play Mode.
    [InitializeOnLoad]
    public static class ForestArcherPlayModeValidator
    {
        private const string PrefabPath = "Assets/Prefabs/Enemies/Ranged/BasicEnemy_ForestArcher.prefab";
        private const string RunningKey = "EchoAfterlight.ForestArcherValidation.Running";
        private const string OriginalSceneKey = "EchoAfterlight.ForestArcherValidation.OriginalScene";
        private const string ResultKey = "EchoAfterlight.ForestArcherValidation.Result";
        private static readonly string[] Names = { "2u BackJump", "5u Cadencia", "10u Cadencia", "15u Cadencia", "21u Idle", "Post Recovery", "Dos lados", "Cancelación mínima", "10 segundos" };
        private static readonly List<string> outcomes = new List<string>();
        private static readonly HashSet<EntityId> seenProjectiles = new HashSet<EntityId>();
        private static readonly List<float> shots = new List<float>();
        private static int test; private static float begun; private static bool action; private static bool exitOnCompletion; private static GameObject archer; private static GameObject player;

        static ForestArcherPlayModeValidator() { EditorApplication.playModeStateChanged -= OnState; EditorApplication.playModeStateChanged += OnState; EditorApplication.update -= Tick; EditorApplication.update += Tick; }

        [MenuItem("Echo Afterlight/Enemies/Run Forest Archer Play Mode Validation")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("Forest Archer validation requires Edit Mode."); return; }
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null) throw new InvalidOperationException("Forest Archer prefab is missing.");
            for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Save or discard open scene changes before validation.");
            string scene = SceneManager.GetActiveScene().path; SessionState.SetString(OriginalSceneKey, string.IsNullOrEmpty(scene) ? "Assets/Scenes/Boot.unity" : scene);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); SessionState.SetBool(RunningKey, true); SessionState.SetString(ResultKey, string.Empty); EditorApplication.isPlaying = true;
        }

        // Entry point for CI/batch execution.  It exits only after the asynchronous Play Mode run finishes.
        public static void RunBatch() { exitOnCompletion = true; Run(); }

        private static void OnState(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(RunningKey, false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode) { test = 0; outcomes.Clear(); Setup(); }
            else if (state == PlayModeStateChange.EnteredEditMode) Finish();
        }

        private static void Setup()
        {
            archer = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath)); archer.name = "FA Test Archer";
            player = new GameObject("FA Test Player"); player.tag = "Player"; Rigidbody2D rb = player.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Kinematic; rb.constraints = RigidbodyConstraints2D.FreezeAll; player.AddComponent<BoxCollider2D>().size = new Vector2(.4f, .9f); player.AddComponent<PlayerHealth>();
            Box("FA Test Floor", new Vector2(0f, -.94f), new Vector2(80f, 1f));
            float distance = test == 0 || test == 5 ? 2f : test == 4 ? 21f : test == 1 ? 5f : test == 2 || test == 8 ? 10f : 15f;
            player.transform.position = new Vector3(distance, 0f, 0f); begun = Time.time; action = false; seenProjectiles.Clear(); shots.Clear();
        }

        private static void Tick()
        {
            if (!SessionState.GetBool(RunningKey, false) || !EditorApplication.isPlaying) return;
            if (archer == null || player == null) { Fail("escena temporal desapareció"); return; }
            ForestArcherAI ai = archer.GetComponent<ForestArcherAI>(); float elapsed = Time.time - begun; RecordShots();
            if (elapsed > (test == 8 ? 12f : 5f)) { Fail("tiempo agotado"); return; }
            switch (test)
            {
                case 0: if (elapsed > 1.1f) Check(ai.State != ForestArcherAI.ArcherState.Attack && shots.Count == 0 && archer.transform.position.x < -.1f, "a 2u no hizo BackJump limpio"); break;
                case 1: case 2: case 3: if (elapsed > 3.2f) Check(ConstantShots(4), $"a {(test == 1 ? 5 : test == 2 ? 10 : 15)}u no mantuvo ataques constantes: {ShotReport()}"); break;
                case 4: if (elapsed > 1f) Check(ai.State == ForestArcherAI.ArcherState.Idle && shots.Count == 0, "a 21u no permaneció Idle"); break;
                case 5:
                    if (!action && elapsed > .9f) { player.transform.position = archer.transform.position + Vector3.right * 10f; action = true; }
                    if (action && elapsed > 2f) Check(shots.Count > 0, "no atacó al terminar BackJump y Recovery");
                    break;
                case 6:
                    if (!action && shots.Count > 0) { if (!CheckOrigin(true)) { Fail("origen derecho incorrecto"); return; } UnityEngine.Object.Destroy(archer); archer = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath)); player.transform.position = new Vector3(-15f, 0f); begun = Time.time; action = true; seenProjectiles.Clear(); shots.Clear(); }
                    else if (action && shots.Count > 0) Check(CheckOrigin(false), "origen izquierdo incorrecto");
                    break;
                case 7:
                    if (!action && ai.State == ForestArcherAI.ArcherState.Attack && elapsed > .05f) { player.transform.position = archer.transform.position + Vector3.right * 2f; action = true; }
                    if (action && elapsed > 1.2f) Check(shots.Count == 0 && ai.State != ForestArcherAI.ArcherState.Attack, "no canceló disparo al entrar en rango mínimo");
                    break;
                case 8: if (elapsed > 10.2f) Check(ConstantShots(15), "diez segundos con eventos perdidos o bloqueo: " + ShotReport()); break;
            }
        }

        private static void RecordShots() { foreach (EnemyProjectile projectile in UnityEngine.Object.FindObjectsByType<EnemyProjectile>()) if (seenProjectiles.Add(projectile.GetEntityId())) shots.Add(Time.time - begun); }
        private static bool ConstantShots(int minimum) { if (shots.Count < minimum) return false; for (int i = 1; i < shots.Count; i++) if (shots[i] - shots[i - 1] < .52f || shots[i] - shots[i - 1] > .66f) return false; return true; }
        private static string ShotReport() { var intervals = new List<string>(); for (int i = 1; i < shots.Count; i++) intervals.Add((shots[i] - shots[i - 1]).ToString("F3")); return $"disparos={shots.Count}; intervalos=[{string.Join(", ", intervals)}]"; }
        private static bool CheckOrigin(bool right) { foreach (EnemyProjectile p in UnityEngine.Object.FindObjectsByType<EnemyProjectile>()) if (right ? p.transform.position.x <= archer.transform.position.x : p.transform.position.x >= archer.transform.position.x) return false; return true; }
        private static void Box(string name, Vector2 pos, Vector2 size) { GameObject go = new GameObject(name); go.transform.position = pos; go.AddComponent<BoxCollider2D>().size = size; }
        private static void Check(bool ok, string reason) { if (ok) Pass(); else Fail(reason); }
        private static void Pass() { outcomes.Add("PASS " + Names[test] + (shots.Count > 0 ? " — " + ShotReport() : string.Empty)); test++; if (test == Names.Length) { SessionState.SetString(ResultKey, "FOREST_ARCHER_PLAYMODE_VALIDATION_PASSED\n" + string.Join("\n", outcomes)); EditorApplication.isPlaying = false; } else Setup(); }
        private static void Fail(string reason) { SessionState.SetString(ResultKey, "FOREST_ARCHER_PLAYMODE_VALIDATION_FAILED: " + Names[Mathf.Min(test, Names.Length - 1)] + " — " + reason + "\n" + string.Join("\n", outcomes)); EditorApplication.isPlaying = false; }
        private static void Finish() { SessionState.SetBool(RunningKey, false); string result = SessionState.GetString(ResultKey, "FOREST_ARCHER_PLAYMODE_VALIDATION_FAILED: sin resultado."); string scene = SessionState.GetString(OriginalSceneKey, "Assets/Scenes/Boot.unity"); if (!string.IsNullOrEmpty(scene) && System.IO.File.Exists(scene)) EditorSceneManager.OpenScene(scene, OpenSceneMode.Single); if (result.StartsWith("FOREST_ARCHER_PLAYMODE_VALIDATION_PASSED", StringComparison.Ordinal)) Debug.Log(result); else Debug.LogError(result); if (exitOnCompletion) EditorApplication.Exit(result.StartsWith("FOREST_ARCHER_PLAYMODE_VALIDATION_PASSED", StringComparison.Ordinal) ? 0 : 1); }
    }
}
