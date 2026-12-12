using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EchoAfterlight.EditorTools
{
    // Editor-only evidence registry. It never cleans, moves, saves or changes objects.
    internal sealed class EnemyAIValidationOwnershipRegistry
    {
        internal enum Ownership { PREEXISTING, VALIDATOR_OWNED, DERIVED_OWNERSHIP_CONFIRMED, AMBIGUOUS_ORIGIN }

        internal sealed class Record
        {
            internal string runId, scenarioId, recordId, mechanism, evidence;
            internal Ownership ownership;
            internal GameObject reference;
            internal EntityId observedInstanceId, rootInstanceId;
            internal ulong sceneHandle;
            internal string scenePath, sceneName, hierarchy;
            internal bool activeSelf, activeInHierarchy, destroyedObserved;
            internal readonly List<string> components = new List<string>();
        }

        internal sealed class SceneRecord
        {
            internal string runId, scenarioId, name, path, mechanism;
            internal ulong handle;
        }

        private readonly List<Record> records = new List<Record>();
        private readonly List<SceneRecord> scenes = new List<SceneRecord>();
        internal IReadOnlyList<Record> Records => records;
        internal IReadOnlyList<SceneRecord> Scenes => scenes;
        internal string RunId { get; }
        internal string ScenarioId { get; private set; }
        internal bool ContinuityLost { get; private set; }
        private const string SessionRunKey = "EchoAfterlight.EnemyAI.Ownership.Run";
        private const string SessionScenarioKey = "EchoAfterlight.EnemyAI.Ownership.Scenario";
        private const string SessionPhaseKey = "EchoAfterlight.EnemyAI.Ownership.Phase";
        private const string SessionInterruptedKey = "EchoAfterlight.EnemyAI.Ownership.Interrupted";
        private const string SessionReviewKey = "EchoAfterlight.EnemyAI.Ownership.ReviewRequired";
        private const string SessionDiagnosticKey = "EchoAfterlight.EnemyAI.Ownership.Diagnostic";
        private static EnemyAIValidationOwnershipRegistry current;

        internal static EnemyAIValidationOwnershipRegistry Begin()
        {
            if (current != null || ReviewRequired || !string.IsNullOrEmpty(SessionState.GetString(SessionRunKey, "")))
                throw new InvalidOperationException("Registro de propiedad existente o continuidad no demostrada.");
            current = new EnemyAIValidationOwnershipRegistry();
            SessionState.SetString(SessionRunKey, current.RunId);
            SessionState.SetString(SessionScenarioKey, current.ScenarioId);
            SessionState.SetString(SessionPhaseKey, "PREFLIGHT");
            SessionState.SetBool(SessionInterruptedKey, false);
            SessionState.SetBool(SessionReviewKey, false);
            current.InventoryInitial();
            return current;
        }

        private EnemyAIValidationOwnershipRegistry()
        {
            RunId = Guid.NewGuid().ToString("N");
            ScenarioId = "preflight";
        }

        // A missing managed registry while SessionState retains a run means domain reload.
        internal static EnemyAIValidationOwnershipRegistry Current
        {
            get
            {
                if (current == null && !string.IsNullOrEmpty(SessionState.GetString(SessionRunKey, "")))
                    throw new InvalidOperationException("Registro de propiedad perdido tras recarga; aislamiento no demostrado.");
                return current ?? throw new InvalidOperationException("No existe registro de propiedad para la ejecución.");
            }
        }

        internal void SetScenario(string scenarioId)
        {
            EnsureContinuity();
            if (string.IsNullOrEmpty(scenarioId)) throw new ArgumentException("Escenario sin identificador.");
            ScenarioId = scenarioId;
            SessionState.SetString(SessionScenarioKey, scenarioId);
        }

        internal void SetPhase(string phase)
        {
            EnsureContinuity();
            SessionState.SetString(SessionPhaseKey, phase);
        }

        internal static bool HasLostContinuity()
        {
            string run = SessionState.GetString(SessionRunKey, "");
            return current == null ? !string.IsNullOrEmpty(run) : run != current.RunId;
        }

        internal static bool ReviewRequired => SessionState.GetBool(SessionReviewKey, false);

        internal static void RequireReview(string reason)
        {
            SessionState.SetBool(SessionInterruptedKey, true);
            SessionState.SetBool(SessionReviewKey, true);
            SessionState.SetString(SessionPhaseKey, "INTERRUPTED_LOCKED");
            SessionState.SetString(SessionDiagnosticKey, "run=" + SessionState.GetString(SessionRunKey, "")
                + "; escenario=" + SessionState.GetString(SessionScenarioKey, "") + "; " + reason);
        }

        // SessionState preserves metadata only: Unity references cannot be reconstructed.
        internal static string MarkInterruptedAfterReload()
        {
            string phase = SessionState.GetString(SessionPhaseKey, "UNKNOWN");
            bool expectedTransition = phase == "ENTERING_PLAY" || phase == "EXITING_PLAY";
            string diagnostic = "Registro perdido tras recarga " + (expectedTransition ? "durante transición prevista" : "inesperada")
                + "; run=" + SessionState.GetString(SessionRunKey, "")
                + "; escenario=" + SessionState.GetString(SessionScenarioKey, "")
                + "; fase=" + phase + "; revisión independiente requerida; sin destrucción automática.";
            SessionState.SetBool(SessionInterruptedKey, true);
            SessionState.SetBool(SessionReviewKey, true);
            SessionState.SetString(SessionPhaseKey, "INTERRUPTED_LOCKED");
            SessionState.SetString(SessionDiagnosticKey, diagnostic);
            return diagnostic;
        }

        internal void RegisterTemporaryScene(Scene scene, string mechanism)
        {
            EnsureContinuity();
            if (!scene.IsValid() || !scene.isLoaded || !string.IsNullOrEmpty(scene.path))
                throw new InvalidOperationException("La escena temporal no está identificada de forma segura.");
            scenes.Add(new SceneRecord { runId = RunId, scenarioId = ScenarioId, handle = scene.handle.GetRawData(),
                name = scene.name, path = scene.path, mechanism = mechanism });
        }

        private void EnsureContinuity()
        {
            if (current != this || ReviewRequired || SessionState.GetString(SessionRunKey, "") != RunId)
            {
                ContinuityLost = true;
                throw new InvalidOperationException("Continuidad del registro no demostrada.");
            }
        }

        private static bool IsRuntimeSceneObject(GameObject obj)
        {
            return obj != null && !EditorUtility.IsPersistent(obj) && obj.scene.IsValid()
                && (obj.scene.isLoaded || obj.scene.name == "DontDestroyOnLoad") && !EditorSceneManager.IsPreviewScene(obj.scene);
        }

        private void InventoryInitial()
        {
            foreach (GameObject obj in Resources.FindObjectsOfTypeAll<GameObject>())
                if (IsRuntimeSceneObject(obj)) Add(obj, Ownership.PREEXISTING, "inventario inicial", "presente antes de ejecutar");
        }

        private Record Find(GameObject obj)
        {
            foreach (Record record in records)
                if (ReferenceEquals(record.reference, obj)) return record;
            return null;
        }

        internal Record FindRegistered(GameObject obj)
        {
            EnsureContinuity();
            return Find(obj);
        }

        internal void VerifyContinuity() => EnsureContinuity();

        private Record Add(GameObject obj, Ownership ownership, string mechanism, string evidence)
        {
            var record = new Record { runId = RunId, scenarioId = ScenarioId, recordId = Guid.NewGuid().ToString("N"),
                reference = obj, ownership = ownership, mechanism = mechanism, evidence = evidence };
            records.Add(record);
            Capture(record);
            return record;
        }

        internal GameObject RegisterCreated(GameObject obj, string mechanism)
        {
            EnsureContinuity();
            if (obj == null || !IsRuntimeSceneObject(obj)) throw new InvalidOperationException("Creación explícita sin objeto de escena válido.");
            Record existing = Find(obj);
            if (existing != null)
            {
                if (existing.ownership != Ownership.VALIDATOR_OWNED) throw new InvalidOperationException("No se reclasifica un objeto existente o ambiguo.");
                return obj;
            }
            Add(obj, Ownership.VALIDATOR_OWNED, mechanism, "referencia devuelta por creación explícita del coordinador");
            // Hierarchy alone does not prove that a child was created by this instance.
            foreach (Transform child in obj.GetComponentsInChildren<Transform>(true))
                if (child != null && child.gameObject != obj && Find(child.gameObject) == null)
                    Add(child.gameObject, Ownership.AMBIGUOUS_ORIGIN, mechanism, "descendiente observado sin trazabilidad causal suficiente");
            return obj;
        }

        // Restricted to the synthetic pilot's freshly instantiated, script-free tree.
        // The caller supplies the direct Instantiate result and the owned source tree.
        internal void RegisterSyntheticClone(GameObject source, GameObject clone)
        {
            EnsureContinuity();
            var sourceNodes = source.GetComponentsInChildren<Transform>(true);
            var cloneNodes = clone.GetComponentsInChildren<Transform>(true);
            if (sourceNodes.Length != cloneNodes.Length || sourceNodes.Length == 0)
                throw new InvalidOperationException("Estructura sintética no verificable.");
            for (int i = 0; i < sourceNodes.Length; i++)
            {
                var src = sourceNodes[i].gameObject;
                var dst = cloneNodes[i].gameObject;
                var srcRecord = Find(src);
                if (srcRecord == null || srcRecord.ownership != Ownership.VALIDATOR_OWNED || Find(dst) != null
                    || !IsRuntimeSceneObject(dst) || src.transform.childCount != dst.transform.childCount)
                    throw new InvalidOperationException("Procedencia de clon sintético no verificable.");
                foreach (Component component in src.GetComponents<Component>())
                    if (!(component is Transform) && !(component is BoxCollider2D))
                        throw new InvalidOperationException("La fuente sintética contiene un componente no permitido.");
                if (src.GetComponents<Component>().Length != dst.GetComponents<Component>().Length)
                    throw new InvalidOperationException("Componentes del clon sintético no coinciden.");
            }
            for (int i = 0; i < cloneNodes.Length; i++)
                Add(cloneNodes[i].gameObject, i == 0 ? Ownership.VALIDATOR_OWNED : Ownership.DERIVED_OWNERSHIP_CONFIRMED,
                    "Instantiate sintético inmediato", "clon sin scripts de árbol fuente propio; correspondencia comprobada");
        }

        internal void CompleteSyntheticPilot()
        {
            EnsureContinuity();
            foreach (Record record in records)
                if (record.ownership != Ownership.PREEXISTING && record.reference != null)
                    throw new InvalidOperationException("Objeto registrado todavía vivo; no se libera el registro.");
            SessionState.SetString(SessionRunKey, "");
            SessionState.SetString(SessionPhaseKey, "COMPLETE");
            current = null;
        }

        // Boundary completion requires the old runtime references to be gone.
        internal void CompleteVerifiedBoundary() => CompleteSyntheticPilot();

        // Called only after the synthetic driver's independent post-interruption audit.
        internal static void ReleaseReviewedSyntheticRun()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !ReviewRequired)
                throw new InvalidOperationException("Revisión sintética o Edit Mode no acreditados.");
            if (current == null || SessionState.GetString(SessionRunKey, "") != current.RunId)
                throw new InvalidOperationException("Identidad de ejecución sintética no verificable.");
            foreach (Record record in current.records)
                if (record.ownership != Ownership.PREEXISTING && record.reference != null)
                    throw new InvalidOperationException("Referencia sintética todavía viva.");
            SessionState.SetString(SessionRunKey, "");
            SessionState.SetBool(SessionReviewKey, false);
            SessionState.SetBool(SessionInterruptedKey, false);
            SessionState.SetString(SessionPhaseKey, "SYNTHETIC_REVIEWED");
            current = null;
        }

        internal void ObserveUnknown(GameObject obj, string mechanism)
        {
            EnsureContinuity();
            if (!IsRuntimeSceneObject(obj)) return;
            Record existing = Find(obj);
            if (existing == null) Add(obj, Ownership.AMBIGUOUS_ORIGIN, mechanism, "observación sin vínculo causal suficiente");
            else Capture(existing);
        }

        internal void Refresh()
        {
            EnsureContinuity();
            foreach (Record record in records) Capture(record);
            // Discovery is not attribution and is not an independent post-cleanup audit.
            foreach (GameObject obj in Resources.FindObjectsOfTypeAll<GameObject>())
                if (IsRuntimeSceneObject(obj) && Find(obj) == null)
                    Add(obj, Ownership.AMBIGUOUS_ORIGIN, "descubrimiento durante ejecución", "objeto nuevo sin vínculo causal demostrado");
        }

        private static void Capture(Record record)
        {
            GameObject obj = record.reference;
            if (obj == null) { record.destroyedObserved = true; return; }
            record.observedInstanceId = obj.GetEntityId();
            record.sceneHandle = obj.scene.handle.GetRawData(); record.scenePath = obj.scene.path; record.sceneName = obj.scene.name;
            record.rootInstanceId = obj.transform.root.gameObject.GetEntityId();
            string path = obj.name;
            for (Transform parent = obj.transform.parent; parent != null; parent = parent.parent) path = parent.name + "/" + path;
            record.hierarchy = path; record.activeSelf = obj.activeSelf; record.activeInHierarchy = obj.activeInHierarchy;
            record.components.Clear();
            foreach (Component component in obj.GetComponents<Component>())
            {
                if (component == null) { record.components.Add("missing component"); continue; }
                string enabled = component is Behaviour b ? b.enabled.ToString() : component is Collider2D c ? c.enabled.ToString() : "N/A";
                record.components.Add(component.GetType().FullName + " | id=" + component.GetEntityId() + " | enabled=" + enabled);
            }
        }
    }
}
