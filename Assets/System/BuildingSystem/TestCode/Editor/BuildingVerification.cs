using System.Collections.Generic;
using Unity.Pipeline.Commands;
using UnityEditor;
using UnityEngine;

namespace Peter28.System.BuildingSystem
{
    public static class BuildingVerification
    {
        [CliCommand("building_verify", "Check building placement, obstruction, support, undo and JSON round trip in Play mode")]
        public static string Verify()
        {
            BuildingController controller = Object.FindAnyObjectByType<BuildingController>();
            if (!EditorApplication.isPlaying || controller == null)
            {
                return "Enter Play mode in BuildingSandbox first.";
            }
            string original = controller.ExportJson();
            List<string> results = new List<string>();
            try
            {
                Check(controller.ImportJson("{\"Version\":1,\"Pieces\":[]}"), "Empty map imports", results);
                BuildRecord floor = new BuildRecord(BuildKind.Floor, new Vector3Int(-4, 0, -3), 0);
                Check(controller.TryPlace(floor), "Ground floor placement", results);
                Check(!controller.TryPlace(floor), "Duplicate placement rejected", results);
                Check(!controller.Validate(new BuildRecord(BuildKind.Floor, new Vector3Int(9, 0, 0), 0), out _), "Boundary rejection", results);
                Check(!controller.Validate(new BuildRecord(BuildKind.Floor, new Vector3Int(3, 0, -1), 0), out _), "Container overlap rejection", results);
                Check(!controller.Validate(new BuildRecord(BuildKind.Floor, new Vector3Int(0, 1, 0), 0), out _), "Unsupported upper floor rejected", results);
                Check(controller.TryPlace(new BuildRecord(BuildKind.Wall, floor.Cell, 0)), "Wall on foundation", results);
                BuildRecord oppositeWall = new BuildRecord(BuildKind.Wall, floor.Cell + Vector3Int.back, 2);
                Check(!controller.Validate(oppositeWall, out _), "Shared wall edge deduplicates across neighboring cells", results);
                Check(controller.TryPlace(new BuildRecord(BuildKind.Floor, floor.Cell + Vector3Int.up, 0)), "Upper floor supported by wall", results);
                BuildPiece supportingWall = controller.Pieces.Find(piece => piece.Record.Kind == BuildKind.Wall);
                Check(!controller.TryRemove(supportingWall), "Supporting wall cannot be removed under an upper floor", results);
                int count = controller.Count;
                controller.UndoPlacement();
                Check(controller.Count == count - 1, "Undo removes entity", results);
                controller.RedoPlacement();
                Check(controller.Count == count, "Redo restores entity", results);
                Check(controller.TryPlace(new BuildRecord(BuildKind.Ramp, new Vector3Int(-2, 0, -3), 1)), "Rotated stair placement", results);
                Check(!controller.Validate(new BuildRecord(BuildKind.Pillar, new Vector3Int(-2, 0, -3), 0), out _), "Different building types cannot overlap", results);
                string json = controller.ExportJson();
                int savedCount = controller.Count;
                Check(controller.ImportJson(json) && controller.Count == savedCount, "JSON save/load round trip", results);
                BuildMap reversed = JsonUtility.FromJson<BuildMap>(json);
                reversed.Pieces.Reverse();
                Check(controller.ImportJson(JsonUtility.ToJson(reversed)) && controller.ExportJson() == json, "Map loads regardless of record order", results);
                Check(!controller.ImportJson("{\"Version\":9,\"Pieces\":[]}") && controller.Count == savedCount, "Unknown version preserves map", results);
                Check(!controller.ImportJson("{\"Version\":1,\"Pieces\":[{\"Format\":1,\"Kind\":0,\"Cell\":{\"x\":1,\"y\":0,\"z\":1},\"Rotation\":0},null]}")
                    && controller.ExportJson() == json, "Partially invalid import rolls back atomically", results);
                Ray ray = new Ray(new Vector3(-11.8f, 30f, -8.9f), Vector3.down);
                controller.UpdateTarget(ray);
                Check(controller.TargetCell == new Vector3Int(-4, 0, -3), "Ray projects to nearest 3m grid cell", results);
                Check(controller.Preview.GetComponentsInChildren<Collider>(true).Length == 0, "Preview has no physics colliders", results);
                BuildRadialGraphic radial = Object.FindAnyObjectByType<BuildRadialGraphic>(FindObjectsInactive.Include);
                Check(radial != null && radial.GetComponent<CanvasRenderer>() != null, "Radial menu has a CanvasRenderer", results);
            }
            finally
            {
                Check(controller.ImportJson(original), "Original demonstration restored", results);
            }
            global::System.IO.Directory.CreateDirectory("Logs");
            string report = string.Join("\n", results);
            global::System.IO.File.WriteAllText("Logs/BuildingVerification.txt", report);
            return report;
        }

        private static void Check(bool success, string label, List<string> results)
        {
            results.Add((success ? "PASS " : "FAIL ") + label);
            if (!success)
            {
                Debug.LogError("Building verification failed: " + label);
            }
        }

        [CliCommand("building_capture", "Capture the 3D sandbox including the construction HUD")]
        public static string Capture([CliArg("path", "PNG destination")] string path = "Logs/BuildingPreview.png")
        {
            BuildHud hud = Object.FindAnyObjectByType<BuildHud>();
            BuildingController controller = Object.FindAnyObjectByType<BuildingController>();
            if (hud == null || hud.Canvas == null || controller == null)
            {
                return "Enter Play mode first.";
            }
            Camera camera = controller.View;
            RenderTexture target = new RenderTexture(1600, 900, 24);
            RenderTexture oldTarget = camera.targetTexture;
            RenderTexture oldActive = RenderTexture.active;
            RenderMode oldMode = hud.Canvas.renderMode;
            Camera oldCamera = hud.Canvas.worldCamera;
            float oldDistance = hud.Canvas.planeDistance;
            Texture2D image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            try
            {
                hud.Canvas.renderMode = RenderMode.ScreenSpaceCamera;
                hud.Canvas.worldCamera = camera;
                hud.Canvas.planeDistance = 0.3f;
                camera.targetTexture = target;
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0f, 0f, 1600f, 900f), 0, 0);
                image.Apply();
                global::System.IO.Directory.CreateDirectory(global::System.IO.Path.GetDirectoryName(path));
                global::System.IO.File.WriteAllBytes(path, image.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = oldTarget;
                RenderTexture.active = oldActive;
                hud.Canvas.renderMode = oldMode;
                hud.Canvas.worldCamera = oldCamera;
                hud.Canvas.planeDistance = oldDistance;
                Object.DestroyImmediate(image);
                Object.DestroyImmediate(target);
            }
            return "Captured " + path;
        }
    }
}
