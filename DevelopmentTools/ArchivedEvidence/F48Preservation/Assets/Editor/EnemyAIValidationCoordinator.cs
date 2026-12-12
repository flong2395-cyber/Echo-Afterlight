using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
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
        [Serializable] private sealed class CheckpointScalar
        {
            public string name, kind, value;
            public float x, y;
        }
        [Serializable] private sealed class BoundaryCheckpoint
        {
            public string runId, continuation, selection, phase;
            public string[] results;
            public CheckpointScalar[] accumulators;
            public int resultStart;
            public double elapsedCase;
            public int index, stage, syntheticMode;
        }
        private const string Key = "EchoAfterlight.EnemyAI.Coordinator.";
        private const string ProtectedManifest = "ENEMY_AI_F4_STATES_CAPABILITIES_COMMIT_MANIFEST.md";
        private const string ProtectedManifestSha256 = "91C28114EC284EDE56C428B20B5A1E2D6B40F123F89EFAA9B162DE04C8F721EA";
        private const string ProtectedPrologue = "Assets/Scenes/Prologue.unity";
        private const string ProtectedPrologueSha256 = "E1C6AF4C9401C3C3D3C5CEF4594EDF42E98F5D0A35B8A17A437B1124EE13A2FA";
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
        private static EnemyAIValidationSelectiveCleanup selectiveCleanup;
        private static readonly List<EnemyAIValidationSelectiveCleanup.Result> pendingCleanup = new List<EnemyAIValidationSelectiveCleanup.Result>();
        private static EnemyAIValidationIndependentAudit.Snapshot initialIndependentInventory, scenarioIndependentInventory;
        private static bool syntheticOnlyAdmission;
        private static bool directedBugAdmission;
        private static readonly HashSet<GameObject> syntheticKnownObjects = new HashSet<GameObject>();
        private static int syntheticCleanupCycle;
        private static double boundaryEditStarted;
        private sealed class CleanupBlockedException : Exception { internal CleanupBlockedException(string message) : base(message) { } }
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
            if (EnemyAIValidationOwnershipRegistry.HasLostContinuity()) InterruptForLostOwnership();
            EditorApplication.playModeStateChanged -= OnState; EditorApplication.playModeStateChanged += OnState;
            EditorApplication.update -= Tick; EditorApplication.update += Tick;
            Application.logMessageReceived -= OnLog; Application.logMessageReceived += OnLog;
        }

        private static void InterruptForLostOwnership()
        {
            if (EnemyAIValidationOwnershipRegistry.ReviewRequired) return;
            string diagnostic = EnemyAIValidationOwnershipRegistry.MarkInterruptedAfterReload();
            SessionState.SetBool(Key + "safetyStop", true);
            SessionState.SetBool(Key + "running", false);
            SessionState.SetBool(Key + "legacyRunning", false);
            SessionState.SetString(Key + "partial", SessionState.GetString(Key + "partial", "")
                + "\nINCONCLUSIVE | continuidad de propiedad | " + diagnostic
                + "\nNOT_RUN | escenarios pendientes | interrupción por pérdida de identidad verificable");
            Debug.LogWarning(diagnostic);
        }

        private static string FileSha256(string path)
        {
            using (var stream = File.OpenRead(path))
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "");
        }

        // Check the independently hashed manifest before trusting its protected-file list.
        internal static string CheckProtectedFiles()
        {
            if (!File.Exists(ProtectedManifest) || FileSha256(ProtectedManifest) != ProtectedManifestSha256)
                throw new InvalidOperationException("Manifiesto protegido ausente o modificado; ejecución bloqueada.");
            var paths = new HashSet<string>(StringComparer.Ordinal);
            bool foundPrologue = false;
            foreach (string line in File.ReadLines(ProtectedManifest))
            {
                Match match = Regex.Match(line, @"^\| EXCLUDE \| `([^`]+)`.*`([A-F0-9]{64})`");
                if (!match.Success) continue;
                string path = match.Groups[1].Value;
                string expected = match.Groups[2].Value;
                if (!paths.Add(path) || Path.IsPathRooted(path) || path.Contains("..") || !File.Exists(path))
                    throw new InvalidOperationException("Exclusión protegida ausente o ruta inválida: " + path);
                if (FileSha256(path) != expected)
                    throw new InvalidOperationException("Hash de exclusión protegida distinto: " + path);
                if (path == ProtectedPrologue) foundPrologue = expected == ProtectedPrologueSha256;
            }
            if (paths.Count != 16 || !foundPrologue)
                throw new InvalidOperationException("Inventario de exclusiones incompleto; ejecución bloqueada.");
            return "manifest=" + ProtectedManifestSha256 + "; prologue=" + ProtectedPrologueSha256 + "; exclusiones=" + paths.Count;
        }

        // The current cleanup destroys all active-scene roots without proving ownership.
        // Keep this gate closed until that path and legacy validators are adapted.
        private static bool IsolationOwnershipReady() => false;
        private static bool SpecializedCleanupReady() => false;

        private static GameObject Own(GameObject obj, string mechanism)
            => EnemyAIValidationOwnershipRegistry.Current.RegisterCreated(obj, mechanism);

        private static EnemyAIValidationSelectiveCleanup Cleanup()
            => selectiveCleanup ?? (selectiveCleanup = new EnemyAIValidationSelectiveCleanup(EnemyAIValidationOwnershipRegistry.Current));

        private static void QueueCleanup(EnemyAIValidationSelectiveCleanup.Result result)
        {
            string summary = "limpieza | run=" + result.runId + " | escenario=" + result.scenarioId + " | candidatos=" + result.items.Count;
            foreach (var item in result.items)
                summary += "\n  propiedad=" + item.ownership + " | registro=" + item.recordId + " | estado=" + item.state + " | " + item.detail;
            Results.Add((result.blocked ? "INCONCLUSIVE | " : "INFO | ") + summary);
            PersistPartial();
            if (result.blocked) { HoldForIsolation(result.blockReason); throw new CleanupBlockedException(result.blockReason); }
            if (!pendingCleanup.Contains(result)) pendingCleanup.Add(result);
        }

        private static bool SceneHasScripts(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                    if (child != null && child.GetComponents<MonoBehaviour>().Length != 0) return true;
            return false;
        }

        // Only scalar observations are serialized. Unity references and EntityIds
        // never cross a boundary; each Start*Case recreates its own local fixtures.
        private static CheckpointScalar[] CaptureAccumulators(string continuation)
        {
            string prefix = continuation == "BUG" ? "bug" : continuation == "FLY" ? "fly" :
                continuation == "RANGED" ? "ranged" : continuation == "TURRET" ? "turret" : null;
            var values = new List<CheckpointScalar>();
            if (prefix == null) return values.ToArray();
            foreach (FieldInfo field in typeof(EnemyAIValidationCoordinator).GetFields(BindingFlags.Static | BindingFlags.NonPublic))
            {
                if (!field.Name.StartsWith(prefix, StringComparison.Ordinal) || field.IsInitOnly) continue;
                Type type = field.FieldType;
                var item = new CheckpointScalar { name = field.Name, kind = type.FullName };
                if (type == typeof(Vector2)) { var v = (Vector2)field.GetValue(null); item.x = v.x; item.y = v.y; }
                else if (type == typeof(bool) || type == typeof(int) || type == typeof(float) || type == typeof(double))
                    item.value = Convert.ToString(field.GetValue(null), System.Globalization.CultureInfo.InvariantCulture);
                else continue;
                values.Add(item);
            }
            values.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            return values.ToArray();
        }

        private static void RestoreAccumulators(BoundaryCheckpoint cp)
        {
            var expected = CaptureAccumulators(cp.continuation);
            if (cp.accumulators == null || cp.accumulators.Length != expected.Length)
                throw new InvalidOperationException("acumuladores ausentes o incompletos");
            for (int i = 0; i < expected.Length; i++)
            {
                var item = cp.accumulators[i];
                if (item == null || item.name != expected[i].name || item.kind != expected[i].kind)
                    throw new InvalidOperationException("identidad de acumulador inválida");
                FieldInfo field = typeof(EnemyAIValidationCoordinator).GetField(item.name, BindingFlags.Static | BindingFlags.NonPublic);
                object value = field.FieldType == typeof(Vector2) ? (object)new Vector2(item.x, item.y) :
                    Convert.ChangeType(item.value, field.FieldType, System.Globalization.CultureInfo.InvariantCulture);
                field.SetValue(null, value);
            }
        }

        private static void BeginPlayBoundary(string continuation, int stage)
        {
            if (!EditorSettings.enterPlayModeOptionsEnabled
                || (EditorSettings.enterPlayModeOptions & EnterPlayModeOptions.DisableDomainReload) == 0
                || (EditorSettings.enterPlayModeOptions & EnterPlayModeOptions.DisableSceneReload) != 0)
                throw new CleanupBlockedException("configuración de recarga no verificada para checkpoint");
            Scene scene = SceneManager.GetActiveScene();
            if (SceneManager.sceneCount != 1 || !scene.IsValid() || !scene.isLoaded || !string.IsNullOrEmpty(scene.path))
                throw new CleanupBlockedException("escena de frontera no exclusiva");
            CheckProtectedFiles();
            var registry = EnemyAIValidationOwnershipRegistry.Current;
            registry.Refresh();
            foreach (GameObject obj in Resources.FindObjectsOfTypeAll<GameObject>())
                if (obj != null && obj.scene.IsValid() && obj.scene.name == "DontDestroyOnLoad")
                    throw new CleanupBlockedException("persistente presente durante frontera");
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (Transform node in root.GetComponentsInChildren<Transform>(true))
                {
                    if (node == null) throw new CleanupBlockedException("jerarquía no verificable");
                    GameObject obj = node.gameObject;
                    var record = registry.FindRegistered(obj);
                    if (record == null || !ReferenceEquals(record.reference, obj) || record.runId != registry.RunId
                        || record.observedInstanceId != obj.GetEntityId() || string.IsNullOrEmpty(record.evidence)
                        || (record.ownership != EnemyAIValidationOwnershipRegistry.Ownership.VALIDATOR_OWNED
                            && record.ownership != EnemyAIValidationOwnershipRegistry.Ownership.DERIVED_OWNERSHIP_CONFIRMED))
                    {
                        string hierarchy = obj.name;
                        for (Transform parent = obj.transform.parent; parent != null; parent = parent.parent) hierarchy = parent.name + "/" + hierarchy;
                        var components = new List<string>();
                        foreach (Component component in obj.GetComponents<Component>())
                            components.Add(component == null ? "<missing>" : component.GetType().FullName);
                        string reason = record == null ? "sin registro" : !ReferenceEquals(record.reference, obj) ? "referencia distinta" :
                            record.runId != registry.RunId ? "ejecución distinta" : record.observedInstanceId != obj.GetEntityId() ? "identidad distinta" :
                            string.IsNullOrEmpty(record.evidence) ? "sin evidencia" : "propiedad no autorizada";
                        throw new CleanupBlockedException("objeto ambiguo o protegido en frontera de Play Mode | nombre=" + obj.name
                            + " | id=" + obj.GetEntityId() + " | escena=" + obj.scene.name + " | jerarquía=" + hierarchy
                            + " | raíz=" + obj.transform.root.name + " | padre=" + (obj.transform.parent == null ? "<ninguno>" : obj.transform.parent.name)
                            + " | activo=" + obj.activeSelf + "/" + obj.activeInHierarchy + " | componentes=" + string.Join(",", components)
                            + " | propiedad=" + (record == null ? "<sin registro>" : record.ownership.ToString())
                            + " | evidencia=" + (record == null ? "<ninguna>" : record.evidence) + " | condición=" + reason);
                    }
                    foreach (Component component in obj.GetComponents<Component>())
                        if (component == null) throw new CleanupBlockedException("componente no verificable en frontera");
                }
            if (!string.IsNullOrEmpty(SessionState.GetString(Key + "boundaryCheckpoint", "")))
                throw new CleanupBlockedException("checkpoint anterior no consumido");
            Results.Add("INFO | checkpoint | run=" + registry.RunId + " | consumidor=" + continuation + " | etapa=" + stage);
            var checkpoint = new BoundaryCheckpoint { runId = registry.RunId, continuation = continuation,
                stage = stage, index = index, selection = SessionState.GetString(Key + "selection", ""),
                results = Results.ToArray(), phase = "EXIT_REQUESTED",
                accumulators = CaptureAccumulators(continuation), resultStart = caseResultStart,
                elapsedCase = Math.Max(0, EditorApplication.timeSinceStartup - started),
                syntheticMode = SessionState.GetInt(Key + "selftestMode", 0) };
            SessionState.SetString(Key + "boundaryCheckpoint", JsonUtility.ToJson(checkpoint));
            PersistPartial();
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlaying && SessionState.GetBool(Key + "running", false)
                    && !string.IsNullOrEmpty(SessionState.GetString(Key + "boundaryCheckpoint", ""))) EditorApplication.isPlaying = false;
            };
        }

        private static void QueueSceneCleanup(string continuation = null, int stage = 0)
        {
            if (continuation != null && SceneHasScripts(SceneManager.GetActiveScene()))
            {
                BeginPlayBoundary(continuation, stage);
                return;
            }
            var result = Cleanup().RequestScene(SceneManager.GetActiveScene());
            result.sceneBoundary = true;
            QueueCleanup(result);
        }

        private static void AdvancePlayBoundary()
        {
            var cp = JsonUtility.FromJson<BoundaryCheckpoint>(SessionState.GetString(Key + "boundaryCheckpoint", ""));
            if (cp == null || cp.phase != "RESTORE_PENDING" || cp.runId != EnemyAIValidationOwnershipRegistry.Current.RunId)
                throw new InvalidOperationException("checkpoint o identidad de ejecución inválidos");
            if (EditorApplication.timeSinceStartup - boundaryEditStarted < 0.5d) return;
            if (initialIndependentInventory == null || SceneManager.sceneCount != 1)
                throw new InvalidOperationException("inventario o escena de frontera no verificables");
            Scene scene = SceneManager.GetActiveScene();
            bool knownEmpty = scene.handle.GetRawData().ToString() == SessionState.GetString(Key + "boundaryEditSceneHandle", "");
            if (!scene.IsValid() || !scene.isLoaded || !string.IsNullOrEmpty(scene.path) || (scene.isDirty && !knownEmpty) || scene.rootCount != 0)
                throw new InvalidOperationException("escena temporal no vacía, modificada o no verificable");
            foreach (GameObject obj in Resources.FindObjectsOfTypeAll<GameObject>())
                if (obj != null && obj.scene.IsValid() && obj.scene.name == "DontDestroyOnLoad")
                    throw new InvalidOperationException("objeto persistente durante la restauración");
            CheckProtectedFiles();
            if (!TryRestoreOriginalScenes(out string error)) throw new InvalidOperationException("restauración: " + error);
            CheckProtectedFiles();
            var audit = EnemyAIValidationIndependentAudit.Compare(initialIndependentInventory, EnemyAIValidationIndependentAudit.Capture(), EnemyAIValidationOwnershipRegistry.Current);
            if (!audit.Satisfactory) throw new InvalidOperationException("auditoría independiente: " + string.Join(" | ", audit.differences));
            if (cp.index < 0 || cp.index >= Prefabs.Length || cp.selection != SessionState.GetString(Key + "selection", "")
                || cp.index >= cp.selection.Length || cp.selection[cp.index] != '1'
                || (cp.continuation != "BUG" && cp.continuation != "FLY" && cp.continuation != "RANGED" && cp.continuation != "TURRET" && cp.continuation != "NEXT"))
                throw new InvalidOperationException("destino del checkpoint inválido");
            EnemyAIValidationOwnershipRegistry.Current.CompleteVerifiedBoundary();
            Results.Clear();
            if (cp.results != null) Results.AddRange(cp.results);
            Results.Add("PASS | auditoría independiente del checkpoint | escenas y valores restaurados");
            cp.results = Results.ToArray();
            cp.phase = "REENTRY_REQUESTED";
            SessionState.SetString(Key + "boundaryCheckpoint", JsonUtility.ToJson(cp));
            PersistPartial();
            initialIndependentInventory = EnemyAIValidationIndependentAudit.Capture();
            EnemyAIValidationOwnershipRegistry.Begin();
            EnemyAIValidationOwnershipRegistry.Current.SetPhase("ENTERING_PLAY");
            Scene temporary = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SessionState.SetString(Key + "boundaryEditSceneHandle", temporary.handle.GetRawData().ToString());
            EditorApplication.isPlaying = true;
        }
        // Test fixtures are collider-only objects; disabling their collider preserves
        // query behavior without destroying a live hierarchy during a scenario.
        private static void DisableOwnedFixtureCollider(GameObject obj)
        {
            var registry = EnemyAIValidationOwnershipRegistry.Current;
            registry.VerifyContinuity();
            var record = registry.FindRegistered(obj);
            if (obj == null || record == null || !ReferenceEquals(record.reference, obj) || record.runId != registry.RunId
                || record.scenarioId != registry.ScenarioId || record.ownership != EnemyAIValidationOwnershipRegistry.Ownership.VALIDATOR_OWNED
                || string.IsNullOrEmpty(record.evidence) || record.observedInstanceId != obj.GetEntityId()
                || EditorUtility.IsPersistent(obj) || obj.scene != SceneManager.GetActiveScene() || !string.IsNullOrEmpty(obj.scene.path)
                || obj.transform.childCount != 0)
                throw new CleanupBlockedException("obstáculo de prueba sin identidad o propiedad verificable");
            BoxCollider2D collider = null;
            foreach (Component component in obj.GetComponents<Component>())
            {
                if (component is Transform) continue;
                if (component is BoxCollider2D box && collider == null) { collider = box; continue; }
                throw new CleanupBlockedException("obstáculo de prueba con componentes no autorizados");
            }
            if (collider == null) throw new CleanupBlockedException("obstáculo de prueba sin collider verificable");
            collider.enabled = false;
        }

        private static void HoldForIsolation(string reason)
        {
            foreach (var pending in pendingCleanup)
            {
                if (selectiveCleanup != null) selectiveCleanup.Interrupt(pending, reason);
                foreach (var item in pending.items)
                    Results.Add("INCONCLUSIVE | interrupción limpieza | registro=" + item.recordId + " | estado=" + item.state);
            }
            EnemyAIValidationOwnershipRegistry.RequireReview(reason);
            Results.Add("INCONCLUSIVE | aislamiento | " + reason + "; coordinador no solicita más destrucciones ni restauración");
            Results.Add("NOT_RUN | escenarios pendientes | limpieza o aislamiento no demostrado");
            SessionState.SetBool(Key + "safetyStop", true);
            SessionState.SetBool(Key + "running", false);
            finished = true;
            PersistPartial();
        }

        public static void Run(bool[] selected)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Se requiere Edit Mode.");
            if (SessionState.GetBool(Key + "running", false) || SessionState.GetBool(Key + "legacyRunning", false))
                throw new InvalidOperationException("Ya hay una validación del coordinador en curso.");
            if (selected == null || selected.Length != Prefabs.Length || Array.IndexOf(selected, true) < 0) throw new InvalidOperationException("Selecciona al menos un prefab.");
            string protectedInventory = CheckProtectedFiles();
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (scene.isDirty || string.IsNullOrEmpty(scene.path))
                    throw new InvalidOperationException("Escena sucia o sin ruta: ejecución bloqueada; no se guardan ni descartan cambios automáticamente.");
                if (scene.isLoaded && scene.path == ProtectedPrologue)
                    throw new InvalidOperationException("Prologue está cargada; ejecución bloqueada para proteger la escena.");
            }
            // Fail closed until ownership and post-cleanup auditing cover every legacy path.
            int syntheticMode = SessionState.GetInt(Key + "selftestMode", 0);
            bool onlyBug = selected[4] && Array.FindAll(selected, x => x).Length == 1;
            if (!IsolationOwnershipReady() && !(syntheticOnlyAdmission && syntheticMode >= 7 && syntheticMode <= 25)
                && !(directedBugAdmission && onlyBug))
                throw new InvalidOperationException("F4.8-A.1: aislamiento incompleto; ejecución bloqueada hasta verificar propiedad, residuos y restauración. " + protectedInventory);
            initialIndependentInventory = EnemyAIValidationIndependentAudit.Capture();
            EnemyAIValidationOwnershipRegistry.Begin();
            SessionState.SetString(Key + "scenes", JsonUtility.ToJson(new SceneSnapshot { scenes = EditorSceneManager.GetSceneManagerSetup() }));
            string selection = ""; foreach (bool value in selected) selection += value ? "1" : "0";
            SessionState.SetString(Key + "selection", selection); SessionState.SetString(Key + "partial", ""); SessionState.SetString(Key + "partialWriteError", "");
            SessionState.SetInt(Key + "index", -1);
            SessionState.SetBool(Key + "finished", false); SessionState.SetBool(Key + "safetyStop", false);
            SessionState.SetBool(Key + "running", true);
            EnemyAIValidationOwnershipRegistry.Current.SetPhase("ENTERING_PLAY");
            try
            {
                Scene temporary = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                SessionState.SetString(Key + "boundaryEditSceneHandle", temporary.handle.GetRawData().ToString());
                if ((syntheticMode >= 12 && syntheticMode <= 16) || (syntheticMode >= 21 && syntheticMode <= 25))
                    SessionState.SetString(Key + "syntheticEditSceneHandle", temporary.handle.GetRawData().ToString());
                EditorApplication.isPlaying = true;
            }
            catch
            {
                SessionState.SetBool(Key + "running", false);
                SessionState.SetBool(Key + "safetyStop", true);
                SessionState.SetString(Key + "partial", "INCONCLUSIVE | inicio | restauración automática omitida; revisión de escenas requerida");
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

        // Separate admission for synthetic cases only; Next branches before loading any prefab.
        internal static void RunCoordinatorSyntheticCase(int mode)
        {
            if (mode < 7 || mode > 25) throw new ArgumentOutOfRangeException(nameof(mode));
            foreach (GameObject obj in Resources.FindObjectsOfTypeAll<GameObject>())
                if (obj != null && obj.scene.IsValid() && obj.scene.name == "DontDestroyOnLoad")
                    throw new InvalidOperationException("Persistente preexistente: ejecución sintética bloqueada.");
            syntheticKnownObjects.Clear();
            var selection = new bool[Prefabs.Length]; selection[0] = true;
            SessionState.SetString(Key + "selftestReport", "");
            SessionState.SetInt(Key + "selftestMode", mode);
            syntheticOnlyAdmission = true;
            try { Run(selection); }
            catch { SessionState.SetInt(Key + "selftestMode", 0); throw; }
            finally { syntheticOnlyAdmission = false; }
        }

        // Explicitly scoped admission for the authorized single real-prefab check.
        internal static void RunDirectedBugCase()
        {
            bool[] selection = new bool[Prefabs.Length]; selection[4] = true;
            SessionState.SetString(Key + "selftestReport", "");
            SessionState.SetInt(Key + "selftestMode", 0);
            SessionState.SetBool(Key + "directedBug", true);
            directedBugAdmission = true;
            try { Run(selection); }
            catch { SessionState.SetBool(Key + "directedBug", false); throw; }
            finally { directedBugAdmission = false; }
        }

        internal static void ExitExpectedSyntheticHold()
        {
            int mode = SessionState.GetInt(Key + "selftestMode", 0);
            if (mode != 15 || !EditorApplication.isPlaying || !SessionState.GetBool(Key + "safetyStop", false))
                throw new InvalidOperationException("No existe un bloqueo sintético esperado y verificable.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (!string.IsNullOrEmpty(SceneManager.GetSceneAt(i).path)) throw new InvalidOperationException("Escena original cargada: salida bloqueada.");
            foreach (GameObject obj in Resources.FindObjectsOfTypeAll<GameObject>())
                if (obj != null && !EditorUtility.IsPersistent(obj) && obj.scene.IsValid()
                    && (obj.scene.isLoaded || obj.scene.name == "DontDestroyOnLoad") && !EditorSceneManager.IsPreviewScene(obj.scene)
                    && (!syntheticKnownObjects.Contains(obj) || obj.scene.name == "DontDestroyOnLoad"))
                    throw new InvalidOperationException("Objeto ajeno al montaje sintético; salida bloqueada.");
            EditorApplication.isPlaying = false;
        }

        private static void OnState(PlayModeStateChange change)
        {
            if (EnemyAIValidationOwnershipRegistry.HasLostContinuity()) { InterruptForLostOwnership(); return; }
            if (SessionState.GetBool(Key + "running", false) && change == PlayModeStateChange.ExitingPlayMode)
            {
                string saved = SessionState.GetString(Key + "boundaryCheckpoint", "");
                if (!string.IsNullOrEmpty(saved))
                {
                    var cp = JsonUtility.FromJson<BoundaryCheckpoint>(saved);
                    if (cp == null || cp.phase != "EXIT_REQUESTED" || cp.runId != EnemyAIValidationOwnershipRegistry.Current.RunId)
                    { HoldForIsolation("checkpoint o transición de salida inválidos"); return; }
                    cp.phase = "WAITING_EDIT";
                    SessionState.SetString(Key + "boundaryCheckpoint", JsonUtility.ToJson(cp));
                    EnemyAIValidationOwnershipRegistry.Current.SetPhase("EXITING_PLAY");
                    return;
                }
            }
            if (SessionState.GetBool(Key + "running", false) && change == PlayModeStateChange.EnteredEditMode
                && !string.IsNullOrEmpty(SessionState.GetString(Key + "boundaryCheckpoint", "")))
            {
                var cp = JsonUtility.FromJson<BoundaryCheckpoint>(SessionState.GetString(Key + "boundaryCheckpoint", ""));
                if (cp == null || cp.phase != "WAITING_EDIT") { HoldForIsolation("checkpoint inesperado al salir"); return; }
                cp.phase = "RESTORE_PENDING";
                SessionState.SetString(Key + "boundaryCheckpoint", JsonUtility.ToJson(cp));
                boundaryEditStarted = EditorApplication.timeSinceStartup;
                return;
            }
            if (SessionState.GetBool(Key + "running", false) && change == PlayModeStateChange.ExitingPlayMode && !finished)
            {
                HoldForIsolation("salida inesperada de Play Mode; revisión independiente requerida");
                return;
            }
            if (SessionState.GetBool(Key + "running", false) && change == PlayModeStateChange.ExitingPlayMode)
                EnemyAIValidationOwnershipRegistry.Current.SetPhase("EXITING_PLAY");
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
                string saved = SessionState.GetString(Key + "boundaryCheckpoint", "");
                if (!string.IsNullOrEmpty(saved))
                {
                    try { ResumePlayBoundary(JsonUtility.FromJson<BoundaryCheckpoint>(saved)); }
                    catch (Exception ex) { HoldForIsolation("reentrada de checkpoint: " + ex.Message); }
                    return;
                }
                EnemyAIValidationOwnershipRegistry.Current.SetPhase("ACTIVE");
                selectiveCleanup = null; pendingCleanup.Clear();
                syntheticCleanupCycle = 0;
                Results.Clear(); RuntimeErrors.Clear(); persistentBaseline.Clear();
                foreach (GameObject item in PersistentObjects()) persistentBaseline.Add(item.GetEntityId());
                index = -1; cleaning = false; finished = false;
                try { EnemyAIValidationOwnershipRegistry.Current.RegisterTemporaryScene(SceneManager.GetActiveScene(), "NewScene EmptyScene Single"); scenarioIndependentInventory = EnemyAIValidationIndependentAudit.Capture(); Next(); } catch (Exception ex) { if (EnemyAIValidationOwnershipRegistry.HasLostContinuity()) InterruptForLostOwnership(); else HoldForIsolation("excepción al preparar el caso: " + ex); }
            }
            else if (change == PlayModeStateChange.EnteredEditMode) Finish();
        }

        private static void ResumePlayBoundary(BoundaryCheckpoint cp)
        {
            if (cp == null || cp.phase != "REENTRY_REQUESTED" || cp.selection != SessionState.GetString(Key + "selection", "")
                || cp.index < 0 || cp.index >= Prefabs.Length || cp.index >= cp.selection.Length || cp.selection[cp.index] != '1')
                throw new InvalidOperationException("checkpoint de reentrada inválido");
            string consumed = cp.runId + "|" + cp.continuation + "|" + cp.stage;
            if (SessionState.GetString(Key + "boundaryConsumed", "") == consumed)
                throw new InvalidOperationException("reentrada duplicada");
            if (cp.results == null || cp.resultStart < 0 || cp.resultStart > cp.results.Length || cp.elapsedCase < 0)
                throw new InvalidOperationException("resultados o tiempo de checkpoint inválidos");
            RestoreAccumulators(cp);
            SessionState.SetString(Key + "boundaryConsumed", consumed);
            SessionState.SetString(Key + "boundaryCheckpoint", "");
            EnemyAIValidationOwnershipRegistry.Current.SetPhase("ACTIVE");
            EnemyAIValidationOwnershipRegistry.Current.RegisterTemporaryScene(SceneManager.GetActiveScene(), "reentrada tras auditoría");
            scenarioIndependentInventory = EnemyAIValidationIndependentAudit.Capture();
            selectiveCleanup = null; pendingCleanup.Clear(); persistentBaseline.Clear();
            foreach (GameObject item in PersistentObjects()) persistentBaseline.Add(item.GetEntityId());
            Results.Clear(); if (cp.results != null) Results.AddRange(cp.results);
            index = cp.index; caseResultStart = cp.resultStart;
            started = EditorApplication.timeSinceStartup - cp.elapsedCase; cleaning = false; finished = false;
            if (cp.syntheticMode >= 21 && cp.syntheticMode <= 25)
            {
                syntheticKnownObjects.Clear();
                enemy = Own(new GameObject("Coordinator checkpoint synthetic recreated"), "recreación sintética explícita");
                syntheticKnownObjects.Add(enemy);
                Results.Add("PASS | checkpoint consumidor " + cp.continuation + " | etapa=" + cp.stage + " | entorno recreado");
                Stop(); return;
            }
            switch (cp.continuation)
            {
                case "BUG": bugStage = cp.stage; bugResetting = true; bugCleanupFrame = Time.frameCount - 1; bugCleanupStarted = EditorApplication.timeSinceStartup; break;
                case "FLY": flyStage = cp.stage; flyResetting = true; flyCleanupFrame = Time.frameCount - 1; flyCleanupStarted = EditorApplication.timeSinceStartup; break;
                case "RANGED": rangedStage = cp.stage; rangedResetting = true; rangedCleanupFrame = Time.frameCount - 1; rangedCleanupStarted = EditorApplication.timeSinceStartup; break;
                case "TURRET": turretStage = cp.stage; turretResetting = true; turretCleanupFrame = Time.frameCount - 1; turretCleanupStarted = EditorApplication.timeSinceStartup; break;
                case "NEXT": Next(); break;
                default: throw new InvalidOperationException("continuación no reconocida");
            }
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
            if (EnemyAIValidationOwnershipRegistry.HasLostContinuity()) { InterruptForLostOwnership(); return; }
            if (SessionState.GetBool(Key + "running", false) && !EditorApplication.isPlayingOrWillChangePlaymode
                && !string.IsNullOrEmpty(SessionState.GetString(Key + "boundaryCheckpoint", "")))
            {
                try { AdvancePlayBoundary(); }
                catch (Exception ex) { HoldForIsolation("checkpoint: " + ex.Message); }
                return;
            }
            if (SessionState.GetBool(Key + "legacyRunning", false) && EditorApplication.isPlaying && EditorApplication.timeSinceStartup - SessionState.GetFloat(Key + "legacyStart", 0) > 120)
            {
                int current = SessionState.GetInt(Key + "legacyIndex", -1);
                if (current >= 0 && current < LegacyResultKeys.Length) SessionState.SetString(LegacyResultKeys[current], "INCONCLUSIVE: timeout de 120 segundos");
                EditorApplication.isPlaying = false;
                return;
            }
            if (!SessionState.GetBool(Key + "running", false) || !EditorApplication.isPlaying || finished) return;
            if (!string.IsNullOrEmpty(SessionState.GetString(Key + "boundaryCheckpoint", ""))) return;
            try
            {
                EnemyAIValidationOwnershipRegistry.Current.Refresh();
                for (int i = pendingCleanup.Count - 1; i >= 0; i--)
                {
                    var result = pendingCleanup[i];
                    if (Cleanup().Poll(result, 5d))
                    {
                        if (result.sceneBoundary)
                        {
                            CheckProtectedFiles();
                            var audit = EnemyAIValidationIndependentAudit.Compare(scenarioIndependentInventory, EnemyAIValidationIndependentAudit.Capture(), EnemyAIValidationOwnershipRegistry.Current);
                            if (!audit.Satisfactory) { HoldForIsolation("auditoría independiente: " + string.Join(" | ", audit.differences)); return; }
                            Results.Add("PASS | auditoría independiente de frontera | inventario y valores globales coinciden");
                        }
                        Results.Add("INFO | limpieza confirmada | run=" + result.runId + " | escenario=" + result.scenarioId + " | objetos=" + result.items.Count);
                        foreach (var item in result.items) Results.Add("INFO | limpieza objeto | registro=" + item.recordId + " | propiedad=" + item.ownership + " | estado=" + item.state);
                        pendingCleanup.RemoveAt(i);
                    }
                    else if (result.blocked) { foreach (var item in result.items) Results.Add("INCONCLUSIVE | limpieza objeto | registro=" + item.recordId + " | estado=" + item.state); HoldForIsolation(result.blockReason); return; }
                }
                if (pendingCleanup.Count != 0) return;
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
                        int mode = SessionState.GetInt(Key + "selftestMode", 0);
                        if (mode >= 12 && mode <= 14)
                        {
                            int target = mode == 12 ? 1 : mode == 13 ? 2 : 3;
                            if (syntheticCleanupCycle < target)
                            {
                                enemy = Own(new GameObject("Coordinator cleanup synthetic root"), "creación sintética explícita");
                                syntheticKnownObjects.Add(enemy); StartSyntheticCleanupCycle(); return;
                            }
                            Results.Add("PASS | coordinador limpieza " + mode + " | ciclos auditados=" + syntheticCleanupCycle);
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
            catch (CleanupBlockedException ex) { HoldForIsolation(ex.Message); }
            catch (Exception ex) { if (EnemyAIValidationOwnershipRegistry.HasLostContinuity()) InterruptForLostOwnership(); else HoldForIsolation("excepción del coordinador: " + ex); }
        }

        private static void Next()
        {
            string selection = SessionState.GetString(Key + "selection", "");
            index = NextSelected(selection, index, Prefabs.Length);
            if (index >= Prefabs.Length) { Stop(); return; }
            EnemyAIValidationOwnershipRegistry.Current.SetScenario("P" + (index + 1).ToString("D2"));
            SessionState.SetInt(Key + "index", index);
            RuntimeErrors.Clear(); started = EditorApplication.timeSinceStartup; caseResultStart = Results.Count;
            observedMovement = false; damageAttempted = false; damageAccepted = false; enemy = null; player = null;
            int fakeMode = SessionState.GetInt(Key + "selftestMode", 0);
            if (fakeMode != 0)
            {
                enemy = Own(new GameObject("Infrastructure coordinator synthetic root"), "new GameObject"); initialPosition = enemy.transform.position;
                if (fakeMode >= 7 && fakeMode <= 25) syntheticKnownObjects.Add(enemy);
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
                enemy = Own(UnityEngine.Object.Instantiate(prefab), "Instantiate prefab");
                if (enemy.GetComponent(entry.controller) == null) { Add("FAIL", "controlador esperado no encontrado: " + entry.controller); return; }
            }
            GameObject floor = Own(new GameObject("Enemy AI Validation Floor"), "new GameObject");
            if (isMelee) Physics2D.SyncTransforms();
            float floorY = basic ? -1.25f : isMelee ? enemy.GetComponent<Collider2D>().bounds.min.y - .52f : isBlink ? -1.095f : isBug ? -.82f : -1f;
            floor.transform.position = new Vector3(0, floorY); floor.AddComponent<BoxCollider2D>().size = new Vector2(100f, 1f);
            player = Own(new GameObject("Enemy AI Validation Player"), "new GameObject"); player.tag = "Player"; player.transform.position = new Vector3(basic || isMelee || isBlink || isBug || isFlying || isRanged || isTurret ? 30f : 4f, 0f, 0f);
            Rigidbody2D playerBody = player.AddComponent<Rigidbody2D>(); playerBody.bodyType = RigidbodyType2D.Kinematic; playerBody.constraints = RigidbodyConstraints2D.FreezeAll;
            player.AddComponent<BoxCollider2D>().size = new Vector2(.4f, .9f); player.AddComponent<PlayerHealth>();
            if (basic || isBlink || isRanged)
            {
                enemy = Own(UnityEngine.Object.Instantiate(prefab), "Instantiate prefab");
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
            EnemyAIValidationOwnershipRegistry.Current.ObserveUnknown(projectile.gameObject, "proyectil observado por sonda Turret");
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
            GameObject template = Own(UnityEngine.Object.Instantiate(source.gameObject), "Instantiate projectile template"); template.name = "Turret validation projectile template";
            template.SetActive(false); template.AddComponent<RangedCoordinatorProjectileProbe>();
            templateField.SetValue(ai, template.GetComponent<EnemyProjectile>()); turretCapture = true;
            player.transform.position = new Vector3(turretStage == 0 ? TurretField<float>(ai, "detectionRange") + .5f : 5f, 0f, 0f);
            Physics2D.SyncTransforms();
        }

        private static void NextTurretCase()
        {
            turretCapture = false; turretStage++;
            QueueSceneCleanup("TURRET", turretStage);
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
            GameObject floor = Own(new GameObject("Enemy AI Validation Floor"), "new GameObject"); floor.transform.position = new Vector3(0f, -1f, 0f); floor.AddComponent<BoxCollider2D>().size = new Vector2(100f, 1f);
            player = Own(new GameObject("Enemy AI Validation Player"), "new GameObject"); player.tag = "Player"; player.transform.position = new Vector3(30f, 0f, 0f);
            Rigidbody2D playerBody = player.AddComponent<Rigidbody2D>(); playerBody.bodyType = RigidbodyType2D.Kinematic; playerBody.constraints = RigidbodyConstraints2D.FreezeAll;
            player.AddComponent<BoxCollider2D>().size = new Vector2(.4f, .9f); player.AddComponent<PlayerHealth>();
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs[index].path);
            if (prefab == null) throw new InvalidOperationException("Prefab BurstTurret no disponible.");
            enemy = Own(UnityEngine.Object.Instantiate(prefab), "Instantiate prefab"); turretResetting = false; StartTurretCase();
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
                    turretWall = Own(new GameObject("Turret validation occluder"), "new GameObject"); turretWall.transform.position = (enemy.transform.position + player.transform.position) * .5f;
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
            EnemyAIValidationOwnershipRegistry.Current.ObserveUnknown(projectile.gameObject, "proyectil observado por sonda Ranged");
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
                GameObject template = Own(UnityEngine.Object.Instantiate(source.gameObject), "Instantiate projectile template"); template.name = "Ranged validation projectile template";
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
            QueueSceneCleanup("RANGED", rangedStage);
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
            GameObject floor = Own(new GameObject("Enemy AI Validation Floor"), "new GameObject"); floor.transform.position = new Vector3(0f, -1.25f, 0f); floor.AddComponent<BoxCollider2D>().size = new Vector2(100f, 1f);
            player = Own(new GameObject("Enemy AI Validation Player"), "new GameObject"); player.tag = "Player"; player.transform.position = new Vector3(30f, 0f, 0f);
            Rigidbody2D playerBody = player.AddComponent<Rigidbody2D>(); playerBody.bodyType = RigidbodyType2D.Kinematic; playerBody.constraints = RigidbodyConstraints2D.FreezeAll;
            player.AddComponent<BoxCollider2D>().size = new Vector2(.4f, .9f); player.AddComponent<PlayerHealth>();
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs[index].path);
            if (prefab == null) throw new InvalidOperationException("Prefab RangedEnemy no disponible.");
            enemy = Own(UnityEngine.Object.Instantiate(prefab), "Instantiate prefab"); rangedResetting = false; StartRangedCase();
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
                rangedWall = Own(new GameObject("Ranged validation occluder"), "new GameObject"); rangedWall.transform.position = (enemy.transform.position + player.transform.position) * .5f;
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
                    player.transform.position = new Vector3(30f, 0f, 0f); DisableOwnedFixtureCollider(rangedWall); Physics2D.SyncTransforms();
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
                flyWall = Own(new GameObject("Flying validation wall"), "new GameObject"); flyWall.transform.position = new Vector3(1.5f, 0f, 0f);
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
            QueueSceneCleanup("FLY", flyStage);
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
            GameObject floor = Own(new GameObject("Enemy AI Validation Floor"), "new GameObject");
            floor.transform.position = new Vector3(0f, -1f, 0f); floor.AddComponent<BoxCollider2D>().size = new Vector2(100f, 1f);
            player = Own(new GameObject("Enemy AI Validation Player"), "new GameObject"); player.tag = "Player"; player.transform.position = new Vector3(30f, 0f, 0f);
            Rigidbody2D playerBody = player.AddComponent<Rigidbody2D>(); playerBody.bodyType = RigidbodyType2D.Kinematic; playerBody.constraints = RigidbodyConstraints2D.FreezeAll;
            player.AddComponent<BoxCollider2D>().size = new Vector2(.4f, .9f); player.AddComponent<PlayerHealth>();
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs[index].path);
            if (prefab == null) throw new InvalidOperationException("Prefab FlyingEnemy no disponible.");
            enemy = Own(UnityEngine.Object.Instantiate(prefab), "Instantiate prefab"); flyResetting = false; Physics2D.SyncTransforms(); StartFlyCase();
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
                bugObstacle = Own(new GameObject("Bug validation movable obstacle"), "new GameObject");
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
            QueueSceneCleanup("BUG", bugStage);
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
            bugFloor = Own(new GameObject("Enemy AI Validation Floor"), "new GameObject");
            bugFloor.transform.position = new Vector3(0f, -.82f, 0f);
            bugFloor.AddComponent<BoxCollider2D>();
            player = Own(new GameObject("Enemy AI Validation Player"), "new GameObject"); player.tag = "Player";
            player.transform.position = new Vector3(30f, 0f, 0f);
            Rigidbody2D playerBody = player.AddComponent<Rigidbody2D>();
            playerBody.bodyType = RigidbodyType2D.Kinematic; playerBody.constraints = RigidbodyConstraints2D.FreezeAll;
            player.AddComponent<BoxCollider2D>().size = new Vector2(.4f, .9f);
            player.AddComponent<PlayerHealth>();
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs[index].path);
            if (prefab == null) throw new InvalidOperationException("Prefab BugCrawler no disponible.");
            enemy = Own(UnityEngine.Object.Instantiate(prefab), "Instantiate prefab");
            bugResetting = false;
            if (SessionState.GetBool(Key + "directedBug", false)) Results.Add("INFO | ResumeBugCase real | etapa=" + bugStage);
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
                GameObject obstacle = Own(new GameObject("Blink validation placement obstacle"), "new GameObject");
                obstacle.transform.position = new Vector3(8f, 0f);
                BoxCollider2D box = obstacle.AddComponent<BoxCollider2D>(); box.size = Vector2.one;
                Physics2D.SyncTransforms();
                blinkRejectedWall = !(bool)BlinkCall(ai, "IsPlacementClear", new object[] { new Vector2(8f, 0f) });
                blinkRejectedPlayer = !(bool)BlinkCall(ai, "IsPlacementClear", new object[] { (Vector2)player.transform.position });
                DisableOwnedFixtureCollider(obstacle);
                player.transform.position = enemy.transform.position + Vector3.right * 3f;
                Physics2D.SyncTransforms();
                float preferredX = player.transform.position.x + BlinkField<float>(ai, "teleportFrontDistance");
                GameObject preferredBlocker = Own(new GameObject("Blink validation preferred destination blocker"), "new GameObject");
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
                DisableOwnedFixtureCollider(preferredBlocker);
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
                    blinkBlocker = Own(new GameObject("Blink validation late obstacle"), "new GameObject");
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
                if (blinkBlocker != null) DisableOwnedFixtureCollider(blinkBlocker);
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
                GameObject wall = Own(new GameObject("Basic validation sight blocker"), "new GameObject");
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
                    if (blocker != null) DisableOwnedFixtureCollider(blocker);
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
            QueueSceneCleanup("NEXT", 0);
            enemy = null; player = null; cleanupFrame = Time.frameCount; cleanupStarted = EditorApplication.timeSinceStartup; cleaning = true;
        }

        private static void Stop()
        {
            int syntheticMode = SessionState.GetInt(Key + "selftestMode", 0);
            if (syntheticMode >= 7 && syntheticMode <= 25)
            {
                Scene scene = SceneManager.GetActiveScene();
                if (SceneManager.sceneCount != 1 || !scene.IsValid() || !scene.isLoaded || !string.IsNullOrEmpty(scene.path))
                { HoldForIsolation("escena sintética no exclusiva"); return; }
                foreach (GameObject obj in Resources.FindObjectsOfTypeAll<GameObject>())
                    if (obj != null && !EditorUtility.IsPersistent(obj) && obj.scene.IsValid()
                        && (obj.scene.isLoaded || obj.scene.name == "DontDestroyOnLoad") && !EditorSceneManager.IsPreviewScene(obj.scene)
                        && (!syntheticKnownObjects.Contains(obj) || obj.scene != scene))
                    { HoldForIsolation("objeto ajeno al montaje sintético; salida automática bloqueada"); return; }
            }
            foreach (GameObject item in PersistentObjects()) if (!persistentBaseline.Contains(item.GetEntityId())) { Results.Add("INCONCLUSIVE | DontDestroyOnLoad nuevo | " + item.name + " (conservado)"); SessionState.SetBool(Key + "safetyStop", true); }
            string partial = string.Join("\n", Results);
            if (partial.Contains("INCONCLUSIVE | aislamiento") || partial.Contains("INCONCLUSIVE limpieza") || partial.Contains("| aislamiento ")) SessionState.SetBool(Key + "safetyStop", true);
            if (SessionState.GetBool(Key + "safetyStop", false)) { HoldForIsolation("no se ha demostrado el aislamiento"); return; }
            SessionState.SetString(Key + "partial", partial); finished = true; SessionState.SetBool(Key + "finished", true); EditorApplication.isPlaying = false;
        }

        private static void StartSyntheticCleanupCycle()
        {
            var child = Own(new GameObject("Coordinator cleanup synthetic inactive"), "creación sintética explícita");
            syntheticKnownObjects.Add(child); child.transform.SetParent(enemy.transform);
            child.AddComponent<BoxCollider2D>().enabled = false; child.SetActive(false);
            QueueSceneCleanup();
            syntheticCleanupCycle++; cleaning = true; cleanupFrame = Time.frameCount; cleanupStarted = EditorApplication.timeSinceStartup;
        }

        private static void TickInfrastructureCase()
        {
            int mode = SessionState.GetInt(Key + "selftestMode", 0);
            if (mode >= 21 && mode <= 25)
            {
                enemy.AddComponent<EnemyAICoordinatorSyntheticBehaviour>();
                var child = Own(new GameObject("Coordinator checkpoint inactive child"), "creación sintética explícita");
                syntheticKnownObjects.Add(child); child.transform.SetParent(enemy.transform); child.SetActive(false);
                Results.Add("INFO | escenario sintético previo al checkpoint | " + mode);
                switch (mode)
                {
                    case 21: NextBugCase(); break;
                    case 22: NextFlyCase(); break;
                    case 23: NextRangedCase(); break;
                    case 24: NextTurretCase(); break;
                    case 25:
                        bool invalidBlocked = false, duplicateBlocked = false;
                        try { ResumePlayBoundary(new BoundaryCheckpoint { phase = "INVALID" }); }
                        catch (InvalidOperationException) { invalidBlocked = true; }
                        string previousConsumed = SessionState.GetString(Key + "boundaryConsumed", "");
                        var duplicate = new BoundaryCheckpoint { phase = "REENTRY_REQUESTED", runId = "synthetic", continuation = "NEXT", stage = 999,
                            selection = SessionState.GetString(Key + "selection", ""), index = index };
                        SessionState.SetString(Key + "boundaryConsumed", "synthetic|NEXT|999");
                        try { ResumePlayBoundary(duplicate); }
                        catch (InvalidOperationException) { duplicateBlocked = true; }
                        finally { SessionState.SetString(Key + "boundaryConsumed", previousConsumed); }
                        Results.Add((invalidBlocked && duplicateBlocked ? "PASS" : "FAIL") + " | checkpoint inválido y duplicado | bloqueo=" + invalidBlocked + "; duplicado=" + duplicateBlocked);
                        enemy.transform.position += Vector3.right; observedMovement = true;
                        Add("PASS", "finalización sintética con desplazamiento controlado"); break;
                }
                return;
            }
            if (mode >= 18 && mode <= 20)
            {
                var registry = EnemyAIValidationOwnershipRegistry.Current;
                var before = EnemyAIValidationIndependentAudit.Capture();
                EnemyAICoordinatorSyntheticBehaviour.spawnOnEnable = mode == 20;
                EnemyAICoordinatorSyntheticBehaviour.auxiliary = null;
                enemy.AddComponent<EnemyAICoordinatorSyntheticBehaviour>();
                EnemyAICoordinatorSyntheticBehaviour.spawnOnEnable = false;
                var child = Own(new GameObject("Coordinator MonoBehaviour inactive child"), "creación sintética explícita");
                syntheticKnownObjects.Add(child); child.transform.SetParent(enemy.transform); child.SetActive(false);
                bool ok = enemy.GetComponent<EnemyAICoordinatorSyntheticBehaviour>() != null && !child.activeSelf;
                if (mode == 20)
                {
                    var auxiliary = EnemyAICoordinatorSyntheticBehaviour.auxiliary;
                    if (auxiliary == null) ok = false;
                    else
                    {
                        syntheticKnownObjects.Add(auxiliary); registry.ObserveUnknown(auxiliary, "callback sintético");
                        var audit = EnemyAIValidationIndependentAudit.Compare(before, EnemyAIValidationIndependentAudit.Capture());
                        var blocked = Cleanup().RequestOne(auxiliary);
                        ok &= audit.differences.Exists(x => x.Contains("Coordinator callback synthetic auxiliary")) && blocked.blocked
                            && registry.FindRegistered(auxiliary)?.ownership == EnemyAIValidationOwnershipRegistry.Ownership.AMBIGUOUS_ORIGIN;
                    }
                }
                Results.Add((ok ? "PASS" : "FAIL") + " | coordinador playmode " + mode + " | MonoBehaviour sintético; descendiente inactivo" + (mode == 20 ? "; auxiliar ambiguo detectado y bloqueado" : ""));
                PersistPartial(); Stop(); return;
            }
            if (mode == 17)
            {
                var fixture = Own(new GameObject("Coordinator synthetic fixture"), "creación sintética explícita");
                syntheticKnownObjects.Add(fixture); var box = fixture.AddComponent<BoxCollider2D>();
                Physics2D.SyncTransforms(); bool before = Physics2D.OverlapPoint(Vector2.zero) == box;
                DisableOwnedFixtureCollider(fixture); Physics2D.SyncTransforms();
                bool after = Physics2D.OverlapPoint(Vector2.zero) != box;
                Results.Add((before && after && !box.enabled && fixture != null ? "PASS" : "FAIL") + " | coordinador fixture 17 | consulta antes=" + before + "; después=" + after + "; objeto preservado");
                PersistPartial(); Stop(); return;
            }
            if (mode >= 12 && mode <= 14) { StartSyntheticCleanupCycle(); return; }
            if (mode == 15)
            {
                var ambiguous = new GameObject("Coordinator cleanup ambiguous");
                syntheticKnownObjects.Add(ambiguous);
                EnemyAIValidationOwnershipRegistry.Current.ObserveUnknown(ambiguous, "bloqueo sintético controlado");
                QueueSceneCleanup(); // Must enter HoldForIsolation and prevent continuation.
                throw new InvalidOperationException("La escena ambigua no fue bloqueada.");
            }
            if (mode == 16)
            {
                StartSyntheticCleanupCycle();
                var boundary = pendingCleanup[pendingCleanup.Count - 1];
                bool pending = boundary.unload != null && !boundary.unload.isDone;
                Results.Add("INFO | interrupción real sintética | descarga pendiente=" + pending);
                PersistPartial();
                EditorApplication.isPlaying = false; // Actual interruption before the boundary has been confirmed.
                return;
            }
            if (mode >= 7 && mode <= 11)
            {
                var registry = EnemyAIValidationOwnershipRegistry.Current;
                bool ok = false; string description;
                if (mode == 7)
                {
                    var child = Own(new GameObject("Coordinator synthetic inactive child"), "creación sintética explícita");
                    syntheticKnownObjects.Add(child);
                    child.transform.SetParent(enemy.transform); child.AddComponent<BoxCollider2D>().enabled = false; child.SetActive(false);
                    ok = registry.FindRegistered(child)?.ownership == EnemyAIValidationOwnershipRegistry.Ownership.VALIDATOR_OWNED;
                    description = "raíz y descendiente sintéticos vivos";
                }
                else if (mode == 8)
                {
                    var ambiguous = new GameObject("Coordinator synthetic ambiguous"); syntheticKnownObjects.Add(ambiguous); registry.ObserveUnknown(ambiguous, "caso sintético");
                    var result = Cleanup().RequestOne(ambiguous);
                    ok = result.blocked && result.blockReason != null && result.blockReason.Contains("propiedad protegida o ambigua");
                    description = "objeto ambiguo bloqueado";
                }
                else if (mode == 9)
                {
                    var child = new GameObject("Coordinator synthetic mixed child"); syntheticKnownObjects.Add(child); registry.ObserveUnknown(child, "caso sintético"); child.transform.SetParent(enemy.transform);
                    var result = Cleanup().RequestOne(enemy);
                    ok = result.blocked && result.blockReason != null && result.blockReason.Contains("propiedad protegida o ambigua");
                    description = "jerarquía mixta bloqueada";
                }
                else if (mode == 10)
                {
                    var before = EnemyAIValidationIndependentAudit.Capture();
                    var residual = new GameObject("Coordinator synthetic inactive residual"); syntheticKnownObjects.Add(residual); residual.AddComponent<BoxCollider2D>().enabled = false; residual.SetActive(false);
                    var audit = EnemyAIValidationIndependentAudit.Compare(before, EnemyAIValidationIndependentAudit.Capture());
                    ok = audit.differences.Exists(x => x.Contains("Coordinator synthetic inactive residual"));
                    description = "residuo inactivo detectado";
                }
                else
                {
                    var incomplete = new EnemyAIValidationSelectiveCleanup.Result { runId = registry.RunId, scenarioId = registry.ScenarioId, requested = true };
                    incomplete.items.Add(new EnemyAIValidationSelectiveCleanup.Item { state = EnemyAIValidationSelectiveCleanup.State.PENDING });
                    Cleanup().Interrupt(incomplete, "interrupción sintética controlada");
                    ok = incomplete.blocked && !incomplete.completed && incomplete.items[0].state == EnemyAIValidationSelectiveCleanup.State.PENDING;
                    description = "interrupción simulada bloquea confirmación";
                }
                Results.Add((ok ? "PASS" : "FAIL") + " | coordinador sintético " + mode + " | " + description);
                PersistPartial(); Stop(); return;
            }
            if (mode == 4 || mode == 5) { Add("PASS", "caso sintético " + index); return; }
            if (mode == 6)
            {
                Scene extra = SceneManager.CreateScene("Infrastructure synthetic additive scene");
                EnemyAIValidationOwnershipRegistry.Current.RegisterTemporaryScene(extra, "CreateScene synthetic additive");
                GameObject marker = Own(new GameObject("Infrastructure additive marker"), "new GameObject"); SceneManager.MoveGameObjectToScene(marker, extra);
                return;
            }
            if (mode == 2) { EditorApplication.isPlaying = false; return; }
            if (mode == 3)
            {
                GameObject marker = Own(new GameObject("Infrastructure coordinator synthetic persistent"), "new GameObject");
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
            if (!completed || SessionState.GetBool(Key + "safetyStop", false))
            {
                WriteReport(MarkRemainingLegacy(report + "\nINCONCLUSIVE | restauración omitida | interrupción o aislamiento no demostrado", 0));
                return;
            }
            try
            {
                if (initialIndependentInventory == null) throw new InvalidOperationException("Inventario independiente inicial no disponible.");
                CheckProtectedFiles();
                for (int i = 0; i < SceneManager.sceneCount; i++)
                    if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Escena sucia: restauración bloqueada sin guardar ni descartar.");
                SceneSnapshot snapshot = JsonUtility.FromJson<SceneSnapshot>(SessionState.GetString(Key + "scenes", ""));
                if (snapshot == null || snapshot.scenes == null || snapshot.scenes.Length == 0) throw new InvalidOperationException("No hay configuración original de escenas.");
                EditorSceneManager.RestoreSceneManagerSetup(snapshot.scenes);
                SceneSetup[] restored = EditorSceneManager.GetSceneManagerSetup(); bool same = restored.Length == snapshot.scenes.Length;
                if (same) for (int i = 0; i < restored.Length; i++) if (restored[i].path != snapshot.scenes[i].path || restored[i].isLoaded != snapshot.scenes[i].isLoaded || restored[i].isActive != snapshot.scenes[i].isActive) { same = false; break; }
                if (!same) throw new InvalidOperationException("Configuración restaurada distinta.");
                CheckProtectedFiles();
                var audit = EnemyAIValidationIndependentAudit.Compare(initialIndependentInventory, EnemyAIValidationIndependentAudit.Capture(), EnemyAIValidationOwnershipRegistry.Current);
                if (!audit.Satisfactory) throw new InvalidOperationException("Auditoría independiente final: " + string.Join(" | ", audit.differences));
                report += "\n" + (same ? "PASS" : "INCONCLUSIVE") + " | restauración de escenas";
                report += "\nPASS | auditoría independiente final | inventario y valores globales coinciden";
            }
            catch (Exception ex) { SessionState.SetBool(Key + "safetyStop", true); EnemyAIValidationOwnershipRegistry.RequireReview("restauración o auditoría final: " + ex.Message); report += "\nINCONCLUSIVE | restauración de escenas | " + ex; }
            SessionState.SetString(Key + "report", report);
            if (SessionState.GetInt(Key + "selftestMode", 0) != 0 || SessionState.GetBool(Key + "directedBug", false))
            {
                if ((SessionState.GetInt(Key + "selftestMode", 0) >= 7 || SessionState.GetBool(Key + "directedBug", false)) && !SessionState.GetBool(Key + "safetyStop", false))
                {
                    try { EnemyAIValidationOwnershipRegistry.Current.CompleteSyntheticPilot(); }
                    catch (Exception ex) { SessionState.SetBool(Key + "safetyStop", true); report += "\nINCONCLUSIVE | cierre de propiedad | " + ex.Message; }
                }
                SessionState.SetString(Key + "selftestReport", report);
                SessionState.SetBool(Key + "selftestSafetyStop", SessionState.GetBool(Key + "safetyStop", false));
                SessionState.SetBool(Key + "selftestPersisted", TryWriteReport(report, "Logs/EnemyAIInfrastructureCoordinator.log", out _));
                SessionState.SetInt(Key + "selftestMode", 0);
                SessionState.SetBool(Key + "directedBug", false);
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
            // Legacy validators have not yet been integrated with ownership-based cleanup.
            // Do not invoke their scene-changing paths until the separate adaptation.
            if (!SpecializedCleanupReady())
            {
                WriteReport(MarkRemainingLegacy(report + "\nINCONCLUSIVE | aislamiento | validadores especializados sin integración de propiedad", next));
                return;
            }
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

    public sealed class EnemyAICoordinatorSyntheticBehaviour : MonoBehaviour
    {
        internal static bool spawnOnEnable;
        internal static GameObject auxiliary;
        private void OnEnable()
        {
            if (spawnOnEnable) auxiliary = new GameObject("Coordinator callback synthetic auxiliary");
        }
    }
}
