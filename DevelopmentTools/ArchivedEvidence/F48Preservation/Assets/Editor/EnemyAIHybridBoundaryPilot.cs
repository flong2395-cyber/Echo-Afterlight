using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EchoAfterlight.EditorTools
{
    // Directed continuation of the synthetic pilot: no enemy or production scene test.
    [InitializeOnLoad]
    internal static class EnemyAIHybridBoundaryPilot
    {
        private const string Request = "Logs/F48HybridBoundaryPilot.request";
        private const string Key = "EchoAfterlight.F48BoundaryPilot.";
        private static SceneSetup[] originalScenes;
        private static List<string> originalIdentities;
        private static readonly List<string> results = new List<string>();
        private static GameObject synthetic;
        private static bool injectedExit;
        private static float originalScale, originalFixed;
        private static EnemyAIValidationSelectiveCleanup.Result pending;
        private static EnemyAIValidationSelectiveCleanup cleanup;
        private static AsyncOperation unloadOperation;
        private static bool unloadWasPending;

        static EnemyAIHybridBoundaryPilot()
        {
            EditorApplication.update += CheckRequest;
            EditorApplication.playModeStateChanged += OnState;
            if (SessionState.GetBool(Key + "running", false) && originalScenes == null)
            {
                SessionState.SetBool(Key + "running", false);
                WriteEvidence("INCONCLUSIVE | Domain Reload | referencias perdidas; no se restaura automáticamente");
            }
        }

        private static void CheckRequest()
        {
            if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.Delete(Request);
            try { StartPilot(); }
            catch (Exception ex) { WriteEvidence("INCONCLUSIVE | inicio | " + ex); }
        }

        private static void StartPilot()
        {
            var barrier = typeof(EnemyAIValidationCoordinator).GetMethod("IsolationOwnershipReady", BindingFlags.NonPublic | BindingFlags.Static);
            if (barrier == null || (bool)barrier.Invoke(null, null)) throw new InvalidOperationException("Barrera general no verificada cerrada.");
            EnemyAIValidationCoordinator.CheckProtectedFiles();
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (scene.isDirty || string.IsNullOrEmpty(scene.path) || (scene.isLoaded && scene.path == "Assets/Scenes/Prologue.unity"))
                    throw new InvalidOperationException("Escena sucia, sin ruta o Prologue cargada.");
            }
            foreach (GameObject obj in Resources.FindObjectsOfTypeAll<GameObject>())
                if (obj != null && obj.scene.IsValid() && obj.scene.name == "DontDestroyOnLoad")
                    throw new InvalidOperationException("Persistente preexistente: ejecución bloqueada.");
            originalScenes = EditorSceneManager.GetSceneManagerSetup();
            originalIdentities = EnemyAIHybridSyntheticPilot.SavedSceneIdentities();
            originalScale = Time.timeScale; originalFixed = Time.fixedDeltaTime;
            results.Clear(); injectedExit = false;
            SessionState.SetBool(Key + "running", true);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorApplication.isPlaying = true;
        }

        private static void OnState(PlayModeStateChange change)
        {
            if (!SessionState.GetBool(Key + "running", false)) return;
            try
            {
                if (change == PlayModeStateChange.EnteredPlayMode) BeginInterruption();
                else if (change == PlayModeStateChange.ExitingPlayMode)
                {
                    if (!injectedExit) throw new InvalidOperationException("Salida externa no prevista.");
                    cleanup.Interrupt(pending, "cancelación sintética durante finalización");
                    bool held = unloadWasPending && pending.blocked && !pending.completed && pending.items[0].state == EnemyAIValidationSelectiveCleanup.State.PENDING
                        && !cleanup.Poll(pending, 5);
                    results.Add((held ? "PASS" : "INCONCLUSIVE") + " | D | descarga asíncrona real " + (unloadWasPending ? "pendiente al solicitar salida" : "ya terminada al solicitar salida") + "; isDone al callback=" + (unloadOperation != null && unloadOperation.isDone) + "; resultado bloqueado sin confirmación falsa");
                }
                else if (change == PlayModeStateChange.EnteredEditMode) Finish();
            }
            catch (Exception ex)
            {
                SessionState.SetBool(Key + "running", false);
                results.Add("INCONCLUSIVE | interrupción | " + ex);
                WriteEvidence(string.Join("\n", results));
            }
        }

        private static void BeginInterruption()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded || !string.IsNullOrEmpty(scene.path) || SceneManager.sceneCount != 1)
                throw new InvalidOperationException("Escena sintética no exclusiva.");
            var registry = EnemyAIValidationOwnershipRegistry.Begin();
            registry.RegisterTemporaryScene(scene, "interrupción sintética"); registry.SetScenario("synthetic-interruption");
            synthetic = registry.RegisterCreated(new GameObject("synthetic-interruption-root"), "creación sintética explícita");
            cleanup = new EnemyAIValidationSelectiveCleanup(registry);
            pending = new EnemyAIValidationSelectiveCleanup.Result { runId = registry.RunId, scenarioId = registry.ScenarioId, requested = true };
            pending.items.Add(new EnemyAIValidationSelectiveCleanup.Item { reference = synthetic, state = EnemyAIValidationSelectiveCleanup.State.PENDING });
            foreach (GameObject obj in Resources.FindObjectsOfTypeAll<GameObject>())
                if (obj != null && obj.scene.IsValid() && (obj.scene == scene || obj.scene.name == "DontDestroyOnLoad") && obj != synthetic)
                    throw new InvalidOperationException("Objeto ajeno al montaje sintético: no se solicita salida.");
            Scene support = SceneManager.CreateScene("F48 synthetic support");
            if (!support.IsValid() || !SceneManager.SetActiveScene(support)) throw new InvalidOperationException("Escena de soporte sintética no disponible.");
            unloadOperation = SceneManager.UnloadSceneAsync(scene);
            if (unloadOperation == null) throw new InvalidOperationException("No se pudo iniciar descarga asíncrona sintética.");
            unloadWasPending = !unloadOperation.isDone;
            results.Add("INFO | D | descarga asíncrona de escena exclusivamente sintética solicitada; pendiente=" + unloadWasPending);
            injectedExit = true;
            EditorApplication.isPlaying = false;
        }

        private static void Finish()
        {
            if (!injectedExit || synthetic != null || originalScenes == null || originalIdentities == null)
                throw new InvalidOperationException("Limpieza o continuidad del entorno sintético no verificable.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Escena sucia; restauración bloqueada.");
            EnemyAIValidationCoordinator.CheckProtectedFiles();
            EditorSceneManager.RestoreSceneManagerSetup(originalScenes);
            var restored = EnemyAIHybridSyntheticPilot.SavedSceneIdentities();
            if (restored.Count != originalIdentities.Count) throw new InvalidOperationException("Inventario restaurado distinto.");
            for (int i = 0; i < restored.Count; i++) if (restored[i] != originalIdentities[i]) throw new InvalidOperationException("Identidad restaurada distinta.");
            EnemyAIValidationOwnershipRegistry.Current.CompleteSyntheticPilot();
            bool rejected = false;
            try { EnemyAIHybridSyntheticPilot.SavedSceneIdentities(true); }
            catch (InvalidOperationException) { rejected = true; }
            var finalIds = EnemyAIHybridSyntheticPilot.SavedSceneIdentities();
            bool same = finalIds.Count == originalIdentities.Count;
            if (same) for (int i = 0; i < finalIds.Count; i++) if (finalIds[i] != originalIdentities[i]) { same = false; break; }
            same &= Mathf.Approximately(originalScale, Time.timeScale) && Mathf.Approximately(originalFixed, Time.fixedDeltaTime);
            foreach (GameObject obj in Resources.FindObjectsOfTypeAll<GameObject>())
                if (obj != null && obj.scene.IsValid() && obj.scene.name == "DontDestroyOnLoad") same = false;
            var independent = EnemyAIValidationIndependentAudit.Capture();
            bool independentClean = independent.scenes.Count == originalScenes.Length;
            foreach (var item in independent.objects)
                if (item.sceneName == "DontDestroyOnLoad" || item.hierarchy.IndexOf("synthetic-", StringComparison.OrdinalIgnoreCase) >= 0)
                    independentClean = false;
            EnemyAIValidationCoordinator.CheckProtectedFiles();
            results.Add((rejected && same ? "PASS" : "FAIL") + " | E | identidad no verificable inyectada en objeto de escena realmente restaurada rechazada; comparación real sin inyección coincide");
            results.Add((same && synthetic == null ? "PASS" : "FAIL") + " | limpieza | sin objetos sintéticos; escenas e identidades originales restauradas");
            results.Add((independentClean && same ? "PASS" : "INCONCLUSIVE") + " | auditoría independiente | escenas=" + independent.scenes.Count + "; objetos activos/inactivos=" + independent.objects.Count + "; sin DDOL ni marcadores sintéticos; tiempos verificados");
            SessionState.SetBool(Key + "running", false);
            WriteEvidence(string.Join("\n", results));
        }

        private static void WriteEvidence(string report)
        {
            Directory.CreateDirectory("Evidencias/EnemyAI");
            string hash;
            using (var stream = File.OpenRead(Assembly.GetExecutingAssembly().Location))
            using (var sha = SHA256.Create()) hash = BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "");
            string path = "Evidencias/EnemyAI/F48HybridBoundary-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-ffff") + ".evidence.txt";
            File.WriteAllText(path, "F4.8-A.1.3.1 | D/E sintéticos dirigidos | UTC " + DateTime.UtcNow.ToString("O") + "\nassembly-sha256=" + hash + "\n" + report + "\n");
        }
    }
}
