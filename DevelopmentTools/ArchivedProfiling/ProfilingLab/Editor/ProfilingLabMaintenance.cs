using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Experimental laboratory maintenance only. No work is started on Editor launch.
[InitializeOnLoad]
public sealed class ProfilingLabMaintenance : EditorWindow
{
    const string Key = "ProfilingLab.Maintenance.Pending";
    const string Output = "E:/Development/Echo Afterlight - Profiling Results/F513E4_maintenance.txt";
    const string ExpectedAssets = "E:/Development/Echo Afterlight - Profiling Lab/Assets";
    static bool subscribed;
    static ProfilingLabMaintenance()
    {
        EditorApplication.delayCall += CompleteAfterReload; EditorApplication.delayCall += FinishReproduction;
    }
    [MenuItem("Tools/Echo Afterlight/Profiling Lab/Maintenance")]
    static void Open() { GetWindow<ProfilingLabMaintenance>("Lab Maintenance"); }
    static bool IsLab() => string.Equals(Application.dataPath.Replace('\\', '/'), ExpectedAssets, StringComparison.OrdinalIgnoreCase);
    void OnGUI()
    {
        EditorGUILayout.LabelField("Laboratory maintenance", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Manual Editor-only operations. Compilation clears the script build cache; no Play Mode or scene changes.", MessageType.Info);
        using (new EditorGUI.DisabledScope(!IsLab() || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling))
        {
            if (GUILayout.Button("Compile scripts (clean build cache)")) StartCompile();
            if (GUILayout.Button("Inspect and export report")) Inspect();
            if (GUILayout.Button("Controlled reload reproduction")) StartReproduction();
        }
        EditorGUILayout.LabelField("Report", Output);
    }
    static void Append(string text) { Directory.CreateDirectory(Path.GetDirectoryName(Output)); File.AppendAllText(Output, DateTime.UtcNow.ToString("o") + " " + text + Environment.NewLine); }
    static string Hash(string path) { using (var sha = SHA256.Create()) using (var stream = File.OpenRead(path)) return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", ""); }
    static void Sources(string label)
    {
        Append(label + " recorder_sha256=" + Hash("Assets/ProfilingLab/Runtime/ProfilingMetricsRecorder.cs"));
        Append(label + " control_sha256=" + Hash("Assets/ProfilingLab/Editor/ProfilingLabCaptureControl.cs"));
    }
    static void StartCompile()
    {
        if (!IsLab() || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
        try {
            Append("REQUEST clean script compilation; project=" + Application.dataPath);
            Sources("BEFORE");
            CompilationPipeline.compilationStarted += Started;
            CompilationPipeline.assemblyCompilationFinished += AssemblyFinished;
            CompilationPipeline.compilationFinished += Finished;
            subscribed = true;
            SessionState.SetBool(Key, true);
            CompilationPipeline.RequestScriptCompilation(RequestScriptCompilationOptions.CleanBuildCache);
        } catch (Exception e) { SessionState.SetBool(Key, false); Unsubscribe(); Append("REQUEST ERROR " + e); }
    }
    static void Started(object context) { Append("COMPILATION STARTED"); }
    static void AssemblyFinished(string assembly, CompilerMessage[] messages)
    {
        int errors = messages.Count(m => m.type == CompilerMessageType.Error);
        Append("ASSEMBLY " + assembly + " errors=" + errors + " warnings=" + messages.Count(m => m.type == CompilerMessageType.Warning));
        foreach (var m in messages.Where(m => m.type == CompilerMessageType.Error)) Append("CSharp ERROR " + m.message);
    }
    static void Finished(object context) { Append("COMPILATION FINISHED; awaiting domain reload"); Unsubscribe(); }
    static void Unsubscribe()
    {
        if (!subscribed) return;
        CompilationPipeline.compilationStarted -= Started;
        CompilationPipeline.assemblyCompilationFinished -= AssemblyFinished;
        CompilationPipeline.compilationFinished -= Finished;
        subscribed = false;
    }
    static void CompleteAfterReload()
    {
        if (!SessionState.GetBool(Key, false) || !IsLab()) return;
        SessionState.SetBool(Key, false);
        try { Append("DOMAIN RELOADED after requested compilation"); Sources("AFTER"); Inspect(); }
        catch (Exception e) { Append("POST-RELOAD ERROR " + e); }
    }
    const string ReproKey = "ProfilingLab.Maintenance.Repro";
    static void Describe(string label, ProfilingMetricsRecorder rec)
    {
        var field = typeof(ProfilingMetricsRecorder).GetField("pendingStart", BindingFlags.Instance | BindingFlags.NonPublic);
        var pending = field.GetValue(rec) as ProfilingRunConfig;
        var identity = GlobalObjectId.GetGlobalObjectIdSlow(rec);
        Append(label + " id=" + rec.GetEntityId() + " global=" + identity + " object=" + rec.gameObject.name + " scene=" + rec.gameObject.scene.path + " enabled=" + rec.enabled + " state=" + rec.State + " start=" + rec.StartPending + " stop=" + rec.StopPending + " pendingType=" + (pending == null ? "NULL" : pending.GetType().FullName) + " runId=" + (rec.Result == null ? "NULL" : rec.Result.runId ?? "NULL"));
        if (pending != null) Append(label + " config scenario=" + pending.scenario + " prefab=" + pending.prefab + " count=" + pending.enemyCount + " repetition=" + pending.repetition + " profile=" + pending.profile + " warmup=" + pending.warmupSeconds + " capture=" + pending.captureSeconds + " maxFps=" + pending.maximumExpectedFps + " margin=" + pending.capacityMargin + " root=" + pending.resultsRoot);
    }
    static void StartReproduction()
    {
        if (!IsLab() || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || SessionState.GetBool(ReproKey, false)) return;
        try {
            var scene = SceneManager.GetActiveScene();
            if (scene.isDirty) { Append("REPRO ABORT scene dirty"); return; }
            var original = Resources.FindObjectsOfTypeAll<ProfilingMetricsRecorder>().Where(r => r.gameObject.scene.IsValid() && r.gameObject.scene.isLoaded && r.gameObject.scene.path == "Assets/ProfilingLab/Scenes/Profiling_SmokeTest.unity").ToArray();
            if (original.Length != 1) { Append("REPRO ABORT recorder count=" + original.Length); return; }
            Append("REPRO BEFORE play=" + EditorApplication.isPlaying + " sceneDirty=" + scene.isDirty + " enterPlayModeOptionsEnabled=" + EditorSettings.enterPlayModeOptionsEnabled + " options=" + EditorSettings.enterPlayModeOptions);
            Describe("ORIGINAL BEFORE", original[0]);
            var go = new GameObject("ProfilingLabMaintenance temporary control");
            go.SetActive(false);
            go.hideFlags = HideFlags.HideAndDontSave;
            var control = go.AddComponent<ProfilingMetricsRecorder>();
            Describe("CONTROL BEFORE", control);
            if (control.StartPending) { Append("REPRO ABORT control initially non-null"); DestroyImmediate(go); return; }
            SessionState.SetString(ReproKey + ".id", control.GetEntityId().ToString());
            SessionState.SetString(ReproKey + ".global", GlobalObjectId.GetGlobalObjectIdSlow(original[0]).ToString());
            SessionState.SetBool(ReproKey, true);
            Append("REPRO REQUEST SCRIPT RELOAD; no capture requested");
            EditorUtility.RequestScriptReload();
        } catch (Exception e) { Append("REPRO ERROR " + e); }
    }
    static void FinishReproduction()
    {
        if (!SessionState.GetBool(ReproKey, false) || !IsLab()) return;
        SessionState.SetBool(ReproKey, false);
        try {
            var original = Resources.FindObjectsOfTypeAll<ProfilingMetricsRecorder>().Where(r => r.gameObject.scene.IsValid() && r.gameObject.scene.isLoaded && r.gameObject.scene.path == "Assets/ProfilingLab/Scenes/Profiling_SmokeTest.unity").ToArray();
            foreach (var rec in original) Describe("ORIGINAL AFTER", rec);
            Append("ORIGINAL expectedGlobal=" + SessionState.GetString(ReproKey + ".global", "UNAVAILABLE") + " count=" + original.Length);
            var matches = Resources.FindObjectsOfTypeAll<ProfilingMetricsRecorder>().Where(r => r.gameObject.name == "ProfilingLabMaintenance temporary control" && r.gameObject.hideFlags == HideFlags.HideAndDontSave).ToArray(); var control = matches.Length == 1 ? matches[0] : null;
            if (control == null) Append("CONTROL AFTER UNAVAILABLE: temporary object did not survive reload");
            else { Describe("CONTROL AFTER", control); DestroyImmediate(control.gameObject); Append("CONTROL destroyed"); }
            Append("REPRO END sceneDirty=" + SceneManager.GetActiveScene().isDirty + " playing=" + EditorApplication.isPlaying);
        } catch (Exception e) { Append("REPRO AFTER ERROR " + e); }
    }
    static void Inspect()
    {
        if (!IsLab() || EditorApplication.isPlayingOrWillChangePlaymode) return;
        try {
            var scene = SceneManager.GetActiveScene();
            Append("INSPECT scene=" + scene.path + " dirty=" + scene.isDirty + " playing=" + EditorApplication.isPlaying);
            foreach (var rec in Resources.FindObjectsOfTypeAll<ProfilingMetricsRecorder>().Where(r => r.gameObject.scene.IsValid() && r.gameObject.scene.isLoaded))
                Append("RECORDER scene=" + rec.gameObject.scene.path + " enabled=" + rec.enabled + " state=" + rec.State + " startPending=" + rec.StartPending + " stopPending=" + rec.StopPending);
            foreach (var probe in Resources.FindObjectsOfTypeAll<ProfilingLabSmokeProbe>().Where(r => r.gameObject.scene.IsValid() && r.gameObject.scene.isLoaded))
                Append("PROBE scene=" + probe.gameObject.scene.path + " enabled=" + probe.enabled);
            Append("EXPORT pending: UNAVAILABLE (export is synchronous; no pending flag exposed)");
            foreach (var type in new[] { typeof(ProfilingMetricsRecorder), typeof(ProfilingLabCaptureControl) }) {
                var asm = type.Assembly;
                Append("LOADED " + type.FullName + " assembly=" + asm.Location + " sha256=" + Hash(asm.Location));
                var members = type.GetMembers(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly);
                var hits = members.Where(m => m.Name.IndexOf("F513E4", StringComparison.OrdinalIgnoreCase) >= 0).Select(m => m.Name).ToArray();
                Append("SYMBOL_SCAN " + type.FullName + " marker=F513E4 hits=" + string.Join(",", hits));
            }
            Append("DIAGNOSTIC ABSENCE=UNAVAILABLE: complete E.4 diagnostic marker inventory not established; symbol scan is limited");
        } catch (Exception e) { Append("INSPECT ERROR " + e); }
    }
}