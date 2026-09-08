using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using CmlLib.Core.ProcessBuilder;

namespace Finland_Client
{
    public static class MinecraftPerformance
    {
        // ============================================================
        // NOVA CLIENT - MAX FPS PERFORMANCE SYSTEM
        // ============================================================

        private const int DefaultRenderDistance = 8;
        private const int DefaultSimulationDistance = 5;

        // ============================================================
        // APPLY MAXIMUM FPS SETTINGS
        // ============================================================

        public static void ApplySettings(
            string profileFolder)
        {
            ApplySettings(
                profileFolder,
                DefaultRenderDistance,
                DefaultSimulationDistance);
        }

        // ============================================================
        // APPLY CUSTOM PERFORMANCE SETTINGS
        // ============================================================

        public static void ApplySettings(
            string profileFolder,
            int renderDistance,
            int simulationDistance)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(profileFolder))
                    return;

                Directory.CreateDirectory(profileFolder);

                string optionsPath =
                    Path.Combine(
                        profileFolder,
                        "options.txt");

                Dictionary<string, string> settings =
                    LoadOptions(optionsPath);

                // ----------------------------------------------------
                // SANITIZE VALUES
                // ----------------------------------------------------

                renderDistance =
                    Math.Clamp(
                        renderDistance,
                        2,
                        32);

                simulationDistance =
                    Math.Clamp(
                        simulationDistance,
                        2,
                        32);

                // ====================================================
                // GRAPHICS
                // ====================================================

                settings["graphics"] =
                    "fast";

                settings["renderDistance"] =
                    renderDistance.ToString();

                settings["simulationDistance"] =
                    simulationDistance.ToString();

                settings["clouds"] =
                    "false";

                settings["particles"] =
                    "minimal";

                settings["entityShadows"] =
                    "false";

                settings["biomeBlendRadius"] =
                    "0";

                settings["entityDistanceScaling"] =
                    "0.50";

                settings["mipmapLevels"] =
                    "0";

                settings["ao"] =
                    "false";

                // ====================================================
                // FPS
                // ====================================================

                settings["enableVsync"] =
                    "false";

                settings["maxFps"] =
                    "0";

                // ====================================================
                // OTHER PERFORMANCE SETTINGS
                // ====================================================

                settings["distortionEffectScale"] =
                    "0.0";

                settings["fovEffectScale"] =
                    "0.0";

                settings["screenEffectScale"] =
                    "0.0";

                settings["darknessEffectScale"] =
                    "0.0";

                settings["glintSpeed"] =
                    "0.5";

                settings["glintStrength"] =
                    "0.75";

                // ====================================================
                // SAVE
                // ====================================================

                SaveOptions(
                    optionsPath,
                    settings);

                Debug.WriteLine(
                    "NOVA CLIENT: Maximum FPS settings applied.");

                Debug.WriteLine(
                    "NOVA CLIENT: Render Distance = "
                    + renderDistance);

