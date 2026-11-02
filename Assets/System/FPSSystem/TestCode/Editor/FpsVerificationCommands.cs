using Unity.Pipeline.Commands;
using UnityEditor;
using UnityEngine;

namespace Peter28.System.FPSSystem
{
    public static class FpsVerificationCommands
    {
        private static string buildStatus = "IDLE";
        [CliCommand("fps_capture", "Capture the FPS camera with its HUD")]
        public static string Capture([CliArg("path", "Output PNG path")] string path = "Logs/FPS-preview.png")
        {
            FpsMotor motor = Object.FindAnyObjectByType<FpsMotor>();
            Canvas canvas = Object.FindAnyObjectByType<Canvas>();
            if (motor == null || canvas == null)
            {
                return "Enter Play mode in VectorArena first.";
            }
            Camera camera = motor.View;
            RenderTexture texture = new RenderTexture(1600, 900, 24);
            RenderTexture previousActive = RenderTexture.active;
            RenderTexture previousTarget = camera.targetTexture;
            RenderMode previousMode = canvas.renderMode;
            Camera previousCamera = canvas.worldCamera;
            float previousDistance = canvas.planeDistance;
            Texture2D image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            try
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 0.2f;
                Canvas.ForceUpdateCanvases();
                camera.targetTexture = texture;
                camera.Render();
                RenderTexture.active = texture;
                image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
                image.Apply();
                global::System.IO.Directory.CreateDirectory(global::System.IO.Path.GetDirectoryName(path));
                global::System.IO.File.WriteAllBytes(path, image.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                canvas.renderMode = previousMode;
                canvas.worldCamera = previousCamera;
                canvas.planeDistance = previousDistance;
                Object.DestroyImmediate(texture);
                Object.DestroyImmediate(image);
            }
            return "Captured " + path;
        }

        [CliCommand("fps_verify_play", "Run the movement and combat checks in Play mode")]
        public static string VerifyPlay()
        {
            if (!EditorApplication.isPlaying)
            {
                return "Enter Play mode in VectorArena first.";
            }
            if (Object.FindAnyObjectByType<FpsPlayVerification>() != null)
            {
                return "Verification already exists. Stop and re-enter Play mode to rerun.";
            }
            new GameObject("FPS verification").AddComponent<FpsPlayVerification>();
            return "Started checks; report at Logs/FPSVerification.txt.";
        }

        [CliCommand("fps_build_windows", "Build the standalone Windows FPS demo")]
        public static string BuildWindows()
        {
            if (EditorApplication.isPlaying)
            {
                return "Exit Play mode first.";
            }
            if (buildStatus == "RUNNING")
            {
                return "A build is already running.";
            }
            buildStatus = "RUNNING";
            global::System.IO.Directory.CreateDirectory("Logs");
            global::System.IO.File.WriteAllText("Logs/FPSBuildResult.txt", buildStatus);
            EditorApplication.update += RunBuild;
            return "Queued Windows build. Poll fps_build_status; report at Logs/FPSBuildResult.txt.";
        }

        [CliCommand("fps_build_status", "Read Windows demo build status", MainThreadRequired = false)]
        public static string BuildStatus()
        {
            return buildStatus;
        }

        private static void RunBuild()
        {
            EditorApplication.update -= RunBuild;
            string path = "Builds/VectorFPS/VectorFPS.exe";
            try
            {
                global::System.IO.Directory.CreateDirectory("Builds/VectorFPS");
                string[] scenes = new string[]
                {
                    FpsDemoBuilder.ScenePath
                };
                UnityEditor.Build.Reporting.BuildReport report = BuildPipeline.BuildPlayer(
                    scenes, path, BuildTarget.StandaloneWindows64, BuildOptions.None);
                buildStatus = report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded
                    ? "SUCCESS: " + path + "; " + report.summary.totalSize + " bytes."
                    : "FAILED: " + report.summary.result;
            }
            catch (global::System.Exception exception)
            {
                buildStatus = "FAILED: " + exception.Message;
                Debug.LogException(exception);
            }
            global::System.IO.Directory.CreateDirectory("Logs");
            global::System.IO.File.WriteAllText("Logs/FPSBuildResult.txt", buildStatus);
        }
    }
}
