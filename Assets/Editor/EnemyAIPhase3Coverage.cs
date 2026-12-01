using System;
using System.Collections.Generic;
using System.IO;
using EchoAfterlight.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EchoAfterlight.EditorTools
{
    [InitializeOnLoad]
    public static class EnemyAIPhase3Coverage
    {
        [Serializable] private sealed class Scenes { public SceneSetup[] setup; }
        private const string Key = "EchoAfterlight.EnemyAI.Phase3Coverage.";
        private const string Request = "Logs/EnemyAIPhase3Coverage.request";
        private const string Report = "Logs/EnemyAIPhase3Coverage.log";
        private static HashSet<EntityId> baseline;
        private static GameObject enemy, player, wall;
        private static int stage, phase, cleanupFrame;
        private static double phaseStarted, cleanupStarted;
        private static bool cleaning, sawIdle, sawPatrol, sawChase, sawReturn, sawHurt, damaged, blocked;
        private static float patrolX;

        static EnemyAIPhase3Coverage() { EditorApplication.playModeStateChanged += OnState; EditorApplication.update += Tick; }

        [MenuItem("Tools/Echo Afterlight/Enemy AI/Run Phase 3 Coverage")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) throw new InvalidOperationException("Se requiere Edit Mode.");
            for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty || string.IsNullOrEmpty(SceneManager.GetSceneAt(i).path)) throw new InvalidOperationException("Guarda las escenas antes de validar.");
            SessionState.SetString(Key + "scenes", JsonUtility.ToJson(new Scenes { setup = EditorSceneManager.GetSceneManagerSetup() }));
            SessionState.SetBool(Key + "background", Application.runInBackground); SessionState.SetBool(Key + "running", true); SessionState.SetBool(Key + "complete", false);
            SessionState.SetString(Key + "report", "ENEMY_AI_PHASE3_COVERAGE");
            try { EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); EditorApplication.isPlaying = true; }
            catch { SessionState.SetBool(Key + "running", false); EditorSceneManager.RestoreSceneManagerSetup(JsonUtility.FromJson<Scenes>(SessionState.GetString(Key + "scenes", "")).setup); throw; }
        }

        private static void OnState(PlayModeStateChange change)
        {
            if (!SessionState.GetBool(Key + "running", false)) return;
            if (change == PlayModeStateChange.EnteredPlayMode)
            {
                Application.runInBackground = true; baseline = new HashSet<EntityId>();
                foreach (GameObject obj in EnemyAIValidationCoordinator.PersistentObjects()) baseline.Add(obj.GetEntityId());
                stage = 0; cleaning = false; Setup();
            }
            else if (change == PlayModeStateChange.ExitingPlayMode) Application.runInBackground = SessionState.GetBool(Key + "background", false);
            else if (change == PlayModeStateChange.EnteredEditMode) Finish();
        }

        private static void Record(string status, string scenario, string detail)
        {
            string value = SessionState.GetString(Key + "report", "") + $"\n{status} | {scenario} | {detail}";
            SessionState.SetString(Key + "report", value); Directory.CreateDirectory("Logs"); File.WriteAllText(Report + ".partial", value);
        }

        private static void Setup()
        {
            phase = 0; phaseStarted = EditorApplication.timeSinceStartup;
            sawIdle = sawPatrol = sawChase = sawReturn = sawHurt = damaged = blocked = false;
            if (stage == 1) sawIdle = true;
            player = new GameObject("Phase3 Player"); player.tag = "Player"; player.transform.position = new Vector3(100f, 0f, 0f);
            Rigidbody2D rb = player.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Kinematic; rb.constraints = RigidbodyConstraints2D.FreezeAll;
            player.AddComponent<BoxCollider2D>().size = new Vector2(.4f, .9f); player.AddComponent<PlayerHealth>();
            string path = stage == 0 ? "Assets/Prefabs/Enemies/Melee/BasicEnemy_ForestAssassin.prefab" : "Assets/Prefabs/Enemies/Ranged/BasicEnemy_ForestArcher.prefab";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (prefab == null) throw new InvalidOperationException("Prefab ausente: " + path);
            enemy = UnityEngine.Object.Instantiate(prefab); Physics2D.SyncTransforms();
            GameObject floor = new GameObject("Phase3 Floor"); floor.transform.position = new Vector3(0f, enemy.GetComponent<Collider2D>().bounds.min.y - .5f, 0f);
            floor.AddComponent<BoxCollider2D>().size = new Vector2(100f, 1f); Physics2D.SyncTransforms();
        }

        private static void Next()
        {
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects()) { root.SetActive(false); UnityEngine.Object.Destroy(root); }
            enemy = player = wall = null; cleaning = true; cleanupFrame = Time.frameCount; cleanupStarted = EditorApplication.timeSinceStartup;
        }

        private static void Tick()
        {
            if (!SessionState.GetBool(Key + "running", false))
            {
                if (!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling && File.Exists(Request))
                { bool fresh = DateTime.UtcNow - File.GetLastWriteTimeUtc(Request) < TimeSpan.FromMinutes(3); File.Delete(Request); if (fresh) { try { Run(); } catch (Exception ex) { File.WriteAllText(Report, "INCONCLUSIVE | inicio | " + ex); } } }
                return;
            }
            if (!EditorApplication.isPlaying) return;
            EditorApplication.QueuePlayerLoopUpdate();
            try
            {
                if (SceneManager.sceneCount != 1) { Record("INCONCLUSIVE", "aislamiento", "escena adicional detectada"); EditorApplication.isPlaying = false; return; }
                if (cleaning)
                {
                    if (Time.frameCount > cleanupFrame && SceneManager.GetActiveScene().rootCount == 0)
                    {
                        if (EnemyAIValidationCoordinator.HasNewPersistent(baseline, EnemyAIValidationCoordinator.PersistentObjects())) { Record("INCONCLUSIVE", "aislamiento", "persistente nuevo conservado"); EditorApplication.isPlaying = false; return; }
                        Record("PASS", "limpieza", "raíces destruidas y sin persistentes nuevos"); cleaning = false; stage++;
                        if (stage == 2) { SessionState.SetBool(Key + "complete", true); EditorApplication.isPlaying = false; } else Setup();
                    }
                    else if (EditorApplication.timeSinceStartup - cleanupStarted > 5d) { Record("INCONCLUSIVE", "limpieza", "timeout"); EditorApplication.isPlaying = false; }
                    return;
                }
                if (enemy == null || player == null) throw new InvalidOperationException("Montaje ausente.");
                double elapsed = EditorApplication.timeSinceStartup - phaseStarted;
                if (stage == 0) Assassin(elapsed); else Archer(elapsed);
            }
            catch (Exception ex) { Record("INCONCLUSIVE", "excepción", ex.ToString()); EditorApplication.isPlaying = false; }
        }

        private static void NextPhase(int next) { phase = next; phaseStarted = EditorApplication.timeSinceStartup; }

        private static void Assassin(double elapsed)
        {
            ForestAssassinAI ai = enemy.GetComponent<ForestAssassinAI>();
            if (phase == 0)
            {
                sawIdle |= ai.CurrentState == ForestAssassinAI.AssassinState.Idle;
                sawPatrol |= ai.CurrentState == ForestAssassinAI.AssassinState.Patrol;
                if (!(sawIdle && sawPatrol) && elapsed < 5d) return;
                player.transform.position = enemy.transform.position + Vector3.right * 12f; Physics2D.SyncTransforms(); NextPhase(1); return;
            }
            if (phase == 1)
            {
                if (ai.CurrentState == ForestAssassinAI.AssassinState.Chase)
                { sawChase = true; player.transform.position = new Vector3(100f, 0f, 0f); Physics2D.SyncTransforms(); NextPhase(2); return; }
                if (elapsed < 3d) return; NextPhase(2); return;
            }
            if (phase == 2)
            {
                sawReturn |= sawChase && ai.CurrentState == ForestAssassinAI.AssassinState.Idle;
                if (!(sawReturn && ai.CurrentState == ForestAssassinAI.AssassinState.Patrol) && elapsed < 5d) return;
                patrolX = enemy.transform.position.x; NextPhase(3); return;
            }
            if (phase == 3)
            {
                bool moved = ai.CurrentState == ForestAssassinAI.AssassinState.Patrol && Mathf.Abs(enemy.transform.position.x - patrolX) > .08f;
                if (!moved && elapsed < 3d) return;
                Record(sawIdle && sawPatrol && sawChase && sawReturn && moved ? "PASS" : "INCONCLUSIVE", "Assassin detección, pérdida y patrulla", $"Idle={sawIdle}, Patrol={sawPatrol}, Chase={sawChase}, retornoIdle={sawReturn}, movimientoPosterior={moved}");
                DamageableDummy health = enemy.GetComponent<DamageableDummy>(); damaged = health.TakeDamage(new DamageInfo(1, Vector2.right, 1f, .2f)); sawHurt = ai.CurrentState == ForestAssassinAI.AssassinState.Hurt;
                NextPhase(4); return;
            }
            bool recovered = damaged && sawHurt && !enemy.GetComponent<DamageableDummy>().IsDead && (ai.CurrentState == ForestAssassinAI.AssassinState.Idle || ai.CurrentState == ForestAssassinAI.AssassinState.Patrol);
            if (!recovered && elapsed < 3d) return;
            Record(recovered ? "PASS" : "INCONCLUSIVE", "Assassin daño y recuperación", $"dañoAceptado={damaged}, Hurt={sawHurt}, recuperación={recovered}, estado={ai.CurrentState}"); Next();
        }

        private static void Archer(double elapsed)
        {
            ForestArcherAI ai = enemy.GetComponent<ForestArcherAI>();
            if (phase == 0)
            {
                sawIdle &= ai.State == ForestArcherAI.ArcherState.Idle;
                if (elapsed < .7d) return;
                player.transform.position = new Vector3(10f, 0f, 0f); Physics2D.SyncTransforms(); NextPhase(1); return;
            }
            if (phase == 1)
            {
                if (ai.State == ForestArcherAI.ArcherState.Attack && UnityEngine.Object.FindObjectsByType<EnemyProjectile>().Length == 0)
                {
                    sawChase = true; wall = new GameObject("Phase3 LOS Wall"); wall.transform.position = new Vector3(5f, 0f, 0f); wall.AddComponent<BoxCollider2D>().size = new Vector2(.3f, 4f); Physics2D.SyncTransforms(); NextPhase(2); return;
                }
                if (elapsed < 3d) return; NextPhase(2); return;
            }
            if (phase == 2)
            {
                blocked |= sawChase && ai.State == ForestArcherAI.ArcherState.Idle && UnityEngine.Object.FindObjectsByType<EnemyProjectile>().Length == 0;
                if (elapsed < .8d) return;
                bool noShot = UnityEngine.Object.FindObjectsByType<EnemyProjectile>().Length == 0;
                Record(sawIdle && sawChase && blocked && noShot ? "PASS" : "INCONCLUSIVE", "Archer detección y bloqueo visual", $"reposoFueraRango={sawIdle}, Attack={sawChase}, IdleConMuro={blocked}, sinProyectil={noShot}");
                if (wall != null) { wall.GetComponent<Collider2D>().enabled = false; UnityEngine.Object.Destroy(wall); Physics2D.SyncTransforms(); }
                NextPhase(3); return;
            }
            bool fired = ai.State == ForestArcherAI.ArcherState.Attack && UnityEngine.Object.FindObjectsByType<EnemyProjectile>().Length > 0;
            if (!fired && elapsed < 3d) return;
            Record(fired ? "PASS" : "INCONCLUSIVE", "Archer recuperación tras bloqueo", "Attack con proyectil tras retirar obstáculo=" + fired); Next();
        }

        private static void Finish()
        {
            SessionState.SetBool(Key + "running", false); Application.runInBackground = SessionState.GetBool(Key + "background", false);
            try
            {
                Scenes saved = JsonUtility.FromJson<Scenes>(SessionState.GetString(Key + "scenes", "")); EditorSceneManager.RestoreSceneManagerSetup(saved.setup);
                SceneSetup[] actual = EditorSceneManager.GetSceneManagerSetup(); bool same = actual.Length == saved.setup.Length;
                if (same) for (int i = 0; i < actual.Length; i++) same &= actual[i].path == saved.setup[i].path && actual[i].isLoaded == saved.setup[i].isLoaded && actual[i].isActive == saved.setup[i].isActive;
                Record(same ? "PASS" : "INCONCLUSIVE", "restauración", "escenas y activa; background=" + Application.runInBackground);
            }
            catch (Exception ex) { Record("INCONCLUSIVE", "restauración", ex.ToString()); }
            if (!SessionState.GetBool(Key + "complete", false)) Record("INCONCLUSIVE", "ejecución", "interrumpida");
            File.WriteAllText(Report, SessionState.GetString(Key + "report", "")); Debug.Log(SessionState.GetString(Key + "report", ""));
        }
    }
}
