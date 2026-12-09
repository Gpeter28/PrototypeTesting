using global::System;
using global::System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Peter28.System.UILayoutSystem
{
    internal sealed class UILayoutEntry
    {
        public string Id { get; }
        public UILayoutMode Mode { get; }
        public Action<bool> ApplyVisibility { get; }
        private readonly object target;
        public bool Open { get; set; }
        public bool Visible { get; set; }
        public bool DesiredVisibility { get; set; }

        public UILayoutEntry(string id, UILayoutMode mode, object target, Action<bool> applyVisibility)
        {
            Id = id;
            Mode = mode;
            this.target = target;
            ApplyVisibility = applyVisibility;
        }

        public void RaiseWithinStack(List<UILayoutEntry> stack)
        {
            // Leave unrelated HUD and tutorial overlays above the navigation group.
            if (target is Transform page && page.parent != null)
            {
                int highest = page.GetSiblingIndex();
                foreach (UILayoutEntry entry in stack)
                {
                    if (entry.target is Transform sibling && sibling.parent == page.parent)
                    {
                        highest = Mathf.Max(highest, sibling.GetSiblingIndex());
                    }
                }
                if (highest > page.GetSiblingIndex())
                {
                    page.SetSiblingIndex(highest);
                }
            }
            else if (target is VisualElement element && element.parent != null)
            {
                VisualElement top = element;
                foreach (UILayoutEntry entry in stack)
                {
                    if (entry.target is VisualElement sibling && sibling.parent == element.parent
                        && element.parent.hierarchy.IndexOf(sibling) > element.parent.hierarchy.IndexOf(top))
                    {
                        top = sibling;
                    }
                }
                if (top != element)
                {
                    element.PlaceInFront(top);
                }
            }
        }
    }
}
