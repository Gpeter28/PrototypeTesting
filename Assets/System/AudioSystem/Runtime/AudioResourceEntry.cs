using global::System.Threading.Tasks;

namespace Peter28.System.AudioSystem
{
    internal sealed class AudioResourceEntry
    {
        public Task<object> Load;
        public object Resource;
        public string Error;
        public int References;
        public float IdleSince;
    }
}
