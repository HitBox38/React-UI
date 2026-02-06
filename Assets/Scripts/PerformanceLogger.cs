using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Profiling;

namespace ReactUI
{
    /// <summary>
    /// Lightweight performance sampler that periodically writes FPS/frame-time and memory metrics to disk as JSON.
    ///
    /// The output is a single valid JSON document:
    /// {
    ///   "schemaVersion": 1,
    ///   "session": { ... },
    ///   "entries": [ { ... }, { ... } ]
    /// }
    ///
    /// Notes:
    /// - The file is opened at startup and closed on disable/quit.
    /// - Uses unscaled delta time so timescale changes don't skew timing.
    /// - Writes to <project-root>/Logs in the Editor by default, and to persistentDataPath/Logs in builds.
    /// </summary>
    public sealed class PerformanceLogger : MonoBehaviour
    {
        public const int SchemaVersion = 1;

        private const string DefaultLogsFolderName = "Logs";
        private const string DefaultFilePrefix = "performance";

        private static PerformanceLogger instance;

        [Header("Enablement")]
        [SerializeField] private bool enableLogging = true;

        [Tooltip("When true, logging runs in the Unity Editor while in Play Mode.")]
        [SerializeField] private bool logInEditor = true;

        [Header("Sampling")]
        [Min(0.1f)]
        [SerializeField] private float sampleIntervalSeconds = 1f;

        [Tooltip("When true, flushes the file stream after every sample. Safer but slightly more IO.")]
        [SerializeField] private bool flushEverySample = true;

        [Header("Output")]
        [SerializeField] private string logsFolderName = DefaultLogsFolderName;

        [SerializeField] private string filePrefix = DefaultFilePrefix;

        [Tooltip("In the Unity Editor, write logs to <project-root>/Logs for convenience. In builds, uses persistentDataPath/Logs.")]
        [SerializeField] private bool useProjectRootInEditor = true;

        public string CurrentLogFilePath => currentLogFilePath;

        private string currentLogFilePath;
        private StreamWriter writer;
        private bool hasWrittenAnyEntries;
        private double nextOpenAttemptRealtime;

        private string sessionId;
        private long sessionStartUnixMs;

        private int gc0AtSessionStart;
        private int gc1AtSessionStart;
        private int gc2AtSessionStart;

        // Sampling accumulators.
        private int intervalFrameCount;
        private float intervalElapsedSeconds;
        private double intervalSumFrameSeconds;
        private float intervalMinFrameSeconds;
        private float intervalMaxFrameSeconds;

        /// <summary>
        /// Ensures a single logger exists. Safe to call from anywhere at runtime.
        /// </summary>
        public static PerformanceLogger EnsureExists()
        {
            if (instance != null)
            {
                return instance;
            }

            instance = FindFirstObjectByType<PerformanceLogger>();
            if (instance != null)
            {
                return instance;
            }

            GameObject go = new GameObject("PerformanceLogger");
            instance = go.AddComponent<PerformanceLogger>();
            return instance;
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);

            ResetIntervalAccumulators();
        }

        private void OnEnable()
        {
            // If domain reload is disabled, be defensive about the static instance.
            if (instance == null) instance = this;

            if (!ShouldRun())
            {
                return;
            }

            TryOpenWriter();

            if (writer == null)
            {
                nextOpenAttemptRealtime = Time.realtimeSinceStartupAsDouble + 5d;
            }
        }

        private void Update()
        {
            if (!ShouldRun())
            {
                return;
            }

            if (writer == null)
            {
                // If we failed to open earlier (permissions, missing path, etc), keep retrying,
                // but never every frame (that would spam IO and logs on failure).
                double now = Time.realtimeSinceStartupAsDouble;
                if (now < nextOpenAttemptRealtime)
                {
                    return;
                }

                TryOpenWriter();
                if (writer == null)
                {
                    nextOpenAttemptRealtime = now + 5d;
                    return;
                }
            }

            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f || float.IsNaN(dt) || float.IsInfinity(dt))
            {
                return;
            }

            intervalElapsedSeconds += dt;
            intervalFrameCount++;
            intervalSumFrameSeconds += dt;

            if (dt < intervalMinFrameSeconds) intervalMinFrameSeconds = dt;
            if (dt > intervalMaxFrameSeconds) intervalMaxFrameSeconds = dt;

            if (intervalElapsedSeconds < sampleIntervalSeconds)
            {
                return;
            }

