using global::System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Peter28.System.InventorySystem
{
    public sealed class InventoryScrollDemo : MonoBehaviour
    {
        public VirtualInventoryGrid Grid;
        public Text Status;
        public Button ModeButton;
        public Button PreviousButton;
        public Button NextButton;
        public Button EndButton;
        public Button ReverseButton;
        public Button EmptyButton;
        public Button ResetButton;
        private readonly List<InventoryDemoItem> items = new List<InventoryDemoItem>();
        private bool paged;
        private int page;
        private int selectedId = -1;
        private int lastBindCount = -1;

        public void Start()
        {
            ModeButton.onClick.AddListener(ToggleMode);
            PreviousButton.onClick.AddListener(Previous);
            NextButton.onClick.AddListener(Next);
            EndButton.onClick.AddListener(End);
            ReverseButton.onClick.AddListener(Reverse);
            EmptyButton.onClick.AddListener(Empty);
            ResetButton.onClick.AddListener(ResetItems);
            ResetItems();
        }

        private void Update()
        {
            if (lastBindCount != Grid.BindCount)
            {
                UpdateStatus();
            }
        }

        public void ResetItems()
        {
            items.Clear();
            for (int i = 1; i <= 1000; i++)
            {
                items.Add(new InventoryDemoItem(i));
            }
            page = 0;
            selectedId = -1;
            Reload();
        }

        public void ToggleMode()
        {
            paged = !paged;
            page = 0;
            Reload();
        }

        public void Previous()
        {
            page = Mathf.Max(0, page - 1);
            Navigate();
        }

        public void Next()
        {
            page = Mathf.Min(Mathf.Max(0, (items.Count - 1) / 50), page + 1);
            Navigate();
        }

        public void End()
        {
            page = Mathf.Max(0, (items.Count - 1) / 50);
            Navigate();
        }

        private void Navigate()
        {
            if (paged)
            {
                Reload();
            }
            else
            {
                Grid.ScrollToIndex(page * 50);
                UpdateStatus();
            }
        }

        public void Reverse()
        {
            items.Reverse();
            Reload();
        }

        public void Empty()
        {
            items.Clear();
            page = 0;
            selectedId = -1;
            Reload();
        }

        private void Reload()
        {
            int count = paged ? Mathf.Min(50, Mathf.Max(0, items.Count - page * 50)) : items.Count;
            Grid.SetData(count, Bind);
            UpdateStatus();
        }

        private void Bind(RectTransform cell, int index)
        {
            int dataIndex = index + (paged ? page * 50 : 0);
            cell.GetComponent<InventoryDemoCell>().Bind(items[dataIndex], selectedId, Select);
        }

        private void Select(int id)
        {
            selectedId = id;
            Grid.RefreshVisible(true);
            UpdateStatus();
        }

        private void UpdateStatus()
        {
            lastBindCount = Grid.BindCount;
            Status.text = (paged ? "PAGED / 50 items per page" : "CONTINUOUS / 50 visible + buffer") +
                "\nData: " + items.Count + "    Pool: " + Grid.PoolCount + "    Binds: " + Grid.BindCount +
                "    Navigation page: " + (items.Count == 0 ? 0 : page + 1) + "/" + Mathf.CeilToInt(items.Count / 50f) +
                "    Selected ID: " + selectedId;
        }
    }
}
