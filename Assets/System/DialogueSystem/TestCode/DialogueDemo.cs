using UnityEngine;
using TMPro;

namespace Peter28.System.DialogueSystem
{
    public sealed class DialogueDemo : MonoBehaviour
    {
        public DialogueRunner Runner;
        public DialogueDefinition Direct;
        public DialogueDefinition Cinematic;
        public DialogueActor Actor;
        public TMP_Text Status;
        private Vector3 initialPosition;
        private Quaternion initialRotation;

        private void Start()
        {
            initialPosition = Actor.transform.position;
            initialRotation = Actor.transform.rotation;
        }

        private void Update()
        {
            Status.text = Runner.IsPlaying ? "玩家输入已锁定 · 演出与 UI 保持运行" : "WASD 移动蓝色角色 · 点击按钮开始测试";
        }

        public void PlayDirect()
        {
            Runner.StartDialogue(Direct);
        }

        public void PlayCinematic()
        {
            if (Runner.IsPlaying)
            {
                return;
            }
            Actor.transform.SetPositionAndRotation(initialPosition, initialRotation);
            Runner.StartDialogue(Cinematic);
        }

        public void Cancel()
        {
            Runner.Cancel();
        }
    }
}
