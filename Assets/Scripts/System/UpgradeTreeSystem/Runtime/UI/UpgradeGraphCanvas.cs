using global::System;
using global::System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Peter28.System.UpgradeTreeSystem
{
    public sealed class UpgradeGraphCanvas : VisualElement
    {
        private readonly Dictionary<string, VisualElement> views = new Dictionary<string, VisualElement>();
        private bool framed;
        public UpgradeTreeAsset Tree { get; private set; }
        public UpgradeTreeRules Rules { get; set; }
        public bool Editable { get; set; }
        public string SelectedId { get; private set; }
        public string ConnectionSourceId { get; set; }
        public float Zoom { get; private set; } = 1f;
        public Vector2 Pan { get; private set; }
        public Action<string> Selected;
        public Action<string> BeforeMove;
        public Action<string> AfterMove;
        public Action<string, Vector2> PositionEdited;
        public Action<string, string> ConnectionRequested;

        public UpgradeGraphCanvas()
        {
            AddToClassList("upgrade-graph");
            focusable = true;
            generateVisualContent += Draw;
            this.AddManipulator(new UpgradeGraphManipulator(this));
            RegisterCallback<GeometryChangedEvent>(evt =>
            {
                if (!framed && Tree != null && contentRect.width > 10f)
                {
                    FrameAll();
                }
                else
                {
                    PositionNodes();
                }
            });
        }

        public void Bind(UpgradeTreeAsset tree, bool resetView = false)
        {
            Tree = tree;
            Clear();
            views.Clear();
            if (tree == null || tree.Nodes == null)
            {
                return;
            }
            foreach (UpgradeNode node in tree.Nodes)
            {
                if (node == null || string.IsNullOrEmpty(node.Id) || views.ContainsKey(node.Id))
                {
                    continue;
                }
                VisualElement view = new VisualElement();
                view.AddToClassList("upgrade-node");
                view.usageHints = UsageHints.DynamicTransform;
                VisualElement ring = new VisualElement();
                ring.AddToClassList("upgrade-node-ring");
                if (node.Icon != null)
                {
                    Image icon = new Image
                    {
                        sprite = node.Icon
                    };
                    icon.AddToClassList("upgrade-node-icon");
                    ring.Add(icon);
                }
                else
                {
                    Label icon = new Label(node.Symbol);
                    icon.AddToClassList("upgrade-node-icon");
                    ring.Add(icon);
                }
                view.Add(ring);
                Label title = new Label(node.Title);
                title.AddToClassList("upgrade-node-title");
                view.Add(title);
                Label status = new Label
                {
                    name = "status"
                };
                status.AddToClassList("upgrade-node-status");
                view.Add(status);
                view.tooltip = node.Title + "\n" + node.Description;
                Add(view);
                views.Add(node.Id, view);
            }
            if (resetView)
            {
                framed = false;
                FrameAll();
            }
            RefreshStates();
            PositionNodes();
        }

        public void SelectNode(string id)
        {
            if (!string.IsNullOrEmpty(ConnectionSourceId) && id != ConnectionSourceId)
            {
                ConnectionRequested?.Invoke(ConnectionSourceId, id);
                ConnectionSourceId = null;
            }
            SelectedId = id;
            RefreshStates();
            Selected?.Invoke(id);
        }

        public void RefreshStates()
        {
            if (Tree == null || Tree.Nodes == null)
            {
                return;
            }
            foreach (UpgradeNode node in Tree.Nodes)
            {
                if (node == null || string.IsNullOrEmpty(node.Id) || !views.TryGetValue(node.Id, out VisualElement view))
                {
                    continue;
                }
                int level = Rules != null ? Rules.Level(node) : node.StartsUnlocked ? node.MaxLevel : 0;
                bool available = Rules == null || Rules.RequirementsMet(node);
                view.EnableInClassList("owned", level >= node.MaxLevel);
                view.EnableInClassList("available", available && level < node.MaxLevel);
                view.EnableInClassList("selected", SelectedId == node.Id);
                string status = Editable ? node.Cost + " 金币 · " + node.MaxLevel + " 级" : level + " / " + node.MaxLevel;
                if (!Editable && level < node.MaxLevel)
                {
                    status += available ? "  ·  " + node.Price(level) + " 金币" : "  ·  未解锁";
                }
                if (node.StartsUnlocked)
                {
                    status = "起点 · 已拥有";
                }
                view.Q<Label>("status").text = status;
            }
            MarkDirtyRepaint();
        }

        public Vector2 GraphToLocal(Vector2 position)
        {
            return contentRect.center + Pan + position * Zoom;
        }

        public Vector2 LocalToGraph(Vector2 position)
        {
            return (position - contentRect.center - Pan) / Zoom;
        }

        public UpgradeNode HitNode(Vector2 local)
        {
            if (Tree == null || Tree.Nodes == null)
            {
                return null;
            }
            Vector2 point = LocalToGraph(local);
            for (int i = Tree.Nodes.Count - 1; i >= 0; i--)
            {
                UpgradeNode node = Tree.Nodes[i];
                if (node != null && new Rect(node.Position + new Vector2(-72f, -34f), new Vector2(144f, 114f)).Contains(point))
                {
                    return node;
                }
            }
            return null;
        }

        public void MoveNode(UpgradeNode node, Vector2 position)
        {
            if (PositionEdited != null)
            {
                PositionEdited(node.Id, position);
            }
            else
            {
                node.Position = position;
            }
            PositionNodes();
        }

        public void PanBy(Vector2 delta)
        {
            Pan += delta;
            PositionNodes();
        }

        public void ZoomAt(Vector2 local, float multiplier)
        {
            Vector2 graphPoint = LocalToGraph(local);
            Zoom = Mathf.Clamp(Zoom * multiplier, 0.3f, 1.8f);
            Pan = local - contentRect.center - graphPoint * Zoom;
            PositionNodes();
        }

        public void FrameAll()
        {
            if (Tree == null || Tree.Nodes == null || Tree.Nodes.Count == 0 || !(contentRect.width > 10f && contentRect.height > 10f))
            {
                return;
            }
            Vector2 minimum = Vector2.zero;
            Vector2 maximum = Vector2.zero;
            foreach (UpgradeNode node in Tree.Nodes)
            {
                if (node != null)
                {
                    minimum = Vector2.Min(minimum, node.Position + new Vector2(-96f, -64f));
                    maximum = Vector2.Max(maximum, node.Position + new Vector2(96f, 110f));
                }
            }
            Vector2 size = maximum - minimum;
            Zoom = Mathf.Clamp(Mathf.Min((contentRect.width - 36f) / Mathf.Max(1f, size.x), (contentRect.height - 30f) / Mathf.Max(1f, size.y)), 0.3f, 1.15f);
            Pan = -(maximum + minimum) * 0.5f * Zoom;
            framed = true;
            PositionNodes();
        }

        private void PositionNodes()
        {
            if (Tree != null && Tree.Nodes != null)
            {
                foreach (UpgradeNode node in Tree.Nodes)
                {
                    if (node != null && !string.IsNullOrEmpty(node.Id) && views.TryGetValue(node.Id, out VisualElement view))
                    {
                        Vector2 local = GraphToLocal(node.Position);
                        view.style.translate = new Translate(local.x, local.y);
                        view.style.scale = new Scale(new Vector3(Zoom, Zoom, 1f));
                        view.style.transformOrigin = new TransformOrigin(72f, 32f, 0f);
                    }
                }
            }
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            Painter2D painter = context.painter2D;
            painter.lineWidth = 1f;
            painter.strokeColor = new Color(0.23f, 0.38f, 0.43f, 0.14f);
            Vector2 origin = GraphToLocal(Vector2.zero);
            for (int ring = 1; ring < 5; ring++)
            {
                painter.BeginPath();
                painter.Arc(origin, ring * 180f * Zoom, Angle.Degrees(0f), Angle.Degrees(360f));
                painter.Stroke();
            }
            if (Tree == null || Tree.Nodes == null)
            {
                return;
            }
            foreach (UpgradeNode node in Tree.Nodes)
            {
                if (node == null || node.Prerequisites == null)
                {
                    continue;
                }
                foreach (UpgradePrerequisite requirement in node.Prerequisites)
                {
                    if (requirement == null)
                    {
                        continue;
                    }
                    UpgradeNode parent = Tree.Find(requirement.NodeId);
                    if (parent == null)
                    {
                        continue;
                    }
                    Vector2 start = GraphToLocal(parent.Position);
                    Vector2 end = GraphToLocal(node.Position);
                    Vector2 direction = (end - start).normalized;
                    start += direction * 34f * Zoom;
                    end -= direction * 34f * Zoom;
                    bool met = Rules != null && Rules.Level(parent) >= requirement.Level;
                    painter.lineWidth = met ? 2.3f : 1.5f;
                    painter.strokeColor = met ? new Color(0.91f, 0.74f, 0.43f, 0.85f) : new Color(0.26f, 0.39f, 0.43f, 0.85f);
                    painter.BeginPath();
                    painter.MoveTo(start);
                    painter.LineTo(end);
                    painter.Stroke();
                    Vector2 perpendicular = new Vector2(-direction.y, direction.x);
                    painter.BeginPath();
                    painter.MoveTo(end - direction * 9f + perpendicular * 4f);
                    painter.LineTo(end);
                    painter.LineTo(end - direction * 9f - perpendicular * 4f);
                    painter.Stroke();
                }
            }
        }
    }
}
