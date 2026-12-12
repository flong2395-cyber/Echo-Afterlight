using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;

// TEMPORARY_LAB_DIAGNOSTIC: attach only to the experimental smoke scene.
public sealed class ProfilingLabSmokeProbe : MonoBehaviour
{
    [SerializeField] Rigidbody2D body;
    [SerializeField] Collider2D ground;
    const double Duration = 10.0;
    sealed class Counter { public string name, category, unit; public ProfilerRecorder recorder; }
    readonly List<Counter> counters = new List<Counter>();
    string run; double start, firstContact = -1; int steps, touchingSteps, lost, stableSteps, frames; bool previous, finished, started;
    Vector2 initialPosition, initialVelocity, stableAnchor; float maxStableDrift;
    void Start()
    {
        run = Guid.NewGuid().ToString("N");
        if (Application.productName != "Echo Afterlight Profiling Lab" || Application.companyName != "DefaultCompany" || !string.Equals(Application.dataPath.Replace('\\', '/'), "E:/Development/Echo Afterlight - Profiling Lab/Assets", StringComparison.OrdinalIgnoreCase) || gameObject.scene.path != "Assets/ProfilingLab/Scenes/Profiling_SmokeTest.unity" || body == null || ground == null || body.gameObject != gameObject || ground.gameObject.scene != gameObject.scene)
        { Debug.LogError("SMOKE_PROBE identity_or_reference_failure run=" + run); enabled = false; return; }
        start = Time.realtimeSinceStartupAsDouble; initialPosition = body.position; initialVelocity = body.linearVelocity; started = true;
        var handles = new List<ProfilerRecorderHandle>(); ProfilerRecorderHandle.GetAvailable(handles);
        string[] wanted = { "Physics2D.Step", "Physics2D.Simulate", "PhysicsCore2D.PhysicsWorld.Simulate", "PhysicsCore2D.PhysicsWorld.Simulate.StepWorlds", "PhysicsCore2D.PhysicsWorld.PreSimulate" };
        var selected = new HashSet<string>();
        foreach (var handle in handles)
        {
            var d = ProfilerRecorderHandle.GetDescription(handle); string name = d.Name, cat = d.Category.Name, unit = d.UnitType.ToString();
            bool main = name == "Main Thread" && cat == "Internal";
            bool contact = name == "Total Contacts" && cat == "Physics2D";
            bool candidate = Array.IndexOf(wanted, name) >= 0;
            if (!main && !contact && !candidate) continue;
            Debug.Log("F512A1_DESC run=" + run + " name=" + name + " category=" + cat + " unit=" + unit);
            if (candidate && (unit != "TimeNanoseconds" || cat.IndexOf("Physics", StringComparison.OrdinalIgnoreCase) < 0)) continue;
            if (!selected.Add(name + "|" + cat)) continue;
            try { var c = new Counter { name = name, category = cat, unit = unit, recorder = new ProfilerRecorder(handle, 4096, ProfilerRecorderOptions.StartImmediately | ProfilerRecorderOptions.Default) }; counters.Add(c); }
            catch (Exception e) { Debug.LogWarning("SMOKE_PROBE counter_start_failure run=" + run + " name=" + name + " category=" + cat + " error=" + e.Message); }
        }
        foreach (var name in wanted) { bool found = false; foreach (var c in counters) if (c.name == name) found = true; if (!found) Debug.Log("F512A1_UNAVAILABLE run=" + run + " name=" + name); }
        var scenes = new StringBuilder(); for (int i = 0; i < SceneManager.sceneCount; i++) { if (i != 0) scenes.Append(","); scenes.Append(SceneManager.GetSceneAt(i).path); }
        var pipeline = GraphicsSettings.currentRenderPipeline;
        Debug.Log("SMOKE_PROBE_START run=" + run + " product=" + Application.productName + " company=" + Application.companyName + " persistentDataPath=" + Application.persistentDataPath + " unity=" + Application.unityVersion + " pipeline=" + (pipeline ? pipeline.name + ":" + pipeline.GetType().FullName : "Built-in") + " renderer=" + "unavailable" + " graphics=" + SystemInfo.graphicsDeviceType + " quality=" + QualitySettings.names[QualitySettings.GetQualityLevel()] + " vsync=" + QualitySettings.vSyncCount + " targetFrameRate=" + Application.targetFrameRate + " fixedDelta=" + Time.fixedDeltaTime + " maximumDelta=" + Time.maximumDeltaTime + " resolution=" + Screen.width + "x" + Screen.height + " scenes=" + scenes);
    }
    void FixedUpdate()
    {
        if (!started || finished) return; steps++;
        bool touching = body.IsTouching(ground);
        if (touching) { touchingSteps++; if (firstContact < 0) { firstContact = Time.realtimeSinceStartupAsDouble - start; stableAnchor = body.position; } }
        if (previous && !touching) lost++; previous = touching;
        if (firstContact >= 0 && touching && body.linearVelocity.sqrMagnitude < 0.0001f && Mathf.Abs(body.angularVelocity) < 0.1f)
        { if (stableSteps == 0) stableAnchor = body.position; stableSteps++; maxStableDrift = Mathf.Max(maxStableDrift, Vector2.Distance(stableAnchor, body.position)); }
        else { stableSteps = 0; maxStableDrift = 0; }
    }
    void Update() { if (!started || finished) return; frames++; if (Time.realtimeSinceStartupAsDouble - start >= Duration) Finish("completed"); }
    void Finish(string reason)
    {
        if (!started || finished) return; finished = true; double elapsed = Time.realtimeSinceStartupAsDouble - start;
        var sb = new StringBuilder(); sb.Append("SMOKE_PROBE_END run=").Append(run).Append(" status=").Append(reason).Append(" elapsedSeconds=").Append(elapsed.ToString("F3")).Append(" initialPosition=").Append(initialPosition).Append(" finalPosition=").Append(body.position).Append(" initialVelocity=").Append(initialVelocity).Append(" finalVelocity=").Append(body.linearVelocity).Append(" observedFrames=").Append(frames).Append(" fixedSteps=").Append(steps).Append(" firstContactSeconds=").Append(firstContact.ToString("F3")).Append(" ground=").Append(ground.name).Append(" groundInstanceId=").Append(ground.GetEntityId().ToString()).Append(" touchingSteps=").Append(touchingSteps).Append(" contactLosses=").Append(lost).Append(" touchingAtEnd=").Append(previous).Append(" stableConsecutiveSteps=").Append(stableSteps).Append(" stableMaxDrift=").Append(maxStableDrift);
        foreach (var c in counters)
        {
            try { var samples = new List<ProfilerRecorderSample>(); bool valid = c.recorder.Valid; if (valid) c.recorder.CopyTo(samples, true); long min = long.MaxValue, max = long.MinValue, last = 0; foreach (var s in samples) { min = Math.Min(min, s.Value); max = Math.Max(max, s.Value); last = s.Value; } sb.Append("\nCOUNTER run=").Append(run).Append(" name=").Append(c.name).Append(" category=").Append(c.category).Append(" unit=").Append(c.unit).Append(" valid=").Append(valid).Append(" running=").Append(c.recorder.IsRunning).Append(" samples=").Append(samples.Count).Append(" wrapped=").Append(c.recorder.WrappedAround).Append(" intervalSeconds=").Append(elapsed.ToString("F3")); if (samples.Count > 0) sb.Append(" min=").Append(min).Append(" max=").Append(max).Append(" last=").Append(last); }
            catch (Exception e) { sb.Append("\nCOUNTER_ERROR name=").Append(c.name).Append(" error=").Append(e.Message); }
            finally { c.recorder.Dispose(); }
        }
        counters.Clear(); Debug.Log(sb.ToString());
    }
    void OnDestroy() { Finish("destroyed_before_completion"); foreach (var c in counters) c.recorder.Dispose(); counters.Clear(); }
}






