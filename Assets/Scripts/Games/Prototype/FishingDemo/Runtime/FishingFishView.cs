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

        public bool Claimed { get; set; }
        public bool Available { get; private set; } = true;

        public void Initialize(FishSpecies species, int index, Rect swimBounds)
        {
            Species = species;
            SpeciesIndex = index;
            bounds = swimBounds;
            phase = Random.value * 6.28f;
            Respawn();
        }

        public void Swim(float deltaTime)
        {
            Claimed = false;
            if (!Available)
            {
                respawnTime -= deltaTime;
                if (respawnTime <= 0f)
                {
                    Respawn();
                }
                return;
            }
            if (!attracted)
            {
                progress = Mathf.Max(0f, progress - deltaTime * 0.65f);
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
            heading = hook.x >= transform.position.x ? 1f : -1f;
            transform.position = Vector3.MoveTowards(transform.position, hook, deltaTime * (Species.SwimSpeed + 1.3f));
            progress = Mathf.Min(1f, progress + deltaTime * catchSpeed / Species.CatchSeconds);
            return progress >= 1f;
        }

        public void Caught()
        {
            Available = false;
            respawnTime = Random.Range(3f, 6f);
            progress = 0f;
            Body.enabled = false;
            ProgressTrack.gameObject.SetActive(false);
        }

        private void Respawn()
        {
            Available = true;
            Body.enabled = true;
            float minimumY = Mathf.Max(bounds.yMin, FishingWorldView.Waterline - Species.MaximumDepth);
            float maximumY = Mathf.Min(bounds.yMax, FishingWorldView.Waterline - Species.MinimumDepth);
            transform.position = new Vector3(Random.Range(bounds.xMin, bounds.xMax), Random.Range(minimumY, maximumY), 0f);
            heading = Random.value > 0.5f ? 1f : -1f;
            progress = 0f;
        }
    }
}
