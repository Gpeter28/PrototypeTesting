using global::System;
using global::System.Threading.Tasks;
using Peter28.System.CameraSystem;
using UnityEngine;

namespace Peter28.System.DialogueSystem
{
    public static class VerifyDialogueDemo
    {
        private static Task<string> running;

        public static string Start()
        {
            if (running != null && !running.IsCompleted)
            {
                return "RUNNING";
            }
            running = Run();
            return "STARTED";
        }

        public static string Result()
        {
            if (running == null || !running.IsCompleted)
            {
                return "RUNNING";
            }
            if (running.IsFaulted)
            {
                return "FAIL: " + running.Exception;
            }
            return running.Result;
        }

        public static async Task<string> Run()
        {
            DialogueDemo demo = UnityEngine.Object.FindAnyObjectByType<DialogueDemo>();
            Require(Application.isPlaying && demo != null, "Open DialogueDemo and enter Play first.");
            DialogueRunner runner = demo.Runner;
            DialogueSetup setup = runner.GetComponent<DialogueSetup>();
            DialogueDemoPlayer player = UnityEngine.Object.FindAnyObjectByType<DialogueDemoPlayer>();
            CameraState initialCamera = setup.Camera.Capture();
            float previousTimeScale = Time.timeScale;
            try
            {
                Require(demo.Direct.TryValidate(out _), "Direct graph validates");
                Require(demo.Cinematic.TryValidate(out _), "Cinematic graph validates");
                DialogueDefinition invalid = ScriptableObject.CreateInstance<DialogueDefinition>();
                invalid.Nodes.Add(new DialogueNode
                {
                    Id = "start",
                    Next = "missing"
                });
                Require(!runner.StartDialogue(invalid) && player.enabled, "Bad graph rejected without locking input");
                UnityEngine.Object.Destroy(invalid);
                IDisposable first = setup.InputLock.Acquire();
                IDisposable second = setup.InputLock.Acquire();
                first.Dispose();
                first.Dispose();
                Require(!player.enabled, "Input lock leases are nested and idempotent");
                second.Dispose();
                Require(player.enabled, "Final lease restores input");
                player.enabled = false;
                setup.InputLock.Acquire().Dispose();
                Require(!player.enabled, "Previously disabled behaviours remain disabled");
                player.enabled = true;
                Require(runner.StartDialogue(demo.Direct), "Start direct dialogue");
                Require(!player.enabled && !runner.IsPerforming, "Direct dialogue locks player only");
                Require(!runner.StartDialogue(demo.Cinematic), "Reentry rejected");
                setup.View.ContinueButton.onClick.Invoke();
                Require(runner.CurrentNode.Id == "choices", "Continue button enters choices");
                runner.Advance();
                Require(runner.CurrentNode.Id == "choices", "Advance cannot bypass choices");
                runner.MoveChoice(11);
                await Task.Delay(100);
                Require(runner.SelectedChoiceIndex == 11 && setup.View.ChoicesScroll.content.anchoredPosition.y > 100f, "Keyboard selection scrolls into view");
                UnityEngine.EventSystems.PointerEventData pointer = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current)
                {
                    scrollDelta = new Vector2(0f, 4f)
                };
                float beforeWheel = setup.View.ChoicesScroll.content.anchoredPosition.y;
                setup.View.ChoicesScroll.OnScroll(pointer);
                Require(setup.View.ChoicesScroll.content.anchoredPosition.y < beforeWheel, "Mouse wheel scrolls options");
                runner.Submit();
                Require(runner.CurrentNode.Id == "answer-12", "Selected branch reached");
                runner.Advance();
                Require(!runner.IsPlaying && player.enabled, "Natural completion restores controls");
                demo.PlayCinematic();
                Require(runner.IsPerforming && !player.enabled, "Cinematic starts locked");
                runner.Submit();
                Require(runner.CurrentNode.Id == "start", "Cannot skip running performance");
                Time.timeScale = 0f;
                await WaitForPerformance(runner);
                Time.timeScale = previousTimeScale;
                Require(Vector3.Distance(demo.Actor.transform.position, setup.Markers[0].transform.position) < 0.01f, "Actor movement completed");
                Require(Vector3.Distance(setup.Camera.transform.position, setup.Markers[1].transform.position) < 0.01f, "Camera movement completed");
                Require(Quaternion.Angle(setup.Camera.transform.rotation, setup.Markers[1].transform.rotation) < 0.01f, "Camera rotation completed");
                Require(Mathf.Abs(setup.Camera.TargetCamera.fieldOfView - 42f) < 0.01f, "Lens changed concurrently");
                runner.Advance();
                await Task.Delay(250);
                Require(demo.Actor.Animator.IsInTransition(0) || demo.Actor.Animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Greet"), "Animator action plays");
                await WaitForPerformance(runner);
                runner.Advance();
                Require(!runner.IsPlaying && player.enabled, "Cinematic natural completion");
                Require(Vector3.Distance(setup.Camera.transform.position, initialCamera.Position) < 0.01f && setup.Camera.TargetCamera.fieldOfView == initialCamera.Parameters.FieldOfView, "Cinematic camera restored");
                demo.PlayCinematic();
                await Task.Delay(300);
                runner.Cancel();
                Vector3 cancelledPosition = demo.Actor.transform.position;
                await Task.Delay(100);
                Require(demo.Actor.transform.position == cancelledPosition && player.enabled, "Cancellation stops actor and unlocks input");
                Require(Vector3.Distance(setup.Camera.transform.position, initialCamera.Position) < 0.01f, "Cancellation restores camera");
                demo.PlayDirect();
                runner.enabled = false;
                Require(player.enabled && !runner.IsPlaying && setup.View.Visibility.alpha == 0f, "Disable cleans up session");
                runner.enabled = true;
                demo.PlayDirect();
                runner.Advance();
                runner.MoveChoice(8);
                return "PASS: validation, nested input locks, direct dialogue, 12 choices, button/wheel/keyboard navigation, branches, parallel movement/rotation/lens, animation, cancellation and disable cleanup.";
            }
            finally
            {
                Time.timeScale = previousTimeScale;
                runner.enabled = true;
            }
        }

        private static async Task WaitForPerformance(DialogueRunner runner)
        {
            for (int i = 0; i < 100 && runner.IsPerforming; i++)
            {
                await Task.Delay(50);
            }
            Require(runner.IsPlaying && !runner.IsPerforming, "Performance completed without failure");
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
