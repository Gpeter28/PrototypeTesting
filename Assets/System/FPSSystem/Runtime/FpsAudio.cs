using UnityEngine;

namespace Peter28.System.FPSSystem
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class FpsAudio : MonoBehaviour
    {
        private AudioSource source;
        private AudioClip shot;
        private AudioClip hit;
        private AudioClip reload;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            shot = CreateTone("Rifle", 0.13f, 110f, 0.75f);
            hit = CreateTone("Hit confirmation", 0.06f, 1250f, 0.12f);
            reload = CreateTone("Magazine click", 0.09f, 320f, 0.35f);
        }

        private AudioClip CreateTone(string clipName, float duration, float frequency, float noiseMix)
        {
            const int sampleRate = 22050;
            float[] samples = new float[Mathf.CeilToInt(duration * sampleRate)];
            global::System.Random random = new global::System.Random(42);
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / sampleRate;
                float envelope = Mathf.Exp(-t * 45f) * Mathf.Min(t * 1500f, 1f);
                float noise = (float)random.NextDouble() * 2f - 1f;
                samples[i] = (Mathf.Sin(t * frequency * Mathf.PI * 2f) * (1f - noiseMix) + noise * noiseMix) * envelope;
            }
            AudioClip clip = AudioClip.Create(clipName, samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        public void PlayShot()
        {
            source.PlayOneShot(shot, 0.45f);
        }

        public void PlayHit()
        {
            source.PlayOneShot(hit, 0.3f);
        }

        public void PlayReload()
        {
            source.PlayOneShot(reload, 0.3f);
        }

        private void OnDestroy()
        {
            Destroy(shot);
            Destroy(hit);
            Destroy(reload);
        }
    }
}
