#if UNITY_EDITOR
using global::System.Collections.Generic;
using global::System.Threading.Tasks;

namespace Peter28.System.AudioSystem
{
    public sealed class TestAudioBackend : AudioBackend
    {
        public readonly List<TestAudioVoice> Voices = new List<TestAudioVoice>();
        public readonly Dictionary<string, TaskCompletionSource<object>> Pending =
            new Dictionary<string, TaskCompletionSource<object>>();
        public int Loads;
        public int Releases;
        public int Shutdowns;
        public bool AutoComplete = true;
        public bool DeferStop;
        public bool FailVoiceCreation;

        public override void Initialize()
        {
        }

        public override Task<object> LoadAsync(string eventId)
        {
            Loads++;
            TaskCompletionSource<object> completion = new TaskCompletionSource<object>();
            Pending[eventId] = completion;
            if (AutoComplete)
            {
                completion.SetResult(new object());
            }
            return completion.Task;
        }

        public override void Release(object resource)
        {
            Releases++;
        }

        public override AudioVoice CreateVoice(object resource, AudioPlayOptions options)
        {
            if (FailVoiceCreation)
            {
                throw new global::System.InvalidOperationException("Voice allocation failed");
            }
            TestAudioVoice voice = new TestAudioVoice
            {
                DeferStop = DeferStop
            };
            Voices.Add(voice);
            return voice;
        }

        public override void Shutdown()
        {
            Shutdowns++;
            foreach (TaskCompletionSource<object> pending in Pending.Values)
            {
                pending.TrySetCanceled();
            }
        }
    }
}
#endif
