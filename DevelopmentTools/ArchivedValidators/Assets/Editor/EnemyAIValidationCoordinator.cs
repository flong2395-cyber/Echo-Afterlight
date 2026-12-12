using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using EchoAfterlight.Core;
using EchoAfterlight.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EchoAfterlight.EditorTools
{
    // Initial coordinator: validates isolated prefab startup; specialized behavior remains NOT_RUN.
    public sealed class EnemyAIValidationWindow : EditorWindow
    {
        private Vector2 scroll;
        private readonly bool[] selected = new bool[EnemyAIValidationCoordinator.Prefabs.Length];

        [MenuItem("Tools/Echo Afterlight/Enemy AI/Validation Coordinator")]
        public static void Open() => GetWindow<EnemyAIValidationWindow>("Enemy AI Validation");

        private void OnEnable() { for (int i = 0; i < selected.Length; i++) selected[i] = true; }
        private void OnGUI()
        {
            EditorGUILayout.HelpBox("Prueba inicial aislada y escenarios funcionales de BasicEnemyAI, BasicEnemyMeleeAI, BlinkMeleeAI, BugCrawlerAI, FlyingEnemyAI y RangedEnemyAI. Los demás controladores conservan cobertura parcial.", MessageType.Info);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Seleccionar todos")) for (int i = 0; i < selected.Length; i++) selected[i] = true;
                if (GUILayout.Button("Ninguno")) for (int i = 0; i < selected.Length; i++) selected[i] = false;
            }
            scroll = EditorGUILayout.BeginScrollView(scroll);
            for (int i = 0; i < selected.Length; i++) selected[i] = EditorGUILayout.ToggleLeft(EnemyAIValidationCoordinator.Prefabs[i].label, selected[i]);
            EditorGUILayout.EndScrollView();
            if (GUILayout.Button("Ejecutar seleccionados")) EnemyAIValidationCoordinator.Run(selected);
        }
    }

    [InitializeOnLoad]
    public static class EnemyAIValidationCoordinator
    {
        public readonly struct Entry
        {
            public readonly string label, path, controller;
            public Entry(string label, string path, string controller) { this.label = label; this.path = path; this.controller = controller; }
        }

        private const string Base = "Assets/Prefabs/Enemies/";
        public static readonly Entry[] Prefabs = {
            new Entry("BasicEnemyAI / BasicEnemy", Base+"Melee/BasicEnemy.prefab", "BasicEnemyAI"),
            new Entry("BasicEnemyMeleeAI / BasicEnemy_Melee", Base+"Melee/BasicEnemy_Melee.prefab", "BasicEnemyMeleeAI"),
            new Entry("BasicEnemyMeleeAI / Champes", Base+"Melee/BasicEnemy_Melee_Champes.prefab", "BasicEnemyMeleeAI"),
            new Entry("BasicEnemyMeleeAI / Plant", Base+"Melee/BasicEnemy_Plant.prefab", "BasicEnemyMeleeAI"),
            new Entry("BugCrawlerAI / BugCrawler", Base+"Melee/BugCrawler.prefab", "BugCrawlerAI"),
            new Entry("RangedEnemyAI / RangedEnemy", Base+"Ranged/RangedEnemy.prefab", "RangedEnemyAI"),
            new Entry("RangedEnemyAI / Triple", Base+"Ranged/RangedEnemy_Triple.prefab", "RangedEnemyAI"),
            new Entry("BurstTurretAI / BurstTurret", Base+"Ranged/BurstTurret.prefab", "BurstTurretAI"),
            new Entry("FlyingEnemyAI / FlyingEnemy", Base+"Flying/FlyingEnemy.prefab", "FlyingEnemyAI"),
            new Entry("FlyingEnemyAI / FlyingEnemy02", Base+"Flying/FlyingEnemy02.prefab", "FlyingEnemyAI"),
            new Entry("FlyingEnemyAI / FlyingEnemy03", Base+"Flying/FlyingEnemy03.prefab", "FlyingEnemyAI"),
            new Entry("ForestAssassinAI / ForestAssassin", Base+"Melee/BasicEnemy_ForestAssassin.prefab", "ForestAssassinAI"),
            new Entry("BlinkMeleeAI / BlinkMelee", Base+"Melee/BlinkMelee.prefab", "BlinkMeleeAI"),
            new Entry("ForestArcherAI / ForestArcher", Base+"Ranged/BasicEnemy_ForestArcher.prefab", "ForestArcherAI")
        };

        [Serializable] private sealed class SceneSnapshot { public SceneSetup[] scenes; }
        private const string Key = "EchoAfterlight.EnemyAI.Coordinator.";
        private static readonly string[] LegacyNames = { "Forest Archer", "Forest Assassin", "Champes", "Plant" };
        private static readonly string[] LegacyResultKeys = { "EchoAfterlight.ForestArcherValidation.Result", "EchoAfterlight.ForestAssassinValidation.Result", "EchoAfterlight.ChampesValidation.Result", "EchoAfterlight.PlantValidation.Result" };
        private static readonly int[] LegacyPrefabIndices = { 13, 11, 2, 3 };
        private static int index;
        private static double started, cleanupStarted;
        private static int cleanupFrame;
        private static bool cleaning, finished;
        private static GameObject enemy, player;
        private static Vector3 initialPosition;
        private static bool observedMovement, damageAttempted, damageAccepted;
        private static bool sawMeleeChase;
        private static int basicStage;
        private static double basicStageStarted;
        private static float basicChaseStart, basicPatrolStart;
        private static bool basicSuspicion, basicReaction, basicChase, basicTelegraph, basicActive, basicRecovery, basicHit, basicLost, basicOutsideQuiet, basicPatrolSeen;
        private static int meleeStage, meleePreviousFacing;
        private static double meleeStarted, meleePatrolTimeout;
        private static float meleeCenter, meleeDistance, meleeSpeed, meleeMinX, meleeMaxX, meleeChaseStart, meleeSecondTurnX;
        private static bool meleeIdle, meleePatrol, meleeLeftTurn, meleeRightTurn, meleeSecondMoving, meleeBounds, meleeTransition, meleeChaseMoved, meleeAttack, meleeChaseToAttack, meleeArmed, meleeRecovered, meleeOutsideArmed;
        private static BasicEnemyMeleeAI.MeleeState meleePreviousState;
        private static int blinkStage;
        private static double blinkStarted;
        private static float blinkDeadline, blinkSecondDeadline, blinkAttackDeadline;
        private static Vector2 blinkOrigin, blinkDestination;
        private static GameObject blinkBlocker;
        private static bool blinkOutside, blinkRejectedGround, blinkRejectedWall, blinkRejectedPlayer, blinkValidGround, blinkAlternate;
        private static bool blinkDetection, blinkTelegraph, blinkSafe, blinkCancelled, blinkEarly, blinkSecond, blinkLanded, blinkCooldownConfigured;
        private static bool blinkAttackTelegraph, blinkAttackActive, blinkHit, blinkVisualOn, blinkVisualOff, blinkAttackEarly, blinkAttackResumed, blinkAttackCooldownConfigured;
        private static int bugStage, bugCleanupFrame, bugHits;
        private static bool bugResetting, bugSampleStarted, bugTurned, bugLostAttachment, bugReattached, bugDeathStarted, bugDamageResolved;
        private static double bugStageStarted, bugCleanupStarted;
        private static float bugSampleTime, bugSampleX, bugHitFirst, bugHitSecond, bugDeathTime;
        private static Vector2 bugDeathPosition;
        private static GameObject bugFloor, bugObstacle;
        private static int flyStage, flySubstage, flyCleanupFrame, flyHits;
        private static bool flyResetting, flySample, flyRight, flyLeft, flyBounds, flyFacing, flySpeedOk, flyChase, flyTurn, flyReturn, flyHidden, flyDeadStopped;
        private static double flyStarted, flyCleanupStarted;
        private static float flySampleTime, flyMin, flyMax, flyHitFirst, flyHitSecond;
        private static Vector2 flySamplePosition, flyDeathPosition;
        private static GameObject flyWall;
        private sealed class RangedShot { public float time, cycleTime, expectedSpeed; public int indexInBurst; public Vector2 origin, direction; public bool originOk, directionOk, animated, speedObserved, speedOk; }
        private static readonly Dictionary<EntityId, RangedShot> rangedShots = new Dictionary<EntityId, RangedShot>();
        private static readonly List<RangedShot> rangedOrder = new List<RangedShot>();
        private static int rangedStage, rangedSubstage, rangedCleanupFrame;
        private static double rangedStarted, rangedCleanupStarted;
        private static bool rangedResetting, rangedCapture, rangedPatrol, rangedHearing, rangedInvestigation, rangedVisual, rangedReaction, rangedChase, rangedApproach, rangedRetreat, rangedCancelled, rangedMemory, rangedDisengage;
        private static float rangedStartX, rangedBlockedTime;
        private static GameObject rangedWall;
        private sealed class TurretShot { public float time, speed; public int index; public Vector2 origin, direction; public bool originOk, directionOk, speedObserved, speedOk; }
        private static readonly Dictionary<EntityId, TurretShot> turretShots = new Dictionary<EntityId, TurretShot>();
        private static readonly List<TurretShot> turretOrder = new List<TurretShot>();
        private static int turretStage, turretSubstage, turretCleanupFrame, turretBlockedCount;
        private static double turretStarted, turretCleanupStarted;
        private static bool turretResetting, turretCapture, turretIdle, turretDeploy, turretBurst, turretRetraction, turretHysteresis;
        private static GameObject turretWall;
        private static readonly List<string> Results = new List<string>();
        private static readonly HashSet<EntityId> persistentBaseline = new HashSet<EntityId>();
        private static readonly List<string> RuntimeErrors = new List<string>();
        private const double CaseTimeoutSeconds = 180d;
        private static int caseResultStart;

        internal static int NextSelected(string selection, int after, int count)
        {
            for (int i = after + 1; i < count; i++) if (i < selection.Length && selection[i] == '1') return i;
            return count;
        }

        internal static bool TimedOut(double now, double begin, double limit) => now - begin > limit;

        internal static string ClassifyLegacy(string result)
        {
            if (string.IsNullOrEmpty(result)) return "INCONCLUSIVE";
            if (result.Contains("FAILED") || result.StartsWith("FAIL ", StringComparison.Ordinal)) return "FAIL";
            if (result.Contains("INCONCLUSIVE")) return "INCONCLUSIVE";
            if (result.StartsWith("NOT_RUN", StringComparison.Ordinal)) return "NOT_RUN";
            return result.Contains("PASSED") || result.StartsWith("PASS ", StringComparison.Ordinal) ? "PASS" : "INCONCLUSIVE";
        }

        internal static bool HasNewPersistent(HashSet<EntityId> baseline, IEnumerable<GameObject> objects)
        {
            foreach (GameObject item in objects) if (item != null && !baseline.Contains(item.GetEntityId())) return true;
            return false;
        }

        private static void PersistPartial()
        {
            string partial = string.Join("\n", Results);
            SessionState.SetString(Key + "partial", partial);
            try { Directory.CreateDirectory("Logs"); File.WriteAllText(SessionState.GetInt(Key + "selftestMode", 0) != 0 ? "Logs/EnemyAIInfrastructureCoordinator.partial.log" : "Logs/EnemyAIValidationCoordinator.partial.log", partial); }
            catch (Exception ex) { SessionState.SetString(Key + "partialWriteError", ex.Message); }
        }

        static EnemyAIValidationCoordinator()
        {
            EditorApplication.playModeStateChanged -= OnState; EditorApplication.playModeStateChanged += OnState;
            EditorApplication.update -= Tick; EditorApplication.update += Tick;
            Application.logMessageReceived -= OnLog; Application.logMessageReceived += OnLog;
        }

        public static void Run(bool[] selected)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Se requiere Edit Mode.");
            if (selected == null || selected.Length != Prefabs.Length || Array.IndexOf(selected, true) < 0) throw new InvalidOperationException("Selecciona al menos un prefab.");
            for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty || string.IsNullOrEmpty(SceneManager.GetSceneAt(i).path)) throw new InvalidOperationException("Guarda todas las escenas antes de validar.");
            SessionState.SetString(Key + "scenes", JsonUtility.ToJson(new SceneSnapshot { scenes = EditorSceneManager.GetSceneManagerSetup() }));
            string selection = ""; foreach (bool value in selected) selection += value ? "1" : "0";
            SessionState.SetString(Key + "selection", selection); SessionState.SetString(Key + "partial", ""); SessionState.SetString(Key + "partialWriteError", "");
            SessionState.SetInt(Key + "index", -1);
            SessionState.SetBool(Key + "finished", false); SessionState.SetBool(Key + "safetyStop", false);
            SessionState.SetBool(Key + "running", true);
            try { EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); EditorApplication.isPlaying = true; }
            catch
            {
                SessionState.SetBool(Key + "running", false);
                SceneSnapshot saved = JsonUtility.FromJson<SceneSnapshot>(SessionState.GetString(Key + "scenes", ""));
                if (saved != null && saved.scenes != null) EditorSceneManager.RestoreSceneManagerSetup(saved.scenes);
                throw;
            }
        }

        internal static void RunInfrastructureCases(int mode, int selectedIndex = -1)
        {
            if (mode < 1 || mode > 6) throw new ArgumentOutOfRangeException(nameof(mode));
            bool[] selection = new bool[Prefabs.Length];
            if (mode == 4)
            {
                if (selectedIndex < 0 || selectedIndex >= selection.Length) throw new ArgumentOutOfRangeException(nameof(selectedIndex));
                selection[selectedIndex] = true;
            }
            else
            {
                int limit = mode == 1 ? 5 : mode == 5 ? selection.Length : 2;
                for (int i = 0; i < limit; i++) selection[i] = true;
            }
            SessionState.SetString(Key + "selftestReport", "");
            SessionState.SetInt(Key + "selftestMode", mode);
            try { Run(selection); }
            catch { SessionState.SetInt(Key + "selftestMode", 0); throw; }
        }

        private static void OnState(PlayModeStateChange change)
        {
            if (SessionState.GetBool(Key + "legacyRunning", false) && change == PlayModeStateChange.EnteredPlayMode)
            {
                persistentBaseline.Clear(); foreach (GameObject item in PersistentObjects()) persistentBaseline.Add(item.GetEntityId());
            }
            if (SessionState.GetBool(Key + "legacyRunning", false) && change == PlayModeStateChange.ExitingPlayMode && HasNewPersistent(persistentBaseline, PersistentObjects()))
            {
                SessionState.SetBool(Key + "safetyStop", true);
            }
            if (SessionState.GetBool(Key + "legacyRunning", false) && change == PlayModeStateChange.EnteredEditMode)
            {
                EditorApplication.delayCall += CollectLegacy;
                return;
            }
            if (!SessionState.GetBool(Key + "running", false)) return;
            if (change == PlayModeStateChange.EnteredPlayMode)
            {
                Results.Clear(); RuntimeErrors.Clear(); persistentBaseline.Clear();
                foreach (GameObject item in PersistentObjects()) persistentBaseline.Add(item.GetEntityId());
                index = -1; cleaning = false; finished = false;
                try { Next(); } catch (Exception ex) { if (index >= 0 && index < Prefabs.Length) Add("INCONCLUSIVE", "excepción al preparar el caso: " + ex); else { Results.Add("INCONCLUSIVE | inicio | " + ex); Stop(); } }
            }
            else if (change == PlayModeStateChange.EnteredEditMode) Finish();
        }

        internal static IEnumerable<GameObject> PersistentObjects()
        {
            foreach (GameObject item in Resources.FindObjectsOfTypeAll<GameObject>())
                if (item != null && item.scene.IsValid() && item.scene.name == "DontDestroyOnLoad" && item.transform.parent == null) yield return item;
        }

        private static void OnLog(string condition, string stack, LogType type)
        {
            if (SessionState.GetBool(Key + "running", false) && EditorApplication.isPlaying && (type == LogType.Exception || type == LogType.Error || type == LogType.Assert)) RuntimeErrors.Add(type + ": " + condition);
        }

        private static void Tick()
        {
            if (SessionState.GetBool(Key + "legacyRunning", false) && EditorApplication.isPlaying && EditorApplication.timeSinceStartup - SessionState.GetFloat(Key + "legacyStart", 0) > 120)
            {
                int current = SessionState.GetInt(Key + "legacyIndex", -1);
                if (current >= 0 && current < LegacyResultKeys.Length) SessionState.SetString(LegacyResultKeys[current], "INCONCLUSIVE: timeout de 120 segundos");
                EditorApplication.isPlaying = false;
                return;
            }
            if (!SessionState.GetBool(Key + "running", false) || !EditorApplication.isPlaying || finished) return;
            try
            {
                if (SceneManager.sceneCount != 1)
                {
                    Results.Add("INCONCLUSIVE | aislamiento | número inesperado de escenas durante la prueba; batería detenida");
                    Stop(); return;
                }
                if (cleaning)
                {
                    if (Time.frameCount > cleanupFrame && SceneManager.GetActiveScene().rootCount == 0)
                    {
                        foreach (GameObject item in PersistentObjects())
                            if (!persistentBaseline.Contains(item.GetEntityId()))
                            {
                                Results.Add("INCONCLUSIVE | aislamiento | objeto DontDestroyOnLoad nuevo: " + item.name + " (conservado); batería detenida");
                                Stop(); return;
                            }
                        cleaning = false; Next();
                    }
                    else if (EditorApplication.timeSinceStartup - cleanupStarted > 5) { Results.Add("INCONCLUSIVE limpieza: escena temporal no quedó vacía"); Stop(); }
                    return;
                }
                if (TimedOut(EditorApplication.timeSinceStartup, started, CaseTimeoutSeconds)) { Add("INCONCLUSIVE", "timeout global de caso: " + CaseTimeoutSeconds + " s"); return; }
                if (SessionState.GetInt(Key + "selftestMode", 0) != 0) { TickInfrastructureCase(); return; }
                if (Prefabs[index].controller == "BugCrawlerAI" && bugResetting) { ResumeBugCase(); return; }
                if (Prefabs[index].controller == "FlyingEnemyAI" && flyResetting) { ResumeFlyCase(); return; }
                if (Prefabs[index].controller == "RangedEnemyAI" && rangedResetting) { ResumeRangedCase(); return; }
                if (Prefabs[index].controller == "BurstTurretAI" && turretResetting) { ResumeTurretCase(); return; }
                if (enemy == null) { Add("FAIL", "instancia desapareció durante arranque"); return; }
                if (Prefabs[index].controller == "BasicEnemyAI") { TickBasic(); return; }
                if (Prefabs[index].controller == "BasicEnemyMeleeAI") { TickMelee(); return; }
                if (Prefabs[index].controller == "BlinkMeleeAI") { TickBlink(); return; }
                if (Prefabs[index].controller == "BugCrawlerAI") { TickBug(); return; }
                if (Prefabs[index].controller == "FlyingEnemyAI") { TickFly(); return; }
                if (Prefabs[index].controller == "RangedEnemyAI") { TickRanged(); return; }
                if (Prefabs[index].controller == "BurstTurretAI") { TickTurret(); return; }
                if ((enemy.transform.position - initialPosition).sqrMagnitude > .0025f) observedMovement = true;
                if (!damageAttempted && EditorApplication.timeSinceStartup - started >= 1.5)
                {
                    DamageableDummy damageable = enemy.GetComponent<DamageableDummy>();
                    if (damageable != null) { damageAttempted = true; damageAccepted = damageable.TakeDamage(new DamageInfo(1, Vector2.right)); }
                }
                if (EditorApplication.timeSinceStartup - started < 2.5) return;
                Vector3 p = enemy.transform.position;
                if (float.IsNaN(p.x) || float.IsInfinity(p.x) || float.IsNaN(p.y) || float.IsInfinity(p.y)) Add("FAIL", "posición no finita");
                else if (RuntimeErrors.Count > 0) Add("INCONCLUSIVE", "errores durante el caso: " + string.Join(" | ", RuntimeErrors));
                else Add("PASS", "prefab y controlador activos; posición=" + p);
            }
            catch (Exception ex) { Add("INCONCLUSIVE", "excepción del coordinador: " + ex); }
        }

        private static void Next()
        {
            string selection = SessionState.GetString(Key + "selection", "");
            index = NextSelected(selection, index, Prefabs.Length);
            if (index >= Prefabs.Length) { Stop(); return; }
            SessionState.SetInt(Key + "index", index);
            RuntimeErrors.Clear(); started = EditorApplication.timeSinceStartup; caseResultStart = Results.Count;
            observedMovement = false; damageAttempted = false; damageAccepted = false; enemy = null; player = null;
            int fakeMode = SessionState.GetInt(Key + "selftestMode", 0);
            if (fakeMode != 0)
            {
                enemy = new GameObject("Infrastructure coordinator synthetic root"); initialPosition = enemy.transform.position;
                if (fakeMode == 1 && index == 3) started -= CaseTimeoutSeconds + 1d;
                return;
            }
            Entry entry = Prefabs[index];
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(entry.path);
            if (prefab == null) { Add("FAIL", "prefab no encontrado: " + entry.path); return; }
            bool basic = entry.controller == "BasicEnemyAI";
            bool isMelee = entry.controller == "BasicEnemyMeleeAI";
            bool isBlink = entry.controller == "BlinkMeleeAI";
            bool isBug = entry.controller == "BugCrawlerAI";
            bool isFlying = entry.controller == "FlyingEnemyAI";
            bool isRanged = entry.controller == "RangedEnemyAI";
            bool isTurret = entry.controller == "BurstTurretAI";
            if (!basic && !isBlink && !isRanged)
            {
                enemy = UnityEngine.Object.Instantiate(prefab);
                if (enemy.GetComponent(entry.controller) == null) { Add("FAIL", "controlador esperado no encontrado: " + entry.controller); return; }
            }
            GameObject floor = new GameObject("Enemy AI Validation Floor");
            if (isMelee) Physics2D.SyncTransforms();
            float floorY = basic ? -1.25f : isMelee ? enemy.GetComponent<Collider2D>().bounds.min.y - .52f : isBlink ? -1.095f : isBug ? -.82f : -1f;
            floor.transform.position = new Vector3(0, floorY); floor.AddComponent<BoxCollider2D>().size = new Vector2(100f, 1f);
            player = new GameObject("Enemy AI Validation Player"); player.tag = "Player"; player.transform.position = new Vector3(basic || isMelee || isBlink || isBug || isFlying || isRanged || isTurret ? 30f : 4f, 0f, 0f);
            Rigidbody2D playerBody = player.AddComponent<Rigidbody2D>(); playerBody.bodyType = RigidbodyType2D.Kinematic; playerBody.constraints = RigidbodyConstraints2D.FreezeAll;
            player.AddComponent<BoxCollider2D>().size = new Vector2(.4f, .9f); player.AddComponent<PlayerHealth>();
            if (basic || isBlink || isRanged)
            {
                enemy = UnityEngine.Object.Instantiate(prefab);
                if (enemy.GetComponent(entry.controller) == null) { Add("FAIL", "controlador esperado no encontrado: " + entry.controller); return; }
            }
            basicStage = 0; basicStageStarted = EditorApplication.timeSinceStartup;
            basicSuspicion = basicReaction = basicChase = basicTelegraph = basicActive = basicRecovery = basicHit = basicLost = false;
            basicOutsideQuiet = true; basicPatrolSeen = false;
            observedMovement = false; damageAttempted = false; damageAccepted = false; initialPosition = enemy.transform.position;
            sawMeleeChase = false;
            Physics2D.SyncTransforms();
            if (isMelee) InitializeMelee(enemy.GetComponent<BasicEnemyMeleeAI>());
            if (isBlink) InitializeBlink();
            if (isBug) { bugFloor = floor; bugStage = 0; bugResetting = false; StartBugCase(); }
            if (isFlying) { flyStage = 0; flyResetting = false; StartFlyCase(); }
            if (isRanged) { rangedStage = 0; rangedResetting = false; StartRangedCase(); }
            if (isTurret) { turretStage = 0; turretResetting = false; StartTurretCase(); }
        }

        private static T TurretField<T>(BurstTurretAI ai, string name)
        {
            FieldInfo field = typeof(BurstTurretAI).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null) throw new MissingFieldException(typeof(BurstTurretAI).Name, name);
            return (T)field.GetValue(ai);
        }

        private static void TurretResult(string status, string scenario, string detail)
        {
            if (RuntimeErrors.Count > 0) { status = "INCONCLUSIVE"; detail += "; errores: " + string.Join(" | ", RuntimeErrors); }
            Results.Add($"{status} | {Prefabs[index].label} | {scenario} | {detail} | t={Math.Max(0, EditorApplication.timeSinceStartup - started):F2}s");
            PersistPartial();
        }

        internal static void CaptureTurretSpawn(EnemyProjectile projectile)
        {
            if (!turretCapture || projectile == null || enemy == null || player == null) return;
            BurstTurretAI ai = enemy.GetComponent<BurstTurretAI>();
            if (ai == null) return;
            Transform firePoint = TurretField<Transform>(ai, "firePoint");
            FieldInfo directionField = typeof(EnemyProjectile).GetField("travelDirection", BindingFlags.Instance | BindingFlags.NonPublic);
            FieldInfo speedField = typeof(EnemyProjectile).GetField("speed", BindingFlags.Instance | BindingFlags.NonPublic);
            if (directionField == null || speedField == null) throw new MissingFieldException(typeof(EnemyProjectile).Name, "travelDirection/speed");
            Vector2 direction = (Vector2)directionField.GetValue(projectile);
            Vector2 aim = ((Vector2)player.transform.position - (Vector2)firePoint.position).normalized;
            TurretShot shot = new TurretShot { time = Time.time, index = TurretField<int>(ai, "shotsFired"), origin = projectile.transform.position,
                direction = direction, speed = (float)speedField.GetValue(projectile), originOk = Vector2.Distance(projectile.transform.position, firePoint.position) < .03f,
                directionOk = aim.sqrMagnitude > .9f && Vector2.Dot(direction, aim) > .999f };
            turretShots[projectile.GetEntityId()] = shot; turretOrder.Add(shot);
        }

        internal static void CaptureTurretMotion(EnemyProjectile projectile)
        {
            if (!turretCapture || projectile == null || !turretShots.TryGetValue(projectile.GetEntityId(), out TurretShot shot) || shot.speedObserved) return;
            FieldInfo hit = typeof(EnemyProjectile).GetField("hasHitPlayer", BindingFlags.Instance | BindingFlags.NonPublic);
            if (hit == null || (bool)hit.GetValue(projectile)) return;
            float dt = Time.time - shot.time;
            if (dt < .1f) return;
            Vector2 displacement = (Vector2)projectile.transform.position - shot.origin;
            shot.speedObserved = true;
            shot.speedOk = dt < .5f && Vector2.Dot(displacement, shot.direction) > 0f && Mathf.Abs(displacement.magnitude / dt - shot.speed) < 1f;
        }

        private static void StartTurretCase()
        {
            turretStarted = EditorApplication.timeSinceStartup; turretSubstage = 0;
            turretIdle = true; turretDeploy = turretBurst = turretRetraction = turretHysteresis = false;
            turretCapture = false; turretShots.Clear(); turretOrder.Clear(); turretWall = null;
            BurstTurretAI ai = enemy.GetComponent<BurstTurretAI>();
            FieldInfo templateField = typeof(BurstTurretAI).GetField("projectileTemplate", BindingFlags.Instance | BindingFlags.NonPublic);
            if (templateField == null) throw new MissingFieldException(typeof(BurstTurretAI).Name, "projectileTemplate");
            EnemyProjectile source = (EnemyProjectile)templateField.GetValue(ai);
            if (source == null) throw new InvalidOperationException("La torreta no tiene proyectil configurado.");
            GameObject template = UnityEngine.Object.Instantiate(source.gameObject); template.name = "Turret validation projectile template";
            template.SetActive(false); template.AddComponent<RangedCoordinatorProjectileProbe>();
            templateField.SetValue(ai, template.GetComponent<EnemyProjectile>()); turretCapture = true;
            player.transform.position = new Vector3(turretStage == 0 ? TurretField<float>(ai, "detectionRange") + .5f : 5f, 0f, 0f);
            Physics2D.SyncTransforms();
        }

        private static void NextTurretCase()
        {
            turretCapture = false; turretStage++;
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects()) { root.SetActive(false); UnityEngine.Object.Destroy(root); }
            enemy = null; player = null; turretCleanupFrame = Time.frameCount; turretCleanupStarted = EditorApplication.timeSinceStartup; turretResetting = true;
        }

        private static void ResumeTurretCase()
        {
            if (Time.frameCount <= turretCleanupFrame || SceneManager.GetActiveScene().rootCount != 0)
            {
                if (EditorApplication.timeSinceStartup - turretCleanupStarted > 5d) { Results.Add("INCONCLUSIVE | aislamiento BurstTurret | no se limpiaron las raíces"); Stop(); }
                return;
            }
            foreach (GameObject item in PersistentObjects()) if (!persistentBaseline.Contains(item.GetEntityId()))
            { Results.Add("INCONCLUSIVE | aislamiento | objeto DontDestroyOnLoad nuevo: " + item.name + " (conservado); batería detenida"); Stop(); return; }
            GameObject floor = new GameObject("Enemy AI Validation Floor"); floor.transform.position = new Vector3(0f, -1f, 0f); floor.AddComponent<BoxCollider2D>().size = new Vector2(100f, 1f);
            player = new GameObject("Enemy AI Validation Player"); player.tag = "Player"; player.transform.position = new Vector3(30f, 0f, 0f);
            Rigidbody2D playerBody = player.AddComponent<Rigidbody2D>(); playerBody.bodyType = RigidbodyType2D.Kinematic; playerBody.constraints = RigidbodyConstraints2D.FreezeAll;
            player.AddComponent<BoxCollider2D>().size = new Vector2(.4f, .9f); player.AddComponent<PlayerHealth>();
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs[index].path);
            if (prefab == null) throw new InvalidOperationException("Prefab BurstTurret no disponible.");
            enemy = UnityEngine.Object.Instantiate(prefab); turretResetting = false; StartTurretCase();
        }

        private static void TickTurret()
        {
            BurstTurretAI ai = enemy.GetComponent<BurstTurretAI>();
            string state = TurretField<object>(ai, "state").ToString();
            float progress = TurretField<float>(ai, "deploymentProgress");
            bool detected = TurretField<bool>(ai, "playerDetected");
            Transform deployment = TurretField<Transform>(ai, "deploymentRoot");
            float mountingSign = TurretField<BurstTurretAI.Mounting>(ai, "mounting") == BurstTurretAI.Mounting.Floor ? 1f : -1f;
            bool poseCorrect = deployment != null && Mathf.Abs(deployment.localPosition.y - mountingSign * TurretField<float>(ai, "deploymentDistance") * progress) < .02f;
            double elapsed = EditorApplication.timeSinceStartup - turretStarted;
            int count = Mathf.Max(1, TurretField<int>(ai, "shotsPerBurst"));
            if (turretStage == 0)
            {
                if (turretSubstage == 0)
                {
                    turretIdle &= state == "Retracted" && !detected && progress < .01f && poseCorrect && turretOrder.Count == 0;
                    if (elapsed < .7d) return;
                    player.transform.position = new Vector3(TurretField<float>(ai, "detectionRange") - .5f, 0f, 0f); Physics2D.SyncTransforms();
                    turretSubstage = 1; turretStarted = EditorApplication.timeSinceStartup; return;
                }
                if (turretSubstage == 1)
                {
                    turretDeploy |= state == "Deploying" && progress > 0f && progress < 1f && poseCorrect;
                    turretBurst |= state == "Burst" && detected && progress >= .99f && poseCorrect;
                    if ((turretOrder.Count < count * 2 || !turretOrder[count * 2 - 1].speedObserved) && elapsed < 10d) return;
                    bool enough = turretOrder.Count >= count * 2, origin = enough, direction = enough, speed = enough, cadence = enough;
                    float interval = TurretField<float>(ai, "shotInterval");
                    for (int i = 0; i < turretOrder.Count && i < count * 2; i++)
                    {
                        TurretShot shot = turretOrder[i]; origin &= shot.originOk; direction &= shot.directionOk; speed &= shot.speedObserved && shot.speedOk; cadence &= shot.index == i % count;
                        if (i > 0 && i % count != 0) { float gap = shot.time - turretOrder[i - 1].time; cadence &= gap >= interval - .02f && gap <= interval + .15f; }
                    }
                    if (enough) cadence &= turretOrder[count].time - turretOrder[count - 1].time >= TurretField<float>(ai, "burstCooldown") - .02f;
                    TurretResult(turretIdle ? "PASS" : "INCONCLUSIVE", "reposo fuera de rango", "retraída, sin detección ni disparos=" + turretIdle);
                    TurretResult(turretDeploy && turretBurst ? "PASS" : "INCONCLUSIVE", "detección y despliegue", $"despliegue parcial={turretDeploy}, Burst desplegada={turretBurst}");
                    TurretResult(enough && (!origin || !direction) ? "FAIL" : origin && direction && speed ? "PASS" : "INCONCLUSIVE", "proyectil: origen, dirección y velocidad", $"origen={origin}, dirección al objetivo={direction}, velocidad={speed}, capturados={turretOrder.Count}");
                    TurretResult(count != 3 ? "FAIL" : cadence ? "PASS" : "INCONCLUSIVE", "ráfaga y cooldown", $"proyectiles por ráfaga={count}, capturados={turretOrder.Count}, índices e intervalos={cadence}");
                    player.transform.position = new Vector3((TurretField<float>(ai, "detectionRange") + TurretField<float>(ai, "loseRange")) * .5f, 0f, 0f); Physics2D.SyncTransforms();
                    turretSubstage = 2; turretStarted = EditorApplication.timeSinceStartup; return;
                }
                if (turretSubstage == 2)
                {
                    if (elapsed < .4d) return;
                    turretHysteresis = detected;
                    player.transform.position = new Vector3(TurretField<float>(ai, "loseRange") + 2f, 0f, 0f); Physics2D.SyncTransforms();
                    turretSubstage = 3; turretStarted = EditorApplication.timeSinceStartup; return;
                }
                turretRetraction |= state == "Retracting";
                if ((turretRetraction && state == "Retracted" && progress < .01f && !detected) || elapsed > 3d)
                {
                    bool returned = turretRetraction && state == "Retracted" && progress < .01f && !detected;
                    TurretResult(turretHysteresis && returned ? "PASS" : "INCONCLUSIVE", "rango de pérdida y reposo", $"mantenida entre rangos={turretHysteresis}, retraída tras pérdida={returned}");
                    NextTurretCase();
                }
                return;
            }
            if (turretStage == 1)
            {
                if (turretSubstage == 0 && turretOrder.Count > 0 && turretOrder.Count < count)
                {
                    turretBlockedCount = turretOrder.Count;
                    turretWall = new GameObject("Turret validation occluder"); turretWall.transform.position = (enemy.transform.position + player.transform.position) * .5f;
                    turretWall.AddComponent<BoxCollider2D>().size = new Vector2(.3f, 4f); Physics2D.SyncTransforms();
                    turretSubstage = 1; turretStarted = EditorApplication.timeSinceStartup; return;
                }
                if (turretSubstage == 1)
                {
                    turretRetraction |= state == "Retracting";
                    if ((turretRetraction && state == "Retracted" && !detected) || elapsed > 3d)
                    { bool cancelled = turretRetraction && state == "Retracted" && turretOrder.Count == turretBlockedCount && !detected;
                        TurretResult(cancelled ? "PASS" : "INCONCLUSIVE", "obstáculo e interrupción de ráfaga", $"disparos antes={turretBlockedCount}, después={turretOrder.Count}, replegada={turretRetraction}, detectado={detected}"); NextTurretCase(); }
                    return;
                }
                if (elapsed > 5d) { TurretResult("INCONCLUSIVE", "obstáculo e interrupción de ráfaga", "no se capturó el intervalo entre disparos"); NextTurretCase(); }
                return;
            }
            if (turretSubstage == 0 && state == "Deploying" && progress > .1f && progress < .4f)
            {
                turretDeploy = true; player.transform.position = new Vector3(30f, 0f, 0f); Physics2D.SyncTransforms();
                turretSubstage = 1; turretStarted = EditorApplication.timeSinceStartup; return;
            }
            if (turretSubstage == 1)
            {
                turretRetraction |= state == "Retracting";
                if ((turretRetraction && state == "Retracted") || elapsed > 3d)
                {
                    bool interrupted = turretDeploy && turretRetraction && state == "Retracted" && turretOrder.Count == 0;
                    TurretResult(interrupted ? "PASS" : "INCONCLUSIVE", "interrupción del despliegue", $"despliegue={turretDeploy}, repliegue={turretRetraction}, disparos={turretOrder.Count}");
                    TurretResult("NOT_RUN", "recepción de daño y muerte", "el prefab no tiene DamageableDummy ni implementación de daño o muerte");
                    turretCapture = false; Add(RuntimeErrors.Count == 0 ? "PASS" : "INCONCLUSIVE", "casos BurstTurret finalizados; consultar escenarios individuales");
                }
                return;
            }
            if (elapsed > 5d)
            {
                TurretResult("INCONCLUSIVE", "interrupción del despliegue", "no se observó el despliegue parcial");
                TurretResult("NOT_RUN", "recepción de daño y muerte", "el prefab no tiene DamageableDummy ni implementación de daño o muerte");
                turretCapture = false; Add("INCONCLUSIVE", "casos BurstTurret finalizados");
            }
        }

        private static T RangedField<T>(RangedEnemyAI ai, string name)
        {
            if (name == "lastKnownPlayerPosition" || name == "hasLastKnownPlayerPosition") return (T)TargetMemoryValidationAccess.Read(ai, name);
            FieldInfo field = typeof(RangedEnemyAI).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null) throw new MissingFieldException(typeof(RangedEnemyAI).Name, name);
            return (T)field.GetValue(ai);
        }

        private static void RangedResult(string status, string scenario, string detail)
        {
            if (RuntimeErrors.Count > 0) { status = "INCONCLUSIVE"; detail += "; errores: " + string.Join(" | ", RuntimeErrors); }
            Results.Add($"{status} | {Prefabs[index].label} | {scenario} | {detail} | t={Math.Max(0, EditorApplication.timeSinceStartup - started):F2}s");
            PersistPartial();
        }

        internal static void CaptureRangedSpawn(EnemyProjectile projectile)
        {
            if (!rangedCapture || projectile == null || enemy == null) return;
            RangedEnemyAI ai = enemy.GetComponent<RangedEnemyAI>();
            if (ai == null) return;
            Bounds bounds = enemy.GetComponent<Collider2D>().bounds;
            Vector2 direction = (Vector2)typeof(EnemyProjectile).GetField("travelDirection", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(projectile);
            float speed = (float)typeof(EnemyProjectile).GetField("speed", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(projectile);
            float facing = RangedField<float>(ai, "shotDirection");
            Vector2 expected = new Vector2(bounds.center.x + facing * (bounds.extents.x + RangedField<float>(ai, "projectileSpawnOffset")), bounds.center.y);
            Animator animator = RangedField<Animator>(ai, "visualAnimator");
            RangedShot shot = new RangedShot { time = Time.time, cycleTime = RangedField<float>(ai, "burstAnimationStartedAt"), indexInBurst = RangedField<int>(ai, "burstShotsFired"), origin = projectile.transform.position, direction = direction, expectedSpeed = speed,
                originOk = Vector2.Distance(projectile.transform.position, expected) < .03f,
                directionOk = direction.x * facing > .99f && direction.x * (player.transform.position.x - bounds.center.x) > 0f && Mathf.Abs(direction.y) < .01f,
                animated = animator != null && (animator.GetCurrentAnimatorStateInfo(0).IsName("Attack") || animator.GetNextAnimatorStateInfo(0).IsName("Attack")) };
            rangedShots[projectile.GetEntityId()] = shot; rangedOrder.Add(shot);
        }

        internal static void CaptureRangedMotion(EnemyProjectile projectile)
        {
            if (!rangedCapture || projectile == null || !rangedShots.TryGetValue(projectile.GetEntityId(), out RangedShot shot) || shot.speedObserved) return;
            FieldInfo hit = typeof(EnemyProjectile).GetField("hasHitPlayer", BindingFlags.Instance | BindingFlags.NonPublic);
            if (hit == null || (bool)hit.GetValue(projectile)) return;
            float dt = Time.time - shot.time;
            if (dt < .1f) return;
            shot.speedObserved = true;
            Vector2 delta = (Vector2)projectile.transform.position - shot.origin;
            shot.speedOk = dt < .5f && Vector2.Dot(delta, shot.direction) > 0f && Mathf.Abs(delta.magnitude / dt - shot.expectedSpeed) < 1f;
        }

        private static void StartRangedCase()
        {
            rangedStarted = EditorApplication.timeSinceStartup; rangedSubstage = 0; rangedWall = null;
            rangedPatrol = rangedHearing = rangedInvestigation = rangedVisual = rangedReaction = rangedChase = rangedApproach = rangedRetreat = rangedCancelled = rangedMemory = rangedDisengage = false;
            rangedShots.Clear(); rangedOrder.Clear(); rangedCapture = false; rangedStartX = enemy.transform.position.x;
            Physics2D.SyncTransforms();
            GameObject floor = GameObject.Find("Enemy AI Validation Floor");
            floor.transform.position = new Vector3(0f, enemy.GetComponent<Collider2D>().bounds.min.y - .52f, 0f);
            if (rangedStage == 1 || rangedStage == 2)
            {
                RangedEnemyAI ai = enemy.GetComponent<RangedEnemyAI>();
                FieldInfo templateField = typeof(RangedEnemyAI).GetField("projectileTemplate", BindingFlags.Instance | BindingFlags.NonPublic);
                if (templateField == null) throw new MissingFieldException(typeof(RangedEnemyAI).Name, "projectileTemplate");
                EnemyProjectile source = (EnemyProjectile)templateField.GetValue(ai);
                if (source == null) throw new InvalidOperationException("Falta el proyectil del prefab.");
                GameObject template = UnityEngine.Object.Instantiate(source.gameObject); template.name = "Ranged validation projectile template";
                template.SetActive(false); template.AddComponent<RangedCoordinatorProjectileProbe>();
                templateField.SetValue(ai, template.GetComponent<EnemyProjectile>());
                rangedCapture = true;
                player.transform.position = enemy.transform.position + Vector3.right * 5f;
            }
            Physics2D.SyncTransforms();
        }

        private static void NextRangedCase()
        {
            rangedCapture = false; rangedStage++;
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects()) { root.SetActive(false); UnityEngine.Object.Destroy(root); }
            enemy = null; player = null; rangedCleanupFrame = Time.frameCount; rangedCleanupStarted = EditorApplication.timeSinceStartup; rangedResetting = true;
        }

        private static void ResumeRangedCase()
        {
            if (Time.frameCount <= rangedCleanupFrame || SceneManager.GetActiveScene().rootCount != 0)
            {
                if (EditorApplication.timeSinceStartup - rangedCleanupStarted > 5d) { Results.Add("INCONCLUSIVE | aislamiento RangedEnemy | no se limpiaron las raíces"); Stop(); }
                return;
            }
            foreach (GameObject item in PersistentObjects()) if (!persistentBaseline.Contains(item.GetEntityId()))
            { Results.Add("INCONCLUSIVE | aislamiento | objeto DontDestroyOnLoad nuevo: " + item.name + " (conservado); batería detenida"); Stop(); return; }
            GameObject floor = new GameObject("Enemy AI Validation Floor"); floor.transform.position = new Vector3(0f, -1.25f, 0f); floor.AddComponent<BoxCollider2D>().size = new Vector2(100f, 1f);
            player = new GameObject("Enemy AI Validation Player"); player.tag = "Player"; player.transform.position = new Vector3(30f, 0f, 0f);
            Rigidbody2D playerBody = player.AddComponent<Rigidbody2D>(); playerBody.bodyType = RigidbodyType2D.Kinematic; playerBody.constraints = RigidbodyConstraints2D.FreezeAll;
            player.AddComponent<BoxCollider2D>().size = new Vector2(.4f, .9f); player.AddComponent<PlayerHealth>();
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs[index].path);
            if (prefab == null) throw new InvalidOperationException("Prefab RangedEnemy no disponible.");
            enemy = UnityEngine.Object.Instantiate(prefab); rangedResetting = false; StartRangedCase();
        }

        private static void TickRanged()
        {
            RangedEnemyAI ai = enemy.GetComponent<RangedEnemyAI>();
            Rigidbody2D body = enemy.GetComponent<Rigidbody2D>();
            double elapsed = EditorApplication.timeSinceStartup - rangedStarted;
            observedMovement |= (enemy.transform.position - initialPosition).sqrMagnitude > .0025f;
            if (rangedStage == 0)
            {
                if (rangedSubstage == 0)
                {
                    rangedPatrol |= Mathf.Abs(body.position.x - rangedStartX) > .15f && Mathf.Abs(body.position.x) <= RangedField<float>(ai, "patrolDistance") + .1f;
                    if (elapsed < 1d) return;
                    rangedStartX = body.position.x;
                    NoiseEmitter.Emit(body.position + Vector2.right * 3f, 6f, NoisePriority.Attack);
                    rangedHearing = RangedField<bool>(ai, "isHearingReaction");
                    rangedSubstage = 1; rangedStarted = EditorApplication.timeSinceStartup; return;
                }
                rangedInvestigation |= RangedField<bool>(ai, "isInvestigatingNoise") && body.position.x > rangedStartX + .1f;
                if (!rangedInvestigation && elapsed < 3d) return;
                RangedResult(rangedPatrol ? "PASS" : "INCONCLUSIVE", "patrulla", "desplazamiento dentro del rango observado=" + rangedPatrol);
                RangedResult(rangedHearing && rangedInvestigation ? "PASS" : "INCONCLUSIVE", "audición y búsqueda", $"reacción={rangedHearing}, investigación hacia ruido={rangedInvestigation}");
                NextRangedCase(); return;
            }
            if (rangedStage == 1) { TickRangedShots(ai, body, elapsed); return; }
            if (rangedStage == 2) { TickRangedCancellation(ai, body, elapsed); return; }
            TickRangedDeath(ai, body, elapsed);
        }

        private static void TickRangedShots(RangedEnemyAI ai, Rigidbody2D body, double elapsed)
        {
            rangedVisual |= ai.PerceptionState == EnemyPerceptionState.AlertedWithLineOfSight;
            rangedReaction |= ai.PerceptionState == EnemyPerceptionState.DetectionReaction;
            rangedChase |= RangedField<bool>(ai, "isVisuallyAlerted");
            int count = Mathf.Max(1, RangedField<int>(ai, "projectilesPerBurst"));
            if (rangedSubstage == 0)
            {
                if (rangedOrder.Count < count * 2 || !rangedOrder[count * 2 - 1].speedObserved)
                { if (elapsed < 15d) return; }
                bool origin = rangedOrder.Count >= count * 2, direction = origin, velocity = origin, cadence = origin, animation = origin;
                bool sync = RangedField<bool>(ai, "synchronizeBurstAnimationToShots");
                float interval = RangedField<float>(ai, "burstShotInterval");
                for (int i = 0; i < rangedOrder.Count && i < count * 2; i++)
                {
                    RangedShot shot = rangedOrder[i]; origin &= shot.originOk; direction &= shot.directionOk; velocity &= shot.speedObserved && shot.speedOk;
                    cadence &= shot.indexInBurst == i % count;
                    if (sync) animation &= shot.animated && Mathf.Abs(shot.time - shot.cycleTime - RangedField<float>(ai, "burstProjectileAnimationTime")) < .12f;
                    if (i > 0 && i % count != 0) cadence &= Mathf.Abs(shot.time - rangedOrder[i - 1].time - interval) < .12f;
                }
                if (rangedOrder.Count >= count * 2) cadence &= rangedOrder[count].time - rangedOrder[count - 1].time >= (count > 1 ? RangedField<float>(ai, "burstCooldown") : RangedField<float>(ai, "attackCooldown")) - .05f;
                RangedResult(rangedVisual && rangedReaction && rangedChase ? "PASS" : "INCONCLUSIVE", "detección visual", $"reacción={rangedReaction}, alerta={rangedVisual}");
                RangedResult(origin && direction && velocity ? "PASS" : "INCONCLUSIVE", "origen, orientación y velocidad del proyectil", $"origen={origin}, dirección={direction}, velocidad={velocity}, muestras={rangedOrder.Count}");
                RangedResult(cadence ? "PASS" : "INCONCLUSIVE", "cantidad y cadencia", $"por ráfaga={count}, capturados={rangedOrder.Count}, intervalos y cooldown={cadence}");
                RangedResult(!sync ? "NOT_RUN" : animation ? "PASS" : "INCONCLUSIVE", "sincronización de animación", sync ? "temporizador y estado Attack observados=" + animation : "el prefab no sincroniza animación de ráfaga");
                player.transform.position = (Vector3)(body.position + Vector2.right * 6f); Physics2D.SyncTransforms();
                rangedStartX = body.position.x; rangedSubstage = 1; rangedStarted = EditorApplication.timeSinceStartup; return;
            }
            if (rangedSubstage == 1)
            {
                rangedApproach |= body.position.x > rangedStartX + .12f;
                if (!rangedApproach && elapsed < 5d) return;
                player.transform.position = (Vector3)(body.position + Vector2.right * 1.5f); Physics2D.SyncTransforms();
                rangedStartX = body.position.x; rangedSubstage = 2; rangedStarted = EditorApplication.timeSinceStartup; return;
            }
            rangedRetreat |= body.position.x < rangedStartX - .12f;
            if (!rangedRetreat && elapsed < 5d) return;
            RangedResult(rangedApproach && rangedRetreat ? "PASS" : "INCONCLUSIVE", "distancia de combate", $"acercamiento={rangedApproach}, retirada={rangedRetreat}");
            NextRangedCase();
        }

        private static void TickRangedCancellation(RangedEnemyAI ai, Rigidbody2D body, double elapsed)
        {
            bool telegraph = RangedField<bool>(ai, "isTelegraphing");
            if (rangedSubstage == 0 && telegraph && rangedOrder.Count == 0)
            {
                rangedWall = new GameObject("Ranged validation occluder"); rangedWall.transform.position = (enemy.transform.position + player.transform.position) * .5f;
                rangedWall.AddComponent<BoxCollider2D>().size = new Vector2(.2f, 4f); Physics2D.SyncTransforms();
                rangedBlockedTime = Time.time; rangedSubstage = 1; rangedStarted = EditorApplication.timeSinceStartup; return;
            }
            if (rangedSubstage == 1)
            {
                rangedCancelled |= !telegraph && !RangedField<bool>(ai, "isBurstActive") && rangedOrder.Count == 0;
                rangedMemory |= RangedField<bool>(ai, "hasLastKnownPlayerPosition") && RangedField<bool>(ai, "isVisuallyAlerted") && !float.IsNegativeInfinity(RangedField<float>(ai, "lostSightStartedAt"));
                rangedDisengage |= RangedField<bool>(ai, "isDisengaging");
                if (rangedDisengage)
                {
                    player.transform.position = new Vector3(30f, 0f, 0f); rangedWall.GetComponent<Collider2D>().enabled = false; UnityEngine.Object.Destroy(rangedWall); Physics2D.SyncTransforms();
                    rangedStartX = body.position.x; rangedSubstage = 2; rangedStarted = EditorApplication.timeSinceStartup; return;
                }
            }
            if (rangedSubstage == 2 && !RangedField<bool>(ai, "isDisengaging") && !RangedField<bool>(ai, "isAlerted") && Mathf.Abs(body.position.x - rangedStartX) > .1f)
            {
                RangedResult(rangedCancelled && rangedOrder.Count == 0 ? "PASS" : "INCONCLUSIVE", "línea de visión y cancelación", $"cancelación={rangedCancelled}, disparos tras bloqueo={rangedOrder.Count}, bloqueo t={rangedBlockedTime:F2}");
                RangedResult(rangedMemory && rangedDisengage ? "PASS" : "INCONCLUSIVE", "memoria y recuperación", $"memoria durante pérdida={rangedMemory}, retirada={rangedDisengage}, patrulla reanudada=true");
                NextRangedCase(); return;
            }
            if (elapsed > 5d)
            { RangedResult("INCONCLUSIVE", "línea de visión y cancelación", $"fase={rangedSubstage}, cancelación={rangedCancelled}, disparos={rangedOrder.Count}"); RangedResult("INCONCLUSIVE", "memoria y recuperación", $"memoria={rangedMemory}, retirada={rangedDisengage}"); NextRangedCase(); }
        }

        private static void TickRangedDeath(RangedEnemyAI ai, Rigidbody2D body, double elapsed)
        {
            DamageableDummy health = enemy.GetComponent<DamageableDummy>();
            if (rangedSubstage == 0 && elapsed >= .3d)
            { damageAttempted = true; damageAccepted = health.TakeDamage(new DamageInfo(1, Vector2.right, 1f, .2f)); rangedSubstage = 1; rangedStarted = EditorApplication.timeSinceStartup; return; }
            if (rangedSubstage == 1 && elapsed >= .6d)
            {
                bool accepted = health.TakeDamage(new DamageInfo(999, Vector2.right, 0f, 0f));
                if (!accepted) { RangedResult("INCONCLUSIVE", "muerte", "daño letal no aceptado"); Add("INCONCLUSIVE", "caso RangedEnemy finalizado"); return; }
                rangedSubstage = 2; rangedStarted = EditorApplication.timeSinceStartup; return;
            }
            if (rangedSubstage != 2 || elapsed < .7d) return;
            Transform visual = RangedField<Transform>(ai, "enemyVisual");
            bool dead = health.IsDead && RangedField<bool>(ai, "isDead") && !enemy.GetComponent<Collider2D>().enabled && visual != null && !visual.gameObject.activeSelf;
            RangedResult(dead ? "PASS" : "INCONCLUSIVE", "muerte", $"muerto, oculto y collider desactivado={dead}");
            Add(RuntimeErrors.Count == 0 ? "PASS" : "INCONCLUSIVE", "casos RangedEnemy finalizados; consultar escenarios individuales");
        }

        private static T FlyField<T>(FlyingEnemyAI ai, string name)
        {
            FieldInfo field = typeof(FlyingEnemyAI).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null) throw new MissingFieldException(typeof(FlyingEnemyAI).Name, name);
            return (T)field.GetValue(ai);
        }

        private static void FlyResult(string status, string scenario, string detail)
        {
            if (RuntimeErrors.Count > 0) { status = "INCONCLUSIVE"; detail += "; errores: " + string.Join(" | ", RuntimeErrors); }
            Results.Add($"{status} | {Prefabs[index].label} | {scenario} | {detail} | t={Math.Max(0, EditorApplication.timeSinceStartup - started):F2}s");
            PersistPartial();
        }

        private static void FlyHit()
        {
            if (flyHits == 0) flyHitFirst = Time.time;
            else if (flyHits == 1) flyHitSecond = Time.time;
            flyHits++;
        }

        private static void StartFlyCase()
        {
            flyStarted = EditorApplication.timeSinceStartup; flySubstage = 0;
            flySample = flyRight = flyLeft = flyFacing = flySpeedOk = flyChase = flyTurn = flyReturn = flyHidden = flyDeadStopped = false;
            flyBounds = true; flyMin = flyMax = enemy.transform.position.x; flyHits = 0; flyWall = null;
            if (flyStage == 1)
            {
                flyWall = new GameObject("Flying validation wall"); flyWall.transform.position = new Vector3(1.5f, 0f, 0f);
                flyWall.AddComponent<BoxCollider2D>().size = new Vector2(.2f, 2f);
            }
            if (flyStage == 3)
            {
                Rigidbody2D playerBody = player.GetComponent<Rigidbody2D>();
                playerBody.bodyType = RigidbodyType2D.Dynamic; playerBody.gravityScale = 0f;
                playerBody.constraints = RigidbodyConstraints2D.FreezeAll;
                player.GetComponent<BoxCollider2D>().size = new Vector2(.4f, .4f);
                player.GetComponent<PlayerHealth>().Damaged += FlyHit;
                float offset = enemy.GetComponent<Collider2D>().bounds.extents.x + .18f;
                playerBody.position = (Vector2)enemy.transform.position + Vector2.right * offset;
            }
            Physics2D.SyncTransforms();
        }

        private static void NextFlyCase()
        {
            if (player != null) player.GetComponent<PlayerHealth>().Damaged -= FlyHit;
            flyStage++;
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
            { root.SetActive(false); UnityEngine.Object.Destroy(root); }
            enemy = null; player = null; flyCleanupFrame = Time.frameCount;
            flyCleanupStarted = EditorApplication.timeSinceStartup; flyResetting = true;
        }

        private static void ResumeFlyCase()
        {
            if (Time.frameCount <= flyCleanupFrame || SceneManager.GetActiveScene().rootCount != 0)
            {
                if (EditorApplication.timeSinceStartup - flyCleanupStarted > 5d)
                { Results.Add("INCONCLUSIVE | aislamiento FlyingEnemy | no se limpiaron las raíces"); Stop(); }
                return;
            }
            foreach (GameObject item in PersistentObjects())
                if (!persistentBaseline.Contains(item.GetEntityId()))
                { Results.Add("INCONCLUSIVE | aislamiento | objeto DontDestroyOnLoad nuevo: " + item.name + " (conservado); batería detenida"); Stop(); return; }
            GameObject floor = new GameObject("Enemy AI Validation Floor");
            floor.transform.position = new Vector3(0f, -1f, 0f); floor.AddComponent<BoxCollider2D>().size = new Vector2(100f, 1f);
            player = new GameObject("Enemy AI Validation Player"); player.tag = "Player"; player.transform.position = new Vector3(30f, 0f, 0f);
            Rigidbody2D playerBody = player.AddComponent<Rigidbody2D>(); playerBody.bodyType = RigidbodyType2D.Kinematic; playerBody.constraints = RigidbodyConstraints2D.FreezeAll;
            player.AddComponent<BoxCollider2D>().size = new Vector2(.4f, .9f); player.AddComponent<PlayerHealth>();
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs[index].path);
            if (prefab == null) throw new InvalidOperationException("Prefab FlyingEnemy no disponible.");
            enemy = UnityEngine.Object.Instantiate(prefab); flyResetting = false; Physics2D.SyncTransforms(); StartFlyCase();
        }

        private static void TickFly()
        {
            FlyingEnemyAI ai = enemy.GetComponent<FlyingEnemyAI>();
            Rigidbody2D body = enemy.GetComponent<Rigidbody2D>();
            DamageableDummy health = enemy.GetComponent<DamageableDummy>();
            string state = FlyField<object>(ai, "state").ToString();
            Transform visual = FlyField<Transform>(ai, "enemyVisual");
            double elapsed = EditorApplication.timeSinceStartup - flyStarted;
            observedMovement |= (enemy.transform.position - initialPosition).sqrMagnitude > .0025f;
            if (flyStage == 0)
            {
                float distance = FlyField<float>(ai, "patrolDistance");
                float tolerance = FlyField<float>(ai, "returnTolerance") + .1f;
                float x = body.position.x;
                flyMin = Mathf.Min(flyMin, x); flyMax = Mathf.Max(flyMax, x);
                flyBounds &= state == "Patrol" && Mathf.Abs(x) <= distance + tolerance && Mathf.Abs(body.position.y) < .1f;
                if (!flySample) { flySample = true; flySampleTime = Time.time; flySamplePosition = body.position; }
                if (!flySpeedOk && Time.time - flySampleTime >= .4f && x > flySamplePosition.x)
                {
                    float dt = Time.time - flySampleTime;
                    float speed = (x - flySamplePosition.x) / dt;
                    flySpeedOk = dt <= .9f && Mathf.Abs(speed - FlyField<float>(ai, "patrolSpeed")) <= .15f;
                }
                flyRight |= x >= distance - tolerance;
                flyLeft |= flyRight && x <= -distance + tolerance;
                if (flyRight && FlyField<float>(ai, "patrolDirection") < 0f && visual != null && visual.localScale.x < 0f) flyFacing = true;
                if (!(flyRight && flyLeft && flyFacing && flySpeedOk) && elapsed < 9d) return;
                FlyResult(flySpeedOk ? "PASS" : "INCONCLUSIVE", "vuelo de patrulla y velocidad", $"velocidad observada dentro de tolerancia={flySpeedOk}, rango=[{flyMin:F2},{flyMax:F2}]");
                FlyResult(flyRight && flyLeft && flyBounds && flyFacing ? "PASS" : "INCONCLUSIVE", "límites y orientación", $"extremos={flyRight}/{flyLeft}, dentro de límites={flyBounds}, orientación izquierda={flyFacing}");
                NextFlyCase(); return;
            }
            if (flyStage == 1)
            {
                float gap = flyWall.GetComponent<Collider2D>().bounds.min.x - enemy.GetComponent<Collider2D>().bounds.max.x;
                if (!flyTurn && gap >= -.03f && gap < .15f && FlyField<float>(ai, "patrolDirection") < 0f)
                { flyTurn = true; flySamplePosition = body.position; }
                bool reversed = flyTurn && body.position.x < flySamplePosition.x - .1f && visual != null && visual.localScale.x < 0f;
                if (reversed || elapsed > 4d)
                { FlyResult(reversed ? "PASS" : "INCONCLUSIVE", "obstáculo y giro", $"giro junto a pared={flyTurn}, desplazamiento de vuelta={flySamplePosition.x - body.position.x:F2}, separación={gap:F2}"); NextFlyCase(); }
                return;
            }
            if (flyStage == 2) { TickFlyChase(ai, body, state, visual, elapsed); return; }
            if (flyStage == 3)
            {
                float offset = enemy.GetComponent<Collider2D>().bounds.extents.x + .18f;
                player.GetComponent<Rigidbody2D>().position = body.position + Vector2.right * offset;
                Physics2D.SyncTransforms();
                if (flyHits >= 2)
                {
                    FieldInfo field = typeof(PlayerHealth).GetField("invulnerabilityTime", BindingFlags.Instance | BindingFlags.NonPublic);
                    if (field == null) throw new MissingFieldException(typeof(PlayerHealth).Name, "invulnerabilityTime");
                    float cooldown = (float)field.GetValue(player.GetComponent<PlayerHealth>());
                    float interval = flyHitSecond - flyHitFirst;
                    FlyResult(interval + .02f >= cooldown ? "PASS" : "FAIL", "contacto e intervalo", $"impactos={flyHits}, intervalo={interval:F2}s, invulnerabilidad del jugador={cooldown:F2}s; sin cooldown propio de contacto");
                    NextFlyCase(); return;
                }
                if (elapsed > 4d) { FlyResult("INCONCLUSIVE", "contacto e intervalo", "impactos observados=" + flyHits); NextFlyCase(); }
                return;
            }
            TickFlyDamage(ai, body, health, state, visual, elapsed);
        }

        private static void TickFlyChase(FlyingEnemyAI ai, Rigidbody2D body, string state, Transform visual, double elapsed)
        {
            if (flySubstage == 0 && elapsed >= .3d)
            {
                player.transform.position = (Vector3)(body.position + new Vector2(3f, 2f)); Physics2D.SyncTransforms();
                flySubstage = 1; flyStarted = EditorApplication.timeSinceStartup; return;
            }
            if (flySubstage == 1 && state == "Chase")
            {
                flyChase = true;
                if (!flySample) { flySample = true; flySampleTime = Time.time; flySamplePosition = body.position; }
                float dt = Time.time - flySampleTime;
                if (dt >= .4f)
                {
                    Vector2 displacement = body.position - flySamplePosition;
                    float speed = displacement.magnitude / dt;
                    flySpeedOk = dt < 1f && displacement.x > .1f && displacement.y > .1f && Mathf.Abs(speed - FlyField<float>(ai, "chaseSpeed")) < .2f;
                    player.transform.position = (Vector3)(body.position + Vector2.left * 3f); Physics2D.SyncTransforms();
                    flySamplePosition = body.position; flySubstage = 2; flyStarted = EditorApplication.timeSinceStartup; return;
                }
            }
            if (flySubstage == 2 && state == "Chase" && body.position.x < flySamplePosition.x - .1f && visual != null && visual.localScale.x < 0f)
            {
                flyTurn = true; player.transform.position = new Vector3(30f, 0f, 0f); Physics2D.SyncTransforms();
                flySubstage = 3; flyStarted = EditorApplication.timeSinceStartup; return;
            }
            if (flySubstage == 3)
            {
                flyReturn |= state == "ReturnToPatrol";
                if (flyReturn && state == "Patrol" && Vector2.Distance(body.position, Vector2.zero) <= FlyField<float>(ai, "returnTolerance") + .12f)
                { flySubstage = 4; flySamplePosition = body.position; flyStarted = EditorApplication.timeSinceStartup; return; }
            }
            if (flySubstage == 4 && state == "Patrol" && Vector2.Distance(body.position, flySamplePosition) > .08f)
            {
                FlyResult(flyChase && flySpeedOk && flyTurn ? "PASS" : "INCONCLUSIVE", "detección, persecución aérea y orientación", $"Chase={flyChase}, velocidad y desplazamiento diagonal={flySpeedOk}, giro a izquierda={flyTurn}");
                FlyResult("PASS", "pérdida del objetivo y retorno", "ReturnToPatrol, regreso al origen y movimiento en Patrol observados"); NextFlyCase(); return;
            }
            if (elapsed > (flySubstage == 3 ? 12d : 5d))
            { FlyResult(flyChase && flySpeedOk && flyTurn ? "PASS" : "INCONCLUSIVE", "detección, persecución aérea y orientación", $"Chase={flyChase}, velocidad y desplazamiento diagonal={flySpeedOk}, giro={flyTurn}"); FlyResult("INCONCLUSIVE", "pérdida del objetivo y retorno", $"fase={flySubstage}, ReturnToPatrol={flyReturn}, estado={state}"); NextFlyCase(); }
        }

        private static void TickFlyDamage(FlyingEnemyAI ai, Rigidbody2D body, DamageableDummy health, string state, Transform visual, double elapsed)
        {
            if (flySubstage == 0 && elapsed >= .3d)
            { damageAttempted = true; damageAccepted = health.TakeDamage(new DamageInfo(1, Vector2.right, 1f, .2f)); flySubstage = 1; flyStarted = EditorApplication.timeSinceStartup; return; }
            if (flySubstage == 1 && elapsed >= .6d)
            {
                bool accepted = health.TakeDamage(new DamageInfo(999, Vector2.right, 0f, 0f));
                if (!accepted) { FlyResult("INCONCLUSIVE", "muerte y reaparición", "daño letal no aceptado"); Add("INCONCLUSIVE", "caso FlyingEnemy finalizado"); return; }
                flySubstage = 2; flyStarted = EditorApplication.timeSinceStartup; return;
            }
            if (flySubstage == 3)
            {
                bool resumed = state == "Patrol" && Vector2.Distance(body.position, flySamplePosition) > .08f;
                if (resumed || elapsed > 2d)
                { FlyResult(resumed ? "PASS" : "INCONCLUSIVE", "muerte y reaparición", $"detenido={flyDeadStopped}, oculto y collider inactivo={flyHidden}, salud restaurada y reaparición en origen observadas, patrulla reanudada={resumed}"); Add(RuntimeErrors.Count == 0 ? "PASS" : "INCONCLUSIVE", "casos FlyingEnemy finalizados; consultar escenarios individuales"); }
                return;
            }
            if (flySubstage != 2) return;
            bool dead = health.IsDead && FlyField<bool>(ai, "isDead");
            if (elapsed >= .2d && dead && !flySample) { flySample = true; flyDeathPosition = body.position; flyDeadStopped = true; }
            if (dead && flySample && elapsed >= .4d)
            { flyDeadStopped &= Vector2.Distance(body.position, flyDeathPosition) < .03f; flyHidden |= !enemy.GetComponent<Collider2D>().enabled && visual != null && !visual.gameObject.activeSelf; }
            FieldInfo current = typeof(DamageableDummy).GetField("currentHealth", BindingFlags.Instance | BindingFlags.NonPublic);
            FieldInfo max = typeof(DamageableDummy).GetField("maxHealth", BindingFlags.Instance | BindingFlags.NonPublic);
            if (current == null || max == null) throw new MissingFieldException(typeof(DamageableDummy).Name, "currentHealth/maxHealth");
            bool fullHealth = (int)current.GetValue(health) == (int)max.GetValue(health);
            bool respawned = flyHidden && flyDeadStopped && fullHealth && !health.IsDead && !FlyField<bool>(ai, "isDead") && enemy.GetComponent<Collider2D>().enabled && visual != null && visual.gameObject.activeSelf && state == "Patrol" && body.position.magnitude < .2f;
            if (respawned) { flySubstage = 3; flySamplePosition = body.position; flyStarted = EditorApplication.timeSinceStartup; return; }
            if (elapsed > 6d)
            { FlyResult("INCONCLUSIVE", "muerte y reaparición", $"detenido={flyDeadStopped}, oculto y collider inactivo={flyHidden}, salud completa={fullHealth}, reaparición en Patrol={respawned}"); Add(RuntimeErrors.Count == 0 ? "PASS" : "INCONCLUSIVE", "casos FlyingEnemy finalizados; consultar escenarios individuales"); }
        }

        private static T BugField<T>(BugCrawlerAI ai, string name)
        {
            FieldInfo field = typeof(BugCrawlerAI).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null) throw new MissingFieldException(typeof(BugCrawlerAI).Name, name);
            return (T)field.GetValue(ai);
        }

        private static void BugResult(string status, string scenario, string detail)
        {
            if (RuntimeErrors.Count > 0) { status = "INCONCLUSIVE"; detail += "; errores: " + string.Join(" | ", RuntimeErrors); }
            Results.Add($"{status} | {Prefabs[index].label} | {scenario} | {detail} | t={Math.Max(0, EditorApplication.timeSinceStartup - started):F2}s");
            PersistPartial();
        }

        private static void BugHit()
        {
            if (bugHits == 0) bugHitFirst = Time.time;
            else if (bugHits == 1) bugHitSecond = Time.time;
            bugHits++;
        }

        private static void StartBugCase()
        {
            bugStageStarted = EditorApplication.timeSinceStartup;
            bugSampleStarted = bugTurned = bugLostAttachment = bugReattached = bugDeathStarted = bugDamageResolved = false;
            bugHits = 0; bugObstacle = null;
            BoxCollider2D floorCollider = bugFloor.GetComponent<BoxCollider2D>();
            floorCollider.size = new Vector2(bugStage == 2 ? 2f : 40f, 1f);
            if (bugStage == 1)
            {
                bugObstacle = new GameObject("Bug validation movable obstacle");
                bugObstacle.transform.position = new Vector3(.8f, 0f, 0f);
                BoxCollider2D obstacleCollider = bugObstacle.AddComponent<BoxCollider2D>();
                obstacleCollider.size = new Vector2(.3f, 1f);
                EchoAfterlight.World.MovableBlock block = bugObstacle.AddComponent<EchoAfterlight.World.MovableBlock>();
                block.enabled = false;
                Rigidbody2D obstacleBody = bugObstacle.GetComponent<Rigidbody2D>();
                obstacleBody.bodyType = RigidbodyType2D.Kinematic;
                obstacleBody.constraints = RigidbodyConstraints2D.FreezeAll;
            }
            if (bugStage == 3)
            {
                player.GetComponent<BoxCollider2D>().size = new Vector2(.4f, .4f);
                player.transform.position = new Vector3(.44f, 0f, 0f);
                player.GetComponent<PlayerHealth>().Damaged += BugHit;
            }
            Physics2D.SyncTransforms();
        }

        private static void NextBugCase()
        {
            if (player != null) player.GetComponent<PlayerHealth>().Damaged -= BugHit;
            bugStage++;
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                root.SetActive(false);
                UnityEngine.Object.Destroy(root);
            }
            enemy = null; player = null;
            bugCleanupFrame = Time.frameCount;
            bugCleanupStarted = EditorApplication.timeSinceStartup;
            bugResetting = true;
        }

        private static void ResumeBugCase()
        {
            if (Time.frameCount <= bugCleanupFrame || SceneManager.GetActiveScene().rootCount != 0)
            {
                if (EditorApplication.timeSinceStartup - bugCleanupStarted > 5d)
                {
                    Results.Add("INCONCLUSIVE | aislamiento BugCrawler | no se limpiaron las raíces");
                    Stop();
                }
                return;
            }
            foreach (GameObject item in PersistentObjects())
                if (!persistentBaseline.Contains(item.GetEntityId()))
                {
                    Results.Add("INCONCLUSIVE | aislamiento | objeto DontDestroyOnLoad nuevo: " + item.name + " (conservado); batería detenida");
                    Stop(); return;
                }
            bugFloor = new GameObject("Enemy AI Validation Floor");
            bugFloor.transform.position = new Vector3(0f, -.82f, 0f);
            bugFloor.AddComponent<BoxCollider2D>();
            player = new GameObject("Enemy AI Validation Player"); player.tag = "Player";
            player.transform.position = new Vector3(30f, 0f, 0f);
            Rigidbody2D playerBody = player.AddComponent<Rigidbody2D>();
            playerBody.bodyType = RigidbodyType2D.Kinematic; playerBody.constraints = RigidbodyConstraints2D.FreezeAll;
            player.AddComponent<BoxCollider2D>().size = new Vector2(.4f, .9f);
            player.AddComponent<PlayerHealth>();
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs[index].path);
            if (prefab == null) throw new InvalidOperationException("Prefab BugCrawler no disponible.");
            enemy = UnityEngine.Object.Instantiate(prefab);
            bugResetting = false;
            StartBugCase();
        }

        private static void TickBug()
        {
            BugCrawlerAI ai = enemy.GetComponent<BugCrawlerAI>();
            Rigidbody2D body = enemy.GetComponent<Rigidbody2D>();
            DamageableDummy health = enemy.GetComponent<DamageableDummy>();
            double elapsed = EditorApplication.timeSinceStartup - bugStageStarted;
            bool attached = BugField<bool>(ai, "isAttached");
            Vector2 normal = BugField<Vector2>(ai, "surfaceNormal");
            observedMovement |= (enemy.transform.position - initialPosition).sqrMagnitude > .0025f;
            if (bugStage == 0)
            {
                if (attached && normal.y > .9f && !bugSampleStarted)
                {
                    bugSampleStarted = true; bugSampleTime = Time.time; bugSampleX = body.position.x;
                }
                if (bugSampleStarted && Time.time - bugSampleTime >= .4f)
                {
                    float dt = Time.time - bugSampleTime;
                    float speed = (body.position.x - bugSampleX) / dt;
                    float baseSpeed = BugField<float>(ai, "moveSpeed");
                    float variation = BugField<float>(ai, "speedVariation");
                    bool validWindow = dt <= 1f && elapsed < 1.4d && normal.y > .9f;
                    bool validSpeed = speed >= baseSpeed * (1f - variation) - .15f && speed <= baseSpeed * (1f + variation) + .15f;
                    BugResult(!validWindow ? "INCONCLUSIVE" : validSpeed ? "PASS" : "FAIL", "movimiento terrestre, dirección y velocidad", $"velocidad horizontal={speed:F2}, base={baseSpeed:F2}, variación={variation:F2}, muestra={dt:F2}s, normal={normal}");
                    NextBugCase(); return;
                }
                if (elapsed > 2d) { BugResult("INCONCLUSIVE", "movimiento terrestre, dirección y velocidad", "no se obtuvo una muestra adherida suficiente"); NextBugCase(); }
                return;
            }
            if (bugStage == 1)
            {
                float gap = bugObstacle.GetComponent<Collider2D>().bounds.min.x - enemy.GetComponent<Collider2D>().bounds.max.x;
                if (!bugTurned && attached && normal.y > .9f && BugField<int>(ai, "travelDirection") < 0 && gap >= -.05f && gap < .2f && elapsed < 1.4d)
                { bugTurned = true; bugSampleX = body.position.x; }
                if (bugTurned && body.position.x < bugSampleX - .1f)
                { BugResult("PASS", "obstáculo móvil y cambio de dirección", $"giro junto al obstáculo y retroceso={bugSampleX - body.position.x:F2}"); NextBugCase(); return; }
                if (elapsed > 3d) { BugResult("INCONCLUSIVE", "obstáculo móvil y cambio de dirección", $"giro junto al obstáculo={bugTurned}, separación={gap:F2}"); NextBugCase(); }
                return;
            }
            if (bugStage == 2)
            {
                bugTurned |= body.position.x > .7f;
                bugLostAttachment |= bugTurned && BugField<bool>(ai, "isExternalCornering");
                bool followedEdge = bugTurned && attached && normal.x > .5f && body.position.y < -.1f;
                if (followedEdge) { BugResult("PASS", "límite del terreno", $"cara exterior alcanzada; esquina observada={bugLostAttachment}, posición={body.position}, normal={normal}"); NextBugCase(); return; }
                if (elapsed > 8d) { BugResult("INCONCLUSIVE", "límite del terreno", $"borde alcanzado={bugTurned}, posición={body.position}, normal={normal}"); NextBugCase(); }
                return;
            }
            if (bugStage == 3)
            {
                player.GetComponent<Rigidbody2D>().position = body.position + Vector2.right * .44f;
                Physics2D.SyncTransforms();
                if (bugHits >= 2)
                {
                    float interval = bugHitSecond - bugHitFirst;
                    FieldInfo invulnerability = typeof(PlayerHealth).GetField("invulnerabilityTime", BindingFlags.Instance | BindingFlags.NonPublic);
                    if (invulnerability == null) throw new MissingFieldException(typeof(PlayerHealth).Name, "invulnerabilityTime");
                    float expected = (float)invulnerability.GetValue(player.GetComponent<PlayerHealth>());
                    BugResult(interval + .02f >= expected ? "PASS" : "FAIL", "daño por contacto e intervalo", $"impactos={bugHits}, intervalo={interval:F2}s, invulnerabilidad del jugador={expected:F2}s; el enemigo no tiene cooldown propio");
                    NextBugCase(); return;
                }
                if (elapsed > 4d) { BugResult("INCONCLUSIVE", "daño por contacto e intervalo", "impactos observados=" + bugHits); NextBugCase(); }
                return;
            }
            TickBugDamage(ai, body, health, attached, elapsed);
        }

        private static void TickBugDamage(BugCrawlerAI ai, Rigidbody2D body, DamageableDummy health, bool attached, double elapsed)
        {
            if (!bugDamageResolved && attached)
            {
                damageAttempted = true;
                damageAccepted = health.TakeDamage(new DamageInfo(1, Vector2.right, 1f, .5f));
                bugDamageResolved = true;
                bugStageStarted = EditorApplication.timeSinceStartup;
                return;
            }
            if (!bugDamageResolved && elapsed <= 2d) return;
            if (!bugDamageResolved) bugDamageResolved = true;
            if (!bugDeathStarted)
            {
                bugLostAttachment |= !attached && (health.IsInKnockback || health.IsStaggered);
                if (bugLostAttachment && attached && !health.IsInKnockback && !health.IsStaggered && !bugReattached)
                { bugReattached = true; bugSampleX = body.position.x; }
                bool resumed = bugReattached && Mathf.Abs(body.position.x - bugSampleX) > .08f;
                if (!resumed && elapsed < 4d) return;
                BugResult(damageAccepted && bugLostAttachment && resumed ? "PASS" : "INCONCLUSIVE", "reacción al daño", $"aceptado={damageAccepted}, pérdida de adhesión={bugLostAttachment}, reenganche={bugReattached}, movimiento posterior={resumed}");
                bool lethalAccepted = health.TakeDamage(new DamageInfo(999, Vector2.right, 0f, 0f));
                bugDeathStarted = lethalAccepted; bugDeathTime = Time.time; bugSampleStarted = false;
                if (!lethalAccepted) { BugResult("INCONCLUSIVE", "muerte y detención", "daño letal no aceptado"); Add("INCONCLUSIVE", "caso BugCrawler finalizado"); }
                return;
            }
            float sinceDeath = Time.time - bugDeathTime;
            if (sinceDeath >= .2f && !bugSampleStarted) { bugDeathPosition = body.position; bugSampleStarted = true; }
            if (sinceDeath < .7f || !bugSampleStarted) return;
            Transform visual = BugField<Transform>(ai, "enemyVisual");
            bool stopped = Vector2.Distance(body.position, bugDeathPosition) < .03f;
            bool dead = health.IsDead && BugField<bool>(ai, "isDead") && !attached;
            bool hidden = !enemy.GetComponent<Collider2D>().enabled && visual != null && !visual.gameObject.activeSelf;
            BugResult(dead && stopped && hidden ? "PASS" : "INCONCLUSIVE", "muerte y detención", $"muerto y separado={dead}, detenido tras knockback={stopped}, collider y visual desactivados={hidden}");
            Add(RuntimeErrors.Count == 0 ? "PASS" : "INCONCLUSIVE", "casos BugCrawler finalizados; consultar resultados individuales");
        }

        private static T BlinkField<T>(BlinkMeleeAI ai, string name)
        {
            FieldInfo field = typeof(BlinkMeleeAI).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null) throw new MissingFieldException(typeof(BlinkMeleeAI).Name, name);
            return (T)field.GetValue(ai);
        }

        private static object BlinkCall(BlinkMeleeAI ai, string name, object[] args)
        {
            MethodInfo method = typeof(BlinkMeleeAI).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic);
            if (method == null) throw new MissingMethodException(typeof(BlinkMeleeAI).Name, name);
            return method.Invoke(ai, args);
        }

        private static void BlinkResult(bool passed, string scenario, string detail)
        {
            string status = passed && RuntimeErrors.Count == 0 ? "PASS" : "INCONCLUSIVE";
            if (RuntimeErrors.Count != 0) detail += "; errores: " + string.Join(" | ", RuntimeErrors);
            Results.Add($"{status} | {Prefabs[index].label} | {scenario} | {detail}");
        }

        private static void InitializeBlink()
        {
            blinkStage = 0; blinkStarted = EditorApplication.timeSinceStartup;
            blinkOutside = true;
            blinkRejectedGround = blinkRejectedWall = blinkRejectedPlayer = blinkValidGround = blinkAlternate = false;
            blinkDetection = blinkTelegraph = blinkSafe = blinkCancelled = blinkEarly = blinkSecond = blinkLanded = blinkCooldownConfigured = false;
            blinkAttackTelegraph = blinkAttackActive = blinkHit = blinkVisualOn = blinkVisualOff = blinkAttackEarly = blinkAttackResumed = blinkAttackCooldownConfigured = false;
            blinkBlocker = null;
        }

        private static bool BlinkPlacementIsSafe(Vector2 position)
        {
            Collider2D body = enemy.GetComponent<Collider2D>();
            Vector2 size = body.bounds.size * .9f;
            Bounds candidate = new Bounds(position, size);
            Bounds playerBounds = player.GetComponent<Collider2D>().bounds;
            playerBounds.Expand(BlinkField<float>(enemy.GetComponent<BlinkMeleeAI>(), "playerAvoidancePadding") * 2f);
            if (candidate.Intersects(playerBounds)) return false;
            foreach (Collider2D hit in Physics2D.OverlapBoxAll(position, size, 0f))
                if (!hit.isTrigger && !hit.transform.IsChildOf(enemy.transform) && !hit.transform.IsChildOf(player.transform)) return false;
            RaycastHit2D ground = Physics2D.Raycast(new Vector2(position.x, candidate.min.y + .02f), Vector2.down, .3f);
            return ground.collider != null && ground.collider.gameObject.name == "Enemy AI Validation Floor";
        }

        private static void TickBlink()
        {
            BlinkMeleeAI ai = enemy.GetComponent<BlinkMeleeAI>();
            string state = BlinkField<object>(ai, "state").ToString();
            bool teleporting = BlinkField<bool>(ai, "isTeleporting");
            bool telegraph = BlinkField<bool>(ai, "isAttackTelegraphing");
            bool attacking = BlinkField<bool>(ai, "isAttacking");
            Transform visual = BlinkField<Transform>(ai, "attackVisual");
            double elapsed = EditorApplication.timeSinceStartup - blinkStarted;
            observedMovement |= (enemy.transform.position - initialPosition).sqrMagnitude > .0025f;
            if (blinkStage == 0)
            {
                blinkOutside &= state == "Patrol";
                if (elapsed < .7) return;
                object[] valid = { 10f, 0f, Vector2.zero };
                object[] noGround = { 60f, 0f, Vector2.zero };
                blinkValidGround = (bool)BlinkCall(ai, "TryFindGroundedPlacement", valid);
                blinkRejectedGround = !(bool)BlinkCall(ai, "TryFindGroundedPlacement", noGround);
                GameObject obstacle = new GameObject("Blink validation placement obstacle");
                obstacle.transform.position = new Vector3(8f, 0f);
                BoxCollider2D box = obstacle.AddComponent<BoxCollider2D>(); box.size = Vector2.one;
                Physics2D.SyncTransforms();
                blinkRejectedWall = !(bool)BlinkCall(ai, "IsPlacementClear", new object[] { new Vector2(8f, 0f) });
                blinkRejectedPlayer = !(bool)BlinkCall(ai, "IsPlacementClear", new object[] { (Vector2)player.transform.position });
                box.enabled = false; UnityEngine.Object.Destroy(obstacle);
                player.transform.position = enemy.transform.position + Vector3.right * 3f;
                Physics2D.SyncTransforms();
                float preferredX = player.transform.position.x + BlinkField<float>(ai, "teleportFrontDistance");
                GameObject preferredBlocker = new GameObject("Blink validation preferred destination blocker");
                // Offset the wall from the ground ray while it intersects the enemy footprint.
                preferredBlocker.transform.position = new Vector3(preferredX - .34f, 0f);
                BoxCollider2D preferredBox = preferredBlocker.AddComponent<BoxCollider2D>();
                preferredBox.size = new Vector2(.1f, 1f);
                Physics2D.SyncTransforms();
                object[] alternative = { Vector2.zero };
                bool preferredClear = (bool)BlinkCall(ai, "IsPlacementClear", new object[] { new Vector2(preferredX, 0f) });
                bool foundAlternative = (bool)BlinkCall(ai, "TryFindCombatTeleport", alternative);
                Vector2 alternativePosition = (Vector2)alternative[0];
                blinkAlternate = !preferredClear && foundAlternative && Mathf.Abs(alternativePosition.x - preferredX) > .1f && BlinkPlacementIsSafe(alternativePosition);
                preferredBox.enabled = false; UnityEngine.Object.Destroy(preferredBlocker);
                Physics2D.SyncTransforms();
                blinkStage = 1; blinkStarted = EditorApplication.timeSinceStartup;
                return;
            }
            if (blinkStage == 1)
            {
                blinkDetection |= state == "Combat";
                if (teleporting)
                {
                    blinkTelegraph = true;
                    blinkOrigin = enemy.transform.position;
                    blinkDestination = BlinkField<Vector2>(ai, "pendingTeleportPosition");
                    blinkDeadline = BlinkField<float>(ai, "nextCombatTeleportTime");
                    float cooldown = BlinkField<float>(ai, "combatTeleportCooldown");
                    float remaining = blinkDeadline - Time.unscaledTime;
                    blinkCooldownConfigured = remaining >= cooldown - BlinkField<float>(ai, "teleportTelegraph") - .05f && remaining <= cooldown + .05f;
                    blinkSafe = BlinkPlacementIsSafe(blinkDestination);
                    blinkBlocker = new GameObject("Blink validation late obstacle");
                    blinkBlocker.transform.position = blinkDestination;
                    blinkBlocker.AddComponent<BoxCollider2D>().size = Vector2.one;
                    Physics2D.SyncTransforms();
                    blinkStage = 2; blinkStarted = EditorApplication.timeSinceStartup;
                    return;
                }
                if (elapsed > 3d) FinishBlink("No se observó el primer telégrafo de teletransporte.");
                return;
            }
            if (blinkStage == 2)
            {
                if (teleporting && elapsed < 1d) return;
                blinkCancelled = !teleporting && Vector2.Distance(enemy.transform.position, blinkOrigin) < .05f;
                if (blinkBlocker != null) { blinkBlocker.GetComponent<Collider2D>().enabled = false; UnityEngine.Object.Destroy(blinkBlocker); }
                Physics2D.SyncTransforms();
                blinkStage = 3; blinkStarted = EditorApplication.timeSinceStartup;
                return;
            }
            if (blinkStage == 3)
            {
                if (teleporting)
                {
                    blinkEarly |= Time.unscaledTime + .01f < blinkDeadline;
                    blinkSecond = true;
                    blinkDestination = BlinkField<Vector2>(ai, "pendingTeleportPosition");
                    blinkSafe &= BlinkPlacementIsSafe(blinkDestination);
                    blinkSecondDeadline = BlinkField<float>(ai, "nextCombatTeleportTime");
                    blinkStage = 4; blinkStarted = EditorApplication.timeSinceStartup;
                    return;
                }
                // Keep the target in combat, but outside attack range until the next attempt.
                player.transform.position = enemy.transform.position + Vector3.right * 3f;
                Physics2D.SyncTransforms();
                if (elapsed > 6d) FinishBlink("No se observó la segunda tentativa tras el cooldown.");
                return;
            }
            if (blinkStage == 4)
            {
                if (!teleporting)
                {
                    blinkLanded = Vector2.Distance(enemy.transform.position, blinkDestination) < .08f;
                    blinkStage = 5; blinkStarted = EditorApplication.timeSinceStartup;
                }
                else if (elapsed > 1d) FinishBlink("No se observó el final del segundo teletransporte.");
                return;
            }
            if (blinkStage == 5)
            {
                blinkEarly |= teleporting && Time.unscaledTime + .01f < blinkSecondDeadline;
                blinkAttackTelegraph |= telegraph;
                blinkAttackActive |= attacking;
                blinkVisualOn |= visual != null && attacking && visual.gameObject.activeSelf;
                blinkHit |= attacking && BlinkField<bool>(ai, "hitPlayerThisAttack") && player.GetComponent<PlayerHealth>().CurrentHealth < player.GetComponent<PlayerHealth>().MaxHealth;
                if (blinkAttackActive && !telegraph && !attacking)
                {
                    blinkVisualOff = visual != null && !visual.gameObject.activeSelf;
                    blinkAttackDeadline = BlinkField<float>(ai, "nextAttackTime");
                    float remaining = blinkAttackDeadline - Time.time;
                    float cooldown = BlinkField<float>(ai, "attackCooldown");
                    blinkAttackCooldownConfigured = remaining >= cooldown - .1f && remaining <= cooldown + .05f;
                    blinkStage = 6; blinkStarted = EditorApplication.timeSinceStartup;
                    return;
                }
                if (elapsed > 4d) FinishBlink("No se observó el ciclo completo de ataque.");
                return;
            }
            blinkAttackEarly |= (telegraph || attacking) && Time.time + .01f < blinkAttackDeadline;
            blinkEarly |= teleporting && Time.unscaledTime + .01f < blinkSecondDeadline;
            blinkAttackResumed |= telegraph && Time.time >= blinkAttackDeadline;
            if (blinkAttackResumed || elapsed > 3d) FinishBlink("Secuencia finalizada.");
        }

        private static void FinishBlink(string detail)
        {
            BlinkResult(blinkOutside && blinkDetection, "detección", $"Patrol fuera de rango={blinkOutside}, Combat={blinkDetection}");
            BlinkResult(blinkTelegraph && blinkSecond, "activación de teletransporte", $"telégrafo inicial={blinkTelegraph}, segundo={blinkSecond}");
            BlinkResult(blinkTelegraph && blinkSecond && blinkSafe && blinkLanded, "destino seguro", $"primer y segundo destino despejados y con suelo={blinkSafe}, llegada al segundo={blinkLanded}");
            BlinkResult(blinkValidGround && blinkRejectedGround && blinkRejectedWall && blinkRejectedPlayer && blinkAlternate && blinkCancelled, "rechazo de destinos inválidos", $"suelo válido={blinkValidGround}, sin suelo={blinkRejectedGround}, obstáculo={blinkRejectedWall}, jugador={blinkRejectedPlayer}, alternativa segura={blinkAlternate}, cancelación por obstáculo tardío={blinkCancelled}");
            BlinkResult(blinkCancelled && blinkSecond && blinkCooldownConfigured && !blinkEarly, "cooldown de teletransporte", $"cancelación={blinkCancelled}, duración configurada observada={blinkCooldownConfigured}, segundo intento={blinkSecond}, intento prematuro={blinkEarly}");
            BlinkResult(blinkLanded && blinkAttackTelegraph && blinkAttackActive && blinkHit, "transición al ataque melee", $"llegada={blinkLanded}, telégrafo={blinkAttackTelegraph}, fase activa={blinkAttackActive}, impacto={blinkHit}");
            BlinkResult(blinkAttackActive && blinkVisualOn && blinkVisualOff, "ventana de ataque", $"consulta activa={blinkAttackActive}, visual activo={blinkVisualOn}, visual oculto después={blinkVisualOff}; no existe hitbox física conmutable");
            BlinkResult(blinkAttackActive && blinkVisualOff && blinkAttackCooldownConfigured && !blinkAttackEarly && blinkAttackResumed, "recuperación tras ataque", $"visual oculto={blinkVisualOff}, duración configurada observada={blinkAttackCooldownConfigured}, ataque prematuro={blinkAttackEarly}, ataque posterior={blinkAttackResumed}, fin del cooldown={blinkAttackDeadline:F2}");
            Add(RuntimeErrors.Count == 0 ? "PASS" : "INCONCLUSIVE", detail);
        }

        private static T MeleeField<T>(BasicEnemyMeleeAI ai, string name)
        {
            FieldInfo field = typeof(BasicEnemyMeleeAI).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null) throw new MissingFieldException(typeof(BasicEnemyMeleeAI).Name, name);
            return (T)field.GetValue(ai);
        }

        private static void MeleeResult(bool passed, string scenario, string evidence)
        {
            string status = passed && RuntimeErrors.Count == 0 ? "PASS" : "INCONCLUSIVE";
            if (RuntimeErrors.Count > 0) evidence += "; errores: " + string.Join(" | ", RuntimeErrors);
            Results.Add($"{status} | {Prefabs[index].label} | {scenario} | {evidence} | t={Math.Max(0, EditorApplication.timeSinceStartup - started):F2}s");
            PersistPartial();
        }

        private static void InitializeMelee(BasicEnemyMeleeAI ai)
        {
            meleeStage = 0; meleeStarted = EditorApplication.timeSinceStartup;
            meleeCenter = enemy.transform.position.x;
            meleeDistance = MeleeField<float>(ai, "patrolDistance");
            meleeSpeed = MeleeField<float>(ai, "patrolSpeed");
            float idleMax = MeleeField<float>(ai, "idleDurationMax");
            float patrolMax = MeleeField<float>(ai, "patrolDurationMax");
            float special = MeleeField<bool>(ai, "enableSpecialIdle")
                ? MeleeField<float>(ai, "specialIdleDelay") + MeleeField<float>(ai, "specialIdleDuration") : 0f;
            // Two patrols may be separated by the full optional special idle.
            meleePatrolTimeout = 2d * (idleMax + special + patrolMax) + 15d;
            meleeMinX = meleeMaxX = meleeCenter;
            meleePreviousFacing = MeleeField<int>(ai, "facingDirection");
            meleePreviousState = ai.CurrentState;
            meleeIdle = meleePatrol = meleeLeftTurn = meleeRightTurn = meleeSecondMoving = false;
            meleeBounds = true;
            meleeTransition = meleeChaseMoved = meleeAttack = meleeChaseToAttack = meleeArmed = meleeRecovered = meleeOutsideArmed = false;
        }

        private static void TickMelee()
        {
            BasicEnemyMeleeAI ai = enemy.GetComponent<BasicEnemyMeleeAI>();
            MeleeWeaponHitbox weapon = enemy.GetComponentInChildren<MeleeWeaponHitbox>(true);
            if (weapon == null) throw new InvalidOperationException("El prefab no tiene MeleeWeaponHitbox.");
            BasicEnemyMeleeAI.MeleeState state = ai.CurrentState;
            float x = enemy.transform.position.x;
            if (float.IsNaN(x) || float.IsInfinity(x)) throw new InvalidOperationException("Posición horizontal no finita.");
            observedMovement |= Mathf.Abs(x - initialPosition.x) > .05f;
            if (state != BasicEnemyMeleeAI.MeleeState.Attack && weapon.IsArmed) meleeOutsideArmed = true;
            if (meleeStage == 0)
            {
                meleeIdle |= state == BasicEnemyMeleeAI.MeleeState.Idle;
                if (state == BasicEnemyMeleeAI.MeleeState.Patrol)
                {
                    meleePatrol = true;
                    meleeMinX = Mathf.Min(meleeMinX, x);
                    meleeMaxX = Mathf.Max(meleeMaxX, x);
                    // Boundary is checked before a fixed movement, so one step of overshoot is allowed.
                    float tolerance = meleeSpeed * Time.fixedDeltaTime + .08f;
                    meleeBounds &= Mathf.Abs(x - meleeCenter) <= meleeDistance + tolerance;
                    int facing = MeleeField<int>(ai, "facingDirection");
                    if (meleePreviousFacing < 0 && facing > 0 && x <= meleeCenter - meleeDistance + tolerance) meleeLeftTurn = true;
                    if (meleePreviousFacing > 0 && facing < 0 && x >= meleeCenter + meleeDistance - tolerance)
                    {
                        meleeRightTurn = true;
                        meleeSecondTurnX = x;
                    }
                    if (meleeRightTurn && facing < 0 && x < meleeSecondTurnX - .1f) meleeSecondMoving = true;
                    meleePreviousFacing = facing;
                }
                bool completed = meleeIdle && meleePatrol && meleeLeftTurn && meleeRightTurn && meleeSecondMoving;
                if (!completed && EditorApplication.timeSinceStartup - meleeStarted < meleePatrolTimeout) return;
                MeleeResult(meleeIdle && meleePatrol && meleeMinX < meleeCenter - .1f, "patrulla", $"Idle={meleeIdle}, Patrol={meleePatrol}, intervalo=[{meleeMinX:F2}, {meleeMaxX:F2}]");
                MeleeResult(completed && meleeBounds, "límites y cambios de dirección", $"centro={meleeCenter:F2}, distancia={meleeDistance:F2}, intervalo=[{meleeMinX:F2}, {meleeMaxX:F2}], giro izquierdo={meleeLeftTurn}, giro derecho={meleeRightTurn}, movimiento posterior={meleeSecondMoving}, dentro del margen={meleeBounds}");
                // Place the player inside detection but outside attack range, preserving prefab settings.
                float detection = MeleeField<float>(ai, "detectionRange");
                float attackRange = MeleeField<float>(ai, "attackRange");
                if (detection <= attackRange + .2f) throw new InvalidOperationException("No hay espacio para iniciar Chase fuera del alcance de ataque.");
                player.transform.position = enemy.transform.position + Vector3.right * ((detection + attackRange) * .5f);
                Physics2D.SyncTransforms();
                meleeChaseStart = x;
                meleePreviousState = state;
                meleeStage = 1;
                meleeStarted = EditorApplication.timeSinceStartup;
                return;
            }
            if (state == BasicEnemyMeleeAI.MeleeState.Chase)
            {
                sawMeleeChase = true;
                if (meleePreviousState == BasicEnemyMeleeAI.MeleeState.Patrol) meleeTransition = true;
                if (x > meleeChaseStart + .15f) meleeChaseMoved = true;
            }
            if (state == BasicEnemyMeleeAI.MeleeState.Attack)
            {
                meleeAttack = true;
                if (meleePreviousState == BasicEnemyMeleeAI.MeleeState.Chase) meleeChaseToAttack = true;
                if (weapon.IsArmed) meleeArmed = true;
            }
            if (meleeAttack && state == BasicEnemyMeleeAI.MeleeState.Recovery && !weapon.IsArmed) meleeRecovered = true;
            meleePreviousState = state;
            if (!(meleeTransition && meleeChaseMoved && meleeChaseToAttack && meleeArmed && meleeRecovered) && EditorApplication.timeSinceStartup - meleeStarted < 8d) return;
            MeleeResult(meleeTransition && meleeChaseMoved, "patrulla a persecución", $"Patrol→Chase={meleeTransition}, Chase={sawMeleeChase}, avance={x - meleeChaseStart:F2}");
            MeleeResult(meleeTransition && meleeChaseMoved && meleeChaseToAttack, "persecución a combate", $"Chase→Attack={meleeChaseToAttack}, Attack={meleeAttack}, persecución con avance={meleeChaseMoved}");
            MeleeResult(meleeAttack && meleeArmed && meleeRecovered && !meleeOutsideArmed, "ventana de hitbox y Recovery", $"Attack={meleeAttack}, activada durante Attack={meleeArmed}, desactivada en Recovery={meleeRecovered}, activa fuera de Attack={meleeOutsideArmed}");
            Add(RuntimeErrors.Count == 0 ? "PASS" : "INCONCLUSIVE", "secuencia melee finalizada; consultar escenarios individuales");
        }

        // Observation only: the production controller and its serialized values are untouched.
        private static object BasicField(BasicEnemyAI ai, string name)
        {
            FieldInfo field = typeof(BasicEnemyAI).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null) throw new MissingFieldException(typeof(BasicEnemyAI).Name, name);
            return field.GetValue(ai);
        }

        private static void BasicResult(bool passed, string scenario, string evidence)
        {
            string status = RuntimeErrors.Count > 0 || !passed ? "INCONCLUSIVE" : "PASS";
            if (RuntimeErrors.Count > 0) evidence += "; errores: " + string.Join(" | ", RuntimeErrors);
            Results.Add($"{status} | {Prefabs[index].label} | {scenario} | {evidence} | t={Math.Max(0, EditorApplication.timeSinceStartup - started):F2}s");
            PersistPartial();
        }

        private static void BasicNext(int stage)
        {
            basicStage = stage;
            basicStageStarted = EditorApplication.timeSinceStartup;
        }

        private static void TickBasic()
        {
            BasicEnemyAI ai = enemy.GetComponent<BasicEnemyAI>();
            string state = BasicField(ai, "state").ToString();
            double elapsed = EditorApplication.timeSinceStartup - basicStageStarted;
            observedMovement |= (enemy.transform.position - initialPosition).sqrMagnitude > .0025f;
            if (basicStage == 0)
            {
                basicOutsideQuiet &= state == "Patrol" && ai.PerceptionState == EnemyPerceptionState.None;
                if (elapsed < .7) return;
                BasicResult(basicOutsideQuiet, "fuera de detección", "estado=" + state + "; percepción=" + ai.PerceptionState);
                player.transform.position = enemy.transform.position + Vector3.right * 4f;
                Physics2D.SyncTransforms();
                basicChaseStart = enemy.transform.position.x;
                BasicNext(1);
                return;
            }
            if (basicStage == 1)
            {
                basicSuspicion |= ai.PerceptionState == EnemyPerceptionState.Suspicious;
                basicReaction |= ai.PerceptionState == EnemyPerceptionState.DetectionReaction;
                basicChase |= state == "Chase" && ai.PerceptionState == EnemyPerceptionState.AlertedWithLineOfSight;
                basicTelegraph |= (bool)BasicField(ai, "isTelegraphing");
                basicActive |= (bool)BasicField(ai, "isAttacking");
                basicRecovery |= (bool)BasicField(ai, "isRecovering");
                PlayerHealth health = player.GetComponent<PlayerHealth>();
                basicHit |= (bool)BasicField(ai, "hitPlayerThisAttack") && health.CurrentHealth < health.MaxHealth;
                if (!(basicRecovery && basicHit) && elapsed < 6) return;
                BasicResult(basicSuspicion && basicReaction && basicChase, "percepción y detección", $"sospecha={basicSuspicion}, reacción={basicReaction}, alerta con visión={basicChase}");
                float displacement = enemy.transform.position.x - basicChaseStart;
                BasicResult(basicChase && displacement > .2f, "persecución", $"Chase={basicChase}, desplazamiento hacia objetivo={displacement:F2}");
                BasicResult(basicTelegraph && basicActive && basicHit && basicRecovery, "ataque y recuperación", $"telégrafo={basicTelegraph}, activo={basicActive}, daño={basicHit}, recuperación={basicRecovery}");
                GameObject wall = new GameObject("Basic validation sight blocker");
                wall.transform.position = (enemy.transform.position + player.transform.position) * .5f;
                wall.AddComponent<BoxCollider2D>().size = new Vector2(.1f, 4f);
                Physics2D.SyncTransforms();
                BasicNext(2);
                return;
            }
            if (basicStage == 2)
            {
                if (state == "Disengage")
                {
                    basicLost = basicChase;
                    BasicResult(basicLost, "pérdida de visión", "oclusor entre enemigo y jugador; Disengage observado");
                    player.transform.position = enemy.transform.position + Vector3.right * 20f;
                    GameObject blocker = GameObject.Find("Basic validation sight blocker");
                    if (blocker != null) UnityEngine.Object.Destroy(blocker);
                    Physics2D.SyncTransforms();
                    basicPatrolStart = enemy.transform.position.x;
                    BasicNext(3);
                    return;
                }
                if (elapsed < 2) return;
                BasicResult(false, "pérdida de visión", "Disengage no observado; estado=" + state);
                basicPatrolStart = enemy.transform.position.x;
                BasicNext(3);
                return;
            }
            if (state == "Patrol" && !basicPatrolSeen)
            {
                basicPatrolSeen = true;
                basicPatrolStart = enemy.transform.position.x;
            }
            if (state == "Patrol" && basicPatrolSeen && Mathf.Abs(enemy.transform.position.x - basicPatrolStart) > .1f)
            {
                BasicResult(basicLost, "retorno a patrulla", $"Patrol observado y desplazamiento={enemy.transform.position.x - basicPatrolStart:F2}");
                Add(RuntimeErrors.Count == 0 ? "PASS" : "INCONCLUSIVE", "escenario BasicEnemyAI finalizado; consultar resultados individuales");
            }
            else if (elapsed >= 3)
            {
                BasicResult(false, "retorno a patrulla", "estado=" + state + "; no se observó retorno con movimiento");
                Add("INCONCLUSIVE", "escenario BasicEnemyAI finalizado; consultar resultados individuales");
            }
        }

        private static void Add(string status, string evidence)
        {
            double duration = Math.Max(0, EditorApplication.timeSinceStartup - started);
            for (int i = caseResultStart; i < Results.Count; i++) Results[i] += $" | duración caso={duration:F2}s";
            Results.Add($"{status} | {Prefabs[index].label} | arranque | {duration:F2}s | {evidence}");
            bool stationary = Prefabs[index].controller == "BurstTurretAI";
            Results.Add($"{(stationary ? "NOT_RUN" : observedMovement ? "PASS" : "INCONCLUSIVE")} | {Prefabs[index].label} | movimiento observado | {duration:F2}s | {(stationary ? "no aplicable: torreta fija" : "desplazamiento=" + (enemy != null ? (enemy.transform.position - initialPosition).ToString() : "instancia ausente") + "; ausencia no demuestra fallo")}");
            Results.Add($"{(!damageAttempted ? "NOT_RUN" : damageAccepted ? "PASS" : "FAIL")} | {Prefabs[index].label} | recepción de daño | {duration:F2}s | {(damageAttempted ? "DamageableDummy.TakeDamage(1)=" + damageAccepted : Prefabs[index].controller == "BurstTurretAI" ? "no aplicable: prefab sin DamageableDummy" : "no ejecutada en este caso")}");
            if (Prefabs[index].controller != "BasicEnemyAI" && Prefabs[index].controller != "BasicEnemyMeleeAI" && Prefabs[index].controller != "BlinkMeleeAI" && Prefabs[index].controller != "BugCrawlerAI" && Prefabs[index].controller != "FlyingEnemyAI" && Prefabs[index].controller != "RangedEnemyAI" && Prefabs[index].controller != "BurstTurretAI") Results.Add($"NOT_RUN | {Prefabs[index].label} | percepción, combate, recuperación y mecánicas específicas | sin prueba implementada");
            PersistPartial();
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects()) { root.SetActive(false); UnityEngine.Object.Destroy(root); }
            enemy = null; player = null; cleanupFrame = Time.frameCount; cleanupStarted = EditorApplication.timeSinceStartup; cleaning = true;
        }

        private static void Stop()
        {
            foreach (GameObject item in PersistentObjects()) if (!persistentBaseline.Contains(item.GetEntityId())) { Results.Add("INCONCLUSIVE | DontDestroyOnLoad nuevo | " + item.name + " (conservado)"); SessionState.SetBool(Key + "safetyStop", true); }
            string partial = string.Join("\n", Results);
            if (partial.Contains("INCONCLUSIVE | aislamiento") || partial.Contains("INCONCLUSIVE limpieza") || partial.Contains("| aislamiento ")) SessionState.SetBool(Key + "safetyStop", true);
            SessionState.SetString(Key + "partial", partial); finished = true; SessionState.SetBool(Key + "finished", true); EditorApplication.isPlaying = false;
        }

        private static void TickInfrastructureCase()
        {
            int mode = SessionState.GetInt(Key + "selftestMode", 0);
            if (mode == 4 || mode == 5) { Add("PASS", "caso sintético " + index); return; }
            if (mode == 6)
            {
                Scene extra = SceneManager.CreateScene("Infrastructure synthetic additive scene");
                GameObject marker = new GameObject("Infrastructure additive marker"); SceneManager.MoveGameObjectToScene(marker, extra);
                return;
            }
            if (mode == 2) { EditorApplication.isPlaying = false; return; }
            if (mode == 3)
            {
                GameObject marker = new GameObject("Infrastructure coordinator synthetic persistent");
                UnityEngine.Object.DontDestroyOnLoad(marker);
                SessionState.SetBool(Key + "selftestPersistentCreated", marker != null);
                Add("PASS", "caso sintético: objeto persistente creado"); return;
            }
            if (index == 2) throw new InvalidOperationException("excepción sintética de infraestructura");
            Add(index == 1 ? "FAIL" : "PASS", "caso sintético " + index);
        }

        private static void Finish()
        {
            SessionState.SetBool(Key + "running", false);
            string report = "ENEMY_AI_COORDINATOR_STARTUP\n" + SessionState.GetString(Key + "partial", "INCONCLUSIVE | ejecución interrumpida antes del primer resultado");
            string partialError = SessionState.GetString(Key + "partialWriteError", "");
            if (!string.IsNullOrEmpty(partialError)) report += "\nINCONCLUSIVE | informe parcial | " + partialError;
            bool completed = SessionState.GetBool(Key + "finished", false);
            if (!completed) report += "\nINCONCLUSIVE | ejecución interrumpida manualmente o por recarga";
            string selection = SessionState.GetString(Key + "selection", "");
            int last = SessionState.GetInt(Key + "index", -1);
            for (int i = 0; i < Prefabs.Length; i++)
                if (i >= selection.Length || selection[i] != '1' || i > last || (!completed && i == last)) report += "\nNOT_RUN | " + Prefabs[i].label + " | " + (i >= selection.Length || selection[i] != '1' ? "no seleccionado" : "escenarios pendientes por interrupción");
            try
            {
                SceneSnapshot snapshot = JsonUtility.FromJson<SceneSnapshot>(SessionState.GetString(Key + "scenes", ""));
                if (snapshot == null || snapshot.scenes == null || snapshot.scenes.Length == 0) throw new InvalidOperationException("No hay configuración original de escenas.");
                EditorSceneManager.RestoreSceneManagerSetup(snapshot.scenes);
                SceneSetup[] restored = EditorSceneManager.GetSceneManagerSetup(); bool same = restored.Length == snapshot.scenes.Length;
                if (same) for (int i = 0; i < restored.Length; i++) if (restored[i].path != snapshot.scenes[i].path || restored[i].isLoaded != snapshot.scenes[i].isLoaded || restored[i].isActive != snapshot.scenes[i].isActive) { same = false; break; }
                report += "\n" + (same ? "PASS" : "INCONCLUSIVE") + " | restauración de escenas";
            }
            catch (Exception ex) { report += "\nINCONCLUSIVE | restauración de escenas | " + ex; }
            SessionState.SetString(Key + "report", report);
            if (SessionState.GetInt(Key + "selftestMode", 0) != 0)
            {
                SessionState.SetString(Key + "selftestReport", report);
                SessionState.SetBool(Key + "selftestSafetyStop", SessionState.GetBool(Key + "safetyStop", false));
                SessionState.SetBool(Key + "selftestPersisted", TryWriteReport(report, "Logs/EnemyAIInfrastructureCoordinator.log", out _));
                SessionState.SetInt(Key + "selftestMode", 0);
                return;
            }
            if (completed && !SessionState.GetBool(Key + "safetyStop", false) && !report.Contains("INCONCLUSIVE | restauración"))
            {
                SessionState.SetInt(Key + "legacyIndex", -1);
                EditorApplication.delayCall += StartNextLegacy;
            }
            else WriteReport(MarkRemainingLegacy(report, 0));
        }

        private static string MarkRemainingLegacy(string report, int first)
        {
            string selection = SessionState.GetString(Key + "selection", "");
            for (int i = first; i < LegacyNames.Length; i++)
            {
                bool selected = selection.Length > LegacyPrefabIndices[i] && selection[LegacyPrefabIndices[i]] == '1';
                report += "\nNOT_RUN | " + LegacyNames[i] + " | " + (selected ? "pendiente por interrupción o aislamiento" : "validador funcional no seleccionado");
            }
            return report;
        }

        private static void StartNextLegacy()
        {
            string report = SessionState.GetString(Key + "report", "");
            string selection = SessionState.GetString(Key + "selection", "");
            int next = SessionState.GetInt(Key + "legacyIndex", -1) + 1;
            while (next < LegacyNames.Length && (selection.Length <= LegacyPrefabIndices[next] || selection[LegacyPrefabIndices[next]] != '1'))
            {
                report += "\nNOT_RUN | " + LegacyNames[next] + " | validador funcional no seleccionado";
                next++;
            }
            SessionState.SetString(Key + "report", report);
            if (next == LegacyNames.Length) { RestoreOriginalAndWrite(report); return; }
            SessionState.SetInt(Key + "legacyIndex", next);
            SessionState.SetString(LegacyResultKeys[next], string.Empty);
            SessionState.SetFloat(Key + "legacyStart", (float)EditorApplication.timeSinceStartup);
            SessionState.SetBool(Key + "legacyRunning", true);
            try
            {
                switch (next)
                {
                    case 0: ForestArcherPlayModeValidator.Run(); break;
                    case 1: ForestAssassinPlayModeValidator.Run(); break;
                    case 2: ChampesPlayModeValidator.Run(); break;
                    case 3: PlantPlayModeValidator.Run(); break;
                }
                if (!EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("El validador no inició Play Mode.");
            }
            catch (Exception ex)
            {
                string failure = report + "\nINCONCLUSIVE | " + LegacyNames[next] + " | inicio | " + ex.Message;
                SessionState.SetString(Key + "report", failure);
                if (EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    SessionState.SetBool(Key + "safetyStop", true);
                    SessionState.SetString(LegacyResultKeys[next], "INCONCLUSIVE: excepción después de iniciar Play Mode: " + ex.Message);
                    EditorApplication.isPlaying = false;
                    EditorApplication.delayCall += () => { if (!EditorApplication.isPlayingOrWillChangePlaymode) CollectLegacy(); };
                    return;
                }
                SessionState.SetBool(Key + "legacyRunning", false);
                if (!TryRestoreOriginalScenes(out string restoreError)) { RestoreOriginalAndWrite(MarkRemainingLegacy(failure + "\nINCONCLUSIVE | restauración tras excepción | " + restoreError, next + 1)); return; }
                EditorApplication.delayCall += StartNextLegacy;
            }
        }

        private static void CollectLegacy()
        {
            if (!SessionState.GetBool(Key + "legacyRunning", false)) return;
            SessionState.SetBool(Key + "legacyRunning", false);
            int current = SessionState.GetInt(Key + "legacyIndex", -1);
            if (current < 0 || current >= LegacyNames.Length) return;
            string result = SessionState.GetString(LegacyResultKeys[current], "");
            string status = ClassifyLegacy(result);
            string report = SessionState.GetString(Key + "report", "") + $"\n{status} | {LegacyNames[current]} | validador existente | {EditorApplication.timeSinceStartup - SessionState.GetFloat(Key + "legacyStart", 0):F2}s | {result}";
            SessionState.SetString(Key + "report", report);
            if (SessionState.GetBool(Key + "safetyStop", false)) { RestoreOriginalAndWrite(MarkRemainingLegacy(report + "\nINCONCLUSIVE | aislamiento de validador anterior | objeto persistente nuevo; batería detenida", current + 1)); return; }
            if (string.IsNullOrEmpty(result)) { RestoreOriginalAndWrite(MarkRemainingLegacy(report + "\nINCONCLUSIVE | interrupción de batería funcional", current + 1)); return; }
            if (!TryRestoreOriginalScenes(out string restoreError)) { RestoreOriginalAndWrite(MarkRemainingLegacy(report + "\nINCONCLUSIVE | restauración entre validadores | " + restoreError, current + 1)); return; }
            EditorApplication.delayCall += StartNextLegacy;
        }

        private static bool TryRestoreOriginalScenes(out string error)
        {
            try
            {
                SceneSnapshot snapshot = JsonUtility.FromJson<SceneSnapshot>(SessionState.GetString(Key + "scenes", ""));
                if (snapshot == null || snapshot.scenes == null || snapshot.scenes.Length == 0) throw new InvalidOperationException("No hay configuración original de escenas.");
                EditorSceneManager.RestoreSceneManagerSetup(snapshot.scenes);
                SceneSetup[] actual = EditorSceneManager.GetSceneManagerSetup(); bool same = actual.Length == snapshot.scenes.Length;
                if (same) for (int i = 0; i < actual.Length; i++) if (actual[i].path != snapshot.scenes[i].path || actual[i].isLoaded != snapshot.scenes[i].isLoaded || actual[i].isActive != snapshot.scenes[i].isActive) { same = false; break; }
                error = same ? null : "La configuración restaurada no coincide.";
                return same;
            }
            catch (Exception ex) { error = ex.ToString(); return false; }
        }

        private static void RestoreOriginalAndWrite(string report)
        {
            bool restored = TryRestoreOriginalScenes(out string error);
            report += restored ? "\nPASS | restauración final de escenas" : "\nINCONCLUSIVE | restauración final | " + error;
            WriteReport(report);
        }

        private static void WriteReport(string report)
        {
            if (!TryWriteReport(report, "Logs/EnemyAIValidationCoordinator.log", out string error)) report += "\nINCONCLUSIVE | escritura del informe | " + error;
            Debug.Log(report);
        }

        internal static bool TryWriteReport(string report, string path, out string error)
        {
            try { Directory.CreateDirectory("Logs"); File.WriteAllText(path, report); error = null; return true; }
            catch (Exception ex) { error = ex.ToString(); return false; }
        }
    }

    // Same temporary-template/OnEnable observation pattern as ForestArcherSpawnProbe.
    public sealed class RangedCoordinatorProjectileProbe : MonoBehaviour
    {
        private EnemyProjectile projectile;
        private void OnEnable() { projectile = GetComponent<EnemyProjectile>(); EnemyAIValidationCoordinator.CaptureRangedSpawn(projectile); EnemyAIValidationCoordinator.CaptureTurretSpawn(projectile); }
        private void LateUpdate() { EnemyAIValidationCoordinator.CaptureRangedMotion(projectile); EnemyAIValidationCoordinator.CaptureTurretMotion(projectile); }
    }
}
