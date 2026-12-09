using global::System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Peter28.System.UILayoutSystem
{
    public static class UILayoutChecks
    {
        [MenuItem("Tools/Peter28/UI Layout/Verify Navigation")]
        private static void RunFromMenu()
        {
            Debug.Log(Run());
        }

        public static string Run()
        {
            Scene scene = EditorSceneManager.NewPreviewScene();
            try
            {
                GameObject root = new GameObject("Layout verification");
                SceneManager.MoveGameObjectToScene(root, scene);
                Canvas town = AddPanel(root, "Town").AddComponent<Canvas>();
                Canvas sea = AddPanel(root, "Sea").AddComponent<Canvas>();
                GameObject hud = AddPanel(root, "HUD");
                GameObject receipt = AddPanel(root, "Receipt");
                VisualElement document = new VisualElement();
                VisualElement workshop = new VisualElement();
                VisualElement confirm = new VisualElement();
                VisualElement tutorial = new VisualElement();
                document.Add(confirm);
                document.Add(workshop);
                document.Add(tutorial);
                UILayoutManager manager = new UILayoutManager();
                manager.Register("town", town, UILayoutMode.StackCover, sortingOrder: 10);
                manager.Register("sea", sea, UILayoutMode.StackCover);
                manager.Register("hud", hud);
                manager.Register("receipt", receipt, UILayoutMode.Interrupt);
                manager.Register("workshop", workshop, UILayoutMode.StackCover);
                manager.Register("confirm", confirm, UILayoutMode.StackOverlay);
                Require(!town.enabled && !sea.enabled && !hud.activeSelf && workshop.style.display.value == DisplayStyle.None, "registration starts hidden");

                manager.Show("hud");
                manager.Replace("town");
                manager.Show("workshop");
                Require(town.gameObject.activeSelf && !town.enabled && manager.IsOpen("town"), "covered Canvas keeps its owner and navigation entry");
                Require(hud.activeSelf && workshop.style.display.value != DisplayStyle.None, "normal HUD and Toolkit page shown together");
                manager.Show("confirm");
                Require(manager.IsVisible("workshop") && manager.IsVisible("confirm"), "overlay leaves previous stack page visible");
                Require(document.IndexOf(confirm) > document.IndexOf(workshop), "new overlay drawn in front of its sibling");
                Require(document.IndexOf(tutorial) > document.IndexOf(confirm), "persistent tutorial remains above the window stack");
                Require(manager.CloseTop() && manager.IsVisible("workshop") && !manager.IsVisible("town"), "pop restores the preceding cover");
                Require(manager.CloseTop() && town.enabled && town.sortingOrder == 10, "last cover releases the underlying Canvas");

                int changes = 0;
                manager.VisibilityChanged += (id, visible) =>
                {
                    changes++;
                    if (id == "sea" && visible)
                    {
                        manager.Show("confirm");
                    }
                };
                manager.Replace("sea");
                Require(!manager.IsOpen("town") && manager.IsVisible("confirm") && sea.enabled, "replace with a new root from a reentrant show callback");
                manager.Unregister("confirm");
                Require(!manager.IsOpen("confirm") && confirm.style.display.value == DisplayStyle.None && sea.enabled, "unregister removes the visible layer");
                int before = changes;
                manager.Replace("sea");
                manager.Show("sea");
                Require(before == changes, "repeated refresh keeps lifecycle events idempotent");
                manager.Show("receipt");
                Require(!sea.enabled && hud.activeSelf && receipt.activeSelf && !manager.CloseTop(), "interrupt clears only the navigation stack");
                manager.Hide("receipt");
                Require(!receipt.activeSelf && !manager.IsOpen("sea"), "cleared windows do not reappear after an interrupt");
                return "UI layout checks passed.";
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static GameObject AddPanel(GameObject parent, string name)
        {
            GameObject panel = new GameObject(name, typeof(RectTransform));
            SceneManager.MoveGameObjectToScene(panel, parent.scene);
            panel.transform.SetParent(parent.transform, false);
            return panel;
        }

        private static void Require(bool condition, string rule)
        {
            if (!condition)
            {
                throw new InvalidOperationException("Layout rule failed: " + rule);
            }
        }
    }
}
