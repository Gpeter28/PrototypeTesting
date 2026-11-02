using global::System;
using Peter28.System.CameraSystem;
using UnityEngine;

namespace Peter28.System.DialogueSystem
{
    public sealed class DialogueRunner : MonoBehaviour
    {
        private IDialogueView view;
        private IDialogueInputLock inputLock;
        private DialogueContext context;
        private DialogueDefinition definition;
        private IDisposable inputLease;
        private IDialoguePerformance performance;
        private CameraState cameraState;
        private bool restoreCamera;
        private int actionIndex;
        private int revision;

        public bool IsPlaying { get; private set; }
        public bool IsPerforming { get; private set; }
        public DialogueNode CurrentNode { get; private set; }
        public int SelectedChoiceIndex { get; private set; }
        public event Action<DialogueDefinition> Started;
        public event Action<DialogueNode> NodeChanged;
        public event Action<int> ChoiceSelected;
        public event Action<bool> Ended;
        public event Action<string> Failed;

        public void Configure(IDialogueView view, IDialogueInputLock inputLock, DialogueContext context)
        {
            if (IsPlaying)
            {
                throw new InvalidOperationException("Cannot configure an active dialogue.");
            }
            this.view = view ?? throw new ArgumentNullException(nameof(view));
            this.inputLock = inputLock ?? throw new ArgumentNullException(nameof(inputLock));
            this.context = context ?? throw new ArgumentNullException(nameof(context));
        }

        public bool StartDialogue(DialogueDefinition dialogue)
        {
            if (IsPlaying || !isActiveAndEnabled)
            {
                return false;
            }
            string error = "Dialogue is missing.";
            if (dialogue == null || !dialogue.TryValidate(out error))
            {
                Failed?.Invoke(error);
                return false;
            }
            if (view == null || inputLock == null || context == null)
            {
                Failed?.Invoke("Configure the view, input lock and bindings first.");
                return false;
            }
            try
            {
                definition = dialogue;
                inputLease = inputLock.Acquire();
                if (dialogue.Mode == DialogueMode.Cinematic && context.Camera != null)
                {
                    cameraState = context.Camera.Capture();
                    restoreCamera = true;
                }
                IsPlaying = true;
                int token = ++revision;
                Started?.Invoke(dialogue);
                if (IsPlaying && token == revision)
                {
                    EnterNode(dialogue.StartNode);
                }
                return IsPlaying;
            }
            catch (Exception exception)
            {
                Fail(exception);
                return false;
            }
        }

        private void Update()
        {
            Tick(Time.unscaledDeltaTime);
        }

        public void Tick(float deltaTime)
        {
            if (!IsPlaying || !IsPerforming)
            {
                return;
            }
            try
            {
                if (performance == null)
                {
                    performance = CurrentNode.Actions[actionIndex].CreatePerformance(context);
                }
                if (!performance.Tick(deltaTime))
                {
                    return;
                }
                performance.Dispose();
                performance = null;
                actionIndex++;
                IsPerforming = actionIndex < CurrentNode.Actions.Count;
                view.SetReady(!IsPerforming);
            }
            catch (Exception exception)
            {
                Fail(exception);
            }
        }

        public void Advance()
        {
            if (!IsPlaying || IsPerforming || CurrentNode.Choices.Count > 0)
            {
                return;
            }
            GoTo(CurrentNode.Next);
        }

        public void MoveChoice(int direction)
        {
            if (!IsPlaying || IsPerforming || CurrentNode.Choices.Count == 0)
            {
                return;
            }
            SelectedChoiceIndex = Mathf.Clamp(SelectedChoiceIndex + direction, 0, CurrentNode.Choices.Count - 1);
            view.SetSelectedChoice(SelectedChoiceIndex);
        }

        public void Submit()
        {
            if (!IsPlaying || IsPerforming)
            {
                return;
            }
            if (CurrentNode.Choices.Count > 0)
            {
                SelectChoice(SelectedChoiceIndex);
            }
            else
            {
                Advance();
            }
        }

        public void SelectChoice(int index)
        {
            if (!IsPlaying || IsPerforming || index < 0 || index >= CurrentNode.Choices.Count)
            {
                return;
            }
            string next = CurrentNode.Choices[index].Next;
            int token = revision;
            ChoiceSelected?.Invoke(index);
            if (IsPlaying && revision == token)
            {
                GoTo(next);
            }
        }

        public void Cancel()
        {
            Finish(true);
        }

        private void GoTo(string id)
        {
            try
            {
                if (string.IsNullOrEmpty(id))
                {
                    Finish(false);
                    return;
                }
                EnterNode(id);
            }
            catch (Exception exception)
            {
                Fail(exception);
            }
        }

        private void EnterNode(string id)
        {
            CurrentNode = definition.FindNode(id) ?? throw new InvalidOperationException("Missing node: " + id);
            actionIndex = 0;
            revision++;
            SelectedChoiceIndex = 0;
            IsPerforming = definition.Mode == DialogueMode.Cinematic && CurrentNode.Actions != null && CurrentNode.Actions.Count > 0;
            int token = revision;
            view.ShowNode(CurrentNode, index =>
            {
                if (token == revision)
                {
                    SelectChoice(index);
                }
            }, () =>
            {
                if (token == revision)
                {
                    Advance();
                }
            });
            view.SetReady(!IsPerforming);
            NodeChanged?.Invoke(CurrentNode);
        }

        private void Finish(bool cancelled)
        {
            bool wasPlaying = IsPlaying;
            IsPlaying = false;
            IsPerforming = false;
            revision++;
            CurrentNode = null;
            definition = null;
            try
            {
                try
                {
                    performance?.Dispose();
                }
                finally
                {
                    performance = null;
                    if (restoreCamera)
                    {
                        restoreCamera = false;
                        context.Camera.Restore(cameraState);
                    }
                }
            }
            finally
            {
                try
                {
                    inputLease?.Dispose();
                }
                finally
                {
                    inputLease = null;
                    view?.Hide();
                }
            }
            if (wasPlaying)
            {
                Ended?.Invoke(cancelled);
            }
        }

        private void Fail(Exception exception)
        {
            Finish(true);
            Debug.LogException(exception, this);
            Failed?.Invoke(exception.Message);
        }

        private void OnDisable()
        {
            Finish(true);
        }
    }
}