                Debug.WriteLine(
                    "NOVA CLIENT: Simulation Distance = "
                    + simulationDistance);
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    "NOVA CLIENT: Performance settings failed: "
                    + ex);
            }
        }

        // ============================================================
        // APPLY ULTRA FPS PROFILE
        // ============================================================

        public static void ApplyUltraFpsSettings(
            string profileFolder)
        {
            try
            {
                ApplySettings(
                    profileFolder,
                    6,
                    4);

                Debug.WriteLine(
                    "NOVA CLIENT: ULTRA FPS profile applied.");
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    "NOVA CLIENT: Ultra FPS settings failed: "
                    + ex);
            }
        }

        // ============================================================
        // LOAD OPTIONS.TXT
        // ============================================================

        private static Dictionary<string, string> LoadOptions(
            string optionsPath)
        {
            Dictionary<string, string> settings =
                new Dictionary<string, string>(
                    StringComparer.OrdinalIgnoreCase);

            try
            {
                if (!File.Exists(optionsPath))
                    return settings;

                foreach (string line in File.ReadAllLines(optionsPath))
                {
                    if (string.IsNullOrWhiteSpace(line))
                        continue;

                    int separator =
                        line.IndexOf(':');

                    if (separator <= 0)
                        continue;

                    string key =
                        line.Substring(
                            0,
                            separator);

                    string value =
                        line.Substring(
                            separator + 1);

                    settings[key] =
                        value;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    "NOVA CLIENT: Could not load options.txt: "
                    + ex);
            }

            return settings;
        }

        // ============================================================
        // SAVE OPTIONS.TXT
        // ============================================================

        private static void SaveOptions(
            string optionsPath,
            Dictionary<string, string> settings)
        {
            try
            {
                List<string> output =
                    new List<string>();

                foreach (
                    KeyValuePair<string, string> setting
                    in settings)
                {
                    output.Add(
                        setting.Key
                        + ":"
                        + setting.Value);
                }

                File.WriteAllLines(
                    optionsPath,
                    output);
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    "NOVA CLIENT: Could not save options.txt: "
                    + ex);
            }
        }

        // ============================================================
        // AUTOMATIC RAM DETECTION
        // ============================================================

        public static (
            int MinimumRamMb,
            int MaximumRamMb)
            GetOptimalMemory()
        {
            try
            {
                long totalRam =
                    GetTotalSystemMemoryMb();

                long availableRam =
                    GetAvailableSystemMemoryMb();

                if (totalRam <= 0)
                {
                    return (
                        3072,
                        6144);
                }

                // ====================================================
                // 4-8 GB SYSTEM
                // ====================================================

                if (totalRam <= 8192)
                {
                    return (
                        2048,
                        4096);
                }

                // ====================================================
                // 12-16 GB SYSTEM
                // ====================================================

                if (totalRam <= 16384)
                {
                    return (
                        3072,
                        6144);
                }

                // ====================================================
                // 24 GB SYSTEM
                // ====================================================

                if (totalRam <= 24576)
                {
                    return (
                        4096,
                        8192);
                }

                // ====================================================
                // 32 GB+
                // ====================================================

                return (
                    4096,
                    8192);
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    "NOVA CLIENT: RAM detection failed: "
                    + ex);
            }

            return (
                3072,
                6144);
        }

        // ============================================================
        // COMPATIBILITY ALIAS
        // ============================================================

        public static (
            int MinimumRamMb,
            int MaximumRamMb)
            GetOptimalMinecraftMemory()
        {
            return GetOptimalMemory();
        }

        // ============================================================
        // GET RECOMMENDED MAX RAM
        // ============================================================

        public static int GetRecommendedMaximumRamMb()
        {
            try
            {
                long totalRam =
                    GetTotalSystemMemoryMb();

                long availableRam =
                    GetAvailableSystemMemoryMb();

                if (totalRam <= 8192)
                    return 4096;

                if (totalRam <= 16384)
                    return 6144;

                if (totalRam <= 24576)
                    return 8192;

                // Don't unnecessarily give Minecraft
                // enormous amounts of memory.

                return 8192;
            }
            catch
            {
                return 6144;
            }
        }

        // ============================================================
        // GET RECOMMENDED MIN RAM
        // ============================================================

        public static int GetRecommendedMinimumRamMb()
        {
            try
            {
                long totalRam =
                    GetTotalSystemMemoryMb();

                if (totalRam <= 8192)
                    return 2048;

                if (totalRam <= 16384)
                    return 3072;

                return 4096;
            }
            catch
            {
                return 3072;
            }
        }

        // ============================================================
        // OPTIMIZED JVM ARGUMENTS
        // ============================================================

        public static MArgument[] GetOptimizedJvmArguments()
        {
            return new[]
            {
                // ====================================================
                // G1 GARBAGE COLLECTOR
                // ====================================================

                MArgument.FromCommandLine(
                    "-XX:+UseG1GC"),

                // ====================================================
                // KEEP GC PAUSES REASONABLE
                // ====================================================

                MArgument.FromCommandLine(
                    "-XX:MaxGCPauseMillis=50"),

                // ====================================================
                // PARALLEL REFERENCE PROCESSING
                // ====================================================

                MArgument.FromCommandLine(
                    "-XX:+ParallelRefProcEnabled"),

                // ====================================================
                // G1 RESERVE SPACE
                // ====================================================

                MArgument.FromCommandLine(
                    "-XX:G1ReservePercent=20"),

                // ====================================================
                // DYNAMIC GC THREADS
                // ====================================================

                MArgument.FromCommandLine(
                    "-XX:+UseDynamicNumberOfGCThreads"),

                // ====================================================
                // DISABLE EXPLICIT FULL GC REQUESTS
                // ====================================================

                MArgument.FromCommandLine(
                    "-XX:+DisableExplicitGC"),

                // ====================================================
                // STRING DEDUPLICATION
                // ====================================================

                MArgument.FromCommandLine(
                    "-XX:+UseStringDeduplication"),

                // ====================================================
                // CLASS DATA SHARING
                // ====================================================

                MArgument.FromCommandLine(
                    "-Xshare:auto")
            };
        }

        // ============================================================
        // OPTIMIZED JVM ARGUMENTS - LIGHT MODE
        // ============================================================

        public static MArgument[] GetLightJvmArguments()
        {
            return new[]
            {
                MArgument.FromCommandLine(
                    "-XX:+UseG1GC"),

                MArgument.FromCommandLine(
                    "-XX:MaxGCPauseMillis=50"),

                MArgument.FromCommandLine(
                    "-XX:+ParallelRefProcEnabled"),

                MArgument.FromCommandLine(
                    "-XX:+DisableExplicitGC"),

                MArgument.FromCommandLine(
                    "-Xshare:auto")
            };
        }

        // ============================================================
        // OPTIMIZE MINECRAFT PROCESS
        // ============================================================

        public static void OptimizeProcess(
            Process process)
        {
            try
            {
                if (process == null)
                    return;

                if (process.HasExited)
                    return;

                // ====================================================
                // PROCESS PRIORITY
                // ====================================================
                //
                // AboveNormal is intentionally used.
                //
                // High priority can interfere with Windows,
                // audio, networking and other applications.
                //
                // ====================================================

                try
                {
                    process.PriorityClass =
                        ProcessPriorityClass.AboveNormal;

                    Debug.WriteLine(
                        "NOVA CLIENT: Minecraft process priority = ABOVE NORMAL.");
                }
                catch (Exception ex)
                {
                    Debug.WriteLine(
                        "NOVA CLIENT: Could not set process priority: "
                        + ex.Message);
                }

                // ====================================================
                // REFRESH PROCESS INFORMATION
                // ====================================================

                try
                {
                    process.Refresh();

                    Debug.WriteLine(
                        "NOVA CLIENT: Minecraft process optimized.");
                }
                catch
                {
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    "NOVA CLIENT: Process optimization failed: "
                    + ex);
            }
        }

        // ============================================================
        // SAFE PROCESS OPTIMIZATION
        // ============================================================

        public static void OptimizeProcessSafe(
            Process process)
        {
            if (process == null)
                return;

            try
            {
                if (process.HasExited)
                    return;

                OptimizeProcess(process);
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    "NOVA CLIENT: Safe process optimization failed: "
                    + ex);
            }
        }

        // ============================================================
        // GET AVAILABLE SYSTEM MEMORY
        // ============================================================

        public static long GetAvailableSystemMemoryMb()
        {
            try
            {
                MEMORYSTATUSEX memoryStatus =
                    new MEMORYSTATUSEX();

                memoryStatus.dwLength =
                    (uint)Marshal.SizeOf<
                        MEMORYSTATUSEX>();

                if (GlobalMemoryStatusEx(
                    ref memoryStatus))
                {
                    return (long)(
                        memoryStatus.ullAvailPhys
                        / (1024UL * 1024UL));
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    "NOVA CLIENT: Could not read available memory: "
                    + ex);
            }

            return 0;
        }

        // ============================================================
        // GET TOTAL SYSTEM MEMORY
        // ============================================================

        public static long GetTotalSystemMemoryMb()
        {
            try
            {
                MEMORYSTATUSEX memoryStatus =
                    new MEMORYSTATUSEX();

                memoryStatus.dwLength =
                    (uint)Marshal.SizeOf<
                        MEMORYSTATUSEX>();

                if (GlobalMemoryStatusEx(
                    ref memoryStatus))
                {
                    return (long)(
                        memoryStatus.ullTotalPhys
                        / (1024UL * 1024UL));
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    "NOVA CLIENT: Could not read total memory: "
                    + ex);
            }

            return 0;
        }

        // ============================================================
        // CHECK AVAILABLE MEMORY
        // ============================================================

        public static bool HasEnoughMemoryForMinecraft()
        {
            try
            {
                long available =
                    GetAvailableSystemMemoryMb();

                // Keep at least 2 GB available
                // for Windows and background applications.

                return available >= 2048;
            }
            catch
            {
                return true;
            }
        }

        // ============================================================
        // GET MEMORY LOAD %
        // ============================================================

        public static int GetSystemMemoryLoad()
        {
            try
            {
                MEMORYSTATUSEX memoryStatus =
                    new MEMORYSTATUSEX();

                memoryStatus.dwLength =
                    (uint)Marshal.SizeOf<
                        MEMORYSTATUSEX>();

                if (GlobalMemoryStatusEx(
                    ref memoryStatus))
                {
                    return (int)
                        memoryStatus.dwMemoryLoad;
                }
            }
            catch
            {
            }

            return 0;
        }

        // ============================================================
        // GET CPU COUNT
        // ============================================================

        public static int GetProcessorCount()
        {
            try
            {
                return Environment.ProcessorCount;
            }
            catch
            {
                return 1;
            }
        }

        // ============================================================
        // DETECT WHETHER SYSTEM IS LOW-END
        // ============================================================

        public static bool IsLowMemorySystem()
        {
            try
            {
                return GetTotalSystemMemoryMb() <= 8192;
            }
            catch
            {
                return false;
            }
        }

        // ============================================================
        // DETECT WHETHER SYSTEM IS HIGH-END
        // ============================================================

        public static bool IsHighEndSystem()
        {
            try
            {
                long ram =
                    GetTotalSystemMemoryMb();

                int cpu =
                    GetProcessorCount();

                return
                    ram >= 16384 &&
                    cpu >= 8;
            }
            catch
            {
                return false;
            }
        }

        // ============================================================
        // GET PERFORMANCE PROFILE
        // ============================================================

        public static string GetRecommendedProfile()
        {
            try
            {
                if (IsLowMemorySystem())
                    return "ULTRA_FPS";

                if (IsHighEndSystem())
                    return "BALANCED_HIGH_FPS";

                return "MAX_FPS";
            }
            catch
            {
                return "MAX_FPS";
            }
        }

        // ============================================================
        // APPLY AUTOMATIC PERFORMANCE PROFILE
        // ============================================================

        public static void ApplyAutomaticSettings(
            string profileFolder)
        {
            try
            {
                string profile =
                    GetRecommendedProfile();

                if (profile ==
                    "ULTRA_FPS")
                {
                    ApplyUltraFpsSettings(
                        profileFolder);

                    return;
                }

                if (profile ==
                    "BALANCED_HIGH_FPS")
                {
                    ApplySettings(
                        profileFolder,
                        10,
                        6);

                    return;
                }

                ApplySettings(
                    profileFolder,
                    8,
                    5);
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    "NOVA CLIENT: Automatic performance profile failed: "
                    + ex);
            }
        }

        // ============================================================
        // WINDOWS MEMORY STATUS
        // ============================================================

        [StructLayout(
            LayoutKind.Sequential)]
        private struct MEMORYSTATUSEX
        {
            public uint dwLength;

            public uint dwMemoryLoad;

            public ulong ullTotalPhys;

            public ulong ullAvailPhys;

            public ulong ullTotalPageFile;

            public ulong ullAvailPageFile;

            public ulong ullTotalVirtual;

            public ulong ullAvailVirtual;

            public ulong ullAvailExtendedVirtual;
        }

        // ============================================================
        // WINDOWS MEMORY API
        // ============================================================

        [DllImport(
            "kernel32.dll",
            SetLastError = true)]
        private static extern bool GlobalMemoryStatusEx(
            ref MEMORYSTATUSEX lpBuffer);
    }
}