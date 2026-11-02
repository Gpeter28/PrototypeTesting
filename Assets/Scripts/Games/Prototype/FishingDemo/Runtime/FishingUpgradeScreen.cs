using Peter28.System.UpgradeTreeSystem;
using UnityEngine;
using UnityEngine.UIElements;

namespace Peter28.Games.Prototype.FishingDemo
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class FishingUpgradeScreen : MonoBehaviour
    {
        public StyleSheet Styles;
        private FishingGame game;
        private VisualElement root;
        private UpgradeGraphCanvas graph;
        private Label wallet;
        private Label chapter;
        private Label title;
        private Label description;
        private Label level;
        private Label effects;
        private Label requirements;
        private Label feedback;
        private Button purchase;
        private string selectedId;
        private string purchaseMessage = "";
        private float refreshAt;

        public bool IsOpen { get; private set; }
        public UpgradeGraphCanvas Graph { get; private set; }

        private void Awake()
        {
            root = GetComponent<UIDocument>().rootVisualElement;
            root.styleSheets.Add(Styles);
            root.AddToClassList("tree-screen");
            root.AddToClassList("tree-hidden");
            VisualElement header = new VisualElement();
            header.AddToClassList("tree-header");
            VisualElement heading = new VisualElement();
            heading.AddToClassList("tree-heading");
            AddLabel(heading, "钓手成长图", "tree-title");
            chapter = AddLabel(heading, "从一枚鱼钩开始，把收获变成下一次的可能。", "tree-muted");
            header.Add(heading);
            wallet = AddLabel(header, "0 金币", "tree-wallet");
            AddButton(header, "返回码头  [Esc]", Close, "tree-button");
            root.Add(header);
            VisualElement body = new VisualElement();
            body.AddToClassList("tree-body");
            graph = new UpgradeGraphCanvas();
            Graph = graph;
            graph.Selected = id =>
            {
                selectedId = id;
                purchaseMessage = "";
                Refresh();
            };
            body.Add(graph);
            ScrollView detail = new ScrollView();
            detail.AddToClassList("tree-detail");
            AddLabel(detail, "UPGRADE  /  装备节点", "tree-section-label");
            title = AddLabel(detail, "选择节点", "tree-detail-title");
            level = AddLabel(detail, "", "tree-muted");
            description = AddLabel(detail, "", "tree-description");
            AddLabel(detail, "升级效果 / 每级", "tree-section-label");
            effects = AddLabel(detail, "", "tree-effects");
            AddLabel(detail, "解锁条件", "tree-section-label");
            requirements = AddLabel(detail, "", "tree-conditions");
            purchase = AddButton(detail, "升级", Buy, "tree-button");
            purchase.AddToClassList("tree-purchase");
            feedback = AddLabel(detail, "", "tree-muted");
            body.Add(detail);
            root.Add(body);
            VisualElement footer = new VisualElement();
            footer.AddToClassList("tree-footer");
            AddLabel(footer, "点击查看节点  ·  拖动空白处平移  ·  滚轮缩放        金色：已拥有 / 可解锁    灰色：条件未满足", "tree-muted");
            AddButton(footer, "查看全图", graph.FrameAll, "tree-button");
            root.Add(footer);
        }

        public void Open(FishingGame owner)
        {
            if (owner.Session.Phase != FishingPhase.Harbor && owner.Session.Phase != FishingPhase.Results)
            {
                owner.Hud.Notify("收竿后可在码头升级装备");
                return;
            }
            game = owner;
            if (game.Session.Upgrades == null)
            {
                return;
            }
            IsOpen = true;
            purchaseMessage = "";
            root.RemoveFromClassList("tree-hidden");
            game.Hud.GetComponent<Canvas>().enabled = false;
            graph.Rules = game.Session.Upgrades;
            graph.Bind(game.Balance.UpgradeTree, true);
            graph.SelectNode(game.Balance.UpgradeTree.Find(selectedId) != null ? selectedId : game.Balance.UpgradeTree.RootId);
            graph.schedule.Execute(graph.FrameAll);
            Refresh();
        }

        public void Close()
        {
            IsOpen = false;
            if (root != null)
            {
                root.AddToClassList("tree-hidden");
            }
            if (game != null)
            {
                game.Hud.GetComponent<Canvas>().enabled = true;
            }
        }

        private void Update()
        {
            if (IsOpen && Time.unscaledTime >= refreshAt)
            {
                Refresh();
                refreshAt = Time.unscaledTime + 0.15f;
            }
        }

        private void Refresh()
        {
            if (game == null)
            {
                return;
            }
            UpgradeTreeRules rules = game.Session.Upgrades;
            UpgradeNode node = rules.Tree.Find(selectedId);
            wallet.text = game.Progress.Coins.ToString("N0") + " 金币";
            chapter.text = "剧情第 " + rules.State.StoryChapter + " 章  ·  已完成 " + game.Progress.CompletedTrips + " 轮钓鱼";
            graph.RefreshStates();
            if (node == null)
            {
                return;
            }
            title.text = node.Title;
            level.text = node.StartsUnlocked ? "初始能力 · 已拥有" : "等级 " + rules.Level(node) + " / " + node.MaxLevel;
            description.text = node.Description;
            global::System.Text.StringBuilder bonus = new global::System.Text.StringBuilder();
            if (node.Effects != null)
            {
                foreach (UpgradeEffect effect in node.Effects)
                {
                    if (effect != null)
                    {
                        bonus.AppendLine(DescribeEffect(effect));
                    }
                }
            }
            effects.text = bonus.Length > 0 ? bonus.ToString() : "开启后续成长路线";
            requirements.text = rules.DescribeRequirements(node);
            bool canBuy = rules.CanBuy(node.Id, game.Progress.Coins, out string reason);
            purchase.SetEnabled(canBuy);
            purchase.text = rules.Level(node) >= node.MaxLevel ? "已拥有 · 满级" : "升级  ·  " + node.Price(rules.Level(node)).ToString("N0") + " 金币";
            purchase.tooltip = reason;
            feedback.text = canBuy ? purchaseMessage : reason;
        }

        private void Buy()
        {
            if (game.BuyUpgradeNode(selectedId))
            {
                purchaseMessage = "升级成功，新的能力已经生效。";
            }
            Refresh();
        }

        public static string DescribeEffect(UpgradeEffect effect)
        {
            switch (effect.Stat)
            {
                case "efficiency":
                    return "咬钩耗能 ×" + Mathf.Pow(0.88f, effect.Amount).ToString("0.00");
                case "speed":
                    return "钓鱼速度 +" + (effect.Amount * 22f).ToString("0.#") + "%";
                case "radius":
                    return "诱鱼半径 +" + (effect.Amount * 0.3f).ToString("0.#") + " 米";
                case "helpers":
                    return "自动钓手 +" + effect.Amount.ToString("0") + " 人（最多 3 人）";
                case "energy":
                    return "每份鱼饵能量 +" + effect.Amount.ToString("0.#");
                case "bait":
                    return "每轮备用鱼饵 +" + effect.Amount.ToString("0");
                default:
                    return effect.Stat + " +" + effect.Amount.ToString("0.##");
            }
        }

        private static Label AddLabel(VisualElement parent, string text, string style)
        {
            Label label = new Label(text);
            label.AddToClassList(style);
            parent.Add(label);
            return label;
        }

        private static Button AddButton(VisualElement parent, string text, global::System.Action action, string style)
        {
            Button button = new Button(action)
            {
                text = text
            };
            button.AddToClassList(style);
            parent.Add(button);
            return button;
        }
    }
}
