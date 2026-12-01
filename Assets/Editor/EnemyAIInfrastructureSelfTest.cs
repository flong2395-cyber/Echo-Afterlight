using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EchoAfterlight.EditorTools
{
    // Exercises infrastructure only; does not instantiate enemy prefabs or run legacy validators.
    [InitializeOnLoad]
    public static class EnemyAIInfrastructureSelfTest
    {
        [Serializable] private sealed class Scenes { public SceneSetup[] setup; }
        private const string Key = "EchoAfterlight.EnemyAI.InfrastructureSelfTest.";
        private const string RequestPath = "Logs/EnemyAIInfrastructureSelfTest.request";
        private const string ReportPath = "Logs/EnemyAIInfrastructureSelfTest.log";
        private static GameObject baselineControl, candidateControl, sceneControl;
        private static HashSet<EntityId> baseline;
        private static int createdFrame;
        private static double waitStarted;

        static EnemyAIInfrastructureSelfTest()
        {
            EditorApplication.update += Update;
            EditorApplication.playModeStateChanged += OnState;
        }

        [MenuItem("Tools/Echo Afterlight/Enemy AI/Run Infrastructure Self-Test")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) throw new InvalidOperationException("Se requiere Edit Mode sin compilación en curso.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty || string.IsNullOrEmpty(SceneManager.GetSceneAt(i).path)) throw new InvalidOperationException("Guarda las escenas abiertas antes de la autoprueba.");
            SessionState.SetString(Key + "report", "ENEMY_AI_INFRASTRUCTURE_SELF_TEST");
            SessionState.SetFloat(Key + "started", (float)EditorApplication.timeSinceStartup);
            SessionState.SetInt(Key + "phase", 0);
            SessionState.SetString(Key + "scenes", JsonUtility.ToJson(new Scenes { setup = EditorSceneManager.GetSceneManagerSetup() }));
            SessionState.SetBool(Key + "running", true);
            try
            {
                int count = EnemyAIValidationCoordinator.Prefabs.Length;
                bool individual = count == 14;
                for (int i = 0; i < count; i++)
                {
                    char[] flags = new string('0', count).ToCharArray(); flags[i] = '1';
                    string selected = new string(flags);
                    individual &= EnemyAIValidationCoordinator.NextSelected(selected, -1, count) == i && EnemyAIValidationCoordinator.NextSelected(selected, i, count) == count;
                }
                Record(individual, "selección individual", "14 selecciones probadas sin cargar prefabs");
                int next = -1; bool sequential = true; string all = new string('1', count);
                for (int i = 0; i < count; i++) { next = EnemyAIValidationCoordinator.NextSelected(all, next, count); sequential &= next == i; }
                sequential &= EnemyAIValidationCoordinator.NextSelected(all, next, count) == count;
                Record(sequential, "selección completa y orden", "recorrido de las 14 entradas");
                Record(EnemyAIValidationCoordinator.ClassifyLegacy("PASS ok") == "PASS" && EnemyAIValidationCoordinator.ClassifyLegacy("FAILED INCONCLUSIVE") == "FAIL" && EnemyAIValidationCoordinator.ClassifyLegacy("") == "INCONCLUSIVE" && EnemyAIValidationCoordinator.ClassifyLegacy("NOT_RUN no aplicable") == "NOT_RUN", "clasificación", "PASS, FAIL, INCONCLUSIVE y NOT_RUN");
                bool rejectedReport = !EnemyAIValidationCoordinator.TryWriteReport("prueba", "Logs", out string writeError) && !string.IsNullOrEmpty(writeError);
                Record(rejectedReport, "error de escritura", "se rechaza escribir un informe sobre un directorio existente");
                FieldInfo indicesField = typeof(EnemyAIValidationCoordinator).GetField("LegacyPrefabIndices", BindingFlags.Static | BindingFlags.NonPublic);
                FieldInfo keysField = typeof(EnemyAIValidationCoordinator).GetField("LegacyResultKeys", BindingFlags.Static | BindingFlags.NonPublic);
                int[] indices = indicesField != null ? (int[])indicesField.GetValue(null) : null;
                string[] keys = keysField != null ? (string[])keysField.GetValue(null) : null;
                Type[] validators = { typeof(ForestArcherPlayModeValidator), typeof(ForestAssassinPlayModeValidator), typeof(ChampesPlayModeValidator), typeof(PlantPlayModeValidator) };
                int[] expectedIndices = { 13, 11, 2, 3 };
                bool legacy = indices != null && keys != null && indices.Length == validators.Length && keys.Length == validators.Length;
                if (legacy) for (int i = 0; i < validators.Length; i++) legacy &= indices[i] == expectedIndices[i] && !string.IsNullOrEmpty(keys[i]) && validators[i].GetMethod("Run", BindingFlags.Public | BindingFlags.Static) != null;
                Record(legacy, "conexión de validadores anteriores", "índices, claves y métodos Run comprobados; validadores no ejecutados");
                Record(!EnemyAIValidationCoordinator.TimedOut(10, 5, 5) && EnemyAIValidationCoordinator.TimedOut(10.01, 5, 5), "timeout", "frontera simulada del reloj");
                bool continued = false;
                try { throw new InvalidOperationException("excepción controlada"); } catch (InvalidOperationException) { continued = true; }
                Record(continued, "excepción y continuidad", "excepción controlada capturada");
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorApplication.isPlaying = true;
            }
            catch (Exception ex) { Record(false, "arranque", ex.ToString()); Finish(); }
        }

        private static void OnState(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Key + "running", false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                try
                {
                    baseline = new HashSet<EntityId>();
                    foreach (GameObject obj in EnemyAIValidationCoordinator.PersistentObjects()) baseline.Add(obj.GetEntityId());
                    baselineControl = new GameObject("Infrastructure self-test baseline"); UnityEngine.Object.DontDestroyOnLoad(baselineControl); baseline.Add(baselineControl.GetEntityId());
                    candidateControl = new GameObject("Infrastructure self-test new persistent"); UnityEngine.Object.DontDestroyOnLoad(candidateControl);
                    Record(EnemyAIValidationCoordinator.HasNewPersistent(baseline, EnemyAIValidationCoordinator.PersistentObjects()), "detección DontDestroyOnLoad", "se detectó el objeto temporal nuevo");
                    sceneControl = new GameObject("Infrastructure self-test scene root");
                    UnityEngine.Object.Destroy(candidateControl); UnityEngine.Object.Destroy(sceneControl);
                    createdFrame = Time.frameCount; waitStarted = EditorApplication.timeSinceStartup;
                    SessionState.SetInt(Key + "phase", 1);
                }
                catch (Exception ex) { Record(false, "montaje Play Mode", ex.ToString()); EditorApplication.isPlaying = false; }
            }
            else if (state == PlayModeStateChange.EnteredEditMode) Finish();
        }

        private static void Update()
        {
            if (SessionState.GetBool(Key + "integrated", false) && !EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling)
            {
                AdvanceIntegrated();
                return;
            }
            if (!SessionState.GetBool(Key + "running", false))
            {
                if (!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling && File.Exists(RequestPath))
                {
                    bool fresh = DateTime.UtcNow - File.GetLastWriteTimeUtc(RequestPath) < TimeSpan.FromMinutes(3);
                    File.Delete(RequestPath);
                    if (fresh) { try { Run(); } catch (Exception ex) { File.WriteAllText(ReportPath, "INCONCLUSIVE | inicio | " + ex); } }
                }
                return;
            }
            if (!EditorApplication.isPlaying || SessionState.GetInt(Key + "phase", 0) != 1) return;
            if (Time.frameCount > createdFrame && sceneControl == null && candidateControl == null)
            {
                Record(SceneManager.GetActiveScene().rootCount == 0, "limpieza de raíces", "raíz temporal destruida tras un frame");
                Record(baselineControl != null && !EnemyAIValidationCoordinator.HasNewPersistent(baseline, EnemyAIValidationCoordinator.PersistentObjects()), "aislamiento persistente", "control previo conservado; candidato temporal eliminado");
                if (baselineControl != null) UnityEngine.Object.Destroy(baselineControl);
                SessionState.SetInt(Key + "phase", 2);
                EditorApplication.isPlaying = false;
            }
            else if (EditorApplication.timeSinceStartup - waitStarted > 5d)
            { Record(false, "timeout de limpieza real", "los objetos temporales no se destruyeron"); EditorApplication.isPlaying = false; }
        }

        private static void Record(bool ok, string test, string evidence)
        {
            string report = SessionState.GetString(Key + "report", "ENEMY_AI_INFRASTRUCTURE_SELF_TEST");
            SessionState.SetString(Key + "report", report + "\n" + (ok ? "PASS" : "FAIL") + " | " + test + " | " + evidence + $" | {EditorApplication.timeSinceStartup - SessionState.GetFloat(Key + "started", 0):F2}s");
        }

        private static void Finish()
        {
            if (!SessionState.GetBool(Key + "running", false)) return;
            SessionState.SetBool(Key + "running", false);
            try
            {
                Scenes saved = JsonUtility.FromJson<Scenes>(SessionState.GetString(Key + "scenes", ""));
                if (saved == null || saved.setup == null) throw new InvalidOperationException("Falta la configuración original.");
                EditorSceneManager.RestoreSceneManagerSetup(saved.setup);
                SceneSetup[] actual = EditorSceneManager.GetSceneManagerSetup(); bool same = actual.Length == saved.setup.Length;
                if (same) for (int i = 0; i < actual.Length; i++) same &= actual[i].path == saved.setup[i].path && actual[i].isActive == saved.setup[i].isActive && actual[i].isLoaded == saved.setup[i].isLoaded;
                Record(same, "restauración de escenas y activa", "comparación con la configuración original");
            }
            catch (Exception ex) { Record(false, "restauración", ex.ToString()); }
            string report = SessionState.GetString(Key + "report", "INCONCLUSIVE | sin informe");
            if (SessionState.GetInt(Key + "phase", 0) != 2) report += "\nINCONCLUSIVE | Play Mode | salida antes de finalizar";
            SessionState.SetString(Key + "report", report);
            Directory.CreateDirectory("Logs"); File.WriteAllText(ReportPath, report);
            if (SessionState.GetInt(Key + "phase", 0) == 2)
            {
                SessionState.SetInt(Key + "integratedMode", 1); SessionState.SetBool(Key + "integratedLaunched", false);
                SessionState.SetBool(Key + "integrated", true);
            }
            else Debug.Log(report);
        }

        private static void AdvanceIntegrated()
        {
            int mode = SessionState.GetInt(Key + "integratedMode", 1);
            const string coordinator = "EchoAfterlight.EnemyAI.Coordinator.";
            if (!SessionState.GetBool(Key + "integratedLaunched", false))
            {
                SessionState.SetBool(Key + "integratedLaunched", true);
                try { EnemyAIValidationCoordinator.RunInfrastructureCases(mode, SessionState.GetInt(Key + "integratedIndex", 0)); }
                catch (Exception ex)
                {
                    Record(false, "inicio integrado " + mode, ex.ToString());
                    SessionState.SetBool(Key + "integrated", false); File.WriteAllText(ReportPath, SessionState.GetString(Key + "report", ""));
                }
                return;
            }
            string result = SessionState.GetString(coordinator + "selftestReport", "");
            if (string.IsNullOrEmpty(result)) return;
            bool restored = result.Contains("PASS | restauración de escenas");
            bool persisted = SessionState.GetBool(coordinator + "selftestPersisted", false) && File.Exists("Logs/EnemyAIInfrastructureCoordinator.log") && File.ReadAllText("Logs/EnemyAIInfrastructureCoordinator.log") == result;
            if (mode == 1)
            {
                bool pass = result.Contains("PASS | BasicEnemyAI / BasicEnemy | arranque") && result.Contains("FAIL | BasicEnemyMeleeAI / BasicEnemy_Melee | arranque") && result.Contains("excepción sintética") && result.Contains("timeout global de caso") && result.Contains("caso sintético 4");
                Record(pass && restored && persisted, "coordinador: fallos, excepción, timeout y continuidad", "cinco casos sintéticos, informe persistente y restauración real");
            }
            else if (mode == 2)
            {
                bool interrupted = result.Contains("ejecución interrumpida manualmente o por recarga") && result.Contains("NOT_RUN | BasicEnemyAI / BasicEnemy") && result.Contains("NOT_RUN | BasicEnemyMeleeAI / BasicEnemy_Melee");
                Record(interrupted && restored, "coordinador: interrupción y NOT_RUN", "salida de Play Mode durante el primer caso");
            }
            else if (mode == 3)
            {
                bool safe = SessionState.GetBool(coordinator + "selftestSafetyStop", false) && SessionState.GetBool(coordinator + "selftestPersistentCreated", false) && result.Contains("objeto DontDestroyOnLoad nuevo") && !result.Contains("caso sintético 1");
                Record(safe && restored, "coordinador: contaminación y parada segura", "se detectó el objeto de prueba y no se ejecutó el siguiente caso");
            }
            else if (mode == 4)
            {
                int selected = SessionState.GetInt(Key + "integratedIndex", 0);
                bool correct = restored && persisted && result.Contains("caso sintético " + selected + "\n");
                for (int i = 0; i < EnemyAIValidationCoordinator.Prefabs.Length; i++)
                    if (i != selected) correct &= result.Contains("NOT_RUN | " + EnemyAIValidationCoordinator.Prefabs[i].label);
                bool allIndividual = SessionState.GetBool(Key + "individualPass", true) && correct;
                SessionState.SetBool(Key + "individualPass", allIndividual);
                if (selected < EnemyAIValidationCoordinator.Prefabs.Length - 1)
                {
                    SessionState.SetInt(Key + "integratedIndex", selected + 1); SessionState.SetBool(Key + "integratedLaunched", false);
                    return;
                }
                Record(allIndividual, "coordinador: 14 selecciones individuales", "14 ejecuciones sintéticas independientes con exclusiones NOT_RUN y restauración");
            }
            else if (mode == 5)
            {
                bool all = restored && persisted;
                for (int i = 0; i < EnemyAIValidationCoordinator.Prefabs.Length; i++) all &= result.Contains("caso sintético " + i + "\n");
                Record(all, "coordinador: selección completa", "14 casos sintéticos secuenciales y limpieza entre ellos");
            }
            else
            {
                bool stopped = SessionState.GetBool(coordinator + "selftestSafetyStop", false) && result.Contains("número inesperado de escenas") && !result.Contains("caso sintético 1");
                Record(stopped && restored && persisted, "coordinador: escena adicional inesperada", "detención y restauración ante una escena temporal aditiva");
            }
            File.WriteAllText(ReportPath, SessionState.GetString(Key + "report", ""));
            if (mode < 6)
            {
                if (mode == 3) { SessionState.SetInt(Key + "integratedIndex", 0); SessionState.SetBool(Key + "individualPass", true); }
                SessionState.SetInt(Key + "integratedMode", mode + 1); SessionState.SetBool(Key + "integratedLaunched", false);
                return;
            }
            SessionState.SetBool(Key + "integrated", false);
            string report = SessionState.GetString(Key + "report", "") + "\nNOT_RUN | validadores anteriores | no ejecutados para evitar pruebas funcionales";
            File.WriteAllText(ReportPath, report); Debug.Log(report);
        }
    }
}
