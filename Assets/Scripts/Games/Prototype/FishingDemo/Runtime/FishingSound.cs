using UnityEngine;
using Peter28.System.SettingsSystem;

namespace Peter28.Games.Prototype.FishingDemo
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class FishingSound : MonoBehaviour
    {
        private AudioSource source;
        private AudioClip[] notes;
        public bool Muted { get; private set; }

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.volume = 0.14f;
            notes = new AudioClip[8];
            for (int i = 0; i < notes.Length; i++)
            {
                float frequency = 330f * Mathf.Pow(2f, i / 12f);
                float[] samples = new float[6600];
                for (int sample = 0; sample < samples.Length; sample++)
                {
                    float t = sample / 22050f;
                    samples[sample] = Mathf.Sin(t * frequency * Mathf.PI * 2f) * Mathf.Exp(-t * 18f) * Mathf.Min(1f, t * 150f);
                }
                notes[i] = AudioClip.Create("Fishing bell " + i, samples.Length, 1, 22050, false);
                notes[i].SetData(samples, 0);
            }
        }

        public void PlayCatch(int species)
        {
            source.PlayOneShot(notes[Mathf.Clamp(species, 0, 5)]);
        }

        public void PlayCast()
        {
            source.PlayOneShot(notes[0]);
        }

        public void PlayPurchase()
        {
            source.PlayOneShot(notes[7]);
        }

        public void ToggleMute()
        {
            SoundSettings.Muted = !SoundSettings.Muted;
        }

        private void OnEnable()
        {
            if (!source)
            {
                source = GetComponent<AudioSource>();
            }
            SoundSettings.MuteChanged += ApplyMute;
            ApplyMute(SoundSettings.Muted);
        }

        private void OnDisable()
        {
            SoundSettings.MuteChanged -= ApplyMute;
        }

        private void ApplyMute(bool muted)
        {
            Muted = muted;
            source.mute = muted;
        }

        private void OnDestroy()
        {
            if (notes == null)
            {
                return;
            }
            for (int i = 0; i < notes.Length; i++)
            {
                Destroy(notes[i]);
            }
        }
    }
}
