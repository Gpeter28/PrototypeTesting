using global::System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Peter28.System.TutorialSystem
{
    public static class TutorialGuideChecks
    {
        [MenuItem("Tools/Peter28/Tutorial/Verify Guide Rules")]
        public static void Verify()
        {
            Debug.Log(Run());
        }

        [MenuItem("Tools/Peter28/Tutorial/Verify Guide Rules", true)]
        private static bool CanVerify()
        {
            return !EditorApplication.isPlayingOrWillChangePlaymode;
        }

        public static string Run()
        {
            if (!CanVerify())
            {
                throw new InvalidOperationException("Run this check in Edit Mode.");
            }

            string key = "Peter28.Tutorial.Check." + Guid.NewGuid().ToString("N");
            Scene scene = EditorSceneManager.NewPreviewScene();
            try
            {
                GameObject host = new GameObject("Tutorial rule check");
                SceneManager.MoveGameObjectToScene(host, scene);
                TutorialGuide guide = host.AddComponent<TutorialGuide>();
                Rect dockBounds = new Rect(20f, 20f, 120f, 60f);
                Rect exitBounds = new Rect(320f, 250f, 64f, 32f);
                TutorialTarget dock = new TutorialTarget("dock", () => dockBounds);
                TutorialTarget exit = new TutorialTarget("exit", () => exitBounds);
                guide.Configure(key, new TutorialStep("depart", dock), new TutorialStep("sail", new TutorialTarget("steer")));
                guide.SetPersistentTargets(exit);
                guide.BeginIfNew();

                Require(guide.IsActive && guide.StepIndex == 0, "first visit starts the first step");
                Require(guide.AllowsPointer("dock", dockBounds.center), "target accepts its own pointer");
                Require(!guide.AllowsPointer("dock", exitBounds.center), "another hole cannot activate the dock");
                Require(!guide.AllowsPointer("exit", dockBounds.center), "the dock cannot activate the exit");
                Require(guide.AllowsPointer("exit", exitBounds.center), "exit works during a step");
                Require(!guide.AllowsAction("steer"), "future action stays locked");

                Vector2 previous = dockBounds.center;
                dockBounds.position += Vector2.right * 160f;
                Require(!guide.AllowsPointer("dock", previous), "old target bounds close");
                Require(guide.AllowsPointer("dock", dockBounds.center), "moved target bounds open");
                guide.Advance();
                Require(guide.StepIndex == 1 && guide.AllowsAction("steer"), "next step unlocks its own action");
                Require(!guide.AllowsPointer("dock", dockBounds.center), "previous step cannot receive a click");
                Require(!guide.AllowsPointer("steer", dockBounds.center), "keyboard-only action opens no pointer area");
                guide.Cancel();
                Require(!guide.IsActive && !guide.IsDismissed, "interruption leaves the first visit available");

                guide.BeginIfNew();
                guide.Advance();
                guide.Advance();
                Require(!guide.IsActive && guide.IsDismissed, "completion releases control and is remembered");
                guide.BeginIfNew();
                Require(!guide.IsActive, "completed guide does not restart automatically");
                guide.Begin();
                Require(guide.StepIndex == 0, "manual replay starts at the first step");
                guide.Skip();
                Require(!guide.IsActive && guide.AllowsAction("unrelated"), "skip restores unrestricted input");
                return "Tutorial guide rules passed.";
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
                PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
            }
        }

        private static void Require(bool condition, string rule)
        {
            if (!condition)
            {
                throw new InvalidOperationException("Tutorial rule failed: " + rule);
            }
        }
    }
}
