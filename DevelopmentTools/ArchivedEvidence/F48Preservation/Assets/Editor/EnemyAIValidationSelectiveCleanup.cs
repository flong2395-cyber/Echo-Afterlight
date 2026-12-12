using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EchoAfterlight.EditorTools
{
    // Cleanup is separate from the independent residue audit, which is not yet implemented.
    internal sealed class EnemyAIValidationSelectiveCleanup
    {
        internal enum State { ELIGIBLE, REQUESTED, PENDING, CONFIRMED, PREVIOUSLY_DESTROYED, BLOCKED, ERROR }
        internal sealed class Item
        {
            internal string recordId, scenarioId, detail;
            internal EnemyAIValidationOwnershipRegistry.Ownership ownership;
            internal GameObject reference;
            internal State state;
        }
        internal sealed class Result
        {
            internal string runId, scenarioId, blockReason;
            internal readonly List<Item> items = new List<Item>();
            internal int requestedFrame;
            internal double requestedAt;
            internal bool requested, blocked, completed, sceneBoundary;
            internal AsyncOperation unload;
        }

        private readonly EnemyAIValidationOwnershipRegistry registry;
        private readonly List<Result> history = new List<Result>();
        internal IReadOnlyList<Result> History => history;

        internal EnemyAIValidationSelectiveCleanup(EnemyAIValidationOwnershipRegistry registry)
        {
            this.registry = registry ?? throw new ArgumentNullException(nameof(registry));
            registry.VerifyContinuity();
        }

        private bool Eligible(GameObject obj, out EnemyAIValidationOwnershipRegistry.Record record, out string reason)
        {
            record = null;
            if (obj == null) { reason = "referencia destruida o no verificable"; return false; }
            record = registry.FindRegistered(obj);
            if (record == null || !ReferenceEquals(record.reference, obj) || record.runId != registry.RunId
                || string.IsNullOrEmpty(record.recordId) || string.IsNullOrEmpty(record.evidence)
                || record.observedInstanceId != obj.GetEntityId())
            { reason = "identidad, ejecución o evidencia no verificable"; return false; }
            if (record.ownership != EnemyAIValidationOwnershipRegistry.Ownership.VALIDATOR_OWNED
                && record.ownership != EnemyAIValidationOwnershipRegistry.Ownership.DERIVED_OWNERSHIP_CONFIRMED)
            { reason = "propiedad protegida o ambigua: " + record.ownership; return false; }
            if (EditorUtility.IsPersistent(obj) || !obj.scene.IsValid())
            { reason = "asset o escena inválida"; return false; }
            reason = null;
            return true;
        }

        internal Result RequestScene(Scene scene)
        {
            registry.VerifyContinuity();
            bool ownedScene = false;
            foreach (var item in registry.Scenes)
                if (item.runId == registry.RunId && item.handle == scene.handle.GetRawData() && item.path == scene.path) ownedScene = true;
            if (!ownedScene || !scene.IsValid() || !scene.isLoaded || !string.IsNullOrEmpty(scene.path))
                return Blocked("escena temporal no verificada");
            return Request(scene.GetRootGameObjects(), scene);
        }

        internal Result RequestOne(GameObject obj)
        {
            registry.VerifyContinuity();
            foreach (Result previous in history)
                if (!previous.blocked && previous.requested && previous.items.Count == 1
                    && ReferenceEquals(previous.items[0].reference, obj)) return previous;
            return Request(new[] { obj }, null);
        }

        private Result Blocked(string reason)
        {
            var result = new Result { runId = registry.RunId, scenarioId = registry.ScenarioId, blocked = true, blockReason = reason };
            history.Add(result);
            return result;
        }

        private Result Request(IEnumerable<GameObject> candidates, Scene? targetScene)
        {
            registry.VerifyContinuity();
            registry.Refresh();
            var result = new Result { runId = registry.RunId, scenarioId = registry.ScenarioId };
            history.Add(result);
            if (!EditorApplication.isPlaying) { result.blocked = true; result.blockReason = "solo se admite Destroy diferido en Play Mode"; return result; }
            var roots = new List<GameObject>();
            var seen = new HashSet<Transform>();
            var rootSet = new HashSet<Transform>();
            foreach (GameObject candidate in candidates)
            {
                if (candidate == null)
                {
                    var old = ReferenceEquals(candidate, null) ? null : registry.FindRegistered(candidate);
                    if (old == null || old.runId != registry.RunId || (old.ownership != EnemyAIValidationOwnershipRegistry.Ownership.VALIDATOR_OWNED && old.ownership != EnemyAIValidationOwnershipRegistry.Ownership.DERIVED_OWNERSHIP_CONFIRMED))
                    { result.blocked = true; result.blockReason = "referencia ausente sin propiedad verificable"; }
                    result.items.Add(new Item { recordId = old?.recordId, ownership = old != null ? old.ownership : EnemyAIValidationOwnershipRegistry.Ownership.AMBIGUOUS_ORIGIN, reference = candidate, state = old == null ? State.BLOCKED : State.PREVIOUSLY_DESTROYED, detail = "sin nueva destrucción" });
                    continue;
                }
                if (!rootSet.Add(candidate.transform)) continue;
                roots.Add(candidate);
                foreach (Transform transform in candidate.GetComponentsInChildren<Transform>(true))
                {
                    if (transform == null || !seen.Add(transform)) continue;
                    GameObject obj = transform.gameObject;
                    bool ok = Eligible(obj, out var record, out string reason);
                    result.items.Add(new Item { recordId = record?.recordId, scenarioId = record?.scenarioId,
                        ownership = record != null ? record.ownership : EnemyAIValidationOwnershipRegistry.Ownership.AMBIGUOUS_ORIGIN,
                        reference = obj, state = ok ? State.ELIGIBLE : State.BLOCKED, detail = reason });
                    if (!ok) { result.blocked = true; result.blockReason = "jerarquía mixta o identidad no demostrada: " + reason; }
                }
            }
            if (result.blocked) return result; // No object is modified if any affected hierarchy is unsafe.
            if (roots.Count != 0)
            {
                if (!targetScene.HasValue || SceneManager.sceneCount != 1)
                { result.blocked = true; result.blockReason = "limpieza individual o escenas adicionales no autorizadas"; return result; }
                foreach (GameObject obj in Resources.FindObjectsOfTypeAll<GameObject>())
                    if (obj != null && obj.scene.IsValid() && obj.scene.name == "DontDestroyOnLoad")
                    { result.blocked = true; result.blockReason = "persistente presente: descarga bloqueada"; return result; }
                foreach (Item item in result.items)
                    if (item.reference != null && item.reference.GetComponents<MonoBehaviour>().Length != 0)
                    { result.blocked = true; result.blockReason = "callbacks de scripts no aislados; descarga bloqueada"; return result; }
                Scene scene = targetScene.Value;
                Scene support = SceneManager.CreateScene("F48 temporary support " + Guid.NewGuid().ToString("N"));
                registry.RegisterTemporaryScene(support, "soporte para descarga controlada");
                if (!SceneManager.SetActiveScene(support))
                { result.blocked = true; result.blockReason = "no se pudo activar soporte temporal"; return result; }
                // Recheck identity, membership and hierarchy immediately before requesting
                // unload. Script-bearing scenes remain blocked: this check alone does not
                // make deferred unload safe against arbitrary callbacks.
                foreach (Item item in result.items)
                    if (item.reference == null || item.reference.scene != scene || !Eligible(item.reference, out _, out _)
                        || item.reference.GetComponents<MonoBehaviour>().Length != 0)
                    { result.blocked = true; result.blockReason = "objeto cambiado antes de descarga"; return result; }
                var now = new HashSet<Transform>();
                foreach (GameObject root in scene.GetRootGameObjects())
                    foreach (Transform child in root.GetComponentsInChildren<Transform>(true)) now.Add(child);
                if (now.Count != seen.Count || !now.SetEquals(seen))
                { result.blocked = true; result.blockReason = "jerarquía cambiada antes de descarga"; return result; }
                result.unload = SceneManager.UnloadSceneAsync(scene);
                if (result.unload == null) { result.blocked = true; result.blockReason = "descarga no iniciada"; return result; }
                result.requestedFrame = Time.frameCount; result.requestedAt = EditorApplication.timeSinceStartup; result.requested = true;
                foreach (Item item in result.items) if (item.state == State.ELIGIBLE) item.state = State.REQUESTED;
                return result;
            }
            // An empty batch schedules no destruction; Poll still waits one frame.
            result.requestedFrame = Time.frameCount; result.requestedAt = EditorApplication.timeSinceStartup;
            result.requested = true;
            return result;
        }

        internal void Interrupt(Result result, string reason)
        {
            if (result == null || result.completed) return;
            result.blocked = true;
            result.blockReason = reason;
            // Preserve prior item states; interruption does not confirm destruction.
        }

        internal bool Poll(Result result, double timeoutSeconds)
        {
            registry.VerifyContinuity();
            if (result == null || result.runId != registry.RunId || result.blocked) return false;
            if (result.completed) return true;
            if (!result.requested) { result.blocked = true; result.blockReason = "destrucción no solicitada"; return false; }
            bool pending = result.unload != null && !result.unload.isDone;
            foreach (Item item in result.items)
            {
                if (item.state == State.PREVIOUSLY_DESTROYED) continue;
                if (Time.frameCount > result.requestedFrame && item.reference == null) item.state = State.CONFIRMED;
                else { item.state = State.PENDING; pending = true; }
            }
            if (pending && EditorApplication.timeSinceStartup - result.requestedAt > timeoutSeconds)
            { result.blocked = true; result.blockReason = "timeout esperando destrucción diferida"; }
            result.completed = !pending && Time.frameCount > result.requestedFrame;
            return result.completed;
        }
    }
}
