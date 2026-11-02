using global::System;
using global::System.IO;
using global::System.Threading.Tasks;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Peter28.System.LoopScrollSystem
{
    public static class VerifyLoopDemo
    {
        public static async Task<string> Main(int direction)
        {
            LoopDemoTabs tabs = UnityEngine.Object.FindAnyObjectByType<LoopDemoTabs>();
            if (!Application.isPlaying || tabs == null)
            {
                throw new InvalidOperationException("Enter Play in UIScene.");
            }
            string result = "";
            if (direction == 0)
            {
                tabs.ShowVertical();
            }
            else
            {
                tabs.ShowHorizontal();
            }
            await Task.Delay(200);
            PooledLoopDemo demo = (direction == 0 ? tabs.Vertical : tabs.Horizontal).GetComponent<PooledLoopDemo>();
            for (int attempt = 0; attempt < 30 && demo.Created < 50; attempt++)
            {
                await Task.Delay(100);
            }
            Require(demo.Created >= 50 && demo.Created < 150, "Bounded visible cell count");
            int initialBinds = demo.Bindings;
            PointerEventData pointer = new PointerEventData(UnityEngine.EventSystems.EventSystem.current);
            pointer.scrollDelta = direction == 0 ? new Vector2(0f, -3f) : new Vector2(-3f, 0f);
            for (int i = 0; i < 25; i++)
            {
                demo.Scroll.OnScroll(pointer);
                await Task.Delay(20);
            }
            Require(demo.Bindings > initialBinds, "Wheel scroll rebinds cells");
            Require(demo.Created < 150, "Scrolling does not create 1000 objects");
            demo.Clear();
            Require(demo.IdleCount == demo.Created && demo.Scroll.content.childCount == 0, "Clear returns all objects");
            int created = demo.Created;
            int gets = demo.Acquired;
            demo.Reload();
            await Task.Delay(100);
            Require(demo.Created == created && demo.Acquired > gets, "Refill reuses pooled objects");
            demo.JumpMiddle();
            await Task.Delay(100);
            Require(ContainsItem(demo, "0501"), "Jump binds item 501");
            demo.ToggleInfinite();
            demo.Scroll.RefillCells(1010);
            await Task.Delay(100);
            Require(demo.Scroll.totalCount == -1, "Infinite mode enabled");
            Require(ContainsItem(demo, "0011"), "Infinite indices wrap data");
            demo.ToggleInfinite();
            await Task.Delay(100);
            Capture(demo, direction == 0 ? "Temp/loop-vertical.png" : "Temp/loop-horizontal.png");
            result += (direction == 0 ? "Vertical" : "Horizontal") + ": created=" + demo.Created + ", get=" + demo.Acquired + ", return=" + demo.Returned + ", binds=" + demo.Bindings + "; ";
            return "PASS wheel, pool return/rent, jump, infinite wrap. " + result;
        }

        private static bool ContainsItem(PooledLoopDemo demo, string id)
        {
            foreach (Text label in demo.Scroll.content.GetComponentsInChildren<Text>())
            {
                if (label.text.Contains(id))
                {
                    return true;
                }
            }
            return false;
        }

        private static void Capture(PooledLoopDemo demo, string path)
        {
            Canvas canvas = demo.GetComponentInParent<Canvas>();
            Camera camera = Camera.main;
            RenderMode mode = canvas.renderMode;
            Camera previousCamera = canvas.worldCamera;
            float distance = canvas.planeDistance;
            RenderTexture previousTarget = camera.targetTexture;
            RenderTexture previousActive = RenderTexture.active;
            RenderTexture target = RenderTexture.GetTemporary(1120, 760, 24);
            Texture2D texture = new Texture2D(1120, 760, TextureFormat.RGB24, false);
            try
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 1f;
                camera.targetTexture = target;
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = target;
                texture.ReadPixels(new Rect(0, 0, 1120, 760), 0, 0);
                texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                canvas.renderMode = mode;
                canvas.worldCamera = previousCamera;
                canvas.planeDistance = distance;
                RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.DestroyImmediate(texture);
                Canvas.ForceUpdateCanvases();
            }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }
    }
}
