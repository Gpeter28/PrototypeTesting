using TMPro;
using UnityEngine;

namespace Peter28.Games.Prototype.FishingDemo
{
    public sealed class FishingPopup : MonoBehaviour
    {
        public TMP_Text Label;
        private Vector2 origin;
        private float age;
        private Vector3 baseline;
        private bool initialized;

        public void Show(Vector2 position, string text)
        {
            if (!initialized)
            {
                baseline = transform.localScale;
                initialized = true;
            }
            origin = position;
            age = 0f;
            Label.text = text;
            Label.alpha = 1f;
            transform.localScale = baseline;
            Label.rectTransform.anchoredPosition = origin;
            gameObject.SetActive(true);
        }

        private void Update()
        {
            age += Time.unscaledDeltaTime;
            transform.localScale = baseline * (1f + Mathf.Sin(Mathf.Clamp01(age / 0.2f) * Mathf.PI) * 0.22f);
            Label.rectTransform.anchoredPosition = origin + Vector2.up * age * 65f;
            Label.alpha = Mathf.Clamp01((1f - age) / 0.45f);
            if (age >= 1f)
            {
                gameObject.SetActive(false);
            }
        }
    }
}
