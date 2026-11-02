using global::System;
using global::System.IO;
using UnityEditor;
using UnityEngine;

namespace Peter28.System.InventoryStorageSystem
{
    public static class InventoryStorageBenchmarkMenu
    {
        [MenuItem("Tools/Peter28/Inventory Storage/Verify Correctness")]
        public static void Verify()
        {
            int assertions = InventoryStorageVerification.Run();
            Debug.Log("Inventory storage verification passed: " + assertions + " assertions.");
        }

        [MenuItem("Tools/Peter28/Inventory Storage/Run Benchmark")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            {
                throw new InvalidOperationException("Run the benchmark in idle Edit Mode.");
            }

            string environment = "Unity " + Application.unityVersion + " Editor / Mono; "
                + SystemInfo.operatingSystem + "; " + SystemInfo.processorType + "; "
                + SystemInfo.processorCount + " logical CPUs; process " + (IntPtr.Size * 8) + " bit; "
                + "Stopwatch frequency " + global::System.Diagnostics.Stopwatch.Frequency + " Hz; "
                + "Profiler enabled: " + UnityEngine.Profiling.Profiler.enabled + "; "
                + "Debug build: " + Debug.isDebugBuild + ".";
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string output = Path.Combine(projectRoot, "Assets/System/InventoryStorageSystem/TestCode/Results");
            string reportPath = InventoryStorageBenchmark.Run(output, environment);
            AssetDatabase.Refresh();
            Debug.Log("Inventory benchmark completed. " + reportPath);
        }
    }
}
