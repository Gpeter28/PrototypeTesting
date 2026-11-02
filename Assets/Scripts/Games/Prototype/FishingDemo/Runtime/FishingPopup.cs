using TMPro;
using UnityEngine;

namespace Peter28.Games.Prototype.FishingDemo
{
    public sealed class FishingPopup : MonoBehaviour
    {
        public TMP_Text Label;
        private Vector2 origin;
        private float age;

        public void Show(Vector2 position, string text)
        {
            origin = position;
            age = 0f;
            Label.text = text;
            Label.alpha = 1f;
            Label.rectTransform.anchoredPosition = origin;
            gameObject.SetActive(true);
        }

        private void Update()
        {
            age += Time.deltaTime;
            Label.rectTransform.anchoredPosition = origin + Vector2.up * age * 65f;
            Label.alpha = Mathf.Clamp01(1.4f - age);
            if (age >= 1.4f)
            {
                gameObject.SetActive(false);
            }
        }
    }
}
