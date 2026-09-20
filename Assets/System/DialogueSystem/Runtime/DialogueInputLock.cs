using global::System;
using UnityEngine;

namespace Peter28.System.DialogueSystem
{
    public sealed class DialogueInputLock : MonoBehaviour, IDialogueInputLock
    {
        [Tooltip("Only gameplay input/movement/attack/interaction scripts. Do not include UI, Animator or DialogueRunner.")]
        public Behaviour[] GameplayBehaviours = new Behaviour[0];
        private bool[] previousStates;
        private Behaviour[] lockedBehaviours;
        private int owners;
        private CursorLockMode cursorLock;
        private bool cursorVisible;

        public bool IsLocked
        {
            get
            {
                return owners > 0;
            }
        }

        public IDisposable Acquire()
        {
            if (owners == 0)
            {
                lockedBehaviours = (Behaviour[])GameplayBehaviours.Clone();
                previousStates = new bool[lockedBehaviours.Length];
                cursorLock = Cursor.lockState;
                cursorVisible = Cursor.visible;
                for (int i = 0; i < lockedBehaviours.Length; i++)
                {
                    Behaviour item = lockedBehaviours[i];
                    if (item != null && item != this)
                    {
                        previousStates[i] = item.enabled;
                        item.enabled = false;
                    }
                }
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            owners++;
            return new DialogueLease(Release);
        }

        private void Release()
        {
            owners = Mathf.Max(0, owners - 1);
            if (owners != 0)
            {
                return;
            }
            for (int i = 0; i < lockedBehaviours.Length; i++)
            {
                if (lockedBehaviours[i] != null && lockedBehaviours[i] != this)
                {
                    lockedBehaviours[i].enabled = previousStates[i];
                }
            }
            Cursor.lockState = cursorLock;
            Cursor.visible = cursorVisible;
        }
    }
}
