using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// Manual editor-only control. Opening or closing this window never starts or stops a run.
public sealed class ProfilingLabCaptureControl : EditorWindow
{
    const string ScenePath = "Assets/ProfilingLab/Scenes/Profiling_SmokeTest.unity";
    [SerializeField] ProfilingMetricsRecorder recorder;
    [SerializeField] string scenario = "SMOKE_INSTRUMENTATION_LIFECYCLE", prefab = "none";
    [SerializeField] int enemyCount, repetition = 1;
    [SerializeField] float warmup = 5, duration = 10;
    [SerializeField] ProfilingRunConfig.ExperimentalProfile profile = ProfilingRunConfig.ExperimentalProfile.A_60;
    string message;

    [MenuItem("Tools/Echo Afterlight/Profiling Lab/Capture Control")]
    static void Open() { GetWindow<ProfilingLabCaptureControl>("Profiling Lab Capture"); }
    void OnEnable() { EditorApplication.playModeStateChanged -= OnPlayModeChanged; EditorApplication.playModeStateChanged += OnPlayModeChanged; }
    void OnDisable() { EditorApplication.playModeStateChanged -= OnPlayModeChanged; }
    void OnPlayModeChanged(PlayModeStateChange change) { if (change == PlayModeStateChange.ExitingPlayMode || change == PlayModeStateChange.EnteredEditMode) recorder = null; Repaint(); }
    void OnInspectorUpdate() { Repaint(); }
    bool ValidConfig()
    {
        return recorder != null && recorder.config != null && !string.IsNullOrWhiteSpace(scenario) && !string.IsNullOrWhiteSpace(prefab)
            && enemyCount >= 0 && repetition >= 1 && !float.IsNaN(warmup) && !float.IsInfinity(warmup) && warmup >= 0
            && !float.IsNaN(duration) && !float.IsInfinity(duration) && duration > 0 && recorder.config.maximumExpectedFps > 0
            && recorder.config.capacityMargin > 0 && Math.Ceiling((double)duration * recorder.config.maximumExpectedFps * recorder.config.capacityMargin) + 2 <= 1048576;
    }
    bool ValidTarget()
    {
        return EditorApplication.isPlaying && EditorApplication.isPlayingOrWillChangePlaymode && recorder != null
            && recorder.gameObject.scene.IsValid() && recorder.gameObject.scene.isLoaded && recorder.gameObject.scene.path == ScenePath
            && recorder.gameObject.activeInHierarchy && recorder.State == ProfilingMetricsRecorder.RunState.IDLE && !recorder.StartPending && !recorder.StopPending;
    }
    void StartCapture()
    {
        if (!ValidTarget() || !ValidConfig()) { message = "Invalid state, scene, recorder or configuration."; return; }
        var source = recorder.config;
        var requested = new ProfilingRunConfig {
            scenario = scenario, prefab = prefab, enemyCount = enemyCount, warmupSeconds = warmup,
            captureSeconds = duration, profile = profile, repetition = repetition,
            maximumExpectedFps = source.maximumExpectedFps, capacityMargin = source.capacityMargin, resultsRoot = source.resultsRoot
        };
        bool previouslyEnabled = recorder.enabled;
        try
        {
            recorder.enabled = true;
            bool queued = recorder.RequestStart(requested);
            message = queued ? "Start request queued." : "Start unavailable.";
            if (!queued && !previouslyEnabled) recorder.enabled = false;
        }
        catch (Exception ex) { message = "Start failed: " + ex.Message; if (!previouslyEnabled && recorder.State == ProfilingMetricsRecorder.RunState.IDLE) recorder.enabled = false; }
    }
    void OnGUI()
    {
        EditorGUILayout.LabelField("Manual capture control", EditorStyles.boldLabel);
        bool locked = recorder != null && (recorder.StartPending || recorder.StopPending || recorder.State == ProfilingMetricsRecorder.RunState.WARMUP || recorder.State == ProfilingMetricsRecorder.RunState.CAPTURING);
        using (new EditorGUI.DisabledScope(locked))
        {
        recorder = (ProfilingMetricsRecorder)EditorGUILayout.ObjectField("Recorder", recorder, typeof(ProfilingMetricsRecorder), true);
        scenario = EditorGUILayout.TextField("Scenario", scenario);
        prefab = EditorGUILayout.TextField("Prefab identification", prefab);
        enemyCount = EditorGUILayout.IntField("Declared enemy count", enemyCount);
        warmup = EditorGUILayout.FloatField("Warmup (seconds)", warmup);
        duration = EditorGUILayout.FloatField("Capture (seconds)", duration);
        profile = (ProfilingRunConfig.ExperimentalProfile)EditorGUILayout.EnumPopup("Profile", profile);
        repetition = EditorGUILayout.IntField("Repetition", repetition);
        }
        EditorGUILayout.HelpBox("Count is descriptive; profile does not change global settings. Enter Play Mode manually and select the scene recorder.", MessageType.Info);
        using (new EditorGUI.DisabledScope(!ValidTarget() || !ValidConfig())) if (GUILayout.Button("Start Capture")) StartCapture();
        bool active = EditorApplication.isPlaying && recorder != null && (recorder.State == ProfilingMetricsRecorder.RunState.WARMUP || recorder.State == ProfilingMetricsRecorder.RunState.CAPTURING);
        bool startPending = recorder != null && recorder.StartPending;
        bool stopPending = recorder != null && recorder.StopPending;
        using (new EditorGUI.DisabledScope(!EditorApplication.isPlaying || (!active && !startPending) || stopPending))
            if (GUILayout.Button(startPending ? "Cancel Pending Start" : "Stop Capture")) { try { message = recorder.RequestStop() ? (startPending ? "Pending start cancelled." : "Stop request queued.") : "Stop unavailable."; } catch (Exception ex) { message = "Stop failed: " + ex.Message; } }
        bool exportable = EditorApplication.isPlaying && recorder != null && recorder.Result != null && !recorder.StartPending && !recorder.StopPending && (recorder.State == ProfilingMetricsRecorder.RunState.COMPLETED || recorder.State == ProfilingMetricsRecorder.RunState.FAILED);
        using (new EditorGUI.DisabledScope(!exportable)) if (GUILayout.Button("Export Results")) { try { message = "Exported: " + ProfilingResultsExporter.Export(recorder); } catch (Exception e) { message = "Export failed: " + e.Message; } }
        if (recorder != null)
        {
            EditorGUILayout.LabelField("Request", recorder.StartPending ? "START PENDING" : recorder.StopPending ? "STOP PENDING" : "NONE");
            EditorGUILayout.LabelField("State", recorder.State.ToString());
            if (!string.IsNullOrEmpty(recorder.RequestError)) EditorGUILayout.HelpBox(recorder.RequestError, MessageType.Error);
            EditorGUILayout.LabelField("Elapsed total / warmup / capture", $"{recorder.ElapsedRunSeconds:F2} / {recorder.ElapsedWarmupSeconds:F2} / {recorder.ElapsedCaptureSeconds:F2} s");
            var r = recorder.Result;
            if (r != null)
            {
                EditorGUILayout.LabelField("Run ID", r.runId ?? "UNAVAILABLE");
                EditorGUILayout.LabelField("Result / reason", (r.state ?? "IN_PROGRESS") + " / " + (r.terminationReason ?? "UNAVAILABLE"));
                EditorGUILayout.LabelField("Configuration status", r.configurationStatus ?? "UNAVAILABLE");
                double elapsed = recorder.State == ProfilingMetricsRecorder.RunState.WARMUP ? recorder.ElapsedWarmupSeconds : recorder.ElapsedCaptureSeconds;
                double total = recorder.State == ProfilingMetricsRecorder.RunState.WARMUP ? r.warmupRequested : r.captureRequested;
                if (active && total > 0) EditorGUI.ProgressBar(EditorGUILayout.GetControlRect(), Mathf.Clamp01((float)(elapsed / total)), "Current phase");
                if (!string.IsNullOrEmpty(r.failure)) EditorGUILayout.HelpBox(r.failure, MessageType.Error);
                if (r.metrics != null) foreach (var m in r.metrics) if (m != null && (!string.IsNullOrEmpty(m.error) || !string.IsNullOrEmpty(m.releaseError))) EditorGUILayout.HelpBox(m.name + ": " + m.error + " " + m.releaseError, MessageType.Warning);
            }
        }
        if (!string.IsNullOrEmpty(message)) EditorGUILayout.HelpBox(message, MessageType.Info);
    }
}

