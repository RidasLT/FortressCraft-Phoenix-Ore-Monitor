using System;
using System.Collections;
using System.Diagnostics;
using System.Threading;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Lab
{
    // How long do 150 machine updates really take? Phoenix 1.00d (LowFrequencyThread.InternalUpdate) works, then sleeps for the rest of 200 ms and
    // counts exactly 200 ms, however long the sleep was. An extractor cuts once in 150 updates, "30 s". Same Unity player, same computer.
    public static class ClockTest
    {
        // Which counter of managed memory works in this player? Ten arrays of 100 000 bytes, then nothing.
        static byte[] kept;
        static void Counters()
        {
            Debug.Log($"LAB COUNT development build {Debug.isDebugBuild}, incremental collector {UnityEngine.Scripting.GarbageCollector.isIncremental}");
            foreach (int arrays in new[] { 10, 0 })
            {
                var marks = UnityEngine.Profiling.Recorder.Get("GC.Alloc"); marks.enabled = false; marks.FilterToCurrentThread();
                using var bytes = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Memory, "GC.Alloc", 256, Unity.Profiling.ProfilerRecorderOptions.CollectOnlyOnCurrentThread | Unity.Profiling.ProfilerRecorderOptions.WrapAroundWhenCapacityReached);
                long thread = GC.GetAllocatedBytesForCurrentThread(), heap = GC.GetTotalMemory(false), mono = UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong(); marks.enabled = true;
                for (int i = 0; i < arrays; i++) kept = new byte[100000];
                marks.enabled = false; long a = GC.GetAllocatedBytesForCurrentThread() - thread, b = GC.GetTotalMemory(false) - heap, c = UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong() - mono; int n = marks.sampleBlockCount; long sum = 0; int k = bytes.Count; for (int i = 0; i < k; i++) sum += bytes.GetSample(i).Value;
                Debug.Log($"LAB COUNT {arrays} arrays of 100000 bytes: GetAllocatedBytesForCurrentThread {a}, GetTotalMemory {b}, GetMonoUsedSizeLong {c}, GC.Alloc marks {n} (valid {marks.isValid}), recorder {k} samples {sum} (valid {bytes.Valid}, unit {bytes.UnitType})");
                marks.CollectFromAllThreads();
            }
        }
        public static IEnumerator Go()
        {
            if (Studio.Arg("-labPart") == "count") { yield return null; Counters(); yield return null; Counters(); yield break; }
            // The picture stands still for a moment, for example while the world is saved. The machines have their own thread and go on.
            foreach (int stall in new[] { 200, 700, 1500 })
            {
                yield return null; yield return null; double real = Time.realtimeSinceStartupAsDouble, scaled = Time.timeAsDouble, raw = Time.unscaledTimeAsDouble; Thread.Sleep(stall); yield return null; yield return null;
                Debug.Log(FormattableString.Invariant($"LAB CLOCK picture stands still for {stall} ms: real time +{Time.realtimeSinceStartupAsDouble - real:F3} s, Time.time +{Time.timeAsDouble - scaled:F3} s, Time.unscaledTime +{Time.unscaledTimeAsDouble - raw:F3} s"));
            }
            foreach (int busy in new[] { 3, 40, 120 })
            {
                int loops = 0; double began = 0, ended = 0; var thread = new Thread(() =>
                {
                    var total = Stopwatch.StartNew(); var one = new Stopwatch(); while (loops < 60) { one.Restart(); while (one.Elapsed.TotalMilliseconds < busy) Thread.SpinWait(200); one.Stop(); int rest = (int)(200f - (float)one.Elapsed.TotalMilliseconds); if (rest >= 0) Thread.Sleep(rest); loops++; } ended = total.Elapsed.TotalSeconds;
                }); began = Time.realtimeSinceStartupAsDouble; thread.Start(); while (thread.IsAlive) yield return null;
                Debug.Log(FormattableString.Invariant($"LAB CLOCK {busy} ms of work per update: one update takes {ended / loops * 1000:F2} ms instead of 200, so one cut every {ended / loops * 150:F2} s of real time"));
            }
        }
    }
}
