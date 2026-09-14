using global::System;
using UnityEngine;
using UnityEngine.UI;

namespace Peter28.System.InventorySystem
{
    public sealed class InventoryDemoCell : MonoBehaviour
    {
        public Text Label;
        public Image Background;
        public Button Button;
        private Action<int> select;

        public int ItemId { get; private set; }

        private void Awake()
        {
            Button.onClick.AddListener(Select);
        }

        public void Bind(InventoryDemoItem item, int selectedId, Action<int> callback)
        {
            ItemId = item.Id;
            select = callback;
            Label.text = item.Name + "\n x" + item.Quantity;
            Background.color = item.Id == selectedId ? new Color(0.15f, 0.65f, 0.56f) : Color.Lerp(new Color(0.12f, 0.18f, 0.27f), new Color(0.27f, 0.24f, 0.4f), item.Id % 5 / 4f);
        }

        private void Select()
        {
            select?.Invoke(ItemId);
        }
    }
}