            WriteSampleAndReset();
        }

        private void OnDisable()
        {
            CloseWriter();
        }

        private void OnApplicationQuit()
        {
            CloseWriter();
        }

        private bool ShouldRun()
        {
            if (!enableLogging)
            {
                return false;
            }

#if UNITY_EDITOR
            if (!logInEditor)
            {
                return false;
            }
#endif

            if (sampleIntervalSeconds < 0.1f)
            {
                sampleIntervalSeconds = 0.1f;
            }

            return true;
        }

        private void ResetIntervalAccumulators()
        {
            intervalFrameCount = 0;
            intervalElapsedSeconds = 0f;
            intervalSumFrameSeconds = 0d;
            intervalMinFrameSeconds = float.MaxValue;
            intervalMaxFrameSeconds = 0f;
        }

        private void WriteSampleAndReset()
        {
            if (writer == null)
            {
                ResetIntervalAccumulators();
                return;
            }

            // Capture before we reset.
            int frames = intervalFrameCount;
            float elapsed = intervalElapsedSeconds;

            if (frames <= 0 || elapsed <= 0.0001f)
            {
                ResetIntervalAccumulators();
                return;
            }

            float avgFrameSeconds = (float)(intervalSumFrameSeconds / frames);
            float avgFps = frames / elapsed;

            float minFrameMs = intervalMinFrameSeconds * 1000f;
            float maxFrameMs = intervalMaxFrameSeconds * 1000f;
            float avgFrameMs = avgFrameSeconds * 1000f;

            float minFps = intervalMaxFrameSeconds > 0f ? (1f / intervalMaxFrameSeconds) : 0f;
            float maxFps = intervalMinFrameSeconds < float.MaxValue ? (1f / intervalMinFrameSeconds) : 0f;

            MemorySnapshot memory = MemorySnapshot.Capture();

            int gc0 = GC.CollectionCount(0) - gc0AtSessionStart;
            int gc1 = GC.CollectionCount(1) - gc1AtSessionStart;
            int gc2 = GC.CollectionCount(2) - gc2AtSessionStart;

            PerformanceLogEntry entry = new PerformanceLogEntry
            {
                unixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                realtimeSinceStartupMs = (long)(Time.realtimeSinceStartupAsDouble * 1000d),
                frames = frames,
                intervalSeconds = elapsed,
                timeScale = Time.timeScale,
                targetFrameRate = Application.targetFrameRate,
                vSyncCount = QualitySettings.vSyncCount,

                avgFps = avgFps,
                minFps = minFps,
                maxFps = maxFps,

                avgFrameTimeMs = avgFrameMs,
                minFrameTimeMs = minFrameMs,
                maxFrameTimeMs = maxFrameMs,

                totalAllocatedMemoryBytes = memory.totalAllocatedMemoryBytes,
                totalReservedMemoryBytes = memory.totalReservedMemoryBytes,
                totalUnusedReservedMemoryBytes = memory.totalUnusedReservedMemoryBytes,
                monoUsedSizeBytes = memory.monoUsedSizeBytes,
                monoHeapSizeBytes = memory.monoHeapSizeBytes,

                gcGen0Collections = gc0,
                gcGen1Collections = gc1,
                gcGen2Collections = gc2,
            };

            try
            {
                string json = JsonUtility.ToJson(entry);

                if (hasWrittenAnyEntries)
                {
                    writer.Write(',');
                    writer.WriteLine();
                }

                writer.Write("    ");
                writer.Write(json);

                hasWrittenAnyEntries = true;

                if (flushEverySample)
                {
                    writer.Flush();
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[PerformanceLogger] Failed to write performance sample. Disabling logging. Exception: {ex.GetType().Name}: {ex.Message}");
                enableLogging = false;
                CloseWriter();
            }
            finally
            {
                ResetIntervalAccumulators();
            }
        }

        private void TryOpenWriter()
        {
            if (writer != null)
            {
                return;
            }

            if (string.IsNullOrEmpty(sessionId))
            {
                sessionId = Guid.NewGuid().ToString("N");
            }

            if (sessionStartUnixMs == 0)
            {
                sessionStartUnixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            }

            gc0AtSessionStart = GC.CollectionCount(0);
            gc1AtSessionStart = GC.CollectionCount(1);
            gc2AtSessionStart = GC.CollectionCount(2);

            string directory;
            try
            {
                directory = ResolveLogsDirectory();
                Directory.CreateDirectory(directory);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[PerformanceLogger] Could not create logs directory. Exception: {ex.GetType().Name}: {ex.Message}");
                return;
            }

            if (!TryCreateNewLogWriter(directory, sessionId, out string filePath, out StreamWriter newWriter))
            {
                return;
            }

            currentLogFilePath = filePath;
            writer = newWriter;

            hasWrittenAnyEntries = false;
            WriteHeader(writer);

            Debug.Log($"[PerformanceLogger] Writing performance log to: {currentLogFilePath}");
        }

        private void WriteHeader(StreamWriter w)
        {
            string sessionJson = BuildSessionJson();
            w.WriteLine("{");
            w.WriteLine($"  \"schemaVersion\": {SchemaVersion},");
            w.WriteLine($"  \"session\": {sessionJson},");
            w.WriteLine("  \"entries\": [");
            w.Flush(); // Ensure header is on disk even if we crash early.
        }

        private string BuildSessionJson()
        {
            // Keep this as a single JSON object string so we can embed it easily.
            // Use invariant formatting for JSON correctness on any locale.
            string id = JsonEscape(sessionId);
            string unityVersion = JsonEscape(Application.unityVersion);
            string appVersion = JsonEscape(Application.version);
            string productName = JsonEscape(Application.productName);
            string platform = JsonEscape(Application.platform.ToString());
            string deviceModel = JsonEscape(SystemInfo.deviceModel);
            string deviceName = JsonEscape(SystemInfo.deviceName);
            string operatingSystem = JsonEscape(SystemInfo.operatingSystem);
            string graphicsDevice = JsonEscape(SystemInfo.graphicsDeviceName);
            string interval = sampleIntervalSeconds.ToString("0.###", CultureInfo.InvariantCulture);

            return "{"
                   + $"\"id\":\"{id}\","
                   + $"\"startUnixMs\":{sessionStartUnixMs},"
                   + $"\"productName\":\"{productName}\","
                   + $"\"applicationVersion\":\"{appVersion}\","
                   + $"\"unityVersion\":\"{unityVersion}\","
                   + $"\"platform\":\"{platform}\","
                   + $"\"deviceName\":\"{deviceName}\","
                   + $"\"deviceModel\":\"{deviceModel}\","
                   + $"\"operatingSystem\":\"{operatingSystem}\","
                   + $"\"graphicsDevice\":\"{graphicsDevice}\","
                   + $"\"targetFrameRate\":{Application.targetFrameRate},"
                   + $"\"vSyncCount\":{QualitySettings.vSyncCount},"
                   + $"\"sampleIntervalSeconds\":{interval}"
                   + "}";
        }

        private string ResolveLogsDirectory()
        {
            string folder = string.IsNullOrWhiteSpace(logsFolderName) ? DefaultLogsFolderName : logsFolderName;

#if UNITY_EDITOR
            if (useProjectRootInEditor)
            {
                string assetsPath = Application.dataPath;
                string projectRoot = Directory.GetParent(assetsPath)?.FullName;

                if (!string.IsNullOrEmpty(projectRoot))
                {
                    return Path.Combine(projectRoot, folder);
                }
            }
#endif

            return Path.Combine(Application.persistentDataPath, folder);
        }

        private bool TryCreateNewLogWriter(string directory, string id, out string filePath, out StreamWriter newWriter)
        {
            string prefix = string.IsNullOrWhiteSpace(filePrefix) ? DefaultFilePrefix : filePrefix;
            prefix = SanitizeFileNameComponent(prefix);

            // Keep filename stable and filesystem-friendly.
            // Include milliseconds to avoid collisions when restarting play mode quickly.
            string timestamp = DateTime.UtcNow.ToString("yyyy-MM-dd_HH-mm-ss-fff", CultureInfo.InvariantCulture);
            string baseName = $"{prefix}_{timestamp}_{id}";

            filePath = null;
            newWriter = null;

            for (int attempt = 0; attempt < 100; attempt++)
            {
                string suffix = attempt == 0 ? string.Empty : $"_{attempt}";
                string candidatePath = Path.Combine(directory, $"{baseName}{suffix}.json");

                try
                {
                    // FileShare.Read allows external tools to tail/parse while the game is running.
                    FileStream stream = new FileStream(candidatePath, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
                    newWriter = new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false))
                    {
                        AutoFlush = false
                    };

                    filePath = candidatePath;
                    return true;
                }
                catch (IOException)
                {
                    // Name collision; try the next suffix.
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[PerformanceLogger] Failed to open log file for writing at '{candidatePath}'. Exception: {ex.GetType().Name}: {ex.Message}");
                    filePath = null;
                    newWriter = null;
                    return false;
                }
            }

            Debug.LogWarning($"[PerformanceLogger] Could not create a unique log file name in '{directory}'.");
            filePath = null;
            newWriter = null;
            return false;
        }

        private static string SanitizeFileNameComponent(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return DefaultFilePrefix;
            }

            char[] invalid = Path.GetInvalidFileNameChars();
            StringBuilder sb = new StringBuilder(value.Length);

            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                bool isInvalid = false;
                for (int j = 0; j < invalid.Length; j++)
                {
                    if (c == invalid[j])
                    {
                        isInvalid = true;
                        break;
                    }
                }

                sb.Append(isInvalid ? '_' : c);
            }

            string result = sb.ToString().Trim();
            return string.IsNullOrEmpty(result) ? DefaultFilePrefix : result;
        }

        private void CloseWriter()
        {
            if (writer == null)
            {
                return;
            }

            try
            {
                writer.WriteLine();
                writer.WriteLine("  ]");
                writer.WriteLine("}");
                writer.Flush();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[PerformanceLogger] Failed while finalizing log file '{currentLogFilePath}'. Exception: {ex.GetType().Name}: {ex.Message}");
            }
            finally
            {
                try
                {
                    writer.Dispose();
                }
                catch
                {
                    // Ignore.
                }

                writer = null;
            }
        }

        private static string JsonEscape(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            // JSON requires escaping backslash, quote, and control chars (< 0x20).
            StringBuilder sb = null;

            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                bool needsEscape = c == '\\' || c == '"' || c < 0x20;

                if (!needsEscape)
                {
                    if (sb != null) sb.Append(c);
                    continue;
                }

                sb ??= new StringBuilder(value.Length + 8);
                if (sb.Length == 0 && i > 0)
                {
                    sb.Append(value, 0, i);
                }

                switch (c)
                {
                    case '\\':
                        sb.Append("\\\\");
                        break;
                    case '"':
                        sb.Append("\\\"");
                        break;
                    case '\b':
                        sb.Append("\\b");
                        break;
                    case '\f':
                        sb.Append("\\f");
                        break;
                    case '\n':
                        sb.Append("\\n");
                        break;
                    case '\r':
                        sb.Append("\\r");
                        break;
                    case '\t':
                        sb.Append("\\t");
                        break;
                    default:
                        sb.Append("\\u");
                        sb.Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        break;
                }
            }

            return sb == null ? value : sb.ToString();
        }

        [Serializable]
        private struct PerformanceLogEntry
        {
            public long unixMs;
            public long realtimeSinceStartupMs;

            public int frames;
            public float intervalSeconds;

            public float timeScale;
            public int targetFrameRate;
            public int vSyncCount;

            public float avgFps;
            public float minFps;
            public float maxFps;

            public float avgFrameTimeMs;
            public float minFrameTimeMs;
            public float maxFrameTimeMs;

            public long totalAllocatedMemoryBytes;
            public long totalReservedMemoryBytes;
            public long totalUnusedReservedMemoryBytes;
            public long monoUsedSizeBytes;
            public long monoHeapSizeBytes;

            public int gcGen0Collections;
            public int gcGen1Collections;
            public int gcGen2Collections;
        }

        private readonly struct MemorySnapshot
        {
            public readonly long totalAllocatedMemoryBytes;
            public readonly long totalReservedMemoryBytes;
            public readonly long totalUnusedReservedMemoryBytes;
            public readonly long monoUsedSizeBytes;
            public readonly long monoHeapSizeBytes;

            private MemorySnapshot(
                long totalAllocatedMemoryBytes,
                long totalReservedMemoryBytes,
                long totalUnusedReservedMemoryBytes,
                long monoUsedSizeBytes,
                long monoHeapSizeBytes)
            {
                this.totalAllocatedMemoryBytes = totalAllocatedMemoryBytes;
                this.totalReservedMemoryBytes = totalReservedMemoryBytes;
                this.totalUnusedReservedMemoryBytes = totalUnusedReservedMemoryBytes;
                this.monoUsedSizeBytes = monoUsedSizeBytes;
                this.monoHeapSizeBytes = monoHeapSizeBytes;
            }

            public static MemorySnapshot Capture()
            {
                long allocated = 0;
                long reserved = 0;
                long unusedReserved = 0;
                long monoUsed = 0;
                long monoHeap = 0;

                try { allocated = Profiler.GetTotalAllocatedMemoryLong(); } catch { /* ignore */ }
                try { reserved = Profiler.GetTotalReservedMemoryLong(); } catch { /* ignore */ }
                try { unusedReserved = Profiler.GetTotalUnusedReservedMemoryLong(); } catch { /* ignore */ }
                try { monoUsed = Profiler.GetMonoUsedSizeLong(); } catch { /* ignore */ }
                try { monoHeap = Profiler.GetMonoHeapSizeLong(); } catch { /* ignore */ }

                return new MemorySnapshot(allocated, reserved, unusedReserved, monoUsed, monoHeap);
            }
        }
    }
}
