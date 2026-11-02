using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Peter28.Games.Prototype.SwarmDemo
{
    public sealed class UpgradeCardView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text description;
        [SerializeField] private TMP_Text rank;
        [SerializeField] private Image icon;
        [SerializeField] private Image accent;
        private DemoGame game;
        private int index;

        public void Initialize(DemoGame owner, int slot)
        {
            game = owner;
            index = slot;
            button.onClick.AddListener(Choose);
        }

        public void Display(UpgradeDefinition definition)
        {
            title.text = $"0{index + 1}  /  {definition.displayName}";
            description.text = definition.GetDescription();
            rank.text = definition.supportPrefab ? $"已部署 {game.Rank(definition.kind)} → {game.Rank(definition.kind) + 1} / {definition.maxRank}"
                : definition.repeatable ? "立即生效" : $"强化等级  {game.Rank(definition.kind)} → {game.Rank(definition.kind) + 1}";
            icon.sprite = definition.icon;
            icon.enabled = definition.icon;
            icon.color = definition.accent;
            accent.color = definition.accent;
        }

        private void Choose()
        {
            game.Choose(index);
        }
    }
}
