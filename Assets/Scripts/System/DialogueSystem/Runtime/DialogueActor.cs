using global::System;
using UnityEngine;

namespace Peter28.System.DialogueSystem
{
    public sealed class DialogueActor : MonoBehaviour, IDialogueActor
    {
        public string ActorId;
        public Animator Animator;

        public IDialoguePerformance MoveTo(Vector3 position, Quaternion rotation, float duration)
        {
            Vector3 start = transform.position;
            Quaternion facing = transform.rotation;
            return new TimedDialoguePerformance(duration, t =>
            {
                if (this == null)
                {
                    throw new InvalidOperationException("Dialogue actor was destroyed.");
                }
                transform.SetPositionAndRotation(Vector3.Lerp(start, position, t), Quaternion.Slerp(facing, rotation, t));
            });
        }

        public IDialoguePerformance PlayAnimation(string state, int layer, float blendDuration, float duration)
        {
            int hash = UnityEngine.Animator.StringToHash(state);
            if (Animator == null || !Animator.isActiveAndEnabled || Animator.runtimeAnimatorController == null || layer < 0 || layer >= Animator.layerCount || !Animator.HasState(layer, hash))
            {
                throw new InvalidOperationException("Missing Animator state: " + state + " on actor " + ActorId);
            }
            Animator.CrossFadeInFixedTime(hash, Mathf.Max(0f, blendDuration), layer);
            return new TimedDialoguePerformance(duration);
        }
    }
}
