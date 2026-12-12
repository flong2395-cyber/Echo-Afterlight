using System;
using UnityEngine;

[Serializable]
public sealed class ProfilingRunConfig
{
    public enum ExperimentalProfile { A_60, B_120, C_Uncapped }
    public string scenario = "SmokeTest";
    public string prefab = "none";
    [Min(0)] public int enemyCount;
    [Min(0)] public int repetition = 1;
    public ExperimentalProfile profile = ExperimentalProfile.A_60;
    [Min(0)] public float warmupSeconds = 30;
    [Min(1)] public float captureSeconds = 60;
    [Min(1)] public int maximumExpectedFps = 1000;
    [Min(1)] public int capacityMargin = 2;
    public string resultsRoot = @"E:\Development\Echo Afterlight - Profiling Results";
}
