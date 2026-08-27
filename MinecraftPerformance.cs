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
        // FINLAND CLIENT MAXIMUM-FPS PERFORMANCE SYSTEM
        // ============================================================

        // ============================================================
        // APPLY MINECRAFT PERFORMANCE SETTINGS
        // ============================================================

        public static void ApplySettings(
            string profileFolder)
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

                // ====================================================
                // GRAPHICS
                // ====================================================

                settings["graphics"] = "fast";

                settings["renderDistance"] = "8";

                settings["simulationDistance"] = "5";

                settings["clouds"] = "false";

                settings["particles"] = "minimal";

                settings["entityShadows"] = "false";

                settings["biomeBlendRadius"] = "0";

                settings["entityDistanceScaling"] = "0.50";

                settings["mipmapLevels"] = "0";

                // ====================================================
                // FPS
                // ====================================================

                settings["enableVsync"] = "false";

                settings["maxFps"] = "0";

                // ====================================================
                // SAVE
                // ====================================================

                SaveOptions(
                    optionsPath,
                    settings);

                Debug.WriteLine(
                    "FINLAND CLIENT: Maximum-FPS settings applied.");
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    "FINLAND CLIENT: Performance settings failed: "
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

                    settings[key] = value;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    "FINLAND CLIENT: Could not load options.txt: "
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
                        setting.Key +
                        ":" +
                        setting.Value);
                }

                File.WriteAllLines(
                    optionsPath,
                    output);
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    "FINLAND CLIENT: Could not save options.txt: "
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
                MEMORYSTATUSEX memoryStatus =
                    new MEMORYSTATUSEX();

                memoryStatus.dwLength =
                    (uint)Marshal.SizeOf<
                        MEMORYSTATUSEX>();

                if (GlobalMemoryStatusEx(
                    ref memoryStatus))
                {
                    ulong totalRamMb =
                        memoryStatus.ullTotalPhys /
                        (1024UL * 1024UL);

                    // =================================================
                    // 8 GB OR LESS
                    // =================================================

                    if (totalRamMb <= 8192)
                    {
                        return (
                            2048,
                            4096);
                    }

                    // =================================================
                    // 12-16 GB
                    // =================================================

                    if (totalRamMb <= 16384)
                    {
                        return (
                            3072,
                            6144);
                    }

                    // =================================================
                    // 24 GB
                    // =================================================

                    if (totalRamMb <= 24576)
                    {
                        return (
                            4096,
                            8192);
                    }

                    // =================================================
                    // 32 GB+
                    // =================================================

                    return (
                        4096,
                        8192);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    "FINLAND CLIENT: RAM detection failed: "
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
                // TARGET SHORT GC PAUSES
                // ====================================================

                MArgument.FromCommandLine(
                    "-XX:MaxGCPauseMillis=50"),

                // ====================================================
                // PARALLEL REFERENCE PROCESSING
                // ====================================================

                MArgument.FromCommandLine(
                    "-XX:+ParallelRefProcEnabled"),

                // ====================================================
                // RESERVE HEAP SPACE FOR G1
                // ====================================================

                MArgument.FromCommandLine(
                    "-XX:G1ReservePercent=20"),

                // ====================================================
                // G1 REGION SIZE
                // ====================================================

                MArgument.FromCommandLine(
                    "-XX:G1HeapRegionSize=16M"),

                // ====================================================
                // STRING DEDUPLICATION
                // ====================================================

                MArgument.FromCommandLine(
                    "-XX:+UseStringDeduplication"),

                // ====================================================
                // DON'T FORCE FULL GC FROM EXPLICIT GC REQUESTS
                // ====================================================

                MArgument.FromCommandLine(
                    "-XX:+DisableExplicitGC"),

                // ====================================================
                // PARALLEL GC THREADS
                // ====================================================

                MArgument.FromCommandLine(
                    "-XX:+UseDynamicNumberOfGCThreads"),

                // ====================================================
                // G1 CONCURRENT REFINEMENT
                // ====================================================

                MArgument.FromCommandLine(
                    "-XX:G1RSetUpdatingPauseTimePercent=5"),

                // ====================================================
                // ENABLE CLASS DATA SHARING
                // ====================================================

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
                // HIGH PRIORITY
                // ====================================================
                //
                // High is intentionally used instead of Realtime.
                //
                // Realtime can make Windows itself unresponsive.
                //
                // ====================================================

                try
                {
                    process.PriorityClass =
                        ProcessPriorityClass.High;

                    Debug.WriteLine(
                        "FINLAND CLIENT: Minecraft process priority = HIGH.");
                }
                catch (Exception ex)
                {
                    Debug.WriteLine(
                        "FINLAND CLIENT: Could not set HIGH priority: "
                        + ex.Message);
                }

                // ====================================================
                // PROCESS MEMORY INFORMATION
                // ====================================================

                try
                {
                    process.Refresh();

                    Debug.WriteLine(
                        "FINLAND CLIENT: Minecraft process optimized.");
                }
                catch
                {
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    "FINLAND CLIENT: Process optimization failed: "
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
                    "FINLAND CLIENT: Safe process optimization failed: "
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
                        memoryStatus.ullAvailPhys /
                        (1024UL * 1024UL));
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    "FINLAND CLIENT: Could not read available memory: "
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
                        memoryStatus.ullTotalPhys /
                        (1024UL * 1024UL));
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    "FINLAND CLIENT: Could not read total memory: "
                    + ex);
            }

            return 0;
        }

        // ============================================================
        // CHECK IF SYSTEM HAS ENOUGH MEMORY
        // ============================================================

        public static bool HasEnoughMemoryForMinecraft()
        {
            try
            {
                long available =
                    GetAvailableSystemMemoryMb();

                // Keep a reasonable amount of RAM available
                // for Windows and background applications.

                return available >= 2048;
            }
            catch
            {
                return true;
            }
        }

        // ============================================================
        // GET RECOMMENDED MAXIMUM RAM
        // ============================================================

        public static int GetRecommendedMaximumRamMb()
        {
            try
            {
                long totalRam =
                    GetTotalSystemMemoryMb();

                if (totalRam <= 8192)
                    return 4096;

                if (totalRam <= 16384)
                    return 6144;

                if (totalRam <= 24576)
                    return 8192;

                return 8192;
            }
            catch
            {
                return 6144;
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