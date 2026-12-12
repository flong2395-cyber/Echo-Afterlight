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
    // Explicit, synthetic-only pilot. It never invokes the enemy validation coordinator.
    [InitializeOnLoad]
    internal static class EnemyAIHybridSyntheticPilot
    {
        private const string Request = "Logs/F48HybridSyntheticPilot.request";
        private const string Key = "EchoAfterlight.F48SyntheticPilot.";
        private static SceneSetup[] originalScenes;
        private static List<string> originalIdentities;
        private static readonly List<string> results = new List<string>();
        private static readonly List<GameObject> synthetic = new List<GameObject>();
        private static float originalScale, originalFixed;
        private static bool expectedExit;

        static EnemyAIHybridSyntheticPilot()
        {
            EditorApplication.update += CheckRequest;
            EditorApplication.playModeStateChanged += OnState;
            if (SessionState.GetBool(Key + "running", false) && originalScenes == null)
            {
                SessionState.SetBool(Key + "running", false);
                WriteEvidence("INCONCLUSIVE | recarga de dominio | referencias del piloto perdidas; requiere revisión, sin restauración automática");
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
            if (SessionState.GetBool(Key + "running", false)) throw new InvalidOperationException("Piloto ya activo.");
            var barrier = typeof(EnemyAIValidationCoordinator).GetMethod("IsolationOwnershipReady", BindingFlags.NonPublic | BindingFlags.Static);
            if (barrier == null || (bool)barrier.Invoke(null, null)) throw new InvalidOperationException("Barrera general no verificada cerrada.");
            EnemyAIValidationCoordinator.CheckProtectedFiles();
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (scene.isDirty || string.IsNullOrEmpty(scene.path) || (scene.isLoaded && scene.path == "Assets/Scenes/Prologue.unity"))
                    throw new InvalidOperationException("Escena sucia, sin ruta o Prologue cargada; piloto bloqueado.");
            }
            foreach (GameObject obj in Resources.FindObjectsOfTypeAll<GameObject>())
                if (obj != null && obj.scene.IsValid() && obj.scene.name == "DontDestroyOnLoad")
                    throw new InvalidOperationException("Persistente preexistente: piloto bloqueado para no afectarlo.");
            originalScenes = EditorSceneManager.GetSceneManagerSetup();
            originalIdentities = SavedSceneIdentities();
            originalScale = Time.timeScale; originalFixed = Time.fixedDeltaTime;
            results.Clear(); synthetic.Clear(); expectedExit = false;
            results.Add("INFO | inicio | barrera general cerrada; escenarios originales sin guardar");
            SessionState.SetBool(Key + "running", true);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorApplication.isPlaying = true;
        }

        internal static List<string> SavedSceneIdentities(bool injectUnverifiable = false)
        {
            var ids = new List<string>();
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                ids.Add("scene|" + scene.path + "|loaded=" + scene.isLoaded + "|active=" + (scene == SceneManager.GetActiveScene()));
                if (!scene.isLoaded) continue;
                foreach (GameObject root in scene.GetRootGameObjects())
                    foreach (Transform transform in root.GetComponentsInChildren<Transform>(true))
                    {
                        GameObject obj = transform.gameObject;
                        AddIdentity(ids, obj, "gameobject|active=" + obj.activeSelf, ref injectUnverifiable);
                        foreach (Component component in obj.GetComponents<Component>())
                        {
                            if (component == null) throw new InvalidOperationException("Componente sin identidad verificable.");
                            string enabled = component is Behaviour b ? b.enabled.ToString() : component is Collider2D c ? c.enabled.ToString() : "N/A";
                            AddIdentity(ids, component, component.GetType().FullName + "|enabled=" + enabled, ref injectUnverifiable);
                        }
                    }
            }
            ids.Sort(StringComparer.Ordinal);
            return ids;
        }

        private static void AddIdentity(List<string> ids, UnityEngine.Object obj, string state, ref bool injectUnverifiable)
        {
            GameObject owner = obj as GameObject;
            if (owner == null && obj is Component component) owner = component.gameObject;
            string sceneGuid = owner == null || string.IsNullOrEmpty(owner.scene.path) ? "" : AssetDatabase.AssetPathToGUID(owner.scene.path);
            string id = GlobalObjectId.GetGlobalObjectIdSlow(obj).ToString();
            if (injectUnverifiable) { id = "GlobalObjectId_V1-0-00000000000000000000000000000000-0-0"; injectUnverifiable = false; }
            if (string.IsNullOrEmpty(sceneGuid) || !id.StartsWith("GlobalObjectId_V1-2-" + sceneGuid + "-", StringComparison.Ordinal))
                throw new InvalidOperationException("Identidad de escena no verificable: " + id);
            ids.Add(id + "|" + state);
        }

        private static GameObject Make(string name, bool active = true)
        {
            var obj = new GameObject(name); synthetic.Add(obj);
            obj.SetActive(active); return obj;
        }

        private static void OnState(PlayModeStateChange change)
        {
            if (!SessionState.GetBool(Key + "running", false)) return;
            try
            {
                if (change == PlayModeStateChange.EnteredPlayMode) RunSynthetic();
                else if (change == PlayModeStateChange.ExitingPlayMode && !expectedExit)
                    throw new InvalidOperationException("Salida no prevista; limpieza no acreditada.");
                else if (change == PlayModeStateChange.EnteredEditMode) Finish();
            }
            catch (Exception ex)
            {
                SessionState.SetBool(Key + "running", false);
                results.Add("INCONCLUSIVE | interrupción | " + ex);
                WriteEvidence(string.Join("\n", results));
            }
        }

        private static void RunSynthetic()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded || !string.IsNullOrEmpty(scene.path) || SceneManager.sceneCount != 1)
                throw new InvalidOperationException("Escena sintética no exclusiva.");
            var protectedSynthetic = Make("synthetic-preexisting");
            var registry = EnemyAIValidationOwnershipRegistry.Begin();
            registry.RegisterTemporaryScene(scene, "piloto sintético"); registry.SetScenario("synthetic-pilot");
            var source = registry.RegisterCreated(Make("synthetic-source"), "creación explícita sintética");
            var active = registry.RegisterCreated(Make("synthetic-active"), "creación explícita sintética"); active.transform.SetParent(source.transform);
            var inactive = registry.RegisterCreated(Make("synthetic-inactive", false), "creación explícita sintética"); inactive.transform.SetParent(source.transform);
            active.AddComponent<BoxCollider2D>(); inactive.AddComponent<BoxCollider2D>().enabled = false;
            GameObject clone = UnityEngine.Object.Instantiate(source);
            foreach (Transform t in clone.GetComponentsInChildren<Transform>(true)) synthetic.Add(t.gameObject);
            registry.RegisterSyntheticClone(source, clone);
            var cloneChildren = clone.GetComponentsInChildren<Transform>(true);
            bool derived = cloneChildren.Length == 3 && registry.FindRegistered(cloneChildren[1].gameObject).ownership == EnemyAIValidationOwnershipRegistry.Ownership.DERIVED_OWNERSHIP_CONFIRMED
                && registry.FindRegistered(cloneChildren[2].gameObject).ownership == EnemyAIValidationOwnershipRegistry.Ownership.DERIVED_OWNERSHIP_CONFIRMED
                && !cloneChildren[2].gameObject.activeSelf && !cloneChildren[2].GetComponent<BoxCollider2D>().enabled;
            results.Add((derived ? "PASS" : "FAIL") + " | propiedad | clon sintético activo/inactivo y componente deshabilitado");
            var cleanup = new EnemyAIValidationSelectiveCleanup(registry);
            GameObject ambiguous = Make("synthetic-ambiguous"); registry.ObserveUnknown(ambiguous, "negativa controlada");
            var a = cleanup.RequestOne(ambiguous);
            results.Add((a.blocked ? "PASS" : "FAIL") + " | A | objeto ambiguo bloqueado");
            protectedSynthetic.transform.SetParent(source.transform);
            var bResult = cleanup.RequestOne(source);
            results.Add((bResult.blocked ? "PASS" : "FAIL") + " | B | descendiente preexistente sintético bloqueado");
            protectedSynthetic.transform.SetParent(null);
            var before = EnemyAIValidationIndependentAudit.Capture();
            GameObject residual = Make("synthetic-inactive-unregistered", false);
            residual.AddComponent<BoxCollider2D>().enabled = false;
            var c = EnemyAIValidationIndependentAudit.Compare(before, EnemyAIValidationIndependentAudit.Capture());
            bool foundResidual = c.differences.Exists(x => x.Contains("synthetic-inactive-unregistered"));
            results.Add((foundResidual ? "PASS" : "FAIL") + " | C | residual inactivo detectado");
            registry.ObserveUnknown(residual, "negativa controlada");
            var interrupted = new EnemyAIValidationSelectiveCleanup.Result { runId = registry.RunId, scenarioId = "synthetic-interruption", requested = true };
            interrupted.items.Add(new EnemyAIValidationSelectiveCleanup.Item { state = EnemyAIValidationSelectiveCleanup.State.PENDING });
            cleanup.Interrupt(interrupted, "interrupción sintética");
            results.Add((interrupted.blocked && !interrupted.completed && interrupted.items[0].state == EnemyAIValidationSelectiveCleanup.State.PENDING ? "INCONCLUSIVE" : "FAIL") + " | D | interrupción simulada conserva pendiente; no se interrumpió finalización real");
            var e = EnemyAIValidationIndependentAudit.Compare(before, null);
            results.Add((!e.Satisfactory ? "INCONCLUSIVE" : "FAIL") + " | E | inventario ausente simulado bloqueado; identidad real no verificable tras restauración no inducida");
            registry.Refresh();
            foreach (GameObject obj in Resources.FindObjectsOfTypeAll<GameObject>())
                if (obj != null && obj.scene.IsValid() && (obj.scene == scene || obj.scene.name == "DontDestroyOnLoad") && !synthetic.Contains(obj))
                    throw new InvalidOperationException("Objeto ajeno al montaje sintético: no se solicita salida automática.");
            results.Add("INFO | finalización | objetos sintéticos vivos=" + synthetic.Count + "; salida controlada de Play Mode solicitada");
            expectedExit = true; EditorApplication.isPlaying = false;
        }

        private static void Finish()
        {
            if (!expectedExit || originalScenes == null || originalIdentities == null) throw new InvalidOperationException("Continuidad del piloto no demostrada.");
            foreach (GameObject obj in synthetic) if (obj != null) throw new InvalidOperationException("Objeto sintético permanece vivo tras salida.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Escena sucia; restauración bloqueada.");
            EnemyAIValidationCoordinator.CheckProtectedFiles();
            EditorSceneManager.RestoreSceneManagerSetup(originalScenes);
            var finalIds = SavedSceneIdentities();
            bool same = originalIdentities.Count == finalIds.Count;
            if (same) for (int i = 0; i < finalIds.Count; i++) if (originalIdentities[i] != finalIds[i]) { same = false; break; }
            if (!same || !Mathf.Approximately(originalScale, Time.timeScale) || !Mathf.Approximately(originalFixed, Time.fixedDeltaTime))
                throw new InvalidOperationException("Identidades o tiempos restaurados no coinciden.");
            EnemyAIValidationCoordinator.CheckProtectedFiles();
            foreach (GameObject obj in Resources.FindObjectsOfTypeAll<GameObject>())
                if (obj != null && obj.scene.IsValid() && obj.scene.name == "DontDestroyOnLoad") throw new InvalidOperationException("Persistente residual no verificable.");
            EnemyAIValidationOwnershipRegistry.Current.CompleteSyntheticPilot();
            results.Add("PASS | positivo | objetos vivos eliminados por salida controlada; identidades GlobalObjectId y escenas restauradas; sin persistentes; hashes protegidos conformes");
            SessionState.SetBool(Key + "running", false);
            WriteEvidence(string.Join("\n", results));
        }

        private static void WriteEvidence(string report)
        {
            Directory.CreateDirectory("Evidencias/EnemyAI");
            string assemblyHash;
            using (var stream = File.OpenRead(Assembly.GetExecutingAssembly().Location))
            using (var sha = SHA256.Create()) assemblyHash = BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "");
            string path = "Evidencias/EnemyAI/F48HybridPilot-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-ffff") + ".evidence.txt";
            File.WriteAllText(path, "F4.8-A.1.3.1 | piloto exclusivamente sintético | UTC " + DateTime.UtcNow.ToString("O") + "\nassembly-sha256=" + assemblyHash + "\n" + report + "\n");
        }
    }
}
