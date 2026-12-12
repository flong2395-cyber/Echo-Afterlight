using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EchoAfterlight.EditorTools
{
    // Independent read-only inventory; no ownership decisions or object destruction.
    internal static class EnemyAIValidationIndependentAudit
    {
        internal sealed class ObjectSnapshot
        {
            internal GameObject reference;
            internal string scenePath, sceneName, hierarchy, stableIdentity;
            internal ulong sceneHandle;
            internal bool activeSelf, activeInHierarchy;
            internal readonly List<string> components = new List<string>();
            internal readonly List<Component> componentReferences = new List<Component>();
            internal readonly List<string> componentIdentities = new List<string>();
        }

        internal sealed class Snapshot
        {
            internal readonly List<ObjectSnapshot> objects = new List<ObjectSnapshot>();
            internal readonly List<string> scenes = new List<string>();
            internal string activeScene;
            internal float timeScale, fixedDeltaTime;
        }

        internal sealed class Result
        {
            internal readonly List<string> differences = new List<string>();
            internal int unchangedPreexisting;
            internal bool Satisfactory => differences.Count == 0;
        }

        internal static Snapshot Capture()
        {
            var snapshot = new Snapshot { activeScene = SceneManager.GetActiveScene().path,
                timeScale = Time.timeScale, fixedDeltaTime = Time.fixedDeltaTime };
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                snapshot.scenes.Add(scene.path + "|loaded=" + scene.isLoaded + "|active=" + (scene == SceneManager.GetActiveScene()));
            }
            foreach (GameObject obj in Resources.FindObjectsOfTypeAll<GameObject>())
            {
                if (obj == null || EditorUtility.IsPersistent(obj) || !obj.scene.IsValid()
                    || (!obj.scene.isLoaded && obj.scene.name != "DontDestroyOnLoad")
                    || EditorSceneManager.IsPreviewScene(obj.scene)) continue;
                var item = new ObjectSnapshot { reference = obj, scenePath = obj.scene.path,
                    sceneName = obj.scene.name, sceneHandle = obj.scene.handle.GetRawData(),
                    activeSelf = obj.activeSelf, activeInHierarchy = obj.activeInHierarchy,
                    stableIdentity = SavedSceneIdentity(obj, obj.scene) };
                item.hierarchy = obj.name;
                for (Transform parent = obj.transform.parent; parent != null; parent = parent.parent)
                    item.hierarchy = parent.name + "/" + item.hierarchy;
                foreach (Component component in obj.GetComponents<Component>())
                {
                    item.componentReferences.Add(component);
                    item.componentIdentities.Add(component == null ? null : SavedSceneIdentity(component, obj.scene));
                    if (component == null) { item.components.Add("missing component"); continue; }
                    string enabled = component is Behaviour b ? b.enabled.ToString() : component is Collider2D c ? c.enabled.ToString() : "N/A";
                    item.components.Add(component.GetType().FullName + "|enabled=" + enabled);
                }
                snapshot.objects.Add(item);
            }
            return snapshot;
        }

        // Different or unverifiable references never establish identity across a reload.
        internal static Result Compare(Snapshot baseline, Snapshot current, EnemyAIValidationOwnershipRegistry registry = null)
        {
            var result = new Result();
            if (baseline == null || current == null)
            { result.differences.Add("identidad de inventario no verificable"); return result; }
            if (HasDuplicateStableIds(baseline) || HasDuplicateStableIds(current))
                result.differences.Add("GlobalObjectId duplicado: identidad no verificable");
            if (baseline.activeScene != current.activeScene || baseline.scenes.Count != current.scenes.Count)
                result.differences.Add("configuración de escenas distinta");
            else for (int i = 0; i < baseline.scenes.Count; i++)
                if (baseline.scenes[i] != current.scenes[i]) { result.differences.Add("orden o estado de escenas distinto"); break; }
            if (!Mathf.Approximately(baseline.timeScale, current.timeScale) || !Mathf.Approximately(baseline.fixedDeltaTime, current.fixedDeltaTime))
                result.differences.Add("valores temporales globales distintos");
            foreach (ObjectSnapshot item in current.objects)
            {
                ObjectSnapshot previous = Find(baseline, item);
                if (previous == null)
                {
                    // The independent inventory discovers the difference first; ownership
                    // evidence, when available, only refines its diagnostic classification.
                    var record = registry?.FindRegistered(item.reference);
                    bool owned = record != null && record.runId == registry.RunId && ReferenceEquals(record.reference, item.reference)
                        && !string.IsNullOrEmpty(record.evidence) && (record.ownership == EnemyAIValidationOwnershipRegistry.Ownership.VALIDATOR_OWNED
                        || record.ownership == EnemyAIValidationOwnershipRegistry.Ownership.DERIVED_OWNERSHIP_CONFIRMED);
                    result.differences.Add((owned ? "residuo temporal registrado: " : "objeto nuevo u origen ambiguo: ") + item.sceneName + "/" + item.hierarchy);
                    continue;
                }
                bool stableMatch = !string.IsNullOrEmpty(item.stableIdentity) && item.stableIdentity == previous.stableIdentity;
                if ((!stableMatch && item.sceneHandle != previous.sceneHandle) || item.scenePath != previous.scenePath || item.hierarchy != previous.hierarchy
                    || item.activeSelf != previous.activeSelf || item.activeInHierarchy != previous.activeInHierarchy
                    || item.components.Count != previous.components.Count)
                    result.differences.Add("objeto preexistente modificado o trasladado: " + item.hierarchy);
                else
                {
                    bool same = true;
                    for (int i = 0; i < item.components.Count; i++)
                        if (item.components[i] != previous.components[i] || (!ReferenceEquals(item.componentReferences[i], previous.componentReferences[i])
                            && (string.IsNullOrEmpty(item.componentIdentities[i]) || item.componentIdentities[i] != previous.componentIdentities[i])))
                        { result.differences.Add("componentes cambiados o identidad no verificable: " + item.hierarchy); same = false; break; }
                    if (same) result.unchangedPreexisting++;
                }
            }
            foreach (ObjectSnapshot item in baseline.objects)
                if (Find(current, item) == null)
                    result.differences.Add("objeto previo ausente o identidad no verificable: " + item.sceneName + "/" + item.hierarchy);
            return result;
        }

        private static string SavedSceneIdentity(UnityEngine.Object obj, Scene scene)
        {
            if (EditorApplication.isPlaying || obj == null || string.IsNullOrEmpty(scene.path)) return null;
            string guid = AssetDatabase.AssetPathToGUID(scene.path);
            if (string.IsNullOrEmpty(guid)) return null;
            string id = GlobalObjectId.GetGlobalObjectIdSlow(obj).ToString();
            return id.StartsWith("GlobalObjectId_V1-2-" + guid + "-", StringComparison.Ordinal)
                && !id.EndsWith("-0-0", StringComparison.Ordinal) ? id : null;
        }

        private static bool HasDuplicateStableIds(Snapshot snapshot)
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (ObjectSnapshot item in snapshot.objects)
            {
                if (!string.IsNullOrEmpty(item.stableIdentity) && !ids.Add(item.stableIdentity)) return true;
                foreach (string id in item.componentIdentities)
                    if (!string.IsNullOrEmpty(id) && !ids.Add(id)) return true;
            }
            return false;
        }

        private static ObjectSnapshot Find(Snapshot snapshot, ObjectSnapshot needle)
        {
            ObjectSnapshot match = null;
            foreach (ObjectSnapshot item in snapshot.objects)
            {
                if (ReferenceEquals(item.reference, needle.reference)) return item;
                if (!string.IsNullOrEmpty(needle.stableIdentity) && item.stableIdentity == needle.stableIdentity)
                {
                    if (match != null) return null;
                    match = item;
                }
            }
            return match;
        }
    }
}
