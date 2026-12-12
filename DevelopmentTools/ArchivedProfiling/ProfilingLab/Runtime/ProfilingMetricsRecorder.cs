using System;
using System.Collections.Generic;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using System.Globalization;

// Laboratory-only; ordinary start and stop requests are accepted from Update.
public sealed class ProfilingMetricsRecorder : MonoBehaviour
{
    public enum RunState { IDLE, WARMUP, CAPTURING, COMPLETED, FAILED, DISPOSED }
    [SerializeField] public ProfilingRunConfig config = new ProfilingRunConfig();
    public RunState State { get; private set; } = RunState.IDLE;
    [Serializable] public sealed class Metric
    {
        public string name, category, unit, status, error, copyError, releaseError; public string nativeSamplesNotRecovered = "UNKNOWN", demonstratedLossCount = "UNKNOWN";
        public bool required;
        public int capacity, sampleCount; public int retainedSamples, completeIntervals, partialStartIntervals, partialEndIntervals, indeterminateIntervals, excludedFromStatistics; public string statisticsEligibility = "NOT_EVALUABLE"; public string missingSampleCount = "UNKNOWN"; public double recorderStartRealSeconds, recorderStopRealSeconds;
        public bool wrapped, lossDetectionIncomplete = true;
        public string effectiveCapacity = "UNKNOWN", wrappedStatus = "UNKNOWN";
        [NonSerialized] public ProfilerRecorder recorder;
        [NonSerialized] public List<ProfilerRecorderSample> samples;
        [NonSerialized] public bool initialized;
    }
    public enum IntervalClassification { COMPLETE_INTERVAL, PARTIAL_START_INTERVAL, PARTIAL_END_INTERVAL, INDETERMINATE_INTERVAL }
    [Serializable] public struct FrameObservation { public int frameIndex, sampleIndex, fixedSteps; public double timestampSeconds, frameTimeSeconds; public bool frameTimeAvailable; public IntervalClassification interval; }
    [Serializable] public sealed class EnvironmentSnapshot
    {
        public string phase, simulationMode, activeScene;
        public double realSeconds;
        public int frameIndex, qualityLevel, vSync, targetFrameRate, width, height, velocityIterations, positionIterations, simulationLayers, simulationModeValue;
        public float timeScale, fixedDeltaTime, maximumDeltaTime, gravityX, gravityY;
        public bool queriesHitTriggers, queriesStartInColliders, reuseCollisionCallbacks, callbacksOnDisable, useSubStepping, useSubStepContacts;
        public int maxSubStepCount; public float minSubStepFPS, defaultContactOffset, bounceThreshold, timeToSleep;
        public string[] loadedScenes;
        public int[] layerCollisionMasks;
    }
    [Serializable] public sealed class ConfigurationChange
    {
        public string status = "INVALID_CONFIGURATION_CHANGED", parameter, originalValue, detectedValue, phase;
        public double realSeconds; public int frameIndex, sampleIndex;
    }
    [Serializable] public sealed class Metadata
    {
        public string terminationReason, stopRequestedPhase;
        public string schema = "f5.1.2-b-v2", exportSchema = "f5.1.3-f1-v1", runId, state, failure, unityVersion, platform, device, graphics, quality, scenario, prefab, profile;
        public string mainThreadAlignment = "UNVERIFIED", physicsAlignment = "UNVERIFIED", nativeTimestamps = "UNAVAILABLE", nativeLossDetection = "INCOMPLETE", frameTimeUnit = "seconds", recorderOptions = "Default | StartImmediately";
        public int enemyCount, repetition, capacity, frameCount, missingFrameIntervals, totalFixedSteps, vSync, targetFrameRate, width, height;
        public float fixedDeltaTime, maximumDeltaTime, timeScale, warmupRequested, captureRequested;
        public double warmupEffective, captureEffective, captureStartRealSeconds;
        public bool frameBufferOverflow, potentialNativeLoss, baselineValid;
        public string experimentalVersion = "F5.1.2-B.1.1", applicationVersion, operatingSystem, processor, processorLogicalCount, systemMemoryMB, gpu, graphicsMemoryMB;
        public string renderPipeline, renderer = "NOT_VERIFIED: effective camera renderer not safely queried", colorSpace, refreshRateHz, refreshRateSource = "Screen.currentResolution.refreshRateRatio", deepProfile = "NOT_VERIFIED: no verified public runtime API", activeScene, physicsSimulationMode;
        public string[] loadedScenes, physicsLayerNames;
        public int[] physicsLayerCollisionMasks;
        public int physicsVelocityIterations, physicsPositionIterations, physicsSimulationLayers, physicsMaxSubStepCount;
        public float physicsGravityX, physicsGravityY, physicsDefaultContactOffset, physicsBounceThreshold, physicsTimeToSleep, physicsMinSubStepFps;
        public bool physicsQueriesHitTriggers, physicsQueriesStartInColliders, physicsReuseCollisionCallbacks, physicsCallbacksOnDisable, physicsUseSubStepping, physicsUseSubStepContacts;
        public string physicsJobOptions = "NOT_VERIFIED: not captured", physicsColliderOverrides = "NOT_VERIFIED: per-object settings not enumerated";
        public string finalEnvironmentStatus = "NOT_VERIFIED", configurationStatus = "VALID", resultsRoot, monitoring = "Critical properties every 30 observed Update callbacks and phase boundaries; brief transient changes may be missed";
        public EnvironmentSnapshot warmupEnvironment, captureEnvironment, finalEnvironment;
        public string captureEnvironmentStatus = "NOT_STARTED";
        public bool captureStarted;
        public AcceptedConfiguration acceptedConfiguration;
        public ConfigurationChange configurationChange;
        public int physicalIntervalsRetained, physicalCompleteIntervals, physicalPartialStartIntervals, physicalPartialEndIntervals, physicalIndeterminateIntervals, physicalExcludedFromStatistics;
        public int frameTimeObservations, frameTimeRetained, frameTimeValid, frameTimeCompleteIntervals, frameTimePartialStartIntervals, frameTimePartialEndIntervals, frameTimeIndeterminateIntervals, frameTimeExcluded; public string frameTimeDemonstratedLosses = "UNKNOWN", frameTimeIndeterminateLosses = "UNKNOWN", frameTimeStatisticsEligibility = "NOT_EVALUABLE";
        public string physicalStatisticsEligibility = "NOT_EVALUABLE", nativeSampleTime = "UNAVAILABLE: production timestamp and frame alignment not established";
        public Metric[] metrics;
    }
    public Metadata Result { get; private set; }
    public FrameObservation[] Frames { get; private set; }
    [Serializable] public sealed class AcceptedConfiguration
    {
        public string runId, scenario, prefab, profile, resultsRoot;
        public int enemyCount, repetition, capacity, maximumExpectedFps, capacityMargin;
        public float warmupSeconds, captureSeconds;
    }
    sealed class FrozenConfiguration
    {
        public readonly string runId, scenario, prefab, profile, resultsRoot;
        public readonly int enemyCount, repetition, capacity, maximumExpectedFps, capacityMargin;
        public readonly float warmupSeconds, captureSeconds;
        public FrozenConfiguration(ProfilingRunConfig c, int bufferCapacity)
        {
            runId = Guid.NewGuid().ToString("N"); scenario = c.scenario; prefab = c.prefab; profile = c.profile.ToString(); resultsRoot = c.resultsRoot;
            enemyCount = c.enemyCount; repetition = c.repetition; capacity = bufferCapacity; warmupSeconds = c.warmupSeconds; captureSeconds = c.captureSeconds;
            maximumExpectedFps = c.maximumExpectedFps; capacityMargin = c.capacityMargin;
        }
        public AcceptedConfiguration Snapshot() => new AcceptedConfiguration { runId = runId, scenario = scenario, prefab = prefab, profile = profile, resultsRoot = resultsRoot, enemyCount = enemyCount, repetition = repetition, capacity = capacity, maximumExpectedFps = maximumExpectedFps, capacityMargin = capacityMargin, warmupSeconds = warmupSeconds, captureSeconds = captureSeconds };
    }
    FrozenConfiguration frozen;
    EnvironmentSnapshot accepted;
    ulong[] acceptedSceneHandles;
    ulong acceptedActiveSceneHandle; int monitorTicks;
    public string FrozenResultsRoot { get { if (frozen == null) throw new InvalidOperationException("No accepted run"); return frozen.resultsRoot; } }
    int frameCount, pendingSteps, totalSteps;
    double warmupStart, captureStart, previousFrame, endedAt;
    bool stopRequested;
    [NonSerialized] bool stopPending;
    [NonSerialized] ProfilingRunConfig pendingStart;
    public bool StartPending => pendingStart != null;
    public bool StopPending => stopPending;
    public string RequestError { get; private set; }

