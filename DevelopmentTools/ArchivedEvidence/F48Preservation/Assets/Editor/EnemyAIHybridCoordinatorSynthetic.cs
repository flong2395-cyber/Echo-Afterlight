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
    // Explicit synthetic-only driver for coordinator routes; never starts enemy validators.
    [InitializeOnLoad]
    internal static class EnemyAIHybridCoordinatorSynthetic
    {
        private const string Request = "Logs/F48CoordinatorSynthetic.request";
        private const string Key = "EchoAfterlight.F48CoordinatorSynthetic.";
        private const string Coordinator = "EchoAfterlight.EnemyAI.Coordinator.";
        private const string ReviewRequest = "Logs/F48SyntheticReview.request";
        private static readonly List<string> evidence = new List<string>();
        private static double started;
        private static bool waiting;
        private static bool holdExitRequested;
        private static double editReviewStarted;
        private static SceneSetup[] beforeScenes;
        private static EnemyAIValidationIndependentAudit.Snapshot beforeAudit;

        static EnemyAIHybridCoordinatorSynthetic() { EditorApplication.update += Tick; }

        private static void Tick()
        {
            if (File.Exists(ReviewRequest) && !EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling)
            {
                File.Delete(ReviewRequest);
                try { ReviewSyntheticInterruption(); }
                catch (Exception ex) { evidence.Clear(); evidence.Add("INCONCLUSIVE | revisión independiente | " + ex); End(17); }
                return;
            }
            if (!SessionState.GetBool(Key + "running", false))
            {
                if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode) return;
                string requested = File.ReadAllText(Request).Trim();
                File.Delete(Request);
                evidence.Clear();
                evidence.Add("INFO | opciones Play Mode | enabled=" + EditorSettings.enterPlayModeOptionsEnabled + " | flags=" + EditorSettings.enterPlayModeOptions);
                SessionState.SetInt(Key + "mode", requested == "directed-bug" ? 26 : requested == "mode25" ? 25 : requested == "modes21-25" ? 21 : requested == "modes18-20" ? 18 : requested == "mode17" ? 17 : requested == "mode16" ? 16 : requested == "modes15-16" ? 15 : 12); SessionState.SetBool(Key + "running", true); waiting = false;
            }
            int mode = SessionState.GetInt(Key + "mode", 12);
            if (!waiting)
            {
                try { waiting = true; holdExitRequested = false; editReviewStarted = 0; started = EditorApplication.timeSinceStartup; beforeScenes = EditorSceneManager.GetSceneManagerSetup(); beforeAudit = EnemyAIValidationIndependentAudit.Capture(); if (mode == 26) EnemyAIValidationCoordinator.RunDirectedBugCase(); else EnemyAIValidationCoordinator.RunCoordinatorSyntheticCase(mode); }
                catch (Exception ex) { evidence.Add("INCONCLUSIVE | caso " + mode + " | inicio: " + ex); End(mode + 1); }
                return;
            }
            if ((mode == 15 || mode == 16) && SessionState.GetBool(Coordinator + "safetyStop", false))
            {
                try
                {
                    if (mode == 15 && EditorApplication.isPlaying && !holdExitRequested)
                    { holdExitRequested = true; EnemyAIValidationCoordinator.ExitExpectedSyntheticHold(); return; }
                    if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                    // Allow Unity's delayed teardown to settle; this is not a cleanup PASS.
                    if (editReviewStarted == 0) { editReviewStarted = EditorApplication.timeSinceStartup; return; }
                    if (EditorApplication.timeSinceStartup - editReviewStarted < 0.5d) return;
                    bool ok = FinishExpectedHold(mode);
                    if (!ok) { End(mode + 1); return; }
                    if (mode == 16) { End(17); return; }
                    SessionState.SetInt(Key + "mode", mode + 1); waiting = false; return;
                }
                catch (Exception ex) { evidence.Add("INCONCLUSIVE | caso " + mode + " | revisión: " + ex); End(mode + 1); return; }
            }
            string report = SessionState.GetString(Coordinator + "selftestReport", "");
            if (mode == 26 && SessionState.GetBool(Coordinator + "safetyStop", false))
            {
                evidence.Add("INCONCLUSIVE | BugCrawler | aislamiento bloqueado; no se fuerza salida ni restauración\n" + SessionState.GetString(Coordinator + "partial", ""));
                End(27); return;
            }
            if (mode == 26 && !string.IsNullOrEmpty(report) && !EditorApplication.isPlayingOrWillChangePlaymode)
            {
                bool ok = report.Contains("INFO | ResumeBugCase real") && report.Contains("PASS | auditoría independiente final") && !report.Contains("INCONCLUSIVE") && !report.Contains("FAIL |");
                evidence.Add((ok ? "PASS" : "INCONCLUSIVE") + " | BugCrawler real | informe completo:\n" + report); End(27); return;
            }
            if (!string.IsNullOrEmpty(report) && !EditorApplication.isPlayingOrWillChangePlaymode)
            {
                string checkpointConsumer = mode == 21 ? "BUG" : mode == 22 ? "FLY" : mode == 23 ? "RANGED" : mode == 24 ? "TURRET" : "NEXT";
                bool ok = (mode >= 21 ? report.Contains("PASS | checkpoint consumidor " + checkpointConsumer + " |") && report.Contains("PASS | auditoría independiente del checkpoint")
                    : report.Contains((mode >= 18 ? "PASS | coordinador playmode " : mode == 17 ? "PASS | coordinador fixture " : "PASS | coordinador limpieza ") + mode + " |"))
                    && (mode != 25 || report.Contains("PASS | checkpoint inválido y duplicado | bloqueo=True; duplicado=True"))
                    && report.Contains("PASS | auditoría independiente final") && !report.Contains("INCONCLUSIVE") && !report.Contains("FAIL |");
                evidence.Add((ok ? "PASS" : "INCONCLUSIVE") + " | caso " + mode + " | informe completo:\n" + report);
                if (!ok) { End(mode + 1); return; }
                if (mode == 16 || mode == 17 || mode == 20 || mode == 25) { End(mode + 1); return; }
                SessionState.SetInt(Key + "mode", mode + 1); waiting = false;
            }
            else if (EditorApplication.timeSinceStartup - started > (mode == 26 ? 600 : 60))
            {
                evidence.Add("INCONCLUSIVE | caso " + mode + " | timeout; no se fuerza salida ni restauración"); End(mode + 1);
            }
        }

        private static bool FinishExpectedHold(int mode)
        {
            string partial = SessionState.GetString(Coordinator + "partial", "");
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                bool knownEmptySynthetic = mode == 16 && scene.rootCount == 0 && string.IsNullOrEmpty(scene.path)
                    && scene.handle.GetRawData().ToString() == SessionState.GetString(Coordinator + "syntheticEditSceneHandle", "");
                if ((!knownEmptySynthetic && scene.isDirty) || scene.rootCount != 0 || !string.IsNullOrEmpty(scene.path))
                    throw new InvalidOperationException("Escena temporal no verificable; restauración bloqueada: dirty=" + scene.isDirty
                        + "; roots=" + scene.rootCount + "; path=" + scene.path + "; handle=" + scene.handle.GetRawData()
                        + "; expected=" + SessionState.GetString(Coordinator + "syntheticEditSceneHandle", ""));
            }
            foreach (GameObject obj in Resources.FindObjectsOfTypeAll<GameObject>())
                if (obj != null && obj.scene.IsValid() && obj.scene.name == "DontDestroyOnLoad")
                    throw new InvalidOperationException("Persistente detectado; restauración bloqueada.");
            EnemyAIValidationCoordinator.CheckProtectedFiles();
            if (beforeScenes == null || beforeAudit == null) throw new InvalidOperationException("Inventario previo perdido.");
            EditorSceneManager.RestoreSceneManagerSetup(beforeScenes);
            var audit = EnemyAIValidationIndependentAudit.Compare(beforeAudit, EnemyAIValidationIndependentAudit.Capture());
            EnemyAIValidationCoordinator.CheckProtectedFiles();
            if (!audit.Satisfactory) throw new InvalidOperationException("Auditoría independiente: " + string.Join(" | ", audit.differences));
            bool expected = partial.Contains("NOT_RUN | escenarios pendientes") && (mode == 15
                ? partial.Contains("propiedad protegida o ambigua")
                : partial.Contains("interrupción real sintética | descarga pendiente=True") && partial.Contains("interrupción limpieza"));
            EnemyAIValidationOwnershipRegistry.ReleaseReviewedSyntheticRun();
            SessionState.SetBool(Coordinator + "safetyStop", false);
            SessionState.SetInt(Coordinator + "selftestMode", 0);
            evidence.Add((expected ? "PASS" : "INCONCLUSIVE") + " | caso " + mode + " | bloqueo e interrupción verificados; auditoría independiente posterior PASS\n" + partial);
            return expected;
        }

        private static void ReviewSyntheticInterruption()
        {
            int priorMode = SessionState.GetInt(Coordinator + "selftestMode", 0);
            if (priorMode < 12 || priorMode > 16 || !SessionState.GetBool(Coordinator + "safetyStop", false))
                throw new InvalidOperationException("No hay una interrupción sintética identificada.");
            EnemyAIValidationCoordinator.CheckProtectedFiles();
            Scene active = SceneManager.GetActiveScene();
            if (SceneManager.sceneCount != 1 || active.path != "Assets/Scenes/Boot.unity" || active.isDirty || active.rootCount != 3)
                throw new InvalidOperationException("Escena original no acreditada; revisión bloqueada.");
            var roots = new HashSet<string>(StringComparer.Ordinal);
            foreach (GameObject root in active.GetRootGameObjects()) roots.Add(root.name);
            if (!roots.SetEquals(new[] { "Main Camera", "Global Light 2D", "Game Bootstrap" }))
                throw new InvalidOperationException("Raíces originales distintas.");
            var inventory = EnemyAIValidationIndependentAudit.Capture();
            foreach (var item in inventory.objects)
                if (item.sceneName == "DontDestroyOnLoad" || item.scenePath != active.path || item.hierarchy.Contains("synthetic"))
                    throw new InvalidOperationException("Objeto temporal, persistente o ambiguo detectado.");
            EnemyAIHybridSyntheticPilot.SavedSceneIdentities();
            EnemyAIValidationOwnershipRegistry.ReleaseReviewedSyntheticRun();
            SessionState.SetBool(Coordinator + "safetyStop", false);
            SessionState.SetInt(Coordinator + "selftestMode", 0);
            evidence.Clear(); evidence.Add("PASS | revisión independiente posterior | Boot activa sin cambios, tres raíces esperadas, sin DDOL ni sintéticos, identidades y hashes protegidos verificados; bloqueo sintético liberado");
            End(17);
        }

        private static void End(int firstNotRun)
        {
            int current = SessionState.GetInt(Key + "mode", 12);
            int last = current >= 21 ? 25 : current >= 18 ? 20 : 16;
            for (int i = firstNotRun; i <= last; i++) evidence.Add("NOT_RUN | caso " + i + " | detención por aislamiento o error previo");
            SessionState.SetBool(Key + "running", false); waiting = false;
            Directory.CreateDirectory("Evidencias/EnemyAI");
            string hash;
            using (var stream = File.OpenRead(Assembly.GetExecutingAssembly().Location))
            using (var sha = SHA256.Create()) hash = BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "");
            string path = "Evidencias/EnemyAI/F48CoordinatorSynthetic-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-ffff") + ".evidence.txt";
            File.WriteAllText(path, "F4.8-A.1.3.2 | coordinador sintético | UTC " + DateTime.UtcNow.ToString("O") + "\nassembly-sha256=" + hash + "\n" + string.Join("\n", evidence) + "\n");
        }
    }
}
