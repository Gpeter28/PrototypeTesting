using UnityEngine;

namespace Peter28.System.OrbitRogue
{
    public sealed class OrbitEffect : MonoBehaviour
    {
        public float Duration = 0.3f;
        private float elapsed;
        private LineRenderer line;

        private void Awake()
        {
            line = GetComponent<LineRenderer>();
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            line.widthMultiplier = Mathf.Lerp(0.1f, 0.01f, elapsed / Duration);
            if (elapsed >= Duration)
            {
                Destroy(gameObject);
            }
        }
    }
}