    static void ValidateRequest(ProfilingRunConfig c)
    {
        if (c == null || string.IsNullOrWhiteSpace(c.scenario) || string.IsNullOrWhiteSpace(c.prefab)
            || string.IsNullOrWhiteSpace(c.resultsRoot) || c.enemyCount < 0 || c.repetition < 1
            || !Enum.IsDefined(typeof(ProfilingRunConfig.ExperimentalProfile), c.profile)
            || float.IsNaN(c.warmupSeconds) || float.IsInfinity(c.warmupSeconds) || c.warmupSeconds < 0
            || float.IsNaN(c.captureSeconds) || float.IsInfinity(c.captureSeconds) || c.captureSeconds <= 0
            || c.maximumExpectedFps < 1 || c.capacityMargin < 1
            || Math.Ceiling((double)c.captureSeconds * c.maximumExpectedFps * c.capacityMargin) + 2 > 1048576)
            throw new ArgumentException("Invalid run configuration.");
    }
    public bool RequestStart(ProfilingRunConfig requested)
    {
        if (State != RunState.IDLE || StartPending || StopPending || !isActiveAndEnabled) return false;
        if (Application.productName != "Echo Afterlight Profiling Lab" || !string.Equals(Application.dataPath.Replace('\\','/'), "E:/Development/Echo Afterlight - Profiling Lab/Assets", StringComparison.OrdinalIgnoreCase) || gameObject.scene.path != "Assets/ProfilingLab/Scenes/Profiling_SmokeTest.unity") throw new InvalidOperationException("Unexpected project or scene.");
        ValidateRequest(requested);
        foreach (var other in UnityEngine.Object.FindObjectsByType<ProfilingMetricsRecorder>(FindObjectsInactive.Include))
            if (other != this && (other.StartPending || other.State == RunState.WARMUP || other.State == RunState.CAPTURING)) return false;
        pendingStart = new ProfilingRunConfig {
            scenario = requested.scenario, prefab = requested.prefab, enemyCount = requested.enemyCount,
            repetition = requested.repetition, profile = requested.profile, warmupSeconds = requested.warmupSeconds,
            captureSeconds = requested.captureSeconds, maximumExpectedFps = requested.maximumExpectedFps,
            capacityMargin = requested.capacityMargin, resultsRoot = requested.resultsRoot
        };
        RequestError = null;
        return true;
    }
    public double ElapsedRunSeconds { get { if (Result == null) return 0; double end = State == RunState.WARMUP || State == RunState.CAPTURING ? Time.realtimeSinceStartupAsDouble : endedAt; return Math.Max(0, end - warmupStart); } }
    public double ElapsedWarmupSeconds { get { if (Result == null) return 0; return State == RunState.WARMUP ? Math.Max(0, Time.realtimeSinceStartupAsDouble - warmupStart) : Result.warmupEffective; } }
    public double ElapsedCaptureSeconds { get { if (Result == null) return 0; return State == RunState.CAPTURING ? Math.Max(0, Time.realtimeSinceStartupAsDouble - captureStart) : Result.captureEffective; } }
    public bool RequestStop()
    {
        if (StartPending && State == RunState.IDLE) { pendingStart = null; RequestError = null; return true; }
        if (stopPending || stopRequested || (State != RunState.WARMUP && State != RunState.CAPTURING)) return false;
        stopPending = true;
        return true;
    }
    void ProcessStop()
    {
        stopPending = false;
        if (State != RunState.WARMUP && State != RunState.CAPTURING) return;
        stopRequested = true;
        double now = Time.realtimeSinceStartupAsDouble;
        Result.terminationReason = "STOPPED_BY_USER";
        Result.stopRequestedPhase = State.ToString();
        Result.baselineValid = false;
        if (State == RunState.CAPTURING) { Finish(now); return; }
        CheckEnvironment();
        Result.warmupEffective = Math.Max(0, now - warmupStart);
        endedAt = now;
        Release();
        try { Result.finalEnvironment = ReadEnvironment("WARMUP_STOPPED"); Result.finalEnvironmentStatus = "AVAILABLE"; }
        catch (Exception ex) { Result.finalEnvironmentStatus = "UNAVAILABLE"; if (string.IsNullOrEmpty(Result.failure)) Result.failure = ex.ToString(); }
        State = string.IsNullOrEmpty(Result.failure) ? RunState.COMPLETED : RunState.FAILED;
        Result.state = Result.configurationChange != null ? "INVALID_CONFIGURATION_CHANGED" : State.ToString();
    }
    bool previousFrameValid;
    static readonly string[] Names = { "Main Thread", "GC Allocated In Frame", "Total Used Memory", "Physics2D.Simulate", "System Used Memory", "Total Contacts", "Solver Simulation Count" };
    static readonly string[] Categories = { "Internal", "Memory", "Memory", "Physics2D", "Memory", "Physics2D", "Physics2D" };
    static readonly string[] Units = { "TimeNanoseconds", "Bytes", "Bytes", "TimeNanoseconds", "Bytes", "Count", "Count" };
    void BeginRun(ProfilingRunConfig requested)
    {
        if (State != RunState.IDLE || !isActiveAndEnabled) throw new InvalidOperationException("Recorder must be enabled and idle.");
        if (Application.productName != "Echo Afterlight Profiling Lab" || !string.Equals(Application.dataPath.Replace('\\','/'), "E:/Development/Echo Afterlight - Profiling Lab/Assets", StringComparison.OrdinalIgnoreCase) || gameObject.scene.path != "Assets/ProfilingLab/Scenes/Profiling_SmokeTest.unity") throw new InvalidOperationException("Unexpected project or scene.");
        ValidateRequest(requested);
        double requestedCapacity = Math.Ceiling((double)requested.captureSeconds * requested.maximumExpectedFps * requested.capacityMargin) + 2;
        if (requestedCapacity > 1048576) throw new ArgumentException("Requested buffer exceeds limit.");
        int capacity = (int)requestedCapacity;
        frozen = new FrozenConfiguration(requested, capacity);
        Frames = new FrameObservation[capacity];
        Result = new Metadata { runId = frozen.runId, scenario = frozen.scenario, prefab = frozen.prefab, enemyCount = frozen.enemyCount, repetition = frozen.repetition, profile = frozen.profile, warmupRequested = frozen.warmupSeconds, captureRequested = frozen.captureSeconds, capacity = frozen.capacity, resultsRoot = frozen.resultsRoot, unityVersion = Application.unityVersion, platform = Application.platform.ToString(), device = SystemInfo.deviceModel, graphics = SystemInfo.graphicsDeviceType.ToString(), quality = QualitySettings.names[QualitySettings.GetQualityLevel()], vSync = QualitySettings.vSyncCount, targetFrameRate = Application.targetFrameRate, fixedDeltaTime = Time.fixedDeltaTime, maximumDeltaTime = Time.maximumDeltaTime, timeScale = Time.timeScale, width = Screen.width, height = Screen.height, metrics = new Metric[Names.Length] };
        Result.acceptedConfiguration = frozen.Snapshot();
        CaptureEnvironment(Result);
        accepted = ReadEnvironment("WARMUP");
        Result.warmupEnvironment = ReadEnvironment("WARMUP");
        acceptedSceneHandles = new ulong[SceneManager.sceneCount];
        for (int i = 0; i < acceptedSceneHandles.Length; i++) acceptedSceneHandles[i] = SceneManager.GetSceneAt(i).handle.GetRawData();
        acceptedActiveSceneHandle = SceneManager.GetActiveScene().handle.GetRawData();
        for (int i = 0; i < Names.Length; i++) Result.metrics[i] = new Metric { name = Names[i], category = Categories[i], unit = Units[i], required = i < 4, capacity = capacity, status = "NOT_STARTED", samples = new List<ProfilerRecorderSample>(capacity) };
        warmupStart = Time.realtimeSinceStartupAsDouble; State = RunState.WARMUP;
    }
    static string Known(string value) { return string.IsNullOrWhiteSpace(value) || value == "Unknown" ? "UNAVAILABLE" : value; }
    static string Positive(int value) { return value > 0 ? value.ToString(CultureInfo.InvariantCulture) : "UNAVAILABLE"; }
    static void CaptureEnvironment(Metadata m)
    {
        m.applicationVersion = Known(Application.version);
        m.operatingSystem = Known(SystemInfo.operatingSystem);
        m.processor = Known(SystemInfo.processorType);
        m.processorLogicalCount = Positive(SystemInfo.processorCount);
        m.systemMemoryMB = Positive(SystemInfo.systemMemorySize);
        m.gpu = Known(SystemInfo.graphicsDeviceName);
        m.graphicsMemoryMB = Positive(SystemInfo.graphicsMemorySize);
        var pipeline = GraphicsSettings.currentRenderPipeline;
        m.renderPipeline = pipeline == null ? "BUILT_IN" : Known(pipeline.name) + " (" + pipeline.GetType().FullName + ")";
        if (pipeline == null) m.renderer = "NOT_APPLICABLE: built-in pipeline";
        m.colorSpace = QualitySettings.activeColorSpace.ToString();
        double hz = Screen.currentResolution.refreshRateRatio.value;
        m.refreshRateHz = hz > 0 && !double.IsNaN(hz) && !double.IsInfinity(hz) ? hz.ToString("R", CultureInfo.InvariantCulture) : "UNAVAILABLE";
        m.activeScene = Known(SceneManager.GetActiveScene().path);
        m.loadedScenes = new string[SceneManager.sceneCount];
        for (int i = 0; i < m.loadedScenes.Length; i++) m.loadedScenes[i] = Known(SceneManager.GetSceneAt(i).path);
        m.physicsSimulationMode = Physics2D.simulationMode.ToString();
        m.physicsVelocityIterations = Physics2D.velocityIterations;
        m.physicsPositionIterations = Physics2D.positionIterations;
        m.physicsGravityX = Physics2D.gravity.x; m.physicsGravityY = Physics2D.gravity.y;
        m.physicsQueriesHitTriggers = Physics2D.queriesHitTriggers;
        m.physicsQueriesStartInColliders = Physics2D.queriesStartInColliders;
        m.physicsReuseCollisionCallbacks = Physics2D.reuseCollisionCallbacks;
        m.physicsCallbacksOnDisable = Physics2D.callbacksOnDisable;
        m.physicsSimulationLayers = Physics2D.simulationLayers.value;
        m.physicsDefaultContactOffset = Physics2D.defaultContactOffset;
        m.physicsBounceThreshold = Physics2D.bounceThreshold;
        m.physicsTimeToSleep = Physics2D.timeToSleep;
        m.physicsUseSubStepping = Physics2D.useSubStepping;
        m.physicsUseSubStepContacts = Physics2D.useSubStepContacts;
        m.physicsMaxSubStepCount = Physics2D.maxSubStepCount;
        m.physicsMinSubStepFps = Physics2D.minSubStepFPS;
        m.physicsLayerNames = new string[32]; m.physicsLayerCollisionMasks = new int[32];
        for (int i = 0; i < 32; i++) { m.physicsLayerNames[i] = Known(LayerMask.LayerToName(i)); m.physicsLayerCollisionMasks[i] = Physics2D.GetLayerCollisionMask(i); }
    }
    EnvironmentSnapshot ReadEnvironment(string phase)
    {
        var e = new EnvironmentSnapshot { phase = phase, realSeconds = Time.realtimeSinceStartupAsDouble, frameIndex = Time.frameCount,
            timeScale = Time.timeScale, fixedDeltaTime = Time.fixedDeltaTime, maximumDeltaTime = Time.maximumDeltaTime,
            targetFrameRate = Application.targetFrameRate, vSync = QualitySettings.vSyncCount, qualityLevel = QualitySettings.GetQualityLevel(), width = Screen.width, height = Screen.height,
            simulationMode = Physics2D.simulationMode.ToString(), simulationModeValue = (int)Physics2D.simulationMode, velocityIterations = Physics2D.velocityIterations, positionIterations = Physics2D.positionIterations,
            simulationLayers = Physics2D.simulationLayers.value, gravityX = Physics2D.gravity.x, gravityY = Physics2D.gravity.y,
            queriesHitTriggers = Physics2D.queriesHitTriggers, queriesStartInColliders = Physics2D.queriesStartInColliders,
            reuseCollisionCallbacks = Physics2D.reuseCollisionCallbacks, callbacksOnDisable = Physics2D.callbacksOnDisable,
            useSubStepping = Physics2D.useSubStepping, useSubStepContacts = Physics2D.useSubStepContacts,
            maxSubStepCount = Physics2D.maxSubStepCount, minSubStepFPS = Physics2D.minSubStepFPS,
            defaultContactOffset = Physics2D.defaultContactOffset, bounceThreshold = Physics2D.bounceThreshold, timeToSleep = Physics2D.timeToSleep,
            activeScene = Known(SceneManager.GetActiveScene().path), loadedScenes = new string[SceneManager.sceneCount], layerCollisionMasks = new int[32] };
        for (int i = 0; i < e.loadedScenes.Length; i++) e.loadedScenes[i] = Known(SceneManager.GetSceneAt(i).path);
        for (int i = 0; i < 32; i++) e.layerCollisionMasks[i] = Physics2D.GetLayerCollisionMask(i);
        return e;
    }
    bool Changed<T>(string parameter, T original, T current) where T : IEquatable<T>
    {
        if (original.Equals(current)) return false;
        if (Result.configurationChange == null) Result.configurationChange = new ConfigurationChange { parameter = parameter, originalValue = Convert.ToString(original, CultureInfo.InvariantCulture), detectedValue = Convert.ToString(current, CultureInfo.InvariantCulture), phase = State.ToString(), realSeconds = Time.realtimeSinceStartupAsDouble, frameIndex = Time.frameCount, sampleIndex = frameCount };
        Result.configurationStatus = "INVALID_CONFIGURATION_CHANGED"; Result.baselineValid = false; return true;
    }
    bool CheckEnvironment()
    {
        var a = accepted;
        if (Changed("Time.timeScale", a.timeScale, Time.timeScale) || Changed("Time.fixedDeltaTime", a.fixedDeltaTime, Time.fixedDeltaTime) || Changed("Time.maximumDeltaTime", a.maximumDeltaTime, Time.maximumDeltaTime) ||
            Changed("Application.targetFrameRate", a.targetFrameRate, Application.targetFrameRate) || Changed("QualitySettings.vSyncCount", a.vSync, QualitySettings.vSyncCount) || Changed("QualityLevel", a.qualityLevel, QualitySettings.GetQualityLevel()) ||
            Changed("Screen.width", a.width, Screen.width) || Changed("Screen.height", a.height, Screen.height) ||
            Changed("Physics2D.simulationMode", a.simulationModeValue, (int)Physics2D.simulationMode) ||
            Changed("Physics2D.velocityIterations", a.velocityIterations, Physics2D.velocityIterations) || Changed("Physics2D.positionIterations", a.positionIterations, Physics2D.positionIterations) ||
            Changed("Physics2D.simulationLayers", a.simulationLayers, Physics2D.simulationLayers.value) || Changed("Physics2D.gravity.x", a.gravityX, Physics2D.gravity.x) || Changed("Physics2D.gravity.y", a.gravityY, Physics2D.gravity.y) ||
            Changed("Physics2D.queriesHitTriggers", a.queriesHitTriggers, Physics2D.queriesHitTriggers) || Changed("Physics2D.queriesStartInColliders", a.queriesStartInColliders, Physics2D.queriesStartInColliders) ||
            Changed("Physics2D.reuseCollisionCallbacks", a.reuseCollisionCallbacks, Physics2D.reuseCollisionCallbacks) || Changed("Physics2D.callbacksOnDisable", a.callbacksOnDisable, Physics2D.callbacksOnDisable) ||
            Changed("Physics2D.useSubStepping", a.useSubStepping, Physics2D.useSubStepping) || Changed("Physics2D.useSubStepContacts", a.useSubStepContacts, Physics2D.useSubStepContacts) ||
            Changed("Physics2D.maxSubStepCount", a.maxSubStepCount, Physics2D.maxSubStepCount) || Changed("Physics2D.minSubStepFPS", a.minSubStepFPS, Physics2D.minSubStepFPS) ||
            Changed("Physics2D.defaultContactOffset", a.defaultContactOffset, Physics2D.defaultContactOffset) || Changed("Physics2D.bounceThreshold", a.bounceThreshold, Physics2D.bounceThreshold) || Changed("Physics2D.timeToSleep", a.timeToSleep, Physics2D.timeToSleep) ||
            Changed("SceneManager.sceneCount", acceptedSceneHandles.Length, SceneManager.sceneCount) || Changed("SceneManager.activeSceneHandle", acceptedActiveSceneHandle, SceneManager.GetActiveScene().handle.GetRawData())) return true;
        for (int i = 0; i < acceptedSceneHandles.Length; i++) { ulong current = SceneManager.GetSceneAt(i).handle.GetRawData(); if (acceptedSceneHandles[i] != current) return Changed("SceneManager.sceneHandle[" + i.ToString(CultureInfo.InvariantCulture) + "]", acceptedSceneHandles[i], current); }
        for (int i = 0; i < 32; i++) if (a.layerCollisionMasks[i] != Physics2D.GetLayerCollisionMask(i)) return Changed("Physics2D.layerMask[" + i.ToString(CultureInfo.InvariantCulture) + "]", a.layerCollisionMasks[i], Physics2D.GetLayerCollisionMask(i));
        return false;
    }
    void InvalidateRun(double now)
    {
        if (State == RunState.CAPTURING) Finish(now);
        else { endedAt = now; Result.warmupEffective = Math.Max(0, now - warmupStart); Result.finalEnvironment = ReadEnvironment("WARMUP_INVALIDATED"); Result.finalEnvironmentStatus = "AVAILABLE"; Result.state = "INVALID_CONFIGURATION_CHANGED"; Result.baselineValid = false; State = RunState.COMPLETED; Release(); }
    }
    void FixedUpdate() { if (State == RunState.CAPTURING) { pendingSteps++; totalSteps++; } }
    void Update()
    {
        if (StartPending)
        {
            var requested = pendingStart;
            pendingStart = null;
            try { BeginRun(requested); }
            catch (Exception ex)
            {
                RequestError = ex.ToString();
                Result = null; frozen = null; Frames = null;
            }
            return;
        }
        if (StopPending)
        {
            try { ProcessStop(); }
            catch (Exception ex)
            {
                RequestError = ex.ToString();
                endedAt = Time.realtimeSinceStartupAsDouble;
                if (Result != null)
                {
                    if (string.IsNullOrEmpty(Result.failure)) Result.failure = RequestError;
                    Result.baselineValid = false;
                    Result.state = Result.configurationChange != null ? "INVALID_CONFIGURATION_CHANGED" : "FAILED";
                }
                Release();
                State = RunState.FAILED;
            }
            return;
        }
        if (State == RunState.WARMUP || State == RunState.CAPTURING)
        {
            monitorTicks++;
            if (monitorTicks >= 30) { monitorTicks = 0; if (CheckEnvironment()) { InvalidateRun(Time.realtimeSinceStartupAsDouble); return; } }
        }
        if (State == RunState.WARMUP && Time.realtimeSinceStartupAsDouble - warmupStart >= frozen.warmupSeconds)
        {
            if (CheckEnvironment()) { InvalidateRun(Time.realtimeSinceStartupAsDouble); return; }
            Result.captureEnvironment = ReadEnvironment("CAPTURE_START");
            Result.captureEnvironmentStatus = "AVAILABLE";
            try { StartRecorders(); } catch (Exception e) { Fail(e.Message); }
            return;
        }
        if (State != RunState.CAPTURING) return;
        double now = Time.realtimeSinceStartupAsDouble;
        if (now - captureStart >= frozen.captureSeconds) { Finish(now); return; }
        if (!previousFrameValid) { Frames[frameCount] = new FrameObservation { frameIndex = Time.frameCount, sampleIndex = frameCount, fixedSteps = pendingSteps, timestampSeconds = now - captureStart, frameTimeAvailable = false, interval = IntervalClassification.PARTIAL_START_INTERVAL }; frameCount++; previousFrame = now; previousFrameValid = true; pendingSteps = 0; Result.missingFrameIntervals++; return; }
        if (frameCount >= Frames.Length - 1) { Result.frameBufferOverflow = true; Finish(now); Result.failure = "Frame buffer capacity reached"; Result.state = "FAILED"; State = RunState.FAILED; return; }
        Frames[frameCount] = new FrameObservation { frameIndex = Time.frameCount, sampleIndex = frameCount, fixedSteps = pendingSteps, timestampSeconds = now - captureStart, frameTimeSeconds = now - previousFrame, frameTimeAvailable = true, interval = IntervalClassification.INDETERMINATE_INTERVAL };
        frameCount++; previousFrame = now; pendingSteps = 0;
    }
    void StartRecorders()
    {
        var handles = new List<ProfilerRecorderHandle>(); ProfilerRecorderHandle.GetAvailable(handles);
        foreach (var m in Result.metrics)
        {
            bool found = false;
            foreach (var h in handles)
            {
                var d = ProfilerRecorderHandle.GetDescription(h);
                if (d.Name != m.name || d.Category.Name != m.category || d.UnitType.ToString() != m.unit) continue;
                found = true;
                try { m.recorderStartRealSeconds = Time.realtimeSinceStartupAsDouble; m.recorder = new ProfilerRecorder(h, m.capacity, ProfilerRecorderOptions.Default | ProfilerRecorderOptions.StartImmediately); m.initialized = m.recorder.Valid; m.status = m.initialized ? "ACTIVE" : "UNAVAILABLE"; }
                catch (Exception e) { m.status = "UNAVAILABLE"; m.error = e.Message; }
                break;
            }
            if (!found) { m.status = "UNAVAILABLE"; m.error = "Exact name, category and unit not found"; }
            if (m.required && !m.initialized) throw new InvalidOperationException("Required metric unavailable: " + m.name);
        }
        captureStart = Time.realtimeSinceStartupAsDouble; Result.captureStartRealSeconds = captureStart; Result.warmupEffective = captureStart - warmupStart; State = RunState.CAPTURING; Result.captureStarted = true;
    }
    void Finish(double now)
    {
        endedAt = now;
        CheckEnvironment();
        if (frameCount < Frames.Length) { Frames[frameCount] = new FrameObservation { frameIndex = Time.frameCount, sampleIndex = frameCount, fixedSteps = pendingSteps, timestampSeconds = now - captureStart, frameTimeAvailable = false, interval = previousFrameValid ? IntervalClassification.PARTIAL_END_INTERVAL : IntervalClassification.INDETERMINATE_INTERVAL }; frameCount++; pendingSteps = 0; }
        Result.captureEffective = now - captureStart; Result.frameCount = frameCount; Result.totalFixedSteps = totalSteps;
        Result.physicalIntervalsRetained = frameCount;
        for (int i = 0; i < frameCount; i++) { switch (Frames[i].interval) { case IntervalClassification.COMPLETE_INTERVAL: Result.physicalCompleteIntervals++; break; case IntervalClassification.PARTIAL_START_INTERVAL: Result.physicalPartialStartIntervals++; break; case IntervalClassification.PARTIAL_END_INTERVAL: Result.physicalPartialEndIntervals++; break; default: Result.physicalIndeterminateIntervals++; break; } }
        Result.physicalExcludedFromStatistics = frameCount - Result.physicalCompleteIntervals;
        Result.frameTimeObservations = frameCount;
        for (int i = 0; i < frameCount; i++)
        {
            var f = Frames[i];
            switch (f.interval) { case IntervalClassification.COMPLETE_INTERVAL: Result.frameTimeCompleteIntervals++; break; case IntervalClassification.PARTIAL_START_INTERVAL: Result.frameTimePartialStartIntervals++; break; case IntervalClassification.PARTIAL_END_INTERVAL: Result.frameTimePartialEndIntervals++; break; default: Result.frameTimeIndeterminateIntervals++; break; }
            if (f.frameTimeAvailable) { Result.frameTimeRetained++; if (!double.IsNaN(f.frameTimeSeconds) && !double.IsInfinity(f.frameTimeSeconds) && f.frameTimeSeconds >= 0) Result.frameTimeValid++; }
        }
        Result.frameTimeExcluded = Result.frameTimeRetained; // No correspondence is yet eligible for complete-interval statistics.

        bool invalid = false;
        foreach (var m in Result.metrics)
        {
            if (!m.initialized) continue;
            try
            {
                m.recorder.Stop(); m.recorderStopRealSeconds = Time.realtimeSinceStartupAsDouble;
                try { m.effectiveCapacity = m.recorder.Capacity.ToString(CultureInfo.InvariantCulture); } catch { m.effectiveCapacity = "UNKNOWN"; }
                m.wrapped = m.recorder.WrappedAround;
                m.wrappedStatus = "AVAILABLE";
                m.recorder.CopyTo(m.samples, true);
                m.sampleCount = m.samples.Count; m.retainedSamples = m.sampleCount; m.indeterminateIntervals = m.sampleCount; m.excludedFromStatistics = m.sampleCount;
                if (m.wrapped || m.sampleCount >= m.capacity) { Result.potentialNativeLoss = true; invalid = true; }
                m.status = m.sampleCount > 0 ? "VALID_UNALIGNED" : "MISSING";
                if (m.required && m.sampleCount == 0 && Result.configurationChange == null && !stopRequested) invalid = true;
            }
            catch (Exception e)
            {
                m.copyError = e.ToString(); m.error = m.copyError; m.status = "COPY_FAILED_PARTIAL_OR_UNKNOWN";
                m.sampleCount = m.samples == null ? 0 : m.samples.Count; m.retainedSamples = m.sampleCount; m.indeterminateIntervals = m.sampleCount; m.excludedFromStatistics = m.sampleCount;
                if (m.required) invalid = true;
            }
            finally { if (!ReleaseOne(m) && m.required) invalid = true; }
        }
        Result.finalEnvironment = ReadEnvironment("CAPTURE_END"); Result.finalEnvironmentStatus = "AVAILABLE";
        Result.baselineValid = false; // Alignment and native coverage require F5.1.3.
        if (!string.IsNullOrEmpty(Result.failure)) invalid = true;
        State = invalid ? RunState.FAILED : RunState.COMPLETED; Result.state = Result.configurationChange != null ? "INVALID_CONFIGURATION_CHANGED" : State.ToString();
    }
    bool ReleaseOne(Metric m)
    {
        if (!m.initialized) return true;
        try { m.recorder.Dispose(); return true; }
        catch (Exception e) { m.releaseError = e.ToString(); if (Result != null && string.IsNullOrEmpty(Result.failure)) Result.failure = "Recorder disposal failure: " + m.name; return false; }
        finally { m.initialized = false; }
    }
    void Release() { if (Result == null || Result.metrics == null) return; foreach (var m in Result.metrics) ReleaseOne(m); }
    void Fail(string reason) { if (State == RunState.WARMUP) { endedAt = Time.realtimeSinceStartupAsDouble; if (Result != null) Result.warmupEffective = Math.Max(0, endedAt - warmupStart); } if (State == RunState.CAPTURING) { Finish(Time.realtimeSinceStartupAsDouble); Result.failure = reason; Result.state = "FAILED"; State = RunState.FAILED; return; } if (Result != null) { Result.failure = reason; Result.frameCount = frameCount; Result.totalFixedSteps = totalSteps; Result.captureEffective = State == RunState.CAPTURING ? Time.realtimeSinceStartupAsDouble - captureStart : 0; Result.state = "FAILED"; } if (Result != null && Result.metrics != null) foreach (var m in Result.metrics) if (m.initialized && m.status == "ACTIVE") m.status = "NOT_RETAINED_ON_FAILURE"; Release(); State = RunState.FAILED; if (Result != null) { try { Result.finalEnvironment = ReadEnvironment("FAILED"); Result.finalEnvironmentStatus = "AVAILABLE"; } catch { Result.finalEnvironmentStatus = "UNAVAILABLE"; } } }
    void OnDisable() { pendingStart = null; stopPending = false; if (State == RunState.WARMUP || State == RunState.CAPTURING) Fail("Interrupted or disabled"); else Release(); }
    void OnDestroy() { pendingStart = null; stopPending = false; if (State == RunState.WARMUP || State == RunState.CAPTURING) Fail("Destroyed during run"); Release(); State = RunState.DISPOSED; }
}
