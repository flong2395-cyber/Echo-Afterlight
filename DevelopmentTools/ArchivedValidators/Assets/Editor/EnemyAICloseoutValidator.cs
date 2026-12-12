using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using EchoAfterlight.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EchoAfterlight.EditorTools
{
    [InitializeOnLoad]
    public static class EnemyAICloseoutValidator
    {
        [Serializable] private sealed class Scenes { public SceneSetup[] setup; }
        private sealed class Shot
        {
            public int number, steps; public float time, fixedTime, lateSpeed, firstStepSpeed, lastStepSpeed;
            public Vector2 origin, direction, previous; public float previousFixed; public bool lateSample, latePass, fixedPass = true, disabled;
        }
        private const string Key = "EchoAfterlight.EnemyAI.Closeout.";
        private const string Report = "Logs/EnemyAICloseout.log";
        private const string Request = "Logs/EnemyAICloseout.request";
        private static readonly string[] Paths = { "Assets/Prefabs/Enemies/Ranged/BurstTurret.prefab", "Assets/Prefabs/Enemies/Melee/BasicEnemy.prefab", "Assets/Prefabs/Enemies/Melee/BasicEnemy_Melee.prefab", "Assets/Prefabs/Enemies/Melee/BlinkMelee.prefab" };
        private static readonly string[] Names = { "BurstTurret", "BasicEnemy", "Deku", "BlinkMelee" };
        private static readonly Dictionary<EntityId, Shot> Shots = new Dictionary<EntityId, Shot>();
        private static HashSet<EntityId> persistentBaseline;
        private static GameObject enemy, player;
        private static int index, cleanupFrame, events;
        private static bool cleaning, damageStarted, damageAccepted, damageImmediate, damageReaction;
        private static double started, cleanupStarted;
        private static int beforeHealth, afterHealth;

        static EnemyAICloseoutValidator()
        {
            EditorApplication.playModeStateChanged += OnState;
            EditorApplication.update += Update;
        }

        [MenuItem("Tools/Echo Afterlight/Enemy AI/Run Pending Closeout")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) throw new InvalidOperationException("Se requiere Edit Mode.");
            for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty || string.IsNullOrEmpty(SceneManager.GetSceneAt(i).path)) throw new InvalidOperationException("Guarda las escenas abiertas antes de validar.");
            SessionState.SetString(Key + "scenes", JsonUtility.ToJson(new Scenes { setup = EditorSceneManager.GetSceneManagerSetup() }));
            SessionState.SetBool(Key + "backgroundBefore", Application.runInBackground);
            SessionState.SetString(Key + "report", "ENEMY_AI_PENDING_CLOSEOUT"); SessionState.SetBool(Key + "running", true); SessionState.SetBool(Key + "complete", false);
            try { EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); EditorApplication.isPlaying = true; }
            catch
            {
                SessionState.SetBool(Key + "running", false);
                Application.runInBackground = SessionState.GetBool(Key + "backgroundBefore", false);
                Scenes saved = JsonUtility.FromJson<Scenes>(SessionState.GetString(Key + "scenes", ""));
                if (saved != null && saved.setup != null) EditorSceneManager.RestoreSceneManagerSetup(saved.setup);
                throw;
            }
        }

        private static void OnState(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Key + "running", false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                Application.runInBackground = true;
                persistentBaseline = new HashSet<EntityId>(); foreach (GameObject item in EnemyAIValidationCoordinator.PersistentObjects()) persistentBaseline.Add(item.GetEntityId());
                index = -1; cleaning = false; Next();
            }
            else if (state == PlayModeStateChange.ExitingPlayMode) Application.runInBackground = SessionState.GetBool(Key + "backgroundBefore", false);
            else if (state == PlayModeStateChange.EnteredEditMode) Finish();
        }

        private static void Log(string line)
        {
            string report = SessionState.GetString(Key + "report", "") + "\n" + line;
            SessionState.SetString(Key + "report", report); Directory.CreateDirectory("Logs"); File.WriteAllText(Report + ".partial", report);
        }

        private static void Next()
        {
            index++; if (index >= Paths.Length) { SessionState.SetBool(Key + "complete", true); EditorApplication.isPlaying = false; return; }
            started = EditorApplication.timeSinceStartup; damageStarted = damageAccepted = damageImmediate = damageReaction = false; events = 0; Shots.Clear();
            player = new GameObject("Closeout Player"); player.tag = "Player"; player.transform.position = new Vector3(index == 0 ? 7.5f : 30f, 0f, 0f);
            Rigidbody2D playerBody = player.AddComponent<Rigidbody2D>(); playerBody.bodyType = RigidbodyType2D.Kinematic; playerBody.constraints = RigidbodyConstraints2D.FreezeAll;
            player.AddComponent<BoxCollider2D>().size = new Vector2(.4f, .9f); player.AddComponent<PlayerHealth>();
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Paths[index]); if (prefab == null) throw new InvalidOperationException("Prefab no encontrado: " + Paths[index]);
            enemy = UnityEngine.Object.Instantiate(prefab); Physics2D.SyncTransforms();
            Log($"TRACE | inicio {Names[index]} | frame={Time.frameCount}, time={Time.time:F3}, timeScale={Time.timeScale:F3}, paused={EditorApplication.isPaused}, focused={Application.isFocused}, background={Application.runInBackground}");
            GameObject floor = new GameObject("Closeout Floor"); float floorTop = index == 0 ? -.5f : enemy.GetComponent<Collider2D>().bounds.min.y - .02f;
            floor.transform.position = new Vector3(0f, floorTop - .5f, 0f); floor.AddComponent<BoxCollider2D>().size = new Vector2(100f, 1f);
            if (index == 0)
            {
                BurstTurretAI ai = enemy.GetComponent<BurstTurretAI>(); FieldInfo field = typeof(BurstTurretAI).GetField("projectileTemplate", BindingFlags.Instance | BindingFlags.NonPublic);
                EnemyProjectile original = (EnemyProjectile)field.GetValue(ai); GameObject template = UnityEngine.Object.Instantiate(original.gameObject);
                template.name = "Closeout projectile template"; template.SetActive(false); template.AddComponent<EnemyAICloseoutProbe>(); field.SetValue(ai, template.GetComponent<EnemyProjectile>());
            }
            else enemy.GetComponent<DamageableDummy>().Damaged += CountDamage;
            Physics2D.SyncTransforms();
        }

        private static T Field<T>(object obj, string name)
        {
            FieldInfo field = obj.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null) throw new MissingFieldException(obj.GetType().Name, name); return (T)field.GetValue(obj);
        }
        private static void CountDamage(DamageInfo info) { if (info.Damage == 1) events++; }

        internal static void Spawn(EnemyProjectile projectile)
        {
            if (!SessionState.GetBool(Key + "running", false) || index != 0 || cleaning || projectile == null) return;
            Rigidbody2D rb = projectile.GetComponent<Rigidbody2D>();
            Shot shot = new Shot { number = Shots.Count + 1, time = Time.time, fixedTime = Time.fixedTime, origin = rb.position, previous = rb.position, previousFixed = Time.fixedTime, direction = Field<Vector2>(projectile, "travelDirection") };
            Shots.Add(projectile.GetEntityId(), shot);
            Log($"TRACE | disparo {shot.number} | t={shot.time:F4} fixed={shot.fixedTime:F4} pos={shot.origin.ToString("F4")} dir={shot.direction.ToString("F4")} speed={Field<float>(projectile, "speed"):F3} localScale={Field<float>(projectile, "localTimeScale"):F3} body={rb.bodyType} simulated={rb.simulated} interpolation={rb.interpolation} gravity={rb.gravityScale:F3} velocity={rb.linearVelocity.ToString("F4")} fixedDelta={Time.fixedDeltaTime:F4}");
        }

        internal static void FixedSample(EnemyProjectile projectile)
        {
            if (projectile == null || !Shots.TryGetValue(projectile.GetEntityId(), out Shot shot) || shot.steps >= 8) return;
            Rigidbody2D rb = projectile.GetComponent<Rigidbody2D>(); float dt = Time.fixedTime - shot.previousFixed;
            if (dt <= 0f) return;
            Vector2 delta = rb.position - shot.previous; float measured = delta.magnitude / dt;
            shot.steps++; if (shot.steps == 1) shot.firstStepSpeed = measured; shot.lastStepSpeed = measured;
            if (shot.steps >= 2) shot.fixedPass &= Mathf.Abs(measured - 6f) < 1f && Vector2.Dot(delta, shot.direction) > 0f;
            Log($"TRACE | disparo {shot.number} paso {shot.steps} | fixed={Time.fixedTime:F4} dt={dt:F4} pos={rb.position.ToString("F4")} delta={delta.ToString("F4")} vPos={measured:F3} rbVelocity={rb.linearVelocity.ToString("F4")} speedField={Field<float>(projectile, "speed"):F3} localScale={Field<float>(projectile, "localTimeScale"):F3}");
            shot.previous = rb.position; shot.previousFixed = Time.fixedTime;
        }

        internal static void LateSample(EnemyProjectile projectile)
        {
            if (projectile == null || !Shots.TryGetValue(projectile.GetEntityId(), out Shot shot) || shot.lateSample || Field<bool>(projectile, "hasHitPlayer")) return;
            float dt = Time.time - shot.time; if (dt < .1f) return;
            Vector2 delta = (Vector2)projectile.transform.position - shot.origin; shot.lateSpeed = delta.magnitude / dt; shot.lateSample = true;
            shot.latePass = dt < .5f && Vector2.Dot(delta, shot.direction) > 0f && Mathf.Abs(shot.lateSpeed - 6f) < 1f;
            Log($"TRACE | disparo {shot.number} muestra original | dt={dt:F4} pos={projectile.transform.position.ToString("F4")} distancia={delta.magnitude:F4} v={shot.lateSpeed:F3} criterio={shot.latePass}");
        }
        internal static void Disabled(EnemyProjectile projectile) { if (projectile != null && Shots.TryGetValue(projectile.GetEntityId(), out Shot shot)) shot.disabled = true; }

        private static void Update()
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
                if (SceneManager.sceneCount != 1) { Log("INCONCLUSIVE | aislamiento | escena adicional"); EditorApplication.isPlaying = false; return; }
                if (cleaning)
                {
                    if (Time.frameCount > cleanupFrame && SceneManager.GetActiveScene().rootCount == 0)
                    {
                        if (EnemyAIValidationCoordinator.HasNewPersistent(persistentBaseline, EnemyAIValidationCoordinator.PersistentObjects())) { Log("INCONCLUSIVE | aislamiento | persistente nuevo conservado"); EditorApplication.isPlaying = false; return; }
                        Log("PASS | limpieza | raíces temporales destruidas; sin persistentes nuevos"); cleaning = false; Next();
                    }
                    else if (EditorApplication.timeSinceStartup - cleanupStarted > 5d) { Log($"INCONCLUSIVE | limpieza | timeout frameInicial={cleanupFrame}, frameActual={Time.frameCount}, raíces={SceneManager.GetActiveScene().rootCount}, paused={EditorApplication.isPaused}, focused={Application.isFocused}, timeScale={Time.timeScale:F3}"); EditorApplication.isPlaying = false; }
                    return;
                }
                if (enemy == null) { Log("INCONCLUSIVE | caso | enemigo ausente"); EditorApplication.isPlaying = false; return; }
                double elapsed = EditorApplication.timeSinceStartup - started;
                if (index == 0)
                {
                    bool ready = Shots.Count >= 6; foreach (Shot shot in Shots.Values) if (shot.number <= 6) ready &= shot.lateSample && shot.steps >= 5;
                    if (!ready && elapsed < 10d) return;
                    bool late = ready, physical = ready; foreach (Shot shot in Shots.Values) if (shot.number <= 6) { late &= shot.lateSample && shot.latePass; physical &= shot.steps >= 5 && shot.fixedPass; Log($"TRACE | resumen disparo {shot.number} | pasos={shot.steps} primero={shot.firstStepSpeed:F3} último={shot.lastStepSpeed:F3} late={shot.lateSpeed:F3} latePass={shot.latePass} fixedPass={shot.fixedPass} disabled={shot.disabled}"); }
                    Log($"{(ready && late && physical ? "PASS" : "INCONCLUSIVE")} | BurstTurret velocidad | esperada=6,000 u/s; muestras={Shots.Count}; criterio previo={late}; pasos físicos={physical}; duración={elapsed:F2}s; frame={Time.frameCount}; paused={EditorApplication.isPaused}; focused={Application.isFocused}; timeScale={Time.timeScale:F3}");
                    Cleanup(); return;
                }
                DamageableDummy health = enemy.GetComponent<DamageableDummy>();
                if (!damageStarted && elapsed >= .4d)
                {
                    beforeHealth = Field<int>(health, "currentHealth"); damageAccepted = health.TakeDamage(new DamageInfo(1, Vector2.right, 1f, .2f)); afterHealth = Field<int>(health, "currentHealth");
                    damageImmediate = health.IsInKnockback && health.IsStaggered; damageStarted = true; started = EditorApplication.timeSinceStartup;
                    if (index == 2) damageReaction = enemy.GetComponent<BasicEnemyMeleeAI>().CurrentState == BasicEnemyMeleeAI.MeleeState.Hurt;
                    else damageReaction = true;
                    return;
                }
                if (damageStarted && elapsed >= .6d)
                {
                    bool recovered = !health.IsInKnockback && !health.IsStaggered && !health.IsDead;
                    bool passed = damageAccepted && beforeHealth - afterHealth == 1 && events == 1 && damageImmediate && damageReaction && recovered;
                    Log($"{(passed ? "PASS" : "INCONCLUSIVE")} | {Names[index]} recepción de daño | antes={beforeHealth}, después={afterHealth}, aceptado={damageAccepted}, eventos={events}, knockback+yStagger={damageImmediate}, Hurt(si aplica)={damageReaction}, recuperación={recovered}, espera={elapsed:F2}s");
                    Cleanup();
                }
                else if (!damageStarted && elapsed > 5d) { Log("INCONCLUSIVE | daño | timeout"); Cleanup(); }
            }
            catch (Exception ex) { Log("INCONCLUSIVE | excepción | " + ex); EditorApplication.isPlaying = false; }
        }

        private static void Cleanup()
        {
            if (index > 0 && enemy != null) enemy.GetComponent<DamageableDummy>().Damaged -= CountDamage;
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects()) { root.SetActive(false); UnityEngine.Object.Destroy(root); }
            enemy = null; player = null; cleaning = true; cleanupFrame = Time.frameCount; cleanupStarted = EditorApplication.timeSinceStartup;
        }

        private static void Finish()
        {
            SessionState.SetBool(Key + "running", false);
            Application.runInBackground = SessionState.GetBool(Key + "backgroundBefore", false);
            Log((Application.runInBackground == SessionState.GetBool(Key + "backgroundBefore", false) ? "PASS" : "INCONCLUSIVE") + $" | restauración ejecución en segundo plano | valor={Application.runInBackground}");
            try
            {
                Scenes saved = JsonUtility.FromJson<Scenes>(SessionState.GetString(Key + "scenes", "")); EditorSceneManager.RestoreSceneManagerSetup(saved.setup);
                SceneSetup[] actual = EditorSceneManager.GetSceneManagerSetup(); bool same = actual.Length == saved.setup.Length;
                if (same) for (int i = 0; i < actual.Length; i++) same &= actual[i].path == saved.setup[i].path && actual[i].isLoaded == saved.setup[i].isLoaded && actual[i].isActive == saved.setup[i].isActive;
                Log((same ? "PASS" : "INCONCLUSIVE") + " | restauración | configuración de escenas y activa");
            }
            catch (Exception ex) { Log("INCONCLUSIVE | restauración | " + ex); }
            if (!SessionState.GetBool(Key + "complete", false)) Log("INCONCLUSIVE | ejecución interrumpida");
            File.WriteAllText(Report, SessionState.GetString(Key + "report", "")); Debug.Log(SessionState.GetString(Key + "report", ""));
        }
    }

    public sealed class EnemyAICloseoutProbe : MonoBehaviour
    {
        private EnemyProjectile projectile;
        private void OnEnable() { projectile = GetComponent<EnemyProjectile>(); EnemyAICloseoutValidator.Spawn(projectile); }
        private void FixedUpdate() { EnemyAICloseoutValidator.FixedSample(projectile); }
        private void LateUpdate() { EnemyAICloseoutValidator.LateSample(projectile); }
        private void OnDisable() { EnemyAICloseoutValidator.Disabled(projectile); }
    }
}
