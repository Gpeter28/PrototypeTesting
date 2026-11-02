using global::System;
using global::System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Peter28.System.DialogueSystem
{
    public sealed class DialogueView : MonoBehaviour, IDialogueView
    {
        public CanvasGroup Visibility;
        public TMP_Text Speaker;
        public TMP_Text Subtitle;
        public TMP_Text Hint;
        public UnityEngine.UI.Button ContinueButton;
        public UnityEngine.UI.ScrollRect ChoicesScroll;
        public UnityEngine.UI.Button ChoiceTemplate;
        private readonly List<UnityEngine.UI.Button> buttons = new List<UnityEngine.UI.Button>();

        private void Awake()
        {
            Hide();
        }

        public void ShowNode(DialogueNode node, Action<int> choose, Action advance)
        {
            Hide();
            Visibility.alpha = 1f;
            Visibility.blocksRaycasts = true;
            Speaker.text = node.Speaker;
            Subtitle.text = node.Text;
            bool hasChoices = node.Choices.Count > 0;
            ChoicesScroll.gameObject.SetActive(hasChoices);
            ContinueButton.gameObject.SetActive(!hasChoices);
            ContinueButton.onClick.RemoveAllListeners();
            ContinueButton.onClick.AddListener(() =>
            {
                advance();
            });
            for (int i = 0; i < node.Choices.Count; i++)
            {
                int index = i;
                UnityEngine.UI.Button button = Instantiate(ChoiceTemplate, ChoicesScroll.content);
                button.gameObject.SetActive(true);
                TMP_Text label = button.GetComponentInChildren<TMP_Text>();
                label.text = node.Choices[i].Text;
                button.onClick.AddListener(() =>
                {
                    choose(index);
                });
                buttons.Add(button);
            }
            Canvas.ForceUpdateCanvases();
            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(ChoicesScroll.content);
            ChoicesScroll.verticalNormalizedPosition = 1f;
            SetSelectedChoice(0);
        }

        public void SetReady(bool ready)
        {
            Visibility.interactable = ready;
            Hint.text = ready ? "↑ ↓ 选择    Enter / Space 确认    鼠标滚轮翻阅" : "演出中…";
        }

        public void SetSelectedChoice(int index)
        {
            for (int i = 0; i < buttons.Count; i++)
            {
                buttons[i].image.color = i == index ? new Color(0.22f, 0.48f, 0.53f, 1f) : new Color(0.08f, 0.13f, 0.19f, 0.96f);
            }
            if (index < 0 || index >= buttons.Count)
            {
                return;
            }
            Canvas.ForceUpdateCanvases();
            RectTransform viewport = ChoicesScroll.viewport;
            Bounds bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(viewport, buttons[index].transform);
            float offset = 0f;
            if (bounds.min.y < viewport.rect.yMin)
            {
                offset = viewport.rect.yMin - bounds.min.y;
            }
            else if (bounds.max.y > viewport.rect.yMax)
            {
                offset = viewport.rect.yMax - bounds.max.y;
            }
            ChoicesScroll.StopMovement();
            Vector2 position = ChoicesScroll.content.anchoredPosition;
            position.y += offset;
            position.y = Mathf.Clamp(position.y, 0f, Mathf.Max(0f, ChoicesScroll.content.rect.height - viewport.rect.height));
            ChoicesScroll.content.anchoredPosition = position;
        }

        public void Hide()
        {
            if (Visibility != null)
            {
                Visibility.alpha = 0f;
                Visibility.interactable = false;
                Visibility.blocksRaycasts = false;
            }
            foreach (UnityEngine.UI.Button button in buttons)
            {
                button.gameObject.SetActive(false);
                Destroy(button.gameObject);
            }
            buttons.Clear();
            if (ChoiceTemplate != null)
            {
                ChoiceTemplate.gameObject.SetActive(false);
            }
        }
    }
}
