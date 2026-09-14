using global::System;
using global::System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Peter28.System.InventorySystem
{
    [RequireComponent(typeof(ScrollRect))]
    public sealed class VirtualInventoryGrid : MonoBehaviour
    {
        [SerializeField] private ScrollRect scroll;
        [SerializeField] private RectTransform cellPrefab;
        [SerializeField] private int columns = 10;
        [SerializeField] private Vector2 cellSize = new Vector2(94f, 76f);
        [SerializeField] private Vector2 spacing = new Vector2(6f, 6f);

        private readonly List<RectTransform> pool = new List<RectTransform>();
        private readonly List<int> bindings = new List<int>();
        private Action<RectTransform, int> bind;
        private Vector2 lastViewportSize;
        private int firstRow = -1;

        public int Count { get; private set; }
        public int BindCount { get; private set; }
        public int PoolCount
        {
            get
            {
                return pool.Count;
            }
        }

        public void Configure(ScrollRect target, RectTransform prefab)
        {
            scroll = target;
            cellPrefab = prefab;
        }

        private void OnEnable()
        {
            if (scroll == null)
            {
                scroll = GetComponent<ScrollRect>();
            }
            scroll.onValueChanged.AddListener(OnScroll);
        }

        private void OnDisable()
        {
            scroll.onValueChanged.RemoveListener(OnScroll);
        }

        public void SetData(int count, Action<RectTransform, int> binder)
        {
            Count = Mathf.Max(0, count);
            bind = binder;
            scroll.StopMovement();
            scroll.content.anchoredPosition = Vector2.zero;
            Rebuild();
        }

        private void LateUpdate()
        {
            if (bind != null && lastViewportSize != scroll.viewport.rect.size)
            {
                Rebuild();
            }
        }

        private void Rebuild()
        {
            lastViewportSize = scroll.viewport.rect.size;
            int rows = Mathf.CeilToInt((float)Count / columns);
            float height = Mathf.Max(0f, rows * (cellSize.y + spacing.y) - spacing.y);
            scroll.content.sizeDelta = new Vector2(0f, Mathf.Max(height, lastViewportSize.y));
            int capacity = Mathf.Min(Count, (Mathf.CeilToInt(lastViewportSize.y / (cellSize.y + spacing.y)) + 2) * columns);
            while (pool.Count < capacity)
            {
                RectTransform cell = Instantiate(cellPrefab, scroll.content);
                cell.sizeDelta = cellSize;
                pool.Add(cell);
                bindings.Add(-1);
            }
            scroll.content.anchoredPosition = new Vector2(0f, Mathf.Clamp(scroll.content.anchoredPosition.y, 0f, Mathf.Max(0f, height - lastViewportSize.y)));
            RefreshVisible(true);
        }

        public void ScrollToIndex(int index)
        {
            scroll.StopMovement();
            float y = (Mathf.Clamp(index, 0, Mathf.Max(0, Count - 1)) / columns) * (cellSize.y + spacing.y);
            scroll.content.anchoredPosition = new Vector2(0f, Mathf.Min(y, Mathf.Max(0f, scroll.content.rect.height - scroll.viewport.rect.height)));
            RefreshVisible(false);
        }

        public void RefreshVisible(bool force)
        {
            if (bind == null || pool.Count == 0)
            {
                return;
            }
            int row = Mathf.Max(0, Mathf.FloorToInt(Mathf.Max(0f, scroll.content.anchoredPosition.y) / (cellSize.y + spacing.y)) - 1);
            if (!force && row == firstRow)
            {
                return;
            }
            firstRow = row;
            int start = row * columns;
            int end = Mathf.Min(Count, start + pool.Count);
            for (int slot = 0; slot < pool.Count; slot++)
            {
                int index = start + (slot - start % pool.Count + pool.Count) % pool.Count;
                RectTransform cell = pool[slot];
                bool active = index < end;
                if (cell.gameObject.activeSelf != active)
                {
                    cell.gameObject.SetActive(active);
                }
                if (!active)
                {
                    bindings[slot] = -1;
                    continue;
                }
                if (force || bindings[slot] != index)
                {
                    cell.anchoredPosition = new Vector2((index % columns) * (cellSize.x + spacing.x), -(index / columns) * (cellSize.y + spacing.y));
                    bindings[slot] = index;
                    bind(cell, index);
                    BindCount++;
                }
            }
        }

        private void OnScroll(Vector2 position)
        {
            RefreshVisible(false);
        }
    }
}
