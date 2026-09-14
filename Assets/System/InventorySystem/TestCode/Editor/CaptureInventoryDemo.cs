using global::System;
using global::System.IO;
using UnityEditor;
using UnityEngine;

namespace Peter28.System.InventorySystem
{
    public static class CaptureInventoryDemo
    {
        public static string Main()
        {
            InventoryScrollDemo demo = UnityEngine.Object.FindAnyObjectByType<InventoryScrollDemo>();
            Canvas canvas = demo.GetComponent<Canvas>();
            Canvas.ForceUpdateCanvases();
            RectTransform panel = demo.transform.Find("Panel") as RectTransform;
            Debug.Log("Canvas: " + canvas.pixelRect + "; Panel: " + panel.rect + "; active: " + canvas.isActiveAndEnabled);
            // Render the same UI through the camera for a capture that includes overlay UI.
            RenderMode originalMode = canvas.renderMode;
            Camera originalCamera = canvas.worldCamera;
            float originalDistance = canvas.planeDistance;
            Camera camera = Camera.main;
            RenderTexture previousTarget = camera.targetTexture;
            RenderTexture previousActive = RenderTexture.active;
            RenderTexture target = RenderTexture.GetTemporary(1120, 720, 24);
            Texture2D texture = new Texture2D(1120, 720, TextureFormat.RGB24, false);
            try
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 1f;
                camera.targetTexture = target;
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = target;
                texture.ReadPixels(new Rect(0f, 0f, 1120f, 720f), 0, 0);
                texture.Apply();
                string path = "Temp/inventory-ui.png";
                File.WriteAllBytes(path, texture.EncodeToPNG());
                return Path.GetFullPath(path);
            }
            finally
            {
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                canvas.renderMode = originalMode;
                canvas.worldCamera = originalCamera;
                canvas.planeDistance = originalDistance;
                RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.DestroyImmediate(texture);
                Canvas.ForceUpdateCanvases();
            }
        }
    }
}
