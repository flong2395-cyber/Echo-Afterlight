using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

// Called explicitly after capture; never writes during measurement.
public static class ProfilingResultsExporter
{
    [Serializable] sealed class Completion
    {
        public string runId, exportSchema, status;
        public string[] requiredFiles;
    }
    [Serializable] sealed class ExportIdentity { public string runId, exportSchema; }
    // Historical metadata has no exportSchema; do not require a marker for it.
    public static string CompletionStatus(string folder)
    {
        try
        {
            string metadata = Path.Combine(folder, "metadata.json");
            if (!File.Exists(metadata)) return "INCOMPLETE";
            var identity = JsonUtility.FromJson<ExportIdentity>(File.ReadAllText(metadata));
            if (identity == null || !Guid.TryParseExact(identity.runId, "N", out _) || !string.Equals(Path.GetFileName(Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)), identity.runId, StringComparison.Ordinal)) return "INCOMPLETE";
            if (string.IsNullOrEmpty(identity.exportSchema)) return "LEGACY";
            if (identity.exportSchema != "f5.1.3-f1-v1") return "INCOMPLETE";
            string marker = Path.Combine(folder, "completion.json");
            if (!File.Exists(marker) || !File.Exists(Path.Combine(folder, "samples.csv"))) return "INCOMPLETE";
            var done = JsonUtility.FromJson<Completion>(File.ReadAllText(marker));
            if (done == null || done.runId != identity.runId || done.exportSchema != identity.exportSchema || done.status != "COMPLETE" || done.requiredFiles == null || done.requiredFiles.Length != 2 || done.requiredFiles[0] != "samples.csv" || done.requiredFiles[1] != "metadata.json") return "INCOMPLETE";
            return "COMPLETE";
        }
        catch (Exception) { return "INCOMPLETE"; }
    }
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    static string Csv(string s) { return "\"" + (s ?? "").Replace("\"", "\"\"") + "\""; }
    public static string Export(ProfilingMetricsRecorder recorder)
    {
        if (recorder == null || recorder.Result == null || (recorder.State != ProfilingMetricsRecorder.RunState.COMPLETED && recorder.State != ProfilingMetricsRecorder.RunState.FAILED)) throw new InvalidOperationException("A completed or failed run is required.");
        string root = Path.GetFullPath(recorder.FrozenResultsRoot).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        if (!string.Equals(root, @"E:\Development\Echo Afterlight - Profiling Results", StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Results root is not the authorized isolated directory.");
        var m = recorder.Result;
        if (string.IsNullOrEmpty(m.runId) || m.runId.Length != 32 || !Guid.TryParseExact(m.runId, "N", out _)) throw new InvalidOperationException("Invalid run ID.");
        string folder = Path.Combine(root, m.runId);
        if (Directory.Exists(folder) || File.Exists(folder)) throw new IOException("Run directory already exists.");
        Directory.CreateDirectory(root); Directory.CreateDirectory(folder);
        using (var stream = new FileStream(Path.Combine(folder, "samples.csv"), FileMode.CreateNew, FileAccess.Write, FileShare.None))
        using (var w = new StreamWriter(stream, new UTF8Encoding(false)))
        {
            w.WriteLine("run_id,scenario,prefab,enemy_count,profile,frame_index,sample_index,timestamp_real_s,source,metric,value,unit,status,interval_classification,statistics_eligibility,exclusion_reason,observation_time_kind,capture_phase");
            string prefix = Csv(m.runId) + "," + Csv(m.scenario) + "," + Csv(m.prefab) + "," + m.enemyCount.ToString(Inv) + "," + Csv(m.profile) + ",";
            for (int i = 0; i < m.frameCount; i++)
            {
                var f = recorder.Frames[i]; string common = prefix + f.frameIndex.ToString(Inv) + "," + f.sampleIndex.ToString(Inv) + "," + f.timestampSeconds.ToString("R", Inv) + ",";
                if (f.frameTimeAvailable) w.WriteLine(common + "observed,Frame Time," + f.frameTimeSeconds.ToString("R", Inv) + ",seconds,VALID_UNVERIFIED_ALIGNMENT,INDETERMINATE_INTERVAL,EXCLUDED,ALIGNMENT_NOT_VERIFIED,UPDATE_OBSERVATION,CAPTURING");
                w.WriteLine(common + "observed,Fixed Steps," + f.fixedSteps.ToString(Inv) + ",count,VALID_UNVERIFIED_ALIGNMENT," + f.interval.ToString() + ",EXCLUDED,PHYSICS_ALIGNMENT_NOT_VERIFIED,UPDATE_OBSERVATION,CAPTURING");
            }
            foreach (var metric in m.metrics)
            {
                if (metric.samples == null || metric.samples.Count == 0) { w.WriteLine(prefix + ",,,native," + Csv(metric.name) + ",," + Csv(metric.unit) + "," + Csv(metric.status) + ",INDETERMINATE_INTERVAL,EXCLUDED,NO_NATIVE_SAMPLE,UNAVAILABLE,NOT_VERIFIED"); continue; }
                for (int i = 0; i < metric.samples.Count; i++) w.WriteLine(prefix + "," + i.ToString(Inv) + ",,native," + Csv(metric.name) + "," + metric.samples[i].Value.ToString(Inv) + "," + Csv(metric.unit) + "," + (string.IsNullOrEmpty(metric.copyError) ? "VALID_UNALIGNED" : "PARTIAL_COPY_FAILED") + ",INDETERMINATE_INTERVAL,EXCLUDED,NATIVE_ALIGNMENT_NOT_VERIFIED,UNAVAILABLE,NOT_VERIFIED");
            }
        }
        using (var stream = new FileStream(Path.Combine(folder, "metadata.json"), FileMode.CreateNew, FileAccess.Write, FileShare.None))
        using (var w = new StreamWriter(stream, new UTF8Encoding(false))) w.Write(JsonUtility.ToJson(m, true));
        var completion = new Completion { runId = m.runId, exportSchema = m.exportSchema, status = "COMPLETE", requiredFiles = new[] { "samples.csv", "metadata.json" } };
        string temporaryMarker = Path.Combine(folder, "completion.json.tmp");
        using (var stream = new FileStream(temporaryMarker, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        using (var w = new StreamWriter(stream, new UTF8Encoding(false))) w.Write(JsonUtility.ToJson(completion, true));
        File.Move(temporaryMarker, Path.Combine(folder, "completion.json"));
        return folder;
    }
}
