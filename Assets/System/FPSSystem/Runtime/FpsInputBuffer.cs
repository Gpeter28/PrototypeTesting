namespace Peter28.System.FPSSystem
{
    /// <summary>Timestamp buffer: invalid actions stay queued until possible or expired.</summary>
    public sealed class FpsInputBuffer
    {
        private float expiresAt = float.NegativeInfinity;

        public void Push(float now, float duration)
        {
            expiresAt = now + duration;
        }

        public bool Consume(float now)
        {
            if (now > expiresAt)
            {
                return false;
            }
            Clear();
            return true;
        }

        public void Clear()
        {
            expiresAt = float.NegativeInfinity;
        }
    }
}
