using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

namespace Peter28.System.ECSExample
{
    // 仅用于首次安装官方 Entities 包，不参与运行时构建。
    public static class EcsPackageInstaller
    {
        private static AddRequest request;
        private static double deadline;

        public static void Install()
        {
            request = Client.Add("com.unity.entities@6.6.0");
            deadline = EditorApplication.timeSinceStartup + 600;
            EditorApplication.update += Poll;
        }

        private static void Poll()
        {
            if (!request.IsCompleted)
            {
                if (EditorApplication.timeSinceStartup > deadline)
                {
                    EditorApplication.update -= Poll;
                    Debug.LogError("[ECSExample] Entities installation timed out.");
                    EditorApplication.Exit(2);
                }

                return;
            }

            EditorApplication.update -= Poll;
            if (request.Status == StatusCode.Success)
            {
                Debug.Log($"[ECSExample] Installed {request.Result.name}@{request.Result.version}");
                EditorApplication.Exit(0);
            }
            else
            {
                Debug.LogError($"[ECSExample] {request.Error.message}");
                EditorApplication.Exit(1);
            }
        }
    }
}
