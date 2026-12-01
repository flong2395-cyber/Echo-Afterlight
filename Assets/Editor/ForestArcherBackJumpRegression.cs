using System;
using System.Collections.Generic;
using System.Reflection;
using EchoAfterlight.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EchoAfterlight.EditorTools
{
    [InitializeOnLoad]
    public static class ForestArcherBackJumpRegression
    {
        private const string Running = "EchoAfterlight.ArcherRegression.Running";
        private const string Original = "EchoAfterlight.ArcherRegression.Original";
        private const string Result = "EchoAfterlight.ArcherRegression.Result";
        private const string Prefab = "Assets/Prefabs/Enemies/Ranged/BasicEnemy_ForestArcher.prefab";
        private static readonly string[] Cases = { "suelo plano", "pared detrás", "precipicio", "techo bajo", "obstáculo en arco", "plataforma inferior", "plataforma superior", "sin destino seguro", "daño en BackJump" };
        private static readonly List<string> Results = new List<string>();
        private static int index;
        private static float started;
        private static bool damageApplied, hurtObserved;
        private static ForestArcherAI ai;
        private static Rigidbody2D body;

        static ForestArcherBackJumpRegression()
        {
            EditorApplication.playModeStateChanged -= OnState;
            EditorApplication.playModeStateChanged += OnState;
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
        }

        [MenuItem("Echo Afterlight/Enemies/Run Forest Archer BackJump Regressions")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("ARCHER_REGRESSION: requiere Edit Mode."); return; }
            if (SceneManager.sceneCount != 1 || SceneManager.GetActiveScene().isDirty || string.IsNullOrEmpty(SceneManager.GetActiveScene().path))
                throw new InvalidOperationException("ARCHER_REGRESSION: abre una única escena guardada y sin cambios antes de ejecutar.");
            if (AssetDatabase.LoadAssetAtPath<GameObject>(Prefab) == null) throw new InvalidOperationException("ARCHER_REGRESSION: prefab no encontrado.");
            SessionState.SetString(Original, SceneManager.GetActiveScene().path);
            SessionState.SetString(Result, "ARCHER_REGRESSION: ejecución interrumpida sin resultado.");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SessionState.SetBool(Running, true);
            EditorApplication.isPlaying = true;
        }

        private static void OnState(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Running, false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode) { index = 0; Results.Clear(); Setup(); }
            else if (state == PlayModeStateChange.EnteredEditMode)
            {
                SessionState.SetBool(Running, false);
                string original = SessionState.GetString(Original, "");
                if (!string.IsNullOrEmpty(original)) EditorSceneManager.OpenScene(original, OpenSceneMode.Single);
                Debug.Log(SessionState.GetString(Result, "ARCHER_REGRESSION: sin resultado"));
            }
        }

        private static void Box(string name, Vector2 position, Vector2 size)
        {
            GameObject item = new GameObject(name); item.transform.position = position; item.AddComponent<BoxCollider2D>().size = size;
        }

        private static void Setup()
        {
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects()) UnityEngine.Object.DestroyImmediate(root);
            GameObject enemy = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefab));
            ai = enemy.GetComponent<ForestArcherAI>(); body = enemy.GetComponent<Rigidbody2D>();
            GameObject player = new GameObject("Regression Player"); player.tag = "Player"; player.transform.position = new Vector3(2f, 0f, 0f);
            Rigidbody2D playerBody = player.AddComponent<Rigidbody2D>(); playerBody.bodyType = RigidbodyType2D.Kinematic; playerBody.constraints = RigidbodyConstraints2D.FreezeAll;
            player.AddComponent<BoxCollider2D>().size = new Vector2(.4f, .9f); player.AddComponent<PlayerHealth>();
            if (index == 2 || index == 5 || index == 6 || index == 7)
                Box("Starting platform", new Vector2(.25f, -.94f), new Vector2(1.5f, 1f));
            else Box("Floor", new Vector2(0f, -.94f), new Vector2(80f, 1f));
            if (index == 1) Box("Wall", new Vector2(-.55f, .55f), new Vector2(.2f, 2f));
            if (index == 3) Box("Ceiling", new Vector2(-1.9f, .65f), new Vector2(4f, .2f));
            if (index == 4) Box("Arc obstacle", new Vector2(-.75f, .65f), new Vector2(.2f, .4f));
            if (index == 5) Box("Lower platform", new Vector2(-2f, -1.54f), new Vector2(3f, 1f));
            if (index == 6) Box("Upper platform", new Vector2(-2f, -.34f), new Vector2(3f, 1f));
            Physics2D.SyncTransforms(); started = Time.time; damageApplied = false; hurtObserved = false;
        }

        private static void Tick()
        {
            if (!SessionState.GetBool(Running, false) || !EditorApplication.isPlaying) return;
            if (ai == null || body == null) { Complete(false, "instancia desapareció"); return; }
            float elapsed = Time.time - started;
            if (index == 8)
            {
                if (!damageApplied && ai.State == ForestArcherAI.ArcherState.BackJump && elapsed > .12f)
                {
                    damageApplied = ai.GetComponent<DamageableDummy>().TakeDamage(new DamageInfo(1, Vector2.right));
                }
                if (damageApplied && ai.State == ForestArcherAI.ArcherState.Hurt) hurtObserved = true;
                if (hurtObserved && ai.State != ForestArcherAI.ArcherState.Hurt && body.bodyType == RigidbodyType2D.Kinematic)
                { Complete(true, "daño aplicado, Hurt observado y control recuperado"); return; }
                if (elapsed > 5f) { Complete(false, $"timeout daño={damageApplied} hurt={hurtObserved} estado={ai.State} cuerpo={body.bodyType}"); }
                return;
            }
            if (elapsed < .8f) return;
            bool jumped = ai.State == ForestArcherAI.ArcherState.BackJump || ai.State == ForestArcherAI.ArcherState.Recovery || body.position.x < -.1f;
            bool expectedJump = index == 0;
            Complete(jumped == expectedJump, $"esperadoSalto={expectedJump}, observadoSalto={jumped}, estado={ai.State}, posición={body.position}");
        }

        private static void Complete(bool passed, string detail)
        {
            Results.Add((passed ? "PASS " : "FAIL ") + Cases[index] + ": " + detail);
            index++;
            if (index < Cases.Length) { Setup(); return; }
            SessionState.SetString(Result, "ARCHER_BACKJUMP_REGRESSIONS\n" + string.Join("\n", Results));
            EditorApplication.isPlaying = false;
        }
    }
}
