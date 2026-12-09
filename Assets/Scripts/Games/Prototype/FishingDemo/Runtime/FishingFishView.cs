using UnityEngine;

namespace Peter28.Games.Prototype.FishingDemo
{
    public sealed class FishingFishView : MonoBehaviour
    {
        public SpriteRenderer Body;
        public Transform ProgressBar;
        public SpriteRenderer ProgressTrack;
        public FishSpecies Species;
        public int SpeciesIndex;
        private Rect bounds;
        private float heading;
        private float phase;
        private float respawnTime;
        private float progress;
        private bool attracted;
        private float graceRemaining;
        private float catchAnimation;
        private Vector3 catchOrigin;
        private Vector3 catchDestination;
        private Vector3 bodyScale;

        public float GraceSeconds { get; set; } = 0.35f;
        public float RespawnDelayMultiplier { get; set; } = 1f;
        public float BiteProgress
        {
            get
            {
                return progress;
            }
        }

        public bool Claimed { get; set; }
        public bool Available { get; private set; } = true;

        public void Initialize(FishSpecies species, int index, Rect swimBounds)
        {
            Species = species;
            SpeciesIndex = index;
            bounds = swimBounds;
            bodyScale = Body.transform.localScale;
            phase = Random.value * 6.28f;
            Respawn();
        }

        public void Swim(float deltaTime)
        {
            Claimed = false;
            if (!Available)
            {
                if (catchAnimation > 0f)
                {
                    catchAnimation = Mathf.Max(0f, catchAnimation - deltaTime);
                    float t = 1f - catchAnimation / 0.22f;
                    float eased = 1f - Mathf.Pow(1f - t, 3f);
                    transform.position = Vector3.Lerp(catchOrigin, catchDestination, eased) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.3f;
                    Body.transform.localScale = bodyScale * Mathf.Lerp(1.15f, 0.1f, eased);
                    Body.enabled = catchAnimation > 0f;
                }
                respawnTime -= deltaTime;
                if (respawnTime <= 0f)
                {
                    Respawn();
                }
                return;
            }
            if (!attracted)
            {
                float decayTime = Mathf.Max(0f, deltaTime - graceRemaining);
                graceRemaining = Mathf.Max(0f, graceRemaining - deltaTime);
                progress = Mathf.Max(0f, progress - decayTime * 0.4f);
                Vector3 position = transform.position;
                position.x += heading * Species.SwimSpeed * deltaTime;
                position.y += Mathf.Sin(Time.time * 1.3f + phase) * deltaTime * 0.13f;
                if (position.x < bounds.xMin || position.x > bounds.xMax)
                {
                    heading *= -1f;
                    position.x = Mathf.Clamp(position.x, bounds.xMin, bounds.xMax);
                }
                position.y = Mathf.Clamp(position.y, bounds.yMin, bounds.yMax);
                transform.position = position;
            }
            attracted = false;
            Body.flipX = heading < 0f;
            Body.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 3f + phase) * 4f);
            ProgressTrack.gameObject.SetActive(progress > 0.01f);
            ProgressBar.localScale = new Vector3(Mathf.Clamp01(progress), 1f, 1f);
        }

        public bool Attract(Vector3 hook, float deltaTime, float catchSpeed)
        {
            if (!Available || Claimed)
            {
                return false;
            }
            Claimed = true;
            attracted = true;
            graceRemaining = GraceSeconds;
            heading = hook.x >= transform.position.x ? 1f : -1f;
            transform.position = Vector3.MoveTowards(transform.position, hook, deltaTime * (Species.SwimSpeed + 1.3f));
            progress = Mathf.Min(1f, progress + deltaTime * catchSpeed / Species.CatchSeconds);
            return progress >= 1f;
        }

        public void Caught()
        {
            Caught(transform.position + Vector3.up * 0.6f);
        }

        public void Caught(Vector3 hook)
        {
            Available = false;
            catchOrigin = transform.position;
            catchDestination = hook;
            catchAnimation = 0.22f;
            respawnTime = Random.Range(3f, 6f) * Mathf.Clamp(RespawnDelayMultiplier, 0.2f, 1f);
            progress = 0f;
            ProgressTrack.gameObject.SetActive(false);
        }

        private void Respawn()
        {
            Available = true;
            Body.enabled = true;
            Body.transform.localScale = bodyScale;
            catchAnimation = 0f;
            graceRemaining = 0f;
            attracted = false;
            Claimed = false;
            float minimumY = Mathf.Max(bounds.yMin, FishingWorldView.Waterline - Species.MaximumDepth);
            float maximumY = Mathf.Min(bounds.yMax, FishingWorldView.Waterline - Species.MinimumDepth);
            transform.position = new Vector3(Random.Range(bounds.xMin, bounds.xMax), Random.Range(minimumY, maximumY), 0f);
            heading = Random.value > 0.5f ? 1f : -1f;
            progress = 0f;
            ProgressTrack.gameObject.SetActive(false);
        }

        public void Restock()
        {
            Respawn();
        }
    }
}
