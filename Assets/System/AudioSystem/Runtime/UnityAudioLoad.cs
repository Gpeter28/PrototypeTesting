using global::System.Threading.Tasks;
using UnityEngine;

namespace Peter28.System.AudioSystem
{
    internal sealed class UnityAudioLoad
    {
        public ResourceRequest Request;
        public TaskCompletionSource<object> Completion;
    }
}
