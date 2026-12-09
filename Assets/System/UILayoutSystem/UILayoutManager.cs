using global::System;
using global::System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Peter28.System.UILayoutSystem
{
    public sealed class UILayoutManager
    {
        private readonly Dictionary<string, UILayoutEntry> layouts = new Dictionary<string, UILayoutEntry>(StringComparer.Ordinal);
        private readonly List<UILayoutEntry> stack = new List<UILayoutEntry>();
        private bool refreshing;
        private bool refreshRequested;

        public event Action<string, bool> VisibilityChanged;

        public void Register(string id, GameObject target, UILayoutMode mode = UILayoutMode.Normal)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }
            Add(new UILayoutEntry(id, mode, target.transform, target.SetActive));
        }

        public void Register(string id, Canvas target, UILayoutMode mode = UILayoutMode.Normal, int? sortingOrder = null)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }
            Add(new UILayoutEntry(id, mode, target.transform, visible => target.enabled = visible));
            if (sortingOrder.HasValue)
            {
                target.overrideSorting = true;
                target.sortingOrder = sortingOrder.Value;
            }
        }

        public void Register(string id, VisualElement target, UILayoutMode mode = UILayoutMode.Normal)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }
            StyleEnum<DisplayStyle> shown = target.style.display;
            if (shown.value == DisplayStyle.None)
            {
                shown = DisplayStyle.Flex;
            }
            Add(new UILayoutEntry(id, mode, target, visible => target.style.display = visible ? shown : DisplayStyle.None));
        }

        private void Add(UILayoutEntry entry)
        {
            if (string.IsNullOrWhiteSpace(entry.Id))
            {
                throw new ArgumentException("A layout needs a nonempty ID.", nameof(entry));
            }
            layouts.Add(entry.Id, entry);
            entry.ApplyVisibility(false);
            Refresh();
        }

        public bool IsOpen(string id)
        {
            return layouts.TryGetValue(id, out UILayoutEntry entry) && entry.Open;
        }

        public bool IsVisible(string id)
        {
            return layouts.TryGetValue(id, out UILayoutEntry entry) && entry.Visible;
        }

        public void SetVisible(string id, bool visible)
        {
            if (visible)
            {
                Show(id);
            }
            else
            {
                Hide(id);
            }
        }

        public void Show(string id)
        {
            UILayoutEntry entry = layouts[id];
            if (entry.Open)
            {
                return;
            }
            entry.Open = true;
            switch (entry.Mode)
            {
                case UILayoutMode.StackOverlay:
                case UILayoutMode.StackCover:
                    stack.Add(entry);
                    entry.RaiseWithinStack(stack);
                    break;
                case UILayoutMode.Interrupt:
                    ClearStack();
                    break;
            }
            Refresh();
        }

        public void Replace(string id)
        {
            UILayoutEntry entry = layouts[id];
            if (entry.Mode != UILayoutMode.StackCover && entry.Mode != UILayoutMode.StackOverlay)
            {
                throw new InvalidOperationException("Only a stack layout can replace the navigation root.");
            }
            if (stack.Count == 1 && stack[0] == entry)
            {
                return;
            }
            ClearStack();
            Show(id);
        }

        private void ClearStack()
        {
            foreach (UILayoutEntry entry in stack)
            {
                entry.Open = false;
            }
            stack.Clear();
        }

        public void Hide(string id)
        {
            UILayoutEntry entry = layouts[id];
            if (entry.Open)
            {
                entry.Open = false;
                stack.Remove(entry);
                Refresh();
            }
        }

        public bool CloseTop()
        {
            if (stack.Count == 0)
            {
                return false;
            }
            Hide(stack[stack.Count - 1].Id);
            return true;
        }

        public void Unregister(string id)
        {
            if (!layouts.TryGetValue(id, out UILayoutEntry entry))
            {
                return;
            }
            layouts.Remove(id);
            stack.Remove(entry);
            if (entry.Visible)
            {
                entry.ApplyVisibility(false);
                VisibilityChanged?.Invoke(id, false);
            }
            Refresh();
        }

        private void Refresh()
        {
            refreshRequested = true;
            if (refreshing)
            {
                return;
            }
            refreshing = true;
            try
            {
                // SetActive can run gameplay callbacks that open, close or register another layout.
                while (refreshRequested)
                {
                    refreshRequested = false;
                    foreach (UILayoutEntry entry in layouts.Values)
                    {
                        entry.DesiredVisibility = entry.Open;
                    }
                    bool covered = false;
                    for (int i = stack.Count - 1; i >= 0; i--)
                    {
                        UILayoutEntry entry = stack[i];
                        entry.DesiredVisibility = !covered;
                        if (entry.Mode == UILayoutMode.StackCover)
                        {
                            covered = true;
                        }
                    }
                    ApplyChanges(false);
                    if (!refreshRequested)
                    {
                        ApplyChanges(true);
                    }
                }
            }
            finally
            {
                refreshing = false;
            }
        }

        private void ApplyChanges(bool visible)
        {
            foreach (UILayoutEntry entry in layouts.Values)
            {
                if (entry.Visible == visible || entry.DesiredVisibility != visible)
                {
                    continue;
                }
                entry.Visible = visible;
                entry.ApplyVisibility(visible);
                VisibilityChanged?.Invoke(entry.Id, visible);
                if (refreshRequested)
                {
                    return;
                }
            }
        }
    }
}
