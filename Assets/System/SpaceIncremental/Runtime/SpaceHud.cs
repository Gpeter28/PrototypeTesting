using global::System.Collections.Generic;
using Peter28.System.EventSystem;
using Peter28.System.UpgradeTreeSystem;
using UnityEngine;
using UnityEngine.UIElements;

namespace Peter28.System.SpaceIncremental
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class SpaceHud : MonoBehaviour
    {
        public SpaceGame Game;
        private UIDocument document;
        private VisualElement root;
        private VisualElement hero;
        private Label bank;
        private Label heading;
        private Label description;
        private Label telemetry;
        private Label notice;
        private Label status;
        private Label expedition;
        private ProgressBar fuel;
        private ProgressBar hull;
        private ProgressBar cargo;
        private Button launch;
        private Button returnButton;
        private EventSubscription subscription;
        private readonly List<Button> upgradeButtons = new List<Button>();
        private readonly List<UpgradeNode> nodes = new List<UpgradeNode>();
        private float nextRefresh;
        private bool dirty = true;

        private void Awake()
        {
            document = GetComponent<UIDocument>();
        }

        private void OnEnable()
        {
            if (Game != null && Game.Session != null)
            {
                RefreshBinding();
            }
        }

        private void Bind(VisualElement currentRoot)
        {
            root = currentRoot;
            bank = root.Q<Label>("bank");
            heading = root.Q<Label>("heading");
            description = root.Q<Label>("description");
            telemetry = root.Q<Label>("telemetry");
            notice = root.Q<Label>("notice");
            status = root.Q<Label>("status");
            expedition = root.Q<Label>("expedition");
            hero = root.Q<VisualElement>("hero");
            fuel = root.Q<ProgressBar>("fuel");
            hull = root.Q<ProgressBar>("hull");
            cargo = root.Q<ProgressBar>("cargo");
            launch = root.Q<Button>("launch");
            returnButton = root.Q<Button>("return");
            launch.clicked += OnLaunch;
            returnButton.clicked += OnReturn;
            if (Game.Session != null)
            {
                subscription = Game.Session.Events.Subscribe<SpaceSessionChangedEvent>(OnSessionChanged, this);
                VisualElement upgrades = root.Q<VisualElement>("upgrades");
                foreach (UpgradeNode node in Game.UpgradeTree.Nodes)
                {
                    if (node.StartsUnlocked)
                    {
                        continue;
                    }
                    string id = node.Id;
                    Button button = new Button(() =>
                    {
                        Game.Buy(id, out string reason);
                        notice.text = reason;
                        dirty = true;
                    });
                    button.AddToClassList("upgrade");
                    upgrades.Add(button);
                    nodes.Add(node);
                    upgradeButtons.Add(button);
                }
            }
            Refresh();
            dirty = false;
        }

        private void OnLaunch()
        {
            Game.Launch();
            dirty = true;
        }

        private void OnReturn()
        {
            Game.Return();
            dirty = true;
        }

        private void OnSessionChanged(SpaceSessionChangedEvent change)
        {
            dirty = true;
        }

        private void RefreshBinding()
        {
            VisualElement currentRoot = document.isActiveAndEnabled ? document.rootVisualElement : null;
            if (currentRoot != root)
            {
                Unbind();
                if (currentRoot != null && Game != null)
                {
                    Bind(currentRoot);
                }
            }
        }

        private void Update()
        {
            RefreshBinding();
            if (root == null || Time.unscaledTime < nextRefresh)
            {
                return;
            }
            if (dirty || Game.Session != null && Game.Session.Phase == SpacePhase.Flying)
            {
                Refresh();
                dirty = false;
            }
            nextRefresh = Time.unscaledTime + 0.1f;
        }

        private void Refresh()
        {
            if (Game.Session == null || !string.IsNullOrEmpty(Game.StartupError))
            {
                heading.text = "SAVE REQUIRES ATTENTION";
                description.text = Game.StartupError ?? "Initialization is pending.";
                launch.SetEnabled(false);
                returnButton.SetEnabled(false);
                return;
            }
            SpaceSession session = Game.Session;
            bool flying = session.Phase == SpacePhase.Flying;
            bool pending = session.Phase == SpacePhase.SettlementPending;
            hero.EnableInClassList("flight-hero", flying);
            heading.text = flying ? "SALVAGE IN PROGRESS" : pending ? "AWAITING SAFE RETURN" : "SALVAGE\nPROTOCOL";
            description.text = flying
                ? "自动瞄准已启动。移动规避，打捞残骸；满舱后返航升级。"
                : pending
                    ? "保存失败，本轮收益仍保留。排除错误后重试结算。"
                    : "深入敌群，带回残骸。\n把每一次出航，变成下一次的优势。";
            bank.text = session.Progress.Bank.ToString("N0") + "  CR";
            status.text = flying ? "01  /  OUTER BELT     ·     LIVE" : "ORBITAL DOCK     /     READY";
            expedition.text = "EXPEDITION " + (session.Progress.CompletedRuns + 1).ToString("00")
                + "     /     " + (flying ? session.Elapsed.ToString("0") + " s" : "OUTER BELT");
            fuel.highValue = session.MaxFuel;
            fuel.value = session.Fuel;
            fuel.title = "FUEL   " + session.Fuel.ToString("0") + " / " + session.MaxFuel.ToString("0") + " s";
            hull.highValue = session.MaxHull;
            hull.value = session.Hull;
            hull.title = "HULL   " + session.Hull.ToString("0") + " / " + session.MaxHull.ToString("0");
            cargo.highValue = session.CargoCapacity;
            cargo.value = session.Cargo;
            cargo.title = "CARGO   " + session.Cargo + " / " + session.CargoCapacity;
            launch.EnableInClassList("hidden", flying || pending);
            returnButton.EnableInClassList("hidden", !flying && !pending);
            returnButton.text = pending ? "重试结算  /  RETRY" : "返航出售  /  R";
            notice.text = session.Message;
            if (!string.IsNullOrEmpty(Game.SaveNotice) && session.Progress.CompletedRuns == 0)
            {
                notice.text += "\n" + Game.SaveNotice;
            }
            telemetry.text = "本轮打捞   " + session.CargoValue + " CR\n"
                + "上次结算   " + session.LastPayout + " CR\n"
                + "武器伤害   " + session.Damage.ToString("0") + "\n"
                + "射击间隔   " + session.FireInterval.ToString("0.00") + " s\n"
                + "自动僚机   " + session.DroneCount + "\n"
                + "本轮击毁   " + session.RunKills + "\n"
                + "敌机 / 弹体   " + Game.Combat.EnemyCount + " / " + Game.Combat.BulletCount;
            for (int i = 0; i < nodes.Count; i++)
            {
                UpgradeNode node = nodes[i];
                int rank = session.Rules.Level(node);
                bool available = session.Rules.CanBuy(node.Id, session.Progress.Bank, out string reason);
                upgradeButtons[i].SetEnabled(session.Phase == SpacePhase.Hangar && available);
                upgradeButtons[i].text = node.Title + "    " + rank + "/" + node.MaxLevel
                    + "\n" + node.Description + "    ·    "
                    + (rank >= node.MaxLevel ? "MAX" : node.Price(rank) + " CR");
                upgradeButtons[i].tooltip = reason;
            }
        }

        private void OnDisable()
        {
            Unbind();
        }

        private void Unbind()
        {
            subscription?.Dispose();
            subscription = null;
            if (launch != null)
            {
                launch.clicked -= OnLaunch;
            }
            if (returnButton != null)
            {
                returnButton.clicked -= OnReturn;
            }
            foreach (Button button in upgradeButtons)
            {
                button.RemoveFromHierarchy();
            }
            upgradeButtons.Clear();
            nodes.Clear();
            launch = null;
            returnButton = null;
            root = null;
        }
    }
}
